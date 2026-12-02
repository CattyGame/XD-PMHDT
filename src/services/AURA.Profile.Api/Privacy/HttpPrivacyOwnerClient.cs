using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace AURA.Profile.Api.Privacy;

public interface IPrivacyOwnerClient
{
    Task<OwnerPrivacyExportResult> ExportAsync(string service, Guid accountId, Guid requestId, CancellationToken ct);
    Task<OwnerPrivacyEraseResult> EraseAsync(string service, Guid accountId, Guid requestId, CancellationToken ct);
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

    public async Task<OwnerPrivacyExportResult> ExportAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
    {
        using var response = await SendAsync(service, "export", accountId, requestId, ct);
        var result = await response.Content.ReadFromJsonAsync<OwnerPrivacyExportResult>(PrivacyJson.Options, ct);
        return result ?? throw new HttpRequestException($"Empty privacy export response from {service}.");
    }

    public async Task<OwnerPrivacyEraseResult> EraseAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
    {
        using var response = await SendAsync(service, "erase", accountId, requestId, ct);
        var result = await response.Content.ReadFromJsonAsync<OwnerPrivacyEraseResult>(PrivacyJson.Options, ct);
        return result ?? throw new HttpRequestException($"Empty privacy erase response from {service}.");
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

        var token = await IssueServiceTokenAsync(target.Audience, target.Scope, ct);
        var client = clients.CreateClient(target.ClientName);
        using var message = new HttpRequestMessage(HttpMethod.Post, $"{target.BasePath}/{action}")
        {
            Content = JsonContent.Create(new { accountId, requestId })
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(message, ct);
        if (!response.IsSuccessStatusCode)
        {
            response.Dispose();
            throw new HttpRequestException($"Owner privacy {action} failed on {service} with {(int)response.StatusCode}.");
        }
        return response;
    }

    private async Task<string> IssueServiceTokenAsync(string audience, string scope, CancellationToken ct)
    {
        var clientId = configuration["ServiceAuth:ClientId"];
        var clientSecret = configuration["ServiceAuth:ClientSecret"];
        if (clientId != "profile-api" || string.IsNullOrWhiteSpace(clientSecret))
            throw new HttpRequestException("Profile service credentials are not configured.");

        using var issued = await clients.CreateClient("IdentityClient").PostAsJsonAsync(
            "/internal/v1/identity/service-tokens",
            new { clientId, clientSecret, audience, scope },
            ct);
        if (!issued.IsSuccessStatusCode)
            throw new HttpRequestException($"Failed to acquire service token for {audience}/{scope}.");

        var token = await issued.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken: ct);
        if (string.IsNullOrWhiteSpace(token?.AccessToken))
            throw new HttpRequestException("Identity returned an empty service token.");

        return token.AccessToken;
    }

    private sealed record TokenResponse(string? AccessToken);
}
