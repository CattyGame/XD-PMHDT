using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace AURA.Profile.Api;

public sealed record UserIdentityResolution(
    bool Succeeded, Guid AccountId, int StatusCode, string Code, string Message, bool Retryable, IReadOnlyList<string> Roles, string? Email = null, bool EmailVerified = false);

/// <summary>
/// Identity is the authority for Firebase verification and UID-to-account mapping.
/// No user identity is derived from request headers, GUIDs, or locally hashed UIDs.
/// </summary>
public sealed class UserIdentityResolver(IHttpClientFactory clients, IConfiguration configuration)
{
    private readonly SemaphoreSlim _tokenFetchLock = new(1, 1);
    private readonly object _tokenCacheLock = new();
    private CachedServiceToken? _cachedServiceToken;

    public async Task<UserIdentityResolution> ResolveAsync(HttpRequest request, CancellationToken ct)
    {
        var values = request.Headers.Authorization;
        if (values.Count != 1
            || !AuthenticationHeaderValue.TryParse(values[0], out var authorization)
            || !string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(authorization.Parameter)
            || authorization.Parameter.Any(char.IsWhiteSpace)
            || authorization.Parameter.Contains(','))
        {
            return Unauthorized();
        }

        var clientId = configuration["ServiceAuth:ClientId"];
        var clientSecret = configuration["ServiceAuth:ClientSecret"];
        if (clientId != "profile-api" || string.IsNullOrWhiteSpace(clientSecret))
        {
            return Unavailable();
        }

        try
        {
            var identity = clients.CreateClient("IdentityClient");
            var (serviceToken, fromCache) = await GetServiceTokenAsync(
                identity, request, clientId, clientSecret, forceRefresh: false, ct);
            if (string.IsNullOrWhiteSpace(serviceToken))
            {
                return Unavailable();
            }

            using var contextResponse = await SendContextRequestAsync(
                identity, request, serviceToken, authorization.Parameter, ct);
            HttpResponseMessage? retryResponse = null;
            var activeResponse = contextResponse;
            try
            {
                if (fromCache && contextResponse.StatusCode == HttpStatusCode.Forbidden)
                {
                    InvalidateCachedServiceToken(serviceToken);
                    var (refreshedToken, _) = await GetServiceTokenAsync(
                        identity, request, clientId, clientSecret, forceRefresh: true, ct);
                    if (string.IsNullOrWhiteSpace(refreshedToken))
                    {
                        return Unavailable();
                    }
                    retryResponse = await SendContextRequestAsync(
                        identity, request, refreshedToken, authorization.Parameter, ct);
                    activeResponse = retryResponse;
                }

                if (activeResponse.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return Unauthorized();
                }
                if (activeResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    return Failure(409, "ERR_PROFILE_NOT_READY", "Tài khoản chưa hoàn tất bootstrap hồ sơ.", true);
                }
                if (activeResponse.StatusCode != HttpStatusCode.OK)
                {
                    // A 403 here rejects this service's scope/audience, not the user's account status.
                    return Unavailable();
                }
                var resolved = await activeResponse.Content.ReadFromJsonAsync<IdentityContext>(cancellationToken: ct);
                if (resolved is null || resolved.AccountId == Guid.Empty
                    || string.IsNullOrWhiteSpace(resolved.AccountStatus))
                {
                    return Unavailable();
                }
                if (!string.Equals(resolved.AccountStatus, "ACTIVE", StringComparison.Ordinal))
                {
                    return Failure(403, "ERR_ACCOUNT_DISABLED", "Tài khoản không ở trạng thái hoạt động.", false);
                }
                return new(true, resolved.AccountId, 200, string.Empty, string.Empty, false, resolved.Roles ?? Array.Empty<string>(), resolved.Email, resolved.EmailVerified);
            }
            finally
            {
                retryResponse?.Dispose();
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException
            or IOException or JsonException or OperationCanceledException)
        {
            return Unavailable();
        }
    }

    private async Task<(string? Token, bool FromCache)> GetServiceTokenAsync(
        HttpClient identity,
        HttpRequest request,
        string clientId,
        string clientSecret,
        bool forceRefresh,
        CancellationToken ct)
    {
        var credentialDigest = ComputeCredentialDigest(clientId, clientSecret);
        if (!forceRefresh && TryGetCachedToken(credentialDigest, out var cached))
        {
            return (cached, true);
        }

        await _tokenFetchLock.WaitAsync(ct);
        try
        {
            if (!forceRefresh && TryGetCachedToken(credentialDigest, out cached))
            {
                return (cached, true);
            }

            using var tokenMessage = new HttpRequestMessage(HttpMethod.Post, "/internal/v1/identity/service-tokens")
            {
                Content = JsonContent.Create(new
                {
                    clientId,
                    clientSecret,
                    audience = "aura-identity",
                    scope = "identity:context"
                })
            };
            ForwardCorrelation(request, tokenMessage);
            using var tokenResponse = await identity.SendAsync(tokenMessage, ct);
            if (tokenResponse.StatusCode != HttpStatusCode.OK)
            {
                return (null, false);
            }
            var issued = await tokenResponse.Content.ReadFromJsonAsync<IssuedServiceToken>(cancellationToken: ct);
            if (issued is null || string.IsNullOrWhiteSpace(issued.AccessToken)
                || !string.Equals(issued.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase))
            {
                return (null, false);
            }

            var ttlSeconds = issued.ExpiresIn is > 0 and <= 3600
                ? Math.Max(1, issued.ExpiresIn.Value - Math.Min(30, Math.Max(1, issued.ExpiresIn.Value / 5)))
                : 30;
            var expiresAt = DateTimeOffset.UtcNow.AddSeconds(ttlSeconds);
            lock (_tokenCacheLock)
            {
                _cachedServiceToken = new CachedServiceToken(credentialDigest, issued.AccessToken, expiresAt);
            }
            return (issued.AccessToken, false);
        }
        finally
        {
            _tokenFetchLock.Release();
        }
    }

    private bool TryGetCachedToken(string credentialDigest, out string token)
    {
        lock (_tokenCacheLock)
        {
            if (_cachedServiceToken is { } cached
                && string.Equals(cached.CredentialDigest, credentialDigest, StringComparison.Ordinal)
                && DateTimeOffset.UtcNow < cached.RefreshBeforeUtc)
            {
                token = cached.Token;
                return true;
            }
        }
        token = string.Empty;
        return false;
    }

    private void InvalidateCachedServiceToken(string token)
    {
        lock (_tokenCacheLock)
        {
            if (_cachedServiceToken is { } cached && string.Equals(cached.Token, token, StringComparison.Ordinal))
            {
                _cachedServiceToken = null;
            }
        }
    }

    private static string ComputeCredentialDigest(string clientId, string clientSecret) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{clientId}\0{clientSecret}")));

    private static async Task<HttpResponseMessage> SendContextRequestAsync(
        HttpClient identity,
        HttpRequest request,
        string serviceToken,
        string userBearerToken,
        CancellationToken ct)
    {
        using var contextMessage = new HttpRequestMessage(HttpMethod.Post, "/internal/v1/identity/context");
        contextMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", serviceToken);
        // Ignore client-supplied X-User-Authorization; copy only the actual public bearer token.
        contextMessage.Headers.Add("X-User-Authorization", "Bearer " + userBearerToken);
        ForwardCorrelation(request, contextMessage);
        return await identity.SendAsync(contextMessage, ct);
    }

    private static void ForwardCorrelation(HttpRequest request, HttpRequestMessage message)
    {
        if (request.HttpContext.Items["CorrelationId"] is string correlationId
            && correlationId.Length is > 0 and <= 64
            && correlationId.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))
        {
            message.Headers.Add("X-Correlation-Id", correlationId);
        }
    }

    private static UserIdentityResolution Failure(int status, string code, string message, bool retryable) =>
        new(false, Guid.Empty, status, code, message, retryable, Array.Empty<string>());

    private static UserIdentityResolution Unauthorized() =>
        Failure(401, "ERR_UNAUTHORIZED", "Cần Firebase ID token hợp lệ để truy cập hồ sơ.", false);

    private static UserIdentityResolution Unavailable() =>
        Failure(503, "ERR_IDENTITY_DEPENDENCY_UNAVAILABLE", "Chưa thể xác minh danh tính qua Identity.", true);

    private sealed record CachedServiceToken(string CredentialDigest, string Token, DateTimeOffset RefreshBeforeUtc);
    private sealed record IssuedServiceToken(string? AccessToken, string? TokenType, int? ExpiresIn = null);
    private sealed record IdentityContext(Guid AccountId, string? AccountStatus, IReadOnlyList<string>? Roles, string? Email, bool EmailVerified);
}
