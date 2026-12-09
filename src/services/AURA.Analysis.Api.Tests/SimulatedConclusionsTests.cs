using System.Text.Json;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class SimulatedConclusionsTests
{
    internal static AnalysisDetailResponse Source(Guid? id = null, int version = 1)
    {
        var analysis = id ?? Guid.NewGuid();
        var result = new AnalysisResultDetail(false,null,null,null,false,"real-model","real-config","real-threshold",
            "Research",version,new(.12,1.25,.65,1.5,120),[],[],[],250,"Real limits")
        {
            ResultId=Guid.NewGuid(),
            Research=JsonDocument.Parse("""{"avr":{"crae_px":91,"crve_px":140},"dr":{"probability_dr":0.73},"systemic":{"source":"REAL_V1"}}""").RootElement.Clone()
        };
        return new(analysis,Guid.NewGuid(),Guid.NewGuid(),"COMPLETED","PENDING",DateTime.UtcNow,DateTime.UtcNow,
            Guid.NewGuid(),Guid.NewGuid(),new(Guid.NewGuid()),null,result,null);
    }

    [Fact]
    public void Creates_only_three_simulated_conclusions_without_mutating_real_outputs()
    {
        var source=Source();
        var before=JsonSerializer.Serialize(source,UploadJson.Options);
        var view=SimulatedConclusions.Create(source,null);
        Assert.True(view.IsSimulated);
        Assert.Equal("Kết quả giả lập",view.Label);
        Assert.Equal(source.AnalysisId,view.AnalysisId);
        Assert.Equal(source.Result!.ResultId,view.SourceResultId);
        Assert.Equal(source.Result.Version,view.SourceResultVersion);
        Assert.Equal(new[]{"HYPERTENSION","CORONARY_ARTERY_DISEASE","STROKE_HISTORY"},view.Findings.Select(f=>f.Code));
        Assert.All(view.Findings,f=>{
            Assert.False(string.IsNullOrWhiteSpace(f.Conclusion));
            Assert.False(string.IsNullOrWhiteSpace(f.Warning));
            Assert.False(string.IsNullOrWhiteSpace(f.Recommendation));
        });
        Assert.Equal(before,JsonSerializer.Serialize(source,UploadJson.Options));
        Assert.Equal(.73,source.Result.Research!.Value.GetProperty("dr").GetProperty("probability_dr").GetDouble());
        Assert.Equal(view,SimulatedConclusions.Create(source,null));
    }

    [Fact]
    public void Does_not_make_up_conclusions_for_failed_pending_or_mock_model_results()
    {
        var source=Source();
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.Create(source with {ProcessingStatus="PROCESSING"},null));
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.Create(source with {Result=null},null));
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.Create(source with {Result=source.Result! with {IsMock=true}},null));
    }

    [Fact]
    public void Rejects_review_from_another_source_result_and_bounds_physician_text()
    {
        var source=Source();
        var review=new SimulatedConclusionReview(Guid.NewGuid(),source.Result!.ResultId,1,Guid.NewGuid(),"AMENDED","Doctor conclusion","Doctor next step",DateTimeOffset.UtcNow);
        var view=SimulatedConclusions.Create(source,review);
        Assert.Equal(review,view.Review);
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.Create(source,review with {SourceResultId=Guid.NewGuid()}));
        var request=new SimulatedConclusionReviewRequest(0,source.Result.ResultId,"AMENDED"," ","next");
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.ValidateReview(request));
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.ValidateReview(request with {Conclusion=new string('a',2001)}));
        Assert.Throws<UploadFailure>(()=>SimulatedConclusions.ValidateReview(request with {BaseVersion=-1,Conclusion="valid"}));
        SimulatedConclusions.ValidateReview(request with {Conclusion="Updated finding"});
    }

    [Fact]
    public void Every_locked_scenario_is_complete_but_never_replaces_DR_or_vessel_metrics()
    {
        foreach(var scenario in SimulatedConclusions.Scenarios)
        {
            Assert.Equal(3,scenario.Findings.Count);
            Assert.DoesNotContain(scenario.Findings,f=>f.Code=="DR"||f.Code=="AVR");
            Assert.All(scenario.Findings,f=>Assert.Contains(f.Status,new[]{"NOT_FLAGGED","REVIEW_REQUIRED"}));
        }
        Assert.Contains(SimulatedConclusions.Scenarios,s=>s.Findings.All(f=>f.Status=="NOT_FLAGGED"));
        Assert.Contains(SimulatedConclusions.Scenarios,s=>s.Findings.Any(f=>f.Status=="REVIEW_REQUIRED"));
    }
}
