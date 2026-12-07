using System.Text.Json;
using System.Text.Json.Nodes;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class SystemicDecisionSupportTests
{
    // Synthetic outputs exercise trust boundaries; they are not clinician decisions or model measurements.
    internal static JsonElement Evidence() => JsonSerializer.SerializeToElement(new
    {
        systemic = new
        {
            status = "AVAILABLE", model_version = SystemicDecisionSupport.ModelVersion,
            model_sha256 = SystemicDecisionSupport.ModelSha256, views_received = 1,
            clinical_risk_available = false, clinical_risk_level = (string?)null, physician_review_required = true,
            findings = SystemicDecisionSupport.Labels.Keys.Select(label => new
            {
                label, dataset = label == "odir_h_label" ? "ODIR" : "RET_AMRITA",
                status = label is "coronary_artery_disease" or "stroke_history" ? "INSUFFICIENT_EVIDENCE" : "REVIEW_SIGNAL",
                score = label is "coronary_artery_disease" or "stroke_history" ? (double?)null : .7,
                threshold = label is "coronary_artery_disease" or "stroke_history" ? (double?)null : label == "odir_h_label" ? .5035555166917055 : .3812116183078565,
                score_interpretation = label is "coronary_artery_disease" or "stroke_history"
                    ? "WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE" : "UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY"
            })
        }
    });

    internal static SystemicReviewData Review(string decision = "CONFIRMED") => new(SystemicDecisionSupport.Version,
        SystemicDecisionSupport.ModelVersion, SystemicDecisionSupport.ModelSha256,
        SystemicDecisionSupport.Labels.Keys.Select(label => new SystemicFindingReview(label, decision)).ToArray());

    [Fact]
    public void Verified_findings_keep_weak_heads_null_and_never_create_clinical_risk()
    {
        var support = SystemicDecisionSupport.Create(Evidence(), false)!;
        Assert.True(support.Available);
        Assert.Equal(4, support.Findings.Count);
        Assert.False(support.ClinicalRiskAvailable);
        Assert.Null(support.ClinicalRiskLevel);
        Assert.All(support.Findings.Where(r => r.Label is "coronary_artery_disease" or "stroke_history"), row =>
        {
            Assert.Equal("INSUFFICIENT_EVIDENCE", row.Status);
            Assert.Null(row.Score); Assert.Null(row.Threshold);
        });
        var cds = ClinicalDecisionSupport.Create(Evidence(), false, "legacy");
        Assert.Equal("UNAVAILABLE", cds.ScreeningStatus);
        Assert.True(cds.Systemic!.Available);
    }

    [Theory]
    [InlineData("model_sha256", "\"wrong\"")]
    [InlineData("clinical_risk_available", "true")]
    [InlineData("clinical_risk_level", "\"LOW\"")]
    [InlineData("views_received", "\"1\"")]
    public void Unverified_payload_is_unavailable_without_an_exception(string field, string json)
    {
        var value = JsonNode.Parse(Evidence().GetRawText())!;
        value["systemic"]![field] = JsonNode.Parse(json);
        var support = SystemicDecisionSupport.Create(JsonSerializer.SerializeToElement(value), false)!;
        Assert.False(support.Available); Assert.Empty(support.Findings); Assert.Null(support.ModelSha256);
    }

    [Fact]
    public void Fabricated_CAD_score_and_mock_inference_are_rejected()
    {
        var value = JsonNode.Parse(Evidence().GetRawText())!;
        value["systemic"]!["findings"]![2]!["score"] = .8;
        Assert.False(SystemicDecisionSupport.Create(JsonSerializer.SerializeToElement(value), false)!.Available);
        Assert.False(SystemicDecisionSupport.Create(Evidence(), true)!.Available);
        Assert.Null(SystemicDecisionSupport.Create(null, false));
    }

    [Fact]
    public void Review_requires_all_labels_and_an_explicit_reasoned_correction()
    {
        SystemicDecisionSupport.ValidateReview(Review(), true);
        var missing = Review() with { Findings = Review().Findings.Take(3).ToArray() };
        Assert.Equal(400, Assert.Throws<UploadFailure>(() => SystemicDecisionSupport.ValidateReview(missing, true)).Status);
        Assert.Equal(400, Assert.Throws<UploadFailure>(() => SystemicDecisionSupport.ValidateReview(Review("ADJUSTED"), false)).Status);
        var changed = Review() with { Findings = Review().Findings.Select(row => row with
            { Decision = "ADJUSTED", Conclusion = "Synthetic physician assessment" }).ToArray() };
        SystemicDecisionSupport.ValidateReview(changed, false);
        Assert.Equal(400, Assert.Throws<UploadFailure>(() => SystemicDecisionSupport.ValidateReview(changed, true)).Status);
        Assert.Equal(409, Assert.Throws<UploadFailure>(() => SystemicDecisionSupport.ValidateReview(Review() with { ModelSha256 = "old" }, true)).Status);
    }
}
