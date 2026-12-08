using System.Text.Json;
using System.Text.Json.Nodes;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class ClinicalRiskEvidenceTests
{
    [Theory]
    [InlineData("{\"riskAvailable\":true,\"riskLevel\":\"HIGH\",\"riskScore\":0.9,\"confidenceScore\":0.99}")]
    [InlineData("{\"riskAvailable\":false,\"riskLevel\":\"LOW\",\"riskScore\":0.1,\"confidenceScore\":0.99}")]
    [InlineData("{\"risk_available\":false,\"risk_level\":\"MODERATE\",\"risk_score\":0.5,\"confidence_score\":0.99}")]
    [InlineData("{\"riskLevel\":\"HIGH\",\"riskScore\":0.9,\"confidenceScore\":0.99}")]
    public void Unvalidated_stored_numbers_never_become_current_clinical_risk(string risk)
    {
        foreach(var mock in new[]{true,false})
        {
            var result=AnalysisResultMapper.Map(1,risk,"{\"vesselDensity\":0.1}","[]",mock,"frangi-v0.2","legacy","legacy",1,"",[]);
            Assert.False(result.RiskAvailable);Assert.Null(result.RiskLevel);Assert.Null(result.RiskScore);Assert.Null(result.ConfidenceScore);
            Assert.Equal(.1,result.Metrics.VesselDensity);
            Assert.Contains(result.Warnings,w=>w.Code=="UNVALIDATED_STORED_RISK_WITHHELD");
            Assert.Equal("NOT_VALIDATED",result.DecisionSupport!.ClinicalRiskStatus);
        }
    }

    [Theory]
    [InlineData(.8,true)]
    [InlineData(.1,false)]
    [InlineData(null,false)]
    public void Each_supported_output_has_an_explicit_risk_limit_without_changing_its_signal(double? dr,bool systemicSignal)
    {
        var result=ClinicalDecisionSupport.Create(ContextualGuidanceTests.Evidence(dr,systemicSignal),false,
            "s45-frangi-1.3.0-integrated-research-aptos-a-v1");
        Assert.Equal("NOT_VALIDATED",result.ClinicalRiskStatus);
        Assert.False(result.ClinicalRiskAvailable);Assert.Null(result.ClinicalRiskLevel);
        Assert.Equal(4,result.ClinicalRiskReasons.Count);
        Assert.Contains(result.ClinicalRiskReasons,x=>x.Code==(dr is null?"DR_OUTPUT_UNAVAILABLE":"DR_BINARY_NOT_SEVERITY"));
        Assert.Contains(result.ClinicalRiskReasons,x=>x.Code=="HYPERTENSION_NOT_CALIBRATED");
        Assert.Contains(result.ClinicalRiskReasons,x=>x.Code=="CAD_RISK_NOT_VALIDATED");
        Assert.Contains(result.ClinicalRiskReasons,x=>x.Code=="STROKE_FUTURE_RISK_NOT_VALIDATED");
        Assert.Equal(dr is null?"UNAVAILABLE":dr>=.5?"POSITIVE":"NEGATIVE",result.ScreeningStatus);
        var missing=ClinicalDecisionSupport.Create(null,false,"legacy");
        Assert.Contains(missing.ClinicalRiskReasons,x=>x.Code=="HYPERTENSION_OUTPUT_UNAVAILABLE");
    }

    [Fact]
    public void New_FR3_metadata_keeps_the_preexisting_encounter_digest_and_source_validation()
    {
        var result=AnalysisResultMapper.Map(1,"null",JsonSerializer.Serialize(new{research=ContextualGuidanceTests.Evidence(.8)}),
            "[]",false,"frangi-v0.2","s45-frangi-1.3.0-integrated-research-aptos-a-v1","threshold",1,"",[]);
        var source=EncounterReview.Create([new(Guid.NewGuid(),"a.jpg","left",Guid.NewGuid(),new string('a',64),"COMPLETED",result)],true);
        var legacy=JsonSerializer.SerializeToNode(source with{SnapshotDigest=""},UploadJson.Options)!;
        var support=legacy["views"]![0]!["result"]!["decisionSupport"]!.AsObject();
        Assert.True(support.Remove("clinicalRiskStatus"));Assert.True(support.Remove("clinicalRiskReasons"));
        Assert.Equal(ReportSnapshotDigest.Compute(legacy.ToJsonString()),source.SnapshotDigest);
        var roundtrip=JsonSerializer.Deserialize<EncounterSupport>(JsonSerializer.Serialize(source,UploadJson.Options),UploadJson.Options)!;
        EncounterReview.Validate(new(source.SnapshotDigest,roundtrip));
        Assert.True(EncounterReview.Matches(source,roundtrip));
        var changed=source with{Views=[source.Views[0] with{Result=result with{Version=2}}]};
        Assert.False(EncounterReview.Matches(source,changed));
    }
}
