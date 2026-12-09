namespace AURA.Analysis.Api.Upload;

public sealed record SimulatedFinding(string Code,string Name,string Status,string Conclusion,string Warning,string Recommendation);
public sealed record SimulatedScenario(string Code,IReadOnlyList<SimulatedFinding> Findings);
public sealed record SimulatedConclusionReview(Guid ReviewId,Guid SourceResultId,int Version,Guid DoctorId,
    string Decision,string Conclusion,string Recommendation,DateTimeOffset CreatedAt);
public sealed record SimulatedConclusionReviewRequest(int BaseVersion,Guid SourceResultId,string Decision,
    string Conclusion,string Recommendation);
public sealed record SimulatedConclusionView(bool IsSimulated,string Label,string ScenarioCode,Guid AnalysisId,
    Guid SourceResultId,int SourceResultVersion,IReadOnlyList<SimulatedFinding> Findings,SimulatedConclusionReview? Review);

public static class SimulatedConclusions
{
    public const string Label = "Kết quả giả lập";
    // Fixed scenarios keep a case stable on reload; they are not inferred from the image or model scores.
    public static readonly IReadOnlyList<SimulatedScenario> Scenarios = Array.AsReadOnly(new[]
    {
        Scenario("SIM-01",false,false,false), Scenario("SIM-02",true,false,false),
        Scenario("SIM-03",false,true,false), Scenario("SIM-04",true,true,true)
    });

    private static SimulatedScenario Scenario(string code,bool hypertension,bool cad,bool stroke) => new(code,
        Array.AsReadOnly(new[]
        {
            Finding("HYPERTENSION","Tăng huyết áp",hypertension,"Đối chiếu huyết áp đo thực tế và tiền sử."),
            Finding("CORONARY_ARTERY_DISEASE","Bệnh mạch vành",cad,"Đối chiếu triệu chứng, tiền sử và thăm khám tim mạch."),
            Finding("STROKE_HISTORY","Tiền sử đột quỵ",stroke,"Đối chiếu bệnh án và tiền sử đột quỵ do bác sĩ ghi nhận.")
        }));

    private static SimulatedFinding Finding(string code,string name,bool flagged,string next) => new(
        code,name,flagged ? "REVIEW_REQUIRED" : "NOT_FLAGGED",
        flagged ? $"Nghi ngờ {name.ToLowerInvariant()} — cần bác sĩ đối chiếu." : $"Chưa ghi nhận nghi ngờ {name.ToLowerInvariant()} trong kịch bản.",
        "Kết luận theo kịch bản, không phải suy luận của AI hoặc bằng chứng có/không mắc bệnh.",next);

    public static SimulatedConclusionView Create(AnalysisDetailResponse source,SimulatedConclusionReview? review)
    {
        if(source.ProcessingStatus!="COMPLETED" || source.Result is not {IsMock:false} result || result.ResultId==Guid.Empty)
            throw new UploadFailure(409,"ERR_REAL_ANALYSIS_REQUIRED","Cần kết quả AI thật đã hoàn tất trước khi hiển thị kết luận giả lập.");
        if(review is not null && review.SourceResultId!=result.ResultId)
            throw new UploadFailure(409,"ERR_STALE_SIMULATED_CONCLUSION","Nguồn AI đã thay đổi; hãy tải lại.");
        var scenario=Scenarios[source.AnalysisId.ToByteArray()[0] % Scenarios.Count];
        return new(true,Label,scenario.Code,source.AnalysisId,result.ResultId,result.Version,scenario.Findings,review);
    }

    public static void ValidateReview(SimulatedConclusionReviewRequest request)
    {
        if(request.BaseVersion<0 || request.SourceResultId==Guid.Empty ||
            request.Decision is not ("CONFIRMED" or "AMENDED") ||
            string.IsNullOrWhiteSpace(request.Conclusion) || request.Conclusion.Length>2000 ||
            string.IsNullOrWhiteSpace(request.Recommendation) || request.Recommendation.Length>2000)
            throw UploadFailure.Validation(new ErrorDetail("simulatedReview","invalid_decision_source_version_or_text"));
    }

    public static void RequireSource(SimulatedConclusionView view,AnalysisDetailResponse detail)
    {
        var expected=Create(detail,view.Review);
        if(view!=expected)
            throw new UploadFailure(409,"ERR_STALE_SIMULATED_CONCLUSION","Kết luận giả lập không khớp nguồn AI hiện hành.");
    }
}

public interface ISimulatedConclusionReviewRepository
{
    Task<SimulatedConclusionReview?> ReadAsync(Guid analysisId,Guid resultId,CancellationToken ct);
    Task<SimulatedConclusionReview> SaveAsync(Guid analysisId,Guid doctorId,SimulatedConclusionReviewRequest request,CancellationToken ct);
}

public sealed class SimulatedConclusionService(AnalysisQueryService queries,ISimulatedConclusionReviewRepository reviews)
{
    public async Task<SimulatedConclusionView> GetAsync(Guid user,Guid? clinic,Guid analysis,string? correlation,CancellationToken ct)
    {
        var detail=await queries.GetAsync(user,clinic,analysis,ct,correlation);
        var view=SimulatedConclusions.Create(detail,null);
        return view with {Review=await reviews.ReadAsync(analysis,view.SourceResultId,ct)};
    }

    public async Task<SimulatedConclusionView> ReviewAsync(Guid doctor,Guid clinic,Guid analysis,
        SimulatedConclusionReviewRequest request,string? correlation,CancellationToken ct)
    {
        SimulatedConclusions.ValidateReview(request);
        var detail=await queries.GetAsync(doctor,clinic,analysis,ct,correlation,"DOCTOR_REVIEW");
        var view=SimulatedConclusions.Create(detail,null);
        if(view.SourceResultId!=request.SourceResultId)
            throw new UploadFailure(409,"ERR_STALE_SIMULATED_CONCLUSION","Nguồn AI đã thay đổi; hãy tải lại.");
        return view with {Review=await reviews.SaveAsync(analysis,doctor,request,ct)};
    }
}
