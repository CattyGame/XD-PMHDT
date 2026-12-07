using System.Text.Json;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class ClinicalDecisionSupportTests
{
    private const string Config = "s45-frangi-1.3.0-integrated-research-aptos-a-v1";
    private static JsonElement Evidence(double probability, string? hash = null, bool avrAvailable = true) =>
        JsonSerializer.SerializeToElement(new
        {
            dr = new { probability_dr = probability, model_version = "resnet34-aptos-25e2fb41f73539e9",
                checkpoint_sha256 = hash ?? "25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494",
                gradcam_method = "GRAD_CAM", gradcam_geometry = "FUNDUS_FOV_PAD_384_V1" },
            avr = new { measurement_available = avrAvailable, avr = avrAvailable ? .7 : (double?)null,
                crae_px = avrAvailable ? 14 : (double?)null, crve_px = avrAvailable ? 20 : (double?)null,
                unavailable_reason = avrAvailable ? null : "INSUFFICIENT_SIX_VESSEL_SETS" }
        });

    [Theory]
    [InlineData(0, "NEGATIVE", "REVIEW_REQUIRED")]
    [InlineData(.499999, "NEGATIVE", "REVIEW_REQUIRED")]
    [InlineData(.5, "POSITIVE", "PRIORITY_REVIEW")]
    [InlineData(1, "POSITIVE", "PRIORITY_REVIEW")]
    public void Binary_screening_is_not_a_calibrated_clinical_risk(double score, string status, string priority)
    {
        var result = ClinicalDecisionSupport.Create(Evidence(score), false, Config);
        Assert.Equal(status, result.ScreeningStatus);
        Assert.Equal(priority, result.ReviewPriority);
        Assert.Equal(score, result.ProbabilityDr);
        Assert.Equal(.5, result.DecisionThreshold);
        Assert.False(result.ClinicalRiskAvailable);
        Assert.Null(result.ClinicalRiskLevel);
        Assert.Contains("HYPERTENSION", result.UnsupportedConditions);
        Assert.Contains(result.Recommendations, x => x.Code == "PHYSICIAN_REVIEW");
        Assert.Contains(result.Warnings, x => x.Code == "UNCALIBRATED_SCORE");
    }

    [Fact]
    public void Missing_or_unverified_model_evidence_never_becomes_negative_screening()
    {
        foreach (var result in new[] {
            ClinicalDecisionSupport.Create(null, false, Config),
            ClinicalDecisionSupport.Create(Evidence(.1), true, Config),
            ClinicalDecisionSupport.Create(Evidence(.1, new string('0',64)), false, Config),
            ClinicalDecisionSupport.Create(Evidence(.1), false, "legacy"),
            ClinicalDecisionSupport.Create(JsonSerializer.SerializeToElement(new {dr=new {probability_dr=.1}}), false, Config),
            ClinicalDecisionSupport.Create(JsonSerializer.SerializeToElement(0), false, Config),
            ClinicalDecisionSupport.Create(Evidence(-.1), false, Config) })
        {
            Assert.Equal("UNAVAILABLE", result.ScreeningStatus);
            Assert.Null(result.ProbabilityDr);
            Assert.Null(result.DecisionThreshold);
            Assert.False(result.ClinicalRiskAvailable);
        }
    }

    [Fact]
    public void Missing_avr_retains_the_DR_finding_and_requests_measurement_review()
    {
        var result = ClinicalDecisionSupport.Create(Evidence(.8, avrAvailable:false), false, Config);
        Assert.Equal("POSITIVE", result.ScreeningStatus);
        Assert.Contains(result.Findings, x => x.Code == "AVR_UNAVAILABLE");
        Assert.Contains(result.Recommendations, x => x.Code == "CHECK_MEASUREMENT");
        Assert.DoesNotContain(result.Findings, x => x.Code == "HYPERTENSION");
        var bytes=JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Contains("\"clinicalRiskLevel\":null", bytes);
    }
}
