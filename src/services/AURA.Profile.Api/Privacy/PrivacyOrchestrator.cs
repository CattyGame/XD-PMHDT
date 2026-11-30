using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AURA.Profile.Api.Privacy;

public sealed class PrivacyOrchestrator(
    IPrivacyStore store,
    IPrivacyOwnerClient ownerClient,
    ILogger<PrivacyOrchestrator> logger)
{
    public const string NotComplianceNotice =
        "AURA self-service privacy export/erasure summary. This operational output is not a legal HIPAA or GDPR compliance certification.";

    private static readonly string[] OwnerServices = ["analysis", "billing", "notification"];

    public async Task<bool> ProcessNextAsync(CancellationToken ct)
    {
        var request = await store.ClaimNextPendingAsync(ct);
        if (request is null) return false;

        try
        {
            if (string.Equals(request.Kind, "ACCESS_EXPORT", StringComparison.Ordinal))
            {
                await ProcessExportAsync(request, ct);
            }
            else if (string.Equals(request.Kind, "ERASE", StringComparison.Ordinal))
            {
                await ProcessEraseAsync(request, ct);
            }
            else
            {
                await store.CompleteRequestAsync(request.RequestId, "REJECTED", ["UNSUPPORTED_PRIVACY_KIND"], null, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Privacy request {RequestId} rejected due to owner orchestration failure: {ErrorType}",
                request.RequestId, ex.GetType().Name);
            await store.CompleteRequestAsync(request.RequestId, "REJECTED", ["OWNER_SERVICE_UNAVAILABLE"], null, ct);
        }

        return true;
    }

    private async Task ProcessExportAsync(PrivacyRequestRecord request, CancellationToken ct)
    {
        var localProfile = await store.ExportLocalProfileAsync(request.AccountId, request.RequestId, ct);
        var ownerExports = new Dictionary<string, object>(StringComparer.Ordinal);
        var reasons = new HashSet<string>(StringComparer.Ordinal);

        foreach (var service in OwnerServices)
        {
            var result = await ownerClient.ExportAsync(service, request.AccountId, request.RequestId, ct);
            if (result.AccountId != request.AccountId)
            {
                throw new InvalidOperationException($"Owner service {service} returned mismatched accountId.");
            }
            ownerExports[service] = result.Data;
            foreach (var r in result.RetentionReasons)
            {
                if (!string.IsNullOrWhiteSpace(r)) reasons.Add(r);
            }
        }

        var bundle = new
        {
            requestId = request.RequestId,
            accountId = request.AccountId,
            generatedAt = DateTimeOffset.UtcNow,
            notice = NotComplianceNotice,
            profile = localProfile,
            services = ownerExports
        };

        var bundleJson = JsonSerializer.Serialize(bundle, PrivacyJson.Options);
        var finalStatus = reasons.Count > 0 ? "PARTIAL" : "COMPLETED";
        await store.CompleteRequestAsync(request.RequestId, finalStatus, reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray(), bundleJson, ct);
    }

    private async Task ProcessEraseAsync(PrivacyRequestRecord request, CancellationToken ct)
    {
        var reasons = new HashSet<string>(StringComparer.Ordinal);

        foreach (var service in OwnerServices)
        {
            var result = await ownerClient.EraseAsync(service, request.AccountId, request.RequestId, ct);
            if (result.AccountId != request.AccountId)
            {
                throw new InvalidOperationException($"Owner service {service} returned mismatched accountId.");
            }
            if (result.Retained || result.RetentionReasons.Count > 0)
            {
                foreach (var r in result.RetentionReasons)
                {
                    if (!string.IsNullOrWhiteSpace(r)) reasons.Add(r);
                }
                if (result.RetentionReasons.Count == 0)
                {
                    reasons.Add($"{service.ToUpperInvariant()}_RETENTION");
                }
            }
        }

        var local = await store.EraseLocalProfileAsync(request.AccountId, request.RequestId, ct);
        if (local.HasRetainedAudit)
        {
            reasons.Add("AUDIT_LOG_RETENTION");
        }

        var orderedReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var finalStatus = orderedReasons.Length > 0 ? "PARTIAL" : "COMPLETED";
        await store.CompleteRequestAsync(request.RequestId, finalStatus, orderedReasons, null, ct);
    }
}

public sealed class PrivacyRequestWorker(
    PrivacyOrchestrator orchestrator,
    ILogger<PrivacyRequestWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await orchestrator.ProcessNextAsync(stoppingToken);
                if (!processed)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(500), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning("PrivacyRequestWorker iteration failed: {ErrorType}", ex.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }
}
