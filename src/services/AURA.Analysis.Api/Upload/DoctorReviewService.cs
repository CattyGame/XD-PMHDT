using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.AspNetCore.Http;

namespace AURA.Analysis.Api.Upload;

public sealed record ClinicalReviewData(string DrFinding, string Conclusion, string Recommendation,
    int AiResultVersion, string CdsVersion)
{
    public EncounterReviewData? EncounterReview { get; init; }
    public ClinicalContextData? ClinicalContext { get; init; }
    public CadV2ReviewData? CadV2Review { get; init; }
    public SystemicReviewData? SystemicReview { get; init; }
}

public sealed record DoctorReviewRequest(
    bool IsApproved,
    int BaseVersion,
    string? CorrectedRiskLevel = null,
    string? Reason = null,
    string? DoctorNotes = null,
    string? IcdrLevel = null)
{
    public ClinicalReviewData? ClinicalReview { get; init; }
}

public sealed record DoctorReviewDto(
    Guid ReviewId,
    Guid AnalysisId,
    int Version,
    bool IsApproved,
    string? CorrectedRiskLevel,
    string? DoctorNotes,
    Guid DoctorId,
    DateTimeOffset CreatedAt,
    string? Reason,
    int AiResultVersion,
    string? IcdrLevel = null)
{
    public ClinicalReviewData? ClinicalReview { get; init; }
}

public sealed record DoctorReviewCommand(
    Guid AnalysisId,
    Guid TenantId,
    Guid PatientId,
    Guid DoctorId,
    int BaseVersion,
    bool IsApproved,
    string? CorrectedRiskLevel,
    string? Reason,
    string? DoctorNotes,
    string? IcdrLevel,
    string CorrelationId)
{
    public ClinicalReviewData? ClinicalReview { get; init; }
}

public interface IDoctorReviewRepository
{
    Task<DoctorReviewDto> SubmitAsync(DoctorReviewCommand command, CancellationToken ct);
}

public sealed class DoctorReviewService(
    IAnalysisQueryRepository analyses,
    IPatientAccessResolver access,
    IDoctorReviewRepository reviews)
{
    public async Task<DoctorReviewDto> SubmitAsync(Guid doctorId, Guid? clinicId, Guid analysisId,
        DoctorReviewRequest request, string correlationId, CancellationToken ct)
    {
        Validate(request);
        var identity = await analyses.FindIdentityAsync(analysisId, ct)
            ?? throw new UploadFailure(404, "ERR_NOT_FOUND", "Không tìm thấy tài nguyên.");

        var decision = await access.ResolveAsync(new PatientAccessRequest(
            doctorId, clinicId, identity.PatientId, "DOCTOR_REVIEW", analysisId)
        {
            CorrelationId = correlationId
        }, ct);
        if (!decision.Allowed || decision.TenantId != identity.TenantId || decision.OwnerPrincipalId != identity.OwnerId)
            throw new UploadFailure(403, "ERR_FORBIDDEN", "Bác sĩ chưa được phân công cho ca bệnh này.");

        var sourceIds=(request.ClinicalReview?.CadV2Review?.Source?.Views.Select(v=>v.AnalysisId) ?? [])
            .Concat(request.ClinicalReview?.EncounterReview?.Source.Views.Select(v=>v.AnalysisId) ?? []).Distinct();
        foreach (var sourceId in sourceIds)
            {
                var sourceAccess = await access.ResolveAsync(new PatientAccessRequest(doctorId, clinicId,
                    identity.PatientId, "DOCTOR_REVIEW", sourceId) { CorrelationId = correlationId }, ct);
                if (!sourceAccess.Allowed || sourceAccess.TenantId != identity.TenantId
                    || sourceAccess.OwnerPrincipalId != identity.OwnerId)
                    throw new UploadFailure(403, "ERR_FORBIDDEN", "Chưa được phân công xem đủ các ảnh trong lượt khám.");
            }
        return await reviews.SubmitAsync(new DoctorReviewCommand(
            analysisId, identity.TenantId, identity.PatientId, doctorId, request.BaseVersion,
            request.IsApproved, request.CorrectedRiskLevel?.Trim().ToUpperInvariant(),
            request.Reason?.Trim(), request.DoctorNotes?.Trim(), request.IcdrLevel?.Trim().ToUpperInvariant(), correlationId)
        {
            ClinicalReview = request.ClinicalReview is { } clinical ? clinical with
            {
                DrFinding = clinical.DrFinding.Trim().ToUpperInvariant(),
                Conclusion = clinical.Conclusion.Trim(),
                Recommendation = clinical.Recommendation.Trim(),
                ClinicalContext = EncounterReview.NormalizeContext(clinical.ClinicalContext),
                SystemicReview = clinical.SystemicReview is { } systemic ? systemic with
                {
                    Findings = systemic.Findings.Select(row => row with { Conclusion = row.Conclusion?.Trim() }).ToArray()
                } : null
            } : null
        }, ct);
    }

    private static void Validate(DoctorReviewRequest request)
    {
        if (request.BaseVersion < 0)
            throw UploadFailure.Validation(new ErrorDetail("baseVersion", "must_be_non_negative"));
        if (request.DoctorNotes?.Length > 2000)
            throw UploadFailure.Validation(new ErrorDetail("doctorNotes", "max_length_2000"));
        if (request.ClinicalReview is { } clinical)
        {
            if (clinical.EncounterReview is { } encounter) EncounterReview.Validate(encounter);
            EncounterReview.NormalizeContext(clinical.ClinicalContext);
            if (clinical.EncounterReview is not null && clinical.CadV2Review is {SameEncounter:false})
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.cadV2Review","encounter_scope_mismatch"));
            if (clinical.CadV2Review is { } cad) CadV2Review.Validate(cad);
            if (clinical.SystemicReview is { } systemic)
                SystemicDecisionSupport.ValidateReview(systemic, request.IsApproved);
            if (clinical.DrFinding?.Trim().ToUpperInvariant() is not ("DR" or "NO_DR" or "UNDETERMINED"))
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.drFinding", "must_be_DR_NO_DR_or_UNDETERMINED"));
            if (string.IsNullOrWhiteSpace(clinical.Conclusion) || clinical.Conclusion.Trim().Length > 2000)
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.conclusion", "required_max_length_2000"));
            if (string.IsNullOrWhiteSpace(clinical.Recommendation) || clinical.Recommendation.Trim().Length > 2000)
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.recommendation", "required_max_length_2000"));
            if (clinical.AiResultVersion < 1)
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.aiResultVersion", "must_be_positive"));
        }
        var icdrLevel = request.IcdrLevel?.Trim().ToUpperInvariant();
        if (icdrLevel is not null && icdrLevel is not ("NO_DR" or "MILD_NPDR" or "MODERATE_NPDR" or "SEVERE_NPDR" or "PROLIFERATIVE_DR"))
            throw UploadFailure.Validation(new ErrorDetail("icdrLevel", "must_be_a_valid_icdr_grade"));
        if (request.IsApproved)
        {
            if (request.CorrectedRiskLevel is not null || request.Reason is not null)
                throw UploadFailure.Validation(new ErrorDetail("review", "approval_cannot_include_correction"));
            return;
        }
        if (icdrLevel is not null)
            throw UploadFailure.Validation(new ErrorDetail("icdrLevel", "requires_approved_doctor_review"));
        var level = request.CorrectedRiskLevel?.Trim().ToUpperInvariant();
        if (level is not ("LOW" or "MODERATE" or "HIGH") && (level is not null || request.ClinicalReview is null))
            throw UploadFailure.Validation(new ErrorDetail("correctedRiskLevel", "required_valid_risk_level"));
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000)
            throw UploadFailure.Validation(new ErrorDetail("reason", "required_max_length_1000"));
    }
}

public sealed class ProfileDoctorAssignmentClient(IHttpClientFactory clients) : IDoctorAssignmentClient
{
    public async Task<IReadOnlyList<Guid>> GetActivePatientIdsAsync(HttpRequest request, Guid clinicId,
        Guid doctorId, string? correlationId, CancellationToken ct, string? search = null)
    {
        if (clinicId == Guid.Empty || doctorId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("clinicContextId", "invalid_uuid"));
        var auth = request.Headers.Authorization;
        if (auth.Count != 1 || !AuthenticationHeaderValue.TryParse(auth[0], out var bearer)
            || !string.Equals(bearer.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(bearer.Parameter))
            throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Cần token người dùng hợp lệ.");
        try
        {
            var patients = new HashSet<Guid>();
            using var client = clients.CreateClient("ProfileAssignments");
            for (var offset = 0; offset <= 10000; offset += 200)
            {
                using var message = new HttpRequestMessage(HttpMethod.Get,
                    $"/api/v1/clinics/{clinicId:D}/assignments?status=ACTIVE&limit=200&offset={offset}" +
                    (string.IsNullOrWhiteSpace(search) ? "" : "&search=" + Uri.EscapeDataString(search.Trim())));
                message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer.Parameter);
                ServiceHttp.AddCorrelation(message, correlationId);
                using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, ct);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Cần token người dùng hợp lệ.");
                if (response.StatusCode == HttpStatusCode.Forbidden)
                    throw new UploadFailure(403, "ERR_FORBIDDEN", "Không có quyền xem danh sách phân công.");
                if (response.StatusCode == HttpStatusCode.NotFound)
                    throw new UploadFailure(404, "ERR_NOT_FOUND", "Không tìm thấy phòng khám.");
                if (response.StatusCode != HttpStatusCode.OK)
                    throw UploadFailure.Dependency("Profile assignments");
                if (response.Content.Headers.ContentLength is > 262144)
                    throw UploadFailure.Dependency("Profile assignments");
                var body = await response.Content.ReadFromJsonAsync<AssignmentResponse>(cancellationToken: ct);
                if (body?.Items is null || body.Items.Count > 200)
                    throw UploadFailure.Dependency("Profile assignments");
                foreach (var patient in body.Items
                    .Where(x => x.Status == "ACTIVE" && x.DoctorId == doctorId && x.PatientId != Guid.Empty)
                    .Select(x => x.PatientId)) patients.Add(patient);
                if (patients.Count > 10000) throw UploadFailure.Dependency("Profile assignments");
                if (body.Items.Count < 200) return patients.ToArray();
            }
            throw UploadFailure.Dependency("Profile assignments");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (UploadFailure) { throw; }
        catch (Exception ex) when (ex is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            throw UploadFailure.Dependency("Profile assignments");
        }
    }

    private sealed record AssignmentResponse(List<AssignmentItem>? Items);
    private sealed record AssignmentItem(Guid DoctorId, Guid PatientId, string? Status);
}

public interface IDoctorAssignmentClient
{
    Task<IReadOnlyList<Guid>> GetActivePatientIdsAsync(HttpRequest request, Guid clinicId,
        Guid doctorId, string? correlationId, CancellationToken ct, string? search = null);
}

public sealed record DoctorWorklistResponse(IReadOnlyList<AnalysisDetailResponse> Items,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? NextCursor);

internal sealed record WorklistCursor(Guid ActorId, Guid ClinicId, long CreatedAtTicks, Guid AnalysisId, string SearchHash = "");

public sealed class DoctorWorklistService(
    IDoctorAssignmentClient assignments,
    IDoctorWorklistRepository worklist,
    IPatientAccessResolver access,
    AnalysisQueryService analyses)
{
    public async Task<DoctorWorklistResponse> GetAsync(HttpRequest request, Guid doctorId, Guid clinicId,
        int limit, string? cursor, CancellationToken ct, string? correlationId, string? search = null)
    {
        if (limit is < 1 or > 100) throw UploadFailure.Validation(new ErrorDetail("limit", "must_be_between_1_and_100"));
        search = search?.Trim() ?? "";
        if (search.Length > 200) throw UploadFailure.Validation(new ErrorDetail("search", "max_length_200"));
        var position = DecodeCursor(cursor, doctorId, clinicId, search);
        var patientIds = await assignments.GetActivePatientIdsAsync(request, clinicId, doctorId, correlationId, ct, search);
        if (patientIds.Count == 0) return new(Array.Empty<AnalysisDetailResponse>(), null);
        var authorized = new List<DoctorWorklistCandidate>(limit + 1);
        DateTime? afterCreatedAt = position is null ? null : new DateTime(position.CreatedAtTicks, DateTimeKind.Utc);
        Guid? afterAnalysisId = position?.AnalysisId;
        while (authorized.Count <= limit)
        {
            const int scanSize = 100;
            var candidates = await worklist.ListDoctorWorklistAsync(clinicId, patientIds, afterCreatedAt, afterAnalysisId,
                scanSize, ct);
            if (candidates.Count == 0) break;
            foreach (var candidate in candidates)
            {
                afterCreatedAt = candidate.CreatedAt;
                afterAnalysisId = candidate.Identity.AnalysisId;
                var decision = await access.ResolveAsync(new PatientAccessRequest(doctorId, clinicId,
                    candidate.Identity.PatientId, "DOCTOR_REVIEW", candidate.Identity.AnalysisId)
                    { CorrelationId = correlationId }, ct);
                if (!decision.Allowed || decision.TenantKind != "CLINIC" || decision.OwnerPrincipalId != clinicId
                    || decision.TenantId != candidate.Identity.TenantId || candidate.Identity.OwnerId != clinicId) continue;
                authorized.Add(candidate);
                if (authorized.Count > limit) break;
            }
            if (authorized.Count > limit || candidates.Count < scanSize) break;
        }
        var hasMore = authorized.Count > limit;
        var page = authorized.Take(limit).ToArray();
        var details = await analyses.GetManyAsync(page.Select(x => x.Identity).ToArray(), correlationId, ct);
        var detailsById = details.ToDictionary(x => x.AnalysisId);
        var items = page.Where(x => detailsById.ContainsKey(x.Identity.AnalysisId))
            .Select(x => detailsById[x.Identity.AnalysisId] with {LatestReview=null}).ToArray();
        var next = hasMore && page.Length > 0
            ? EncodeCursor(new(doctorId, clinicId, page[^1].CreatedAt.Ticks, page[^1].Identity.AnalysisId, SearchBinding(search))) : null;
        return new(items, next);
    }

    private static string EncodeCursor(WorklistCursor cursor) => Base64UrlTextEncoder.Encode(
        Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cursor)));

    private static string SearchBinding(string search) => search.Length == 0 ? "" :
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(search)));

    private static WorklistCursor? DecodeCursor(string? value, Guid actorId, Guid clinicId, string search)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            if (value.Length > 512) throw new FormatException();
            var cursor = JsonSerializer.Deserialize<WorklistCursor>(Base64UrlTextEncoder.Decode(value));
            if (cursor is null || cursor.ActorId != actorId || cursor.ClinicId != clinicId || cursor.SearchHash != SearchBinding(search)
                || cursor.AnalysisId == Guid.Empty || cursor.CreatedAtTicks < DateTime.MinValue.Ticks
                || cursor.CreatedAtTicks > DateTime.MaxValue.Ticks) throw new FormatException();
            return cursor;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or ArgumentException)
        { throw UploadFailure.Validation(new ErrorDetail("cursor", "invalid_or_out_of_scope")); }
    }
}
