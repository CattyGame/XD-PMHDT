using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AURA.Analysis.Api.Upload;

public sealed record AnalysisIdentity(Guid AnalysisId, Guid BatchId, Guid TenantId, Guid PatientId, Guid OwnerId);

public sealed record AnalysisJobDetail(Guid JobId, string Status, int RetryCount, int AttemptNo);
public sealed record AnalysisImageRef(Guid FileId, string Kind = "original");
public sealed record AnalysisAnnotationRef(Guid FileId, string Kind);
public sealed record AnalysisWarningDetail(string Code, string Message);
public sealed record AnalysisMetricsDetail(double? VesselDensity, double? TortuosityIndex,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? AvRatio,
    double? FractalDimension, int? BranchingPoints);

public sealed record AnalysisResultDetail(
    bool RiskAvailable,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? RiskLevel,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? RiskScore,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? ConfidenceScore,
    bool IsMock,
    string ModelVersion,
    string ConfigVersion,
    string ThresholdVersion,
    string Disclaimer,
    int Version,
    AnalysisMetricsDetail Metrics,
    IReadOnlyList<string> Indicators,
    IReadOnlyList<AnalysisAnnotationRef> Annotations,
    IReadOnlyList<AnalysisWarningDetail> Warnings,
    double ProcessingTimeMs,
    string Limitations)
{
    public Guid ResultId { get; init; }
    public JsonElement? Research { get; init; }
    public AiDecisionSupport? DecisionSupport => RiskAvailable ? null : ClinicalDecisionSupport.Create(Research, IsMock, ConfigVersion);
}

public sealed record AnalysisErrorDetail(string Code, string Message, string? CorrelationId, bool Retryable);

public sealed record AnalysisDetailResponse(
    Guid AnalysisId,
    Guid BatchId,
    Guid PatientId,
    string ProcessingStatus,
    string ReviewStatus,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid OwnerId,
    Guid RequesterId,
    AnalysisImageRef Image,
    AnalysisJobDetail? Job,
    AnalysisResultDetail? Result,
    AnalysisErrorDetail? Error,
    Guid? ExistingAnalysisId = null,
    int ReviewVersion = 0)
{
    public DoctorReviewDto? LatestReview { get; init; }
}

public interface IAnalysisQueryRepository
{
    Task<AnalysisIdentity?> FindIdentityAsync(Guid analysisId, CancellationToken ct);
    Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity identity, string? correlationId, CancellationToken ct);
}

public interface IDoctorWorklistRepository
{
    Task<IReadOnlyList<DoctorWorklistCandidate>> ListDoctorWorklistAsync(Guid clinicId, IReadOnlyCollection<Guid> patientIds,
        DateTime? afterCreatedAt, Guid? afterAnalysisId, int limit, CancellationToken ct);
}

public sealed record DoctorWorklistCandidate(AnalysisIdentity Identity, DateTime CreatedAt);

public interface IAnalysisBulkQueryRepository
{
    Task<IReadOnlyList<AnalysisDetailResponse>> ReadManyAsync(IReadOnlyList<AnalysisIdentity> identities,
        string? correlationId, CancellationToken ct);
}

public sealed class AnalysisQueryService(IAnalysisQueryRepository repository, IPatientAccessResolver access)
{
    private static UploadFailure NotFound() => new(404, "ERR_NOT_FOUND", "Không tìm thấy tài nguyên.");

    public async Task<AnalysisDetailResponse> GetAsync(Guid requesterId, Guid? clinicId, Guid analysisId,
        CancellationToken ct, string? correlationId = null, string action = "ANALYSIS_READ")
    {
        ct.ThrowIfCancellationRequested();
        if (requesterId == Guid.Empty) throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Cần xác thực tài khoản.");
        if (clinicId == Guid.Empty) throw UploadFailure.Validation(new ErrorDetail("clinicContextId", "invalid_uuid"));
        if (analysisId == Guid.Empty) throw NotFound();

        try
        {
            var identity = await repository.FindIdentityAsync(analysisId, ct);
            if (identity is null) throw NotFound();

            var decision = await access.ResolveAsync(new PatientAccessRequest(
                requesterId, clinicId, identity.PatientId, action, analysisId)
            {
                CorrelationId = correlationId
            }, ct);

            if (!decision.Allowed || decision.TenantId != identity.TenantId || decision.OwnerPrincipalId != identity.OwnerId)
            {
                if (action == "DOCTOR_REVIEW")
                    throw new UploadFailure(403, "ERR_FORBIDDEN", "Bác sĩ chưa được phân công cho ca bệnh này.");
                throw NotFound();
            }

            var result = await repository.ReadAsync(identity, correlationId, ct);
            if (result is null) throw NotFound();
            await RequireSourceAccessAsync(requesterId,clinicId,EncounterReview.SourceIds(result.LatestReview?.ClinicalReview)
                .Where(id=>id!=analysisId),ct,correlationId,action);
            return result;
        }
        catch (UploadFailure) { throw; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception) { throw UploadFailure.Dependency("analysis read dependencies"); }
    }

    public async Task RequireSourceAccessAsync(Guid requesterId,Guid? clinicId,IEnumerable<Guid> ids,
        CancellationToken ct,string? correlationId=null,string action="ANALYSIS_READ")
    {
        foreach(var id in ids.Distinct())
        {
            var identity=await repository.FindIdentityAsync(id,ct);
            if(identity is null)throw NotFound();
            var decision=await access.ResolveAsync(new PatientAccessRequest(requesterId,clinicId,identity.PatientId,action,id)
                {CorrelationId=correlationId},ct);
            if(!decision.Allowed || decision.TenantId!=identity.TenantId || decision.OwnerPrincipalId!=identity.OwnerId)
            {
                if(action=="DOCTOR_REVIEW")throw new UploadFailure(403,"ERR_FORBIDDEN","Không còn quyền xem đủ các ảnh nguồn đã lưu.");
                throw NotFound();
            }
        }
    }

    public async Task<IReadOnlyList<AnalysisDetailResponse>> GetManyAsync(IReadOnlyList<AnalysisIdentity> identities,
        string? correlationId, CancellationToken ct)
    {
        if (identities.Count == 0) return Array.Empty<AnalysisDetailResponse>();
        if (identities.Select(x => x.AnalysisId).Distinct().Count() != identities.Count
            || identities.Any(x => x.AnalysisId == Guid.Empty || x.TenantId == Guid.Empty))
            throw UploadFailure.Dependency("Analysis worklist projection");
        if (repository is IAnalysisBulkQueryRepository bulk)
            return await bulk.ReadManyAsync(identities, correlationId, ct);
        var rows = new List<AnalysisDetailResponse>(identities.Count);
        foreach (var identity in identities)
        {
            var row = await repository.ReadAsync(identity, correlationId, ct);
            if (row is not null) rows.Add(row);
        }
        return rows;
    }
}
