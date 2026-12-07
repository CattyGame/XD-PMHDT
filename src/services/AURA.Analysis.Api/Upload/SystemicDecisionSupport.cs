using System.Text.Json;
using System.Text.Json.Serialization;

namespace AURA.Analysis.Api.Upload;

public sealed record SystemicAiFinding(string Label, string Target, string Dataset, string Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? Score,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? Threshold, string Summary);

public sealed record SystemicSupport(string Version, bool Available,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? ModelVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? ModelSha256,
    IReadOnlyList<SystemicAiFinding> Findings, string? UnavailableReason,
    bool PhysicianReviewRequired = true, bool ClinicalRiskAvailable = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? ClinicalRiskLevel = null);

public sealed record SystemicFindingReview(string Label, string Decision, string? Conclusion = null)
{
    public string? AiStatus { get; init; }
}
public sealed record SystemicReviewData(string Version, string ModelVersion, string ModelSha256,
    IReadOnlyList<SystemicFindingReview> Findings);

public static class SystemicDecisionSupport
{
    public const string Version = "aura-cds-systemic-v1";
    public const string ModelVersion = "aura-systemic-findings-linear-v1";
    public const string ModelSha256 = "867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d";
    public static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>
    {
        ["odir_h_label"] = "Nhãn H cấp bệnh nhân trong ODIR",
        ["hypertension"] = "Nhãn tăng huyết áp trong hồ sơ RET-Amrita",
        ["coronary_artery_disease"] = "Nhãn bệnh mạch vành trong hồ sơ RET-Amrita",
        ["stroke_history"] = "Nhãn tiền sử đột quỵ trong hồ sơ RET-Amrita"
    };

    public static SystemicSupport? Create(JsonElement? research, bool isMock)
    {
        if (research is not { ValueKind: JsonValueKind.Object } root
            || !root.TryGetProperty("systemic", out var value)) return null;
        var unavailable = new SystemicSupport(Version, false, null, null, [], "SYSTEMIC_MODEL_UNAVAILABLE");
        if (isMock || value.ValueKind != JsonValueKind.Object
            || Text(value, "status") != "AVAILABLE" || Text(value, "model_version") != ModelVersion
            || Text(value, "model_sha256") != ModelSha256
            || !value.TryGetProperty("clinical_risk_available", out var risk) || risk.ValueKind != JsonValueKind.False
            || !value.TryGetProperty("clinical_risk_level", out var level) || level.ValueKind != JsonValueKind.Null
            || !value.TryGetProperty("physician_review_required", out var review) || review.ValueKind != JsonValueKind.True
            || !value.TryGetProperty("views_received", out var views) || views.ValueKind != JsonValueKind.Number
            || !views.TryGetInt32(out var count) || count != 1
            || !value.TryGetProperty("findings", out var rows) || rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() != 4)
            return unavailable;
        var findings = new List<SystemicAiFinding>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows.EnumerateArray())
        {
            var label = Text(row, "label");
            var status = Text(row, "status");
            var dataset = Text(row, "dataset");
            if (label is null || !Labels.TryGetValue(label, out var target) || !seen.Add(label)
                || dataset != (label == "odir_h_label" ? "ODIR" : "RET_AMRITA")) return unavailable;
            double? score = null, threshold = null;
            string summary;
            if (label is "coronary_artery_disease" or "stroke_history")
            {
                if (status != "INSUFFICIENT_EVIDENCE" || !Null(row, "score") || !Null(row, "threshold")
                    || Text(row, "score_interpretation") != "WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE") return unavailable;
                summary = "Bằng chứng của model chưa đủ để phát nhận định bệnh cho nhãn này; cần bác sĩ đánh giá riêng.";
            }
            else
            {
                score = Number(row, "score"); threshold = Number(row, "threshold");
                var expected = label == "odir_h_label" ? .5035555166917055 : .3812116183078565;
                if (score is not (>= 0 and <= 1) || threshold is null || Math.Abs(threshold.Value - expected) > 1e-12
                    || status is not ("REVIEW_SIGNAL" or "NO_MODEL_SIGNAL")
                    || (status == "REVIEW_SIGNAL") != (score >= threshold)
                    || Text(row, "score_interpretation") != "UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY") return unavailable;
                summary = status == "REVIEW_SIGNAL"
                    ? "Model có tín hiệu tương ứng nhãn nguồn; bác sĩ đối chiếu ảnh, tiền sử và khám trước khi kết luận."
                    : "Model chưa có tín hiệu vượt ngưỡng cho nhãn nguồn; kết quả không loại trừ bệnh.";
            }
            findings.Add(new(label, target, dataset!, status!, score, threshold, summary));
        }
        return new(Version, true, ModelVersion, ModelSha256, findings, null);
    }

    public static void ValidateReview(SystemicReviewData review, bool isApproved)
    {
        if (review.Version != Version || review.ModelVersion != ModelVersion || review.ModelSha256 != ModelSha256)
            throw new UploadFailure(409, "ERR_STALE_CLINICAL_REVIEW", "Phiên bản systemic đã thay đổi; hãy tải lại ca.");
        if (review.Findings is null || review.Findings.Count != Labels.Count
            || review.Findings.Any(r => r is null || !Labels.ContainsKey(r.Label ?? ""))
            || review.Findings.Select(r => r.Label).Distinct(StringComparer.Ordinal).Count() != Labels.Count)
            throw UploadFailure.Validation(new ErrorDetail("clinicalReview.systemicReview.findings", "requires_each_source_label_once"));
        foreach (var row in review.Findings)
        {
            if (row.Decision is not ("CONFIRMED" or "ADJUSTED" or "NOT_ASSESSED")
                || (row.AiStatus is not null && row.AiStatus is not ("REVIEW_SIGNAL" or "NO_MODEL_SIGNAL" or "INSUFFICIENT_EVIDENCE"))
                || (row.Decision == "ADJUSTED" ? string.IsNullOrWhiteSpace(row.Conclusion) || row.Conclusion.Trim().Length > 2000
                    : row.Conclusion is not null))
                throw UploadFailure.Validation(new ErrorDetail("clinicalReview.systemicReview.findings", "invalid_decision_or_conclusion"));
        }
        if (isApproved && review.Findings.Any(row => row.Decision == "ADJUSTED"))
            throw UploadFailure.Validation(new ErrorDetail("isApproved", "systemic_adjustment_requires_correction"));
    }

    private static string? Text(JsonElement value, string name) => value.ValueKind == JsonValueKind.Object
        && value.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
    private static bool Null(JsonElement value, string name) => value.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Null;
    private static double? Number(JsonElement value, string name) => value.TryGetProperty(name, out var p)
        && p.ValueKind == JsonValueKind.Number && p.TryGetDouble(out var n) && double.IsFinite(n) ? n : null;
}
