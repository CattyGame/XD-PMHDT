using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace AURA.Profile.Api.Privacy;

public interface IPrivacyOwnerClient
{
    Task<OwnerPrivacyExportResult> ExportAsync(string service, Guid accountId, Guid requestId, CancellationToken ct);
    Task<OwnerPrivacyEraseResult> EraseAsync(string service, Guid accountId, Guid requestId, CancellationToken ct);
}

public sealed class PrivacyOwnerCallException(
    string service,
    int statusCode,
    bool isTransient,
    string errorCode,
    string message) : Exception(message)
{
    public string Service { get; } = service;
    public int StatusCode { get; } = statusCode;
    public bool IsTransient { get; } = isTransient;
    public string ErrorCode { get; } = errorCode;
}

public sealed class HttpPrivacyOwnerClient(IHttpClientFactory clients, IConfiguration configuration) : IPrivacyOwnerClient
{
    private static readonly Dictionary<string, (string ClientName, string Audience, string Scope, string BasePath)> Targets =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["analysis"] = ("AnalysisClient", "aura-analysis", "analysis:privacy", "/internal/v1/analysis/privacy"),
            ["billing"] = ("BillingClient", "aura-billing", "billing:privacy", "/internal/v1/billing/privacy"),
            ["notification"] = ("NotificationClient", "aura-notification", "notification:privacy", "/internal/v1/notification/privacy")
        };

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private readonly Dictionary<string, (string Token, string Secret, DateTimeOffset RefreshAt)> _tokenCache =
        new(StringComparer.OrdinalIgnoreCase);

    public async Task<OwnerPrivacyExportResult> ExportAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
    {
        using var response = await SendAsync(service, "export", accountId, requestId, ct);
        OwnerPrivacyExportResult? result;
        try
        {
            result = await response.Content.ReadFromJsonAsync<OwnerPrivacyExportResult>(PrivacyJson.Options, ct);
        }
        catch (JsonException)
        {
            throw new PrivacyOwnerCallException(service, (int)response.StatusCode, false, "OWNER_CONTRACT_INVALID",
                $"Owner privacy export contract mismatch on {service}.");
        }

        if (result is null
            || !string.Equals(result.Service, service, StringComparison.OrdinalIgnoreCase)
            || result.AccountId != accountId
            || result.RecordCount < 0
            || result.RetentionReasons is null
            || result.Data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            throw new PrivacyOwnerCallException(service, (int)response.StatusCode, false, "OWNER_CONTRACT_INVALID",
                $"Owner privacy export returned incomplete or mismatched payload for {service}.");
        }

        return result;
    }

    public async Task<OwnerPrivacyEraseResult> EraseAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
    {
        using var response = await SendAsync(service, "erase", accountId, requestId, ct);
        try
        {
            if (string.Equals(service, "notification", StringComparison.OrdinalIgnoreCase))
            {
                var tokenDto = await response.Content.ReadFromJsonAsync<TokenOwnerEraseResponse>(PrivacyJson.Options, ct);
                if (tokenDto is null
                    || !string.Equals(tokenDto.Service, service, StringComparison.OrdinalIgnoreCase)
                    || tokenDto.AccountId != accountId
                    || tokenDto.RetentionReasons is null
                    || tokenDto.ErasedCount < 0
                    || tokenDto.DeletedBlobs < 0
                    || tokenDto.InvalidatedTokens < 0
                    || !tokenDto.TombstoneRecorded)
                {
                    throw new PrivacyOwnerCallException(service, (int)response.StatusCode, false, "OWNER_CONTRACT_INVALID",
                        $"Owner privacy erase returned invalid or incomplete payload for {service}.");
                }

                return new OwnerPrivacyEraseResult(
                    tokenDto.Service,
                    tokenDto.AccountId,
                    tokenDto.Retained,
                    tokenDto.RetentionReasons,
                    tokenDto.ErasedCount,
                    tokenDto.DeletedBlobs,
                    0,
                    tokenDto.InvalidatedTokens,
                    tokenDto.TombstoneRecorded);
            }

            var cacheDto = await response.Content.ReadFromJsonAsync<CacheOwnerEraseResponse>(PrivacyJson.Options, ct);
            if (cacheDto is null
                || !string.Equals(cacheDto.Service, service, StringComparison.OrdinalIgnoreCase)
                || cacheDto.AccountId != accountId
                || cacheDto.RetentionReasons is null
                || cacheDto.ErasedCount < 0
                || cacheDto.DeletedBlobs < 0
                || cacheDto.InvalidatedCaches < 0
                || !cacheDto.TombstoneRecorded)
            {
                throw new PrivacyOwnerCallException(service, (int)response.StatusCode, false, "OWNER_CONTRACT_INVALID",
                    $"Owner privacy erase returned invalid or incomplete payload for {service}.");
            }

            return new OwnerPrivacyEraseResult(
                cacheDto.Service,
                cacheDto.AccountId,
                cacheDto.Retained,
                cacheDto.RetentionReasons,
                cacheDto.ErasedCount,
                cacheDto.DeletedBlobs,
                cacheDto.InvalidatedCaches,
                0,
                cacheDto.TombstoneRecorded);
        }
        catch (JsonException)
        {
            throw new PrivacyOwnerCallException(service, (int)response.StatusCode, false, "OWNER_CONTRACT_INVALID",
                $"Owner privacy erase contract mismatch on {service}.");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        string service,
        string action,
        Guid accountId,
        Guid requestId,
        CancellationToken ct)
    {
        if (!Targets.TryGetValue(service, out var target))
            throw new ArgumentException($"Unknown privacy owner service: {service}", nameof(service));

        var token = await IssueServiceTokenAsync(service, target.Audience, target.Scope, ct);
        var client = clients.CreateClient(target.ClientName);
        using var message = new HttpRequestMessage(HttpMethod.Post, $"{target.BasePath}/{action}")
        {
            Content = JsonContent.Create(new { accountId, requestId })
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(message, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
        {
            throw new PrivacyOwnerCallException(service, 503, true, "OWNER_SERVICE_UNAVAILABLE",
                $"Owner privacy {action} transport failed on {service}.");
        }

        if (!response.IsSuccessStatusCode)
        {
            var statusCode = (int)response.StatusCode;
            response.Dispose();
            var isTransient = statusCode >= 500 || response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
            var errorCode = isTransient ? "OWNER_SERVICE_UNAVAILABLE" : "OWNER_CONTRACT_OR_AUTH_ERROR";
            throw new PrivacyOwnerCallException(service, statusCode, isTransient, errorCode,
                $"Owner privacy {action} failed on {service} with {statusCode}.");
        }
        return response;
    }

    private async Task<string> IssueServiceTokenAsync(string service, string audience, string scope, CancellationToken ct)
    {
        var clientId = configuration["ServiceAuth:ClientId"];
        var clientSecret = configuration["ServiceAuth:ClientSecret"];
        if (clientId != "profile-api" || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new PrivacyOwnerCallException(service, 503, false, "OWNER_CONTRACT_OR_AUTH_ERROR",
                "Profile service credentials are not configured.");
        }

        await _tokenLock.WaitAsync(ct);
        try
        {
            if (_tokenCache.TryGetValue(service, out var cached)
                && string.Equals(cached.Secret, clientSecret, StringComparison.Ordinal)
                && cached.RefreshAt > DateTimeOffset.UtcNow)
            {
                return cached.Token;
            }

            HttpResponseMessage issued;
            try
            {
                issued = await clients.CreateClient("IdentityClient").PostAsJsonAsync(
                    "/internal/v1/identity/service-tokens",
                    new { clientId, clientSecret, audience, scope },
                    ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
            {
                throw new PrivacyOwnerCallException(service, 503, true, "OWNER_SERVICE_UNAVAILABLE",
                    $"Identity service token call failed for {audience}/{scope}.");
            }

            using (issued)
            {
                if (!issued.IsSuccessStatusCode)
                {
                    var statusCode = (int)issued.StatusCode;
                    var isTransient = statusCode >= 500 || issued.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;
                    throw new PrivacyOwnerCallException(service, statusCode, isTransient,
                        isTransient ? "OWNER_SERVICE_UNAVAILABLE" : "OWNER_CONTRACT_OR_AUTH_ERROR",
                        $"Failed to acquire service token for {audience}/{scope} ({statusCode}).");
                }

                TokenResponse? token;
                try
                {
                    token = await issued.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
                }
                catch (JsonException)
                {
                    throw new PrivacyOwnerCallException(service, 503, false, "OWNER_CONTRACT_INVALID",
                        "Identity returned an invalid service token payload.");
                }

                if (string.IsNullOrWhiteSpace(token?.AccessToken)
                    || (!string.IsNullOrWhiteSpace(token.TokenType) && !string.Equals(token.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new PrivacyOwnerCallException(service, 503, false, "OWNER_CONTRACT_INVALID",
                        "Identity returned an empty or unsupported service token.");
                }

                var ttlSeconds = token.ExpiresIn is > 0 and <= 300 ? token.ExpiresIn : 60;
                var refreshAt = DateTimeOffset.UtcNow.AddSeconds(Math.Max(5, ttlSeconds - 30));
                _tokenCache[service] = (token.AccessToken, clientSecret, refreshAt);
                return token.AccessToken;
            }
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    private sealed record TokenResponse(string? AccessToken, string? TokenType, int ExpiresIn);

    private sealed record CacheOwnerEraseResponse(
        [property: JsonRequired] string Service,
        [property: JsonRequired] Guid AccountId,
        [property: JsonRequired] bool Retained,
        [property: JsonRequired] IReadOnlyList<string> RetentionReasons,
        [property: JsonRequired] int ErasedCount,
        [property: JsonRequired] int DeletedBlobs,
        [property: JsonRequired] int InvalidatedCaches,
        [property: JsonRequired] bool TombstoneRecorded);

    private sealed record TokenOwnerEraseResponse(
        [property: JsonRequired] string Service,
        [property: JsonRequired] Guid AccountId,
        [property: JsonRequired] bool Retained,
        [property: JsonRequired] IReadOnlyList<string> RetentionReasons,
        [property: JsonRequired] int ErasedCount,
        [property: JsonRequired] int DeletedBlobs,
        [property: JsonRequired] int InvalidatedTokens,
        [property: JsonRequired] bool TombstoneRecorded);
}
