using System.Text.Json;
using System.Text.Json.Serialization;

namespace AURA.Profile.Api.Privacy;

public static class PrivacyJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
}

public sealed record PrivacyRequestBody(
    [property: JsonRequired] string Kind,
    [property: JsonRequired] string Reason);

public sealed record PrivacyReceipt(
    Guid RequestId,
    string Status,
    IReadOnlyList<string> RetentionReasons,
    string StatusUrl);

public sealed record PrivacyRequestRecord(
    Guid RequestId,
    Guid AccountId,
    string Kind,
    string Reason,
    string Status,
    IReadOnlyList<string> RetentionReasons,
    string? ExportBundleJson,
    string? IdempotencyKey,
    string? PayloadSha256,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? CompletedAt);

public sealed record OwnerPrivacyExportResult(
    string Service,
    Guid AccountId,
    int RecordCount,
    JsonElement Data,
    IReadOnlyList<string> RetentionReasons);

public sealed record OwnerPrivacyEraseResult(
    string Service,
    Guid AccountId,
    bool Retained,
    IReadOnlyList<string> RetentionReasons,
    int ErasedCount,
    int DeletedBlobs,
    int InvalidatedCachesOrTokens,
    bool TombstoneRecorded);

public sealed record ProfileSelfExportData(
    Guid AccountId,
    object? Profile,
    IReadOnlyList<object> Patients,
    IReadOnlyList<object> Memberships,
    IReadOnlyList<object> CameraGrants,
    IReadOnlyList<object> DoctorAssignments);
