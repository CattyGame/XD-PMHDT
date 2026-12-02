namespace AURA.Profile.Api.Privacy;

public sealed record CreatePrivacyRequestOutcome(
    bool Succeeded,
    int StatusCode,
    string ErrorCode,
    string ErrorMessage,
    PrivacyReceipt? Receipt);

public sealed record LocalProfileEraseOutcome(
    int RevokedGrants,
    int RevokedMemberships,
    bool HasRetainedAudit,
    bool TombstoneRecorded,
    int RevokedAssignments = 0,
    int ErasedPersonalPatients = 0,
    bool HasRetainedClinicRecords = false);

public interface IPrivacyStore
{
    Task<CreatePrivacyRequestOutcome> CreateRequestAsync(
        Guid accountId,
        string kind,
        string reason,
        string? idempotencyKey,
        string payloadSha256,
        CancellationToken ct);

    Task<PrivacyRequestRecord?> GetRequestForOwnerAsync(Guid accountId, Guid requestId, CancellationToken ct);

    Task<PrivacyRequestRecord?> ClaimNextPendingAsync(CancellationToken ct);

    Task SaveOwnerProgressAsync(
        Guid requestId,
        Guid leaseId,
        string ownerProgressJson,
        CancellationToken ct);

    Task ScheduleRetryAsync(
        Guid requestId,
        Guid leaseId,
        int attempts,
        string errorCode,
        CancellationToken ct);

    Task ReleaseLeaseAsync(
        Guid requestId,
        Guid leaseId,
        CancellationToken ct);

    Task CompleteRequestAsync(
        Guid requestId,
        Guid? leaseId,
        string status,
        IReadOnlyList<string> retentionReasons,
        string? exportBundleJson,
        CancellationToken ct);

    Task<ProfileSelfExportData> ExportLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct);

    Task<LocalProfileEraseOutcome> EraseLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct);

    Task<bool> IsTombstonedAsync(string subjectKind, Guid subjectId, CancellationToken ct);
}
