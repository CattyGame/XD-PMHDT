using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Upload;

namespace AURA.Analysis.Api.Http;

public static partial class AnalysisEndpoints
{
    private static void MapSimulatedConclusions(WebApplication app)
    {
        if(!app.Configuration.GetValue<bool>("Analysis:EnableSimulatedConclusions"))return;
        app.MapGet("/api/v1/analyses/{analysisId}/simulated-conclusion",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            var user=await User(c);
            return Results.Json(await c.RequestServices.GetRequiredService<SimulatedConclusionService>()
                .GetAsync(user.AccountId,Clinic(c),ResourceId(analysisId),Correlation(c),c.RequestAborted),UploadJson.Options);
        }));
        app.MapPut("/api/v1/analyses/{analysisId}/simulated-conclusion/review",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            var clinic=Clinic(c)??throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            Limit(c,24*1024);
            var request=await c.Request.ReadFromJsonAsync<SimulatedConclusionReviewRequest>(c.RequestAborted)
                ??throw UploadFailure.Validation(new ErrorDetail("body","required"));
            return Results.Json(await c.RequestServices.GetRequiredService<SimulatedConclusionService>()
                .ReviewAsync(user.AccountId,clinic,ResourceId(analysisId),request,Correlation(c),c.RequestAborted),UploadJson.Options);
        }));
        app.MapPost("/api/v1/analyses/{analysisId}/simulated-conclusion/reports",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            var user=await User(c);var id=ResourceId(analysisId);var clinic=Clinic(c);
            var view=await c.RequestServices.GetRequiredService<SimulatedConclusionService>()
                .GetAsync(user.AccountId,clinic,id,Correlation(c),c.RequestAborted);
            return Results.Json(await c.RequestServices.GetRequiredService<AnalysisReportService>()
                .CreateAnalysisPdfAsync(user.AccountId,clinic,id,Correlation(c),c.RequestAborted,view),UploadJson.Options);
        }));
    }
}
