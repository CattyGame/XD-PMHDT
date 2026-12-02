using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AURA.Profile.Api.Privacy;

public sealed class PrivacyOrchestrator(
    IPrivacyStore store,
    IPrivacyOwnerClient ownerClient,
    ILogger<PrivacyOrchestrator> logger,
    int maxAttempts = 5)
{
    public const string NotComplianceNotice =
        "AURA self-service privacy export/erasure summary. This operational output is not a legal HIPAA or GDPR compliance certification.";

    private static readonly string[] OwnerServices = ["analysis", "billing", "notification"];
    private readonly int _maxAttempts = Math.Max(1, maxAttempts);

    public async Task<bool> ProcessNextAsync(CancellationToken ct)
    {
        var request = await store.ClaimNextPendingAsync(ct);
        if (request is null) return false;

        var leaseId = request.LeaseId ?? Guid.Empty;
        var progress = ParseProgress(request.OwnerProgressJson);

        try
        {
            if (string.Equals(request.Kind, "ACCESS_EXPORT", StringComparison.Ordinal))
            {
                await ProcessExportAsync(request, leaseId, progress, ct);
            }
            else if (string.Equals(request.Kind, "ERASE", StringComparison.Ordinal))
            {
                await ProcessEraseAsync(request, leaseId, progress, ct);
            }
            else
            {
                await store.CompleteRequestAsync(request.RequestId, leaseId, "REJECTED", ["UNSUPPORTED_PRIVACY_KIND"], null, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            try
            {
                await store.ReleaseLeaseAsync(request.RequestId, leaseId, CancellationToken.None);
            }
            catch
            {
                // Best effort; expired lease will be reclaimed cleanly.
            }
            throw;
        }
        catch (Exception ex)
        {
            var (isTransient, errorCode) = ClassifyFailure(ex, ct);
            var hasCommittedSideEffects = string.Equals(request.Kind, "ERASE", StringComparison.Ordinal)
                && progress.CompletedOwners.Count > 0;

            logger.LogWarning(
                "Privacy request {RequestId} attempt {Attempt}/{MaxAttempts} failed ({ErrorCode}, transient={Transient}, partialCommitted={Partial}).",
                request.RequestId, request.Attempts, _maxAttempts, errorCode, isTransient, hasCommittedSideEffects);

            if (isTransient && request.Attempts < _maxAttempts)
            {
                await store.ScheduleRetryAsync(request.RequestId, leaseId, request.Attempts, errorCode, ct);
                return true;
            }

            if (hasCommittedSideEffects)
            {
                var reasons = new HashSet<string>(progress.RetentionReasons, StringComparer.Ordinal)
                {
                    "OWNER_ERASURE_INCOMPLETE"
                };
                if (!string.IsNullOrWhiteSpace(errorCode))
                {
                    reasons.Add(errorCode);
                }
                await store.CompleteRequestAsync(
                    request.RequestId,
                    leaseId,
                    "PARTIAL",
                    reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray(),
                    null,
                    ct);
                return true;
            }

            await store.CompleteRequestAsync(request.RequestId, leaseId, "REJECTED", [errorCode], null, ct);
        }

        return true;
    }

    private async Task ProcessExportAsync(
        PrivacyRequestRecord request,
        Guid leaseId,
        PrivacyProgressState progress,
        CancellationToken ct)
    {
        var localProfile = await store.ExportLocalProfileAsync(request.AccountId, request.RequestId, ct);
        var reasons = new HashSet<string>(progress.RetentionReasons, StringComparer.Ordinal);

        foreach (var service in OwnerServices)
        {
            if (progress.CompletedOwners.Contains(service) && progress.ExportPayloads.ContainsKey(service))
            {
                continue;
            }

            var result = await ownerClient.ExportAsync(service, request.AccountId, request.RequestId, ct);
            if (result.AccountId != request.AccountId || !string.Equals(result.Service, service, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Owner service {service} returned mismatched accountId or service.");
            }

            progress.ExportPayloads[service] = result.Data.Clone();
            progress.CompletedOwners.Add(service);
            foreach (var r in result.RetentionReasons)
            {
                if (!string.IsNullOrWhiteSpace(r)) reasons.Add(r);
            }
            progress.RetentionReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToList();

            await store.SaveOwnerProgressAsync(request.RequestId, leaseId, SerializeProgress(progress), ct);
        }

        var bundle = new
        {
            requestId = request.RequestId,
            accountId = request.AccountId,
            generatedAt = DateTimeOffset.UtcNow,
            notice = NotComplianceNotice,
            profile = localProfile,
            services = progress.ExportPayloads
        };

        var bundleJson = JsonSerializer.Serialize(bundle, PrivacyJson.Options);
        var orderedReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var finalStatus = orderedReasons.Length > 0 ? "PARTIAL" : "COMPLETED";
        await store.CompleteRequestAsync(request.RequestId, leaseId, finalStatus, orderedReasons, bundleJson, ct);
    }

    private async Task ProcessEraseAsync(
        PrivacyRequestRecord request,
        Guid leaseId,
        PrivacyProgressState progress,
        CancellationToken ct)
    {
        var reasons = new HashSet<string>(progress.RetentionReasons, StringComparer.Ordinal);

        foreach (var service in OwnerServices)
        {
            if (progress.CompletedOwners.Contains(service))
            {
                continue;
            }

            var result = await ownerClient.EraseAsync(service, request.AccountId, request.RequestId, ct);
            if (result.AccountId != request.AccountId || !string.Equals(result.Service, service, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Owner service {service} returned mismatched accountId or service.");
            }
            if (!result.TombstoneRecorded)
            {
                throw new InvalidOperationException($"Owner service {service} did not record a tombstone.");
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

            progress.CompletedOwners.Add(service);
            progress.RetentionReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToList();
            await store.SaveOwnerProgressAsync(request.RequestId, leaseId, SerializeProgress(progress), ct);
        }

        if (!progress.CompletedOwners.Contains("profile"))
        {
            var local = await store.EraseLocalProfileAsync(request.AccountId, request.RequestId, ct);
            if (local.HasRetainedAudit)
            {
                reasons.Add("AUDIT_LOG_RETENTION");
            }
            if (local.HasRetainedClinicRecords)
            {
                reasons.Add("CLINIC_RECORD_RETENTION");
            }

            progress.CompletedOwners.Add("profile");
            progress.RetentionReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToList();
            await store.SaveOwnerProgressAsync(request.RequestId, leaseId, SerializeProgress(progress), ct);
        }

        var orderedReasons = reasons.OrderBy(x => x, StringComparer.Ordinal).ToArray();
        var finalStatus = orderedReasons.Length > 0 ? "PARTIAL" : "COMPLETED";
        await store.CompleteRequestAsync(request.RequestId, leaseId, finalStatus, orderedReasons, null, ct);
    }

    private static (bool IsTransient, string ErrorCode) ClassifyFailure(Exception ex, CancellationToken ct)
    {
        if (ex is PrivacyOwnerCallException poc)
        {
            return (poc.IsTransient, poc.ErrorCode);
        }
        if (ex is HttpRequestException or IOException or TimeoutException)
        {
            return (true, "OWNER_SERVICE_UNAVAILABLE");
        }
        if (ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return (true, "OWNER_SERVICE_UNAVAILABLE");
        }
        if (ex is NpgsqlException npg && npg.IsTransient)
        {
            return (true, "OWNER_SERVICE_UNAVAILABLE");
        }
        if (ex is JsonException)
        {
            return (false, "OWNER_CONTRACT_INVALID");
        }
        return (false, "OWNER_CONTRACT_OR_AUTH_ERROR");
    }

    private static PrivacyProgressState ParseProgress(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new PrivacyProgressState();
        }
        try
        {
            return JsonSerializer.Deserialize<PrivacyProgressState>(json, PrivacyJson.Options) ?? new PrivacyProgressState();
        }
        catch (JsonException)
        {
            return new PrivacyProgressState();
        }
    }

    private static string SerializeProgress(PrivacyProgressState state) =>
        JsonSerializer.Serialize(state, PrivacyJson.Options);

    private sealed class PrivacyProgressState
    {
        public HashSet<string> CompletedOwners { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> RetentionReasons { get; set; } = new();
        public Dictionary<string, JsonElement> ExportPayloads { get; set; } = new(StringComparer.Ordinal);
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
