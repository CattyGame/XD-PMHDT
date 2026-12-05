using System.Text.Json.Serialization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace AURA.Analysis.Api.Upload;

public sealed record PatientHistoryItem(Guid AnalysisId, Guid BatchId, string ProcessingStatus,
    string ReviewStatus, DateTime CreatedAt);
public sealed record PatientHistoryResponse(Guid PatientId, IReadOnlyList<PatientHistoryItem> Items,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] Guid? NextBeforeId);

public interface IPatientHistoryRepository
{
    Task<IReadOnlyList<PatientHistoryItem>> ListAsync(Guid tenantId, Guid clinicId, Guid patientId,
        int limit, Guid? beforeId, CancellationToken ct);
}

public sealed class PatientHistoryService(IPatientHistoryRepository repository, IPatientAccessResolver access)
{
    public async Task<PatientHistoryResponse> GetAsync(Guid actor, Guid clinic, Guid patient, int limit,
        Guid? beforeId, string? correlationId, CancellationToken ct)
    {
        if (actor == Guid.Empty) throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Cần xác thực tài khoản.");
        if (patient == Guid.Empty) throw new UploadFailure(404, "ERR_NOT_FOUND", "Không tìm thấy tài nguyên.");
        if (clinic == Guid.Empty || limit is < 1 or > 100 || beforeId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("history", "invalid_selector_or_page"));
        // No analysisId: a case-only assignment must not grant longitudinal history.
        var decision = await access.ResolveAsync(new(actor, clinic, patient, "ANALYSIS_READ")
            { CorrelationId = correlationId }, ct);
        if (!decision.Allowed || decision.TenantId == Guid.Empty || decision.TenantKind != "CLINIC" || decision.OwnerPrincipalId != clinic)
            throw new UploadFailure(404, "ERR_NOT_FOUND", "Không tìm thấy tài nguyên.");
        var rows = await repository.ListAsync(decision.TenantId, clinic, patient, limit + 1, beforeId, ct);
        return new(patient, rows.Take(limit).ToArray(), rows.Count > limit ? rows[limit - 1].AnalysisId : null);
    }
}

public sealed record PersonalAnalysisHistoryItem(Guid AnalysisId, Guid BatchId, string ProcessingStatus,
    string ReviewStatus, DateTime CreatedAt);
public sealed record PersonalAnalysisHistoryResponse(IReadOnlyList<PersonalAnalysisHistoryItem> Items,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? NextCursor);
public sealed record PersonalHistoryRow(Guid TenantId, PersonalAnalysisHistoryItem Item);
internal sealed record PersonalHistoryCursor(Guid ActorId, Guid TenantId, long CreatedAtTicks, Guid AnalysisId);

public interface IPersonalAnalysisHistoryRepository
{
    Task<IReadOnlyList<PersonalHistoryRow>> ListAsync(Guid actorId, Guid? tenantId, DateTime? afterCreatedAt,
        Guid? afterAnalysisId, int limit, CancellationToken ct);
}

public sealed class PersonalAnalysisHistoryService(IPersonalAnalysisHistoryRepository repository)
{
    public async Task<PersonalAnalysisHistoryResponse> GetAsync(Guid actorId, int limit, string? cursor, CancellationToken ct)
    {
        if (actorId == Guid.Empty) throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Cần xác thực tài khoản.");
        if (limit is < 1 or > 100) throw UploadFailure.Validation(new ErrorDetail("limit", "must_be_between_1_and_100"));
        var position = Decode(cursor, actorId);
        var rows = await repository.ListAsync(actorId, position?.TenantId,
            position is null ? null : new DateTime(position.CreatedAtTicks, DateTimeKind.Utc), position?.AnalysisId, limit + 1, ct);
        if(rows.Select(x=>x.TenantId).Distinct().Skip(1).Any())
            throw UploadFailure.Dependency("Personal tenant binding");
        var page = rows.Take(limit).ToArray();
        var next = rows.Count > limit && page.Length > 0
            ? Encode(new(actorId, page[^1].TenantId, page[^1].Item.CreatedAt.Ticks, page[^1].Item.AnalysisId)) : null;
        return new(page.Select(x => x.Item).ToArray(), next);
    }

    private static string Encode(PersonalHistoryCursor cursor) => Base64UrlTextEncoder.Encode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cursor)));
    private static PersonalHistoryCursor? Decode(string? value, Guid actorId)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            if (value.Length > 512) throw new FormatException();
            var cursor = JsonSerializer.Deserialize<PersonalHistoryCursor>(Base64UrlTextEncoder.Decode(value));
            if (cursor is null || cursor.ActorId != actorId || cursor.TenantId == Guid.Empty || cursor.AnalysisId == Guid.Empty
                || cursor.CreatedAtTicks < DateTime.MinValue.Ticks || cursor.CreatedAtTicks > DateTime.MaxValue.Ticks) throw new FormatException();
            return cursor;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        { throw UploadFailure.Validation(new ErrorDetail("cursor", "invalid_or_out_of_scope")); }
    }
}
