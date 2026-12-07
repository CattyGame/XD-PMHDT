using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AURA.Analysis.Api.Upload;

public sealed record ClinicalSupportMessage(string Code, string Message);
public sealed record AiDecisionSupport(string Version, string Scope, string ScreeningStatus,
    string ReviewPriority, string Summary,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? ProbabilityDr,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] double? DecisionThreshold,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? DrModelVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? DrCheckpointSha256,
    bool ClinicalRiskAvailable,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? ClinicalRiskLevel,
    IReadOnlyList<ClinicalSupportMessage> Findings, IReadOnlyList<ClinicalSupportMessage> Warnings,
    IReadOnlyList<ClinicalSupportMessage> Recommendations, IReadOnlyList<string> UnsupportedConditions)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SystemicSupport? Systemic { get; init; }
}

/// <summary>Deterministic interpretation of pinned evidence; never a systemic risk predictor.</summary>
public static class ClinicalDecisionSupport
{
    public const string Version = "aura-cds-dr-v1";
    public const string SelectedDrHash = "25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494";
    public const double BinaryThreshold = .5;

    public static AiDecisionSupport Create(JsonElement? research, bool isMock, string configVersion)
    {
        var root = research ?? default;
        var dr = Object(root, "dr");
        var probability = Number(dr, "probability_dr");
        var verified = !isMock && configVersion.EndsWith("-integrated-research-aptos-a-v1", StringComparison.Ordinal)
            && Text(dr, "checkpoint_sha256") == SelectedDrHash
            && Text(dr, "model_version") == "resnet34-aptos-25e2fb41f73539e9"
            && Text(dr, "gradcam_geometry") == "FUNDUS_FOV_PAD_384_V1"
            && Text(dr, "gradcam_method") == "GRAD_CAM" && probability is >= 0 and <= 1;
        var status = !verified ? "UNAVAILABLE" : probability >= BinaryThreshold ? "POSITIVE" : "NEGATIVE";
        var summary = status switch
        {
            "POSITIVE" => "Mô hình phân loại ảnh vào nhóm DR. Cần bác sĩ đối chiếu ảnh và khám trước khi kết luận.",
            "NEGATIVE" => "Mô hình phân loại ảnh vào nhóm NO_DR. Kết quả này không loại trừ bệnh hoặc xác nhận nguy cơ thấp.",
            _ => "Chưa có đầu ra DR đã xác minh để tạo nhận định. Cần bác sĩ đánh giá; không mặc định kết quả âm tính."
        };
        var findings = new List<ClinicalSupportMessage> { new("DR_" + status, summary) };
        var warnings = new List<ClinicalSupportMessage> {
            new("CLINICAL_RISK_UNAVAILABLE", "Chưa có đánh giá nguy cơ lâm sàng được kiểm định cho tăng huyết áp, tim mạch hoặc đột quỵ."),
            new("UNCALIBRATED_SCORE", "Điểm DR là đầu ra mô hình chưa hiệu chuẩn xác suất; không phải xác suất mắc bệnh của người bệnh."),
            new("PHYSICIAN_CONFIRMATION_REQUIRED", "Nhận định AI chờ bác sĩ xác nhận hoặc chỉnh sửa; không tự phân độ ICDR hoặc chỉ định điều trị.") };
        var recommendations = new List<ClinicalSupportMessage> {
            new("PHYSICIAN_REVIEW", "Đề nghị bác sĩ đối chiếu ảnh gốc, Grad-CAM, tiền sử và khám lâm sàng; ghi kết luận và bước tiếp theo riêng."),
            new("PATIENT_FOLLOW_UP", "Trao đổi kết quả với bác sĩ phụ trách. Không tự thay đổi thuốc hoặc lịch theo dõi chỉ dựa vào kết quả AI.") };
        var avr = Object(root, "avr");
        var ratio = Number(avr, "avr"); var crae = Number(avr, "crae_px"); var crve = Number(avr, "crve_px");
        var available = !isMock && avr.ValueKind == JsonValueKind.Object
            && avr.TryGetProperty("measurement_available", out var flag) && flag.ValueKind == JsonValueKind.True
            && ratio > 0 && crae > 0 && crve > 0 && Math.Abs(ratio.Value - crae.Value / crve.Value) <= 1e-6;
        if (available)
            findings.Add(new("AVR_MEASURED", "AVR đo được: " + ratio!.Value.ToString("0.###", CultureInfo.InvariantCulture)
                + ". Chỉ số hình thái mạch này không tự xác định bệnh hoặc mức nguy cơ lâm sàng."));
        else
        {
            findings.Add(new("AVR_UNAVAILABLE", "Không có phép đo AVR khả dụng; không thay bằng 0 và không suy ra nguy cơ thấp."));
            recommendations.Add(new("CHECK_MEASUREMENT", "Kiểm tra chất lượng ảnh, bờ đĩa thị và các vị trí đo mạch; bác sĩ quyết định có cần ảnh bổ sung."));
        }
        if (!verified)
            warnings.Add(new("DR_EVIDENCE_UNAVAILABLE", "Đầu ra thiếu hoặc không khớp model/cấu hình hiện hành; nhận định DR tự động không khả dụng."));
        return new(Version, "DR_SCREENING_RESEARCH", status,
            status == "POSITIVE" ? "PRIORITY_REVIEW" : "REVIEW_REQUIRED", summary,
            verified ? probability : null, verified ? BinaryThreshold : null,
            verified ? Text(dr, "model_version") : null, verified ? SelectedDrHash : null,
            false, null, findings, warnings, recommendations,
            ["HYPERTENSION", "STROKE", "CARDIOVASCULAR_RISK", "ICDR_GRADING", "OCT"])
            { Systemic = SystemicDecisionSupport.Create(research, isMock) };
    }

    private static JsonElement Object(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var child)
        && child.ValueKind == JsonValueKind.Object ? child : default;
    private static string? Text(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var child)
        && child.ValueKind == JsonValueKind.String ? child.GetString() : null;
    private static double? Number(JsonElement value, string name) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(name, out var child)
        && child.ValueKind == JsonValueKind.Number && child.TryGetDouble(out var number) && double.IsFinite(number) ? number : null;
}
