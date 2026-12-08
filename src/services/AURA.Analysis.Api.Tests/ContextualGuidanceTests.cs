using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class ContextualGuidanceTests
{
    private const string Config = "s45-frangi-1.3.0-integrated-research-aptos-a-v1";

    internal static JsonElement Evidence(double? dr, bool signal = true, string? reason = null)
    {
        var value = JsonNode.Parse(SystemicDecisionSupportTests.Evidence().GetRawText())!;
        if (dr is not null) value["dr"] = JsonSerializer.SerializeToNode(new {
            probability_dr = dr, model_version = "resnet34-aptos-25e2fb41f73539e9",
            checkpoint_sha256 = ClinicalDecisionSupport.SelectedDrHash,
            gradcam_method = "GRAD_CAM", gradcam_geometry = "FUNDUS_FOV_PAD_384_V1" });
        value["avr"] = JsonSerializer.SerializeToNode(new {
            measurement_available = reason is null, avr = reason is null ? .7 : (double?)null,
            crae_px = reason is null ? 14 : (double?)null, crve_px = reason is null ? 20 : (double?)null,
            unavailable_reason = reason });
        if (!signal)
            foreach (var row in value["systemic"]!["findings"]!.AsArray().Take(2))
            { row!["score"] = .1; row["status"] = "NO_MODEL_SIGNAL"; }
        return JsonSerializer.SerializeToElement(value);
    }

    [Theory]
    [InlineData(.8, "DR_EYE_EXAM", "DR_REVIEW_SIGNAL")]
    [InlineData(.1, "DR_FOLLOW_UP_CONTEXT", "DR_NEGATIVE_NOT_EXCLUSION")]
    [InlineData(null, "DR_RECHECK_INPUT", "DR_EVIDENCE_UNAVAILABLE")]
    public void Each_DR_outcome_has_distinct_advice_without_assigning_risk(double? score, string action, string warning)
    {
        var result = ClinicalDecisionSupport.Create(Evidence(score), false, Config);
        Assert.Equal("aura-fr5-guidance-v1", result.GuidanceVersion);
        Assert.Contains(result.Recommendations, x => x.Code == action);
        Assert.Contains(result.Warnings, x => x.Code == warning);
        Assert.Single(result.Recommendations.Where(x => x.Code.StartsWith("DR_")));
        Assert.False(result.ClinicalRiskAvailable); Assert.Null(result.ClinicalRiskLevel);
    }

    [Theory]
    [InlineData("OPTIC_DISC_NOT_LOCALIZED", "thấy rõ đĩa thị")]
    [InlineData("INCOMPLETE_ZONE_B", "bao phủ vùng đo")]
    [InlineData("INSUFFICIENT_SIX_VESSEL_SETS", "không ép đủ số mạch")]
    [InlineData("UNKNOWN", "đối chiếu thủ công")]
    public void Missing_measurements_request_the_recorded_correction(string reason, string expected)
    {
        var result = ClinicalDecisionSupport.Create(Evidence(.8, reason: reason), false, Config);
        Assert.Contains(expected, Assert.Single(result.Recommendations, x => x.Code == "CHECK_MEASUREMENT").Message);
        Assert.Contains(result.Warnings, x => x.Code == "VASCULAR_MEASUREMENT_UNAVAILABLE");
        Assert.DoesNotContain(result.Recommendations, x => x.Code == "VERIFY_CALIPERS");
    }

    [Theory]
    [InlineData(true, "VERIFY_BLOOD_PRESSURE")]
    [InlineData(false, "COMPARE_BP_HISTORY")]
    public void Systemic_actions_follow_verified_signals_and_keep_weak_heads_withheld(bool signal, string action)
    {
        var result = ClinicalDecisionSupport.Create(Evidence(.1, signal), false, Config);
        Assert.Contains(result.Recommendations, x => x.Code == action);
        Assert.Equal(signal, result.Recommendations.Any(x => x.Code == "REVIEW_ODIR_H_IMAGE"));
        Assert.Contains(result.Warnings, x => x.Code == "ODIR_H_SOURCE_LABEL");
        Assert.Contains(result.Recommendations, x => x.Code == "CAD_CLINICAL_CONTEXT");
        Assert.Contains(result.Recommendations, x => x.Code == "VERIFY_STROKE_HISTORY");
        Assert.All(result.Systemic!.Findings.TakeLast(2), x => { Assert.Null(x.Score); Assert.Null(x.Threshold); });
        Assert.False(result.ClinicalRiskAvailable); Assert.Null(result.ClinicalRiskLevel);
    }

    [Fact]
    public void Forged_systemic_model_cannot_generate_a_positive_disease_action()
    {
        var value = JsonNode.Parse(Evidence(.8).GetRawText())!;
        value["systemic"]!["model_sha256"] = new string('0',64);
        foreach (var result in new[] { ClinicalDecisionSupport.Create(JsonSerializer.SerializeToElement(value), false, Config),
            ClinicalDecisionSupport.Create(Evidence(.8), true, Config) })
        {
            Assert.Contains(result.Recommendations, x => x.Code == "COMPLETE_SYSTEMIC_CONTEXT");
            Assert.DoesNotContain(result.Recommendations, x => x.Code is "VERIFY_BLOOD_PRESSURE" or "REVIEW_ODIR_H_IMAGE");
            Assert.False(result.ClinicalRiskAvailable); Assert.Null(result.ClinicalRiskLevel);
        }
    }

    [Theory]
    [InlineData("REVIEW_SUGGESTED", "REVIEW_CAD_V2_SOURCE", "CAD_V2_REVIEW_SIGNAL")]
    [InlineData("NO_REVIEW_SIGNAL", "CAD_V2_CONTINUE_CONTEXT", "CAD_V2_NO_SIGNAL_NOT_EXCLUSION")]
    [InlineData("UNAVAILABLE", "CAD_V2_COMPLETE_SOURCE", "CAD_V2_SOURCE_UNAVAILABLE")]
    public void Cad_guidance_is_scoped_to_its_own_status(string status, string action, string warning)
    {
        var result = new CadV2Support(CadV2Review.Version, status, false, [], null, "Synthetic", "");
        Assert.Equal(action, Assert.Single(result.Recommendations).Code);
        Assert.Equal(warning, Assert.Single(result.Warnings).Code);
        Assert.Empty((result with { Status = "DISABLED" }).Recommendations);
    }

    [Fact]
    public void Adding_guidance_preserves_the_existing_CAD_source_digest()
    {
        var source = CadV2Review.Evaluate([new(Guid.Parse("10000000-0000-4000-8000-000000000001"),
            "a.jpg", Guid.Parse("20000000-0000-4000-8000-000000000002"), 1, new string('a',64), .5)], false);
        var legacy = new { CadV2Review.ModelSha256, CadV2Review.Threshold, CadV2Review.Band,
            result = new { source.Version, source.Status, source.SameEncounter, source.Views,
                source.TriggerAnalysisId, source.Summary, SnapshotDigest = "" } };
        var expected = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(legacy,
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }))).ToLowerInvariant();
        Assert.Equal(expected, source.SnapshotDigest);
    }
}
