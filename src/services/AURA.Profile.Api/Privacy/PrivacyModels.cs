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
    DateTimeOffset? CompletedAt,
    Guid? LeaseId = null,
    int Attempts = 0,
    string OwnerProgressJson = "{}",
    string? LastErrorCode = null,
    DateTimeOffset? ExportExpiresAt = null);

public sealed record OwnerPrivacyExportResult(
    [property: JsonRequired] string Service,
    [property: JsonRequired] Guid AccountId,
    [property: JsonRequired] int RecordCount,
    [property: JsonRequired] JsonElement Data,
    [property: JsonRequired] IReadOnlyList<string> RetentionReasons);

public sealed record OwnerPrivacyEraseResult(
    [property: JsonRequired] string Service,
    [property: JsonRequired] Guid AccountId,
    [property: JsonRequired] bool Retained,
    [property: JsonRequired] IReadOnlyList<string> RetentionReasons,
    [property: JsonRequired] int ErasedCount,
    [property: JsonRequired] int DeletedBlobs,
    int InvalidatedCaches,
    int InvalidatedTokens,
    [property: JsonRequired] bool TombstoneRecorded);

public sealed record ProfileSelfExportData(
    Guid AccountId,
    object? Profile,
    IReadOnlyList<object> Patients,
    IReadOnlyList<object> Memberships,
    IReadOnlyList<object> CameraGrants,
    IReadOnlyList<object> DoctorAssignments);
