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
    public string GuidanceVersion { get; init; } = ClinicalDecisionSupport.GuidanceVersion;
    public string ClinicalRiskStatus => "NOT_VALIDATED";
    public IReadOnlyList<ClinicalSupportMessage> ClinicalRiskReasons { get; init; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SystemicSupport? Systemic { get; init; }
}

/// <summary>Deterministic interpretation of pinned evidence; never a systemic risk predictor.</summary>
public static class ClinicalDecisionSupport
{
    public const string Version = "aura-cds-dr-v1";
    public const string GuidanceVersion = "aura-fr5-guidance-v1";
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
            new("PATIENT_FOLLOW_UP", "Trao đổi kết quả với bác sĩ phụ trách. Không tự thay đổi thuốc hoặc lịch theo dõi chỉ dựa vào kết quả AI.") };
        if (status == "POSITIVE")
        {
            warnings.Add(new("DR_REVIEW_SIGNAL", "DR · Có tín hiệu cần bác sĩ xem xét; mô hình nhị phân không xác định mức độ tổn thương hoặc lịch điều trị."));
            recommendations.Insert(0, new("DR_EYE_EXAM", "DR · Đối chiếu ảnh gốc và Grad-CAM; bổ sung tiền sử đái tháo đường, lần khám mắt gần nhất và đánh giá chuyên khoa mắt trước khi xác nhận."));
        }
        else if (status == "NEGATIVE")
        {
            warnings.Add(new("DR_NEGATIVE_NOT_EXCLUSION", "DR · Chưa có tín hiệu vượt ngưỡng không có nghĩa đã loại trừ DR hoặc các bệnh khác."));
            recommendations.Insert(0, new("DR_FOLLOW_UP_CONTEXT", "DR · Đối chiếu triệu chứng, tiền sử đái tháo đường và lần khám mắt gần nhất; bác sĩ quyết định có cần khám hoặc bổ sung ảnh, không tự dừng theo dõi."));
        }
        else
            recommendations.Insert(0, new("DR_RECHECK_INPUT", "DR · Kiểm tra chất lượng ảnh và phiên bản mô hình/cấu hình; phân tích lại hoặc bổ sung ảnh phù hợp trước khi dùng nhận định DR."));
        var avr = Object(root, "avr");
        var ratio = Number(avr, "avr"); var crae = Number(avr, "crae_px"); var crve = Number(avr, "crve_px");
        var available = !isMock && avr.ValueKind == JsonValueKind.Object
            && avr.TryGetProperty("measurement_available", out var flag) && flag.ValueKind == JsonValueKind.True
            && ratio > 0 && crae > 0 && crve > 0 && Math.Abs(ratio.Value - crae.Value / crve.Value) <= 1e-6;
        if (available)
        {
            findings.Add(new("AVR_MEASURED", "AVR đo được: " + ratio!.Value.ToString("0.###", CultureInfo.InvariantCulture)
                + ". Chỉ số hình thái mạch này không tự xác định bệnh hoặc mức nguy cơ lâm sàng."));
            recommendations.Add(new("VERIFY_CALIPERS", "Đo mạch · Đối chiếu bờ đĩa thị, vùng đo và các vị trí caliper trên ảnh; không dùng riêng AVR/CRAE/CRVE để kết luận tăng huyết áp hoặc bệnh tim mạch."));
        }
        else
        {
            findings.Add(new("AVR_UNAVAILABLE", "Không có phép đo AVR khả dụng; không thay bằng 0 và không suy ra nguy cơ thấp."));
            var next = Text(avr, "unavailable_reason") switch
            {
                "OPTIC_DISC_NOT_LOCALIZED" => "Đo mạch · Chưa định vị được đĩa thị; bổ sung ảnh thấy rõ đĩa thị và trường võng mạc trước khi đo lại.",
                "INCOMPLETE_ZONE_B" => "Đo mạch · Vùng đo quanh đĩa thị chưa đầy đủ; kiểm tra khung chụp và bổ sung ảnh bao phủ vùng đo.",
                "INSUFFICIENT_SIX_VESSEL_SETS" => "Đo mạch · Chưa đủ bộ động mạch/tĩnh mạch ổn định; kiểm tra ảnh và vị trí đo, cân nhắc ảnh bổ sung hoặc đo thủ công; không ép đủ số mạch.",
                _ => "Đo mạch · Kiểm tra chất lượng ảnh, bờ đĩa thị và các vị trí đo; bổ sung ảnh hoặc đối chiếu thủ công khi chưa có phép đo hợp lệ."
            };
            warnings.Add(new("VASCULAR_MEASUREMENT_UNAVAILABLE", "Đo mạch · AVR/CRAE/CRVE chưa khả dụng; không dùng các giá trị thiếu để đánh giá bệnh hoặc nguy cơ."));
            recommendations.Add(new("CHECK_MEASUREMENT", next));
        }
        if (!verified)
            warnings.Add(new("DR_EVIDENCE_UNAVAILABLE", "Đầu ra thiếu hoặc không khớp model/cấu hình hiện hành; nhận định DR tự động không khả dụng."));
        var systemic = SystemicDecisionSupport.Create(research, isMock);
        if (systemic?.Available == true)
            foreach (var row in systemic.Findings)
                switch (row.Label)
                {
                    case "odir_h_label":
                        warnings.Add(new("ODIR_H_SOURCE_LABEL", row.Status == "REVIEW_SIGNAL"
                            ? "Nhãn H · Có tín hiệu theo nhãn H cấp bệnh nhân của ODIR; không đồng nghĩa đã chẩn đoán tăng huyết áp toàn thân."
                            : "Nhãn H · Chưa có tín hiệu theo nhãn nguồn ODIR; không thay thế đo huyết áp hoặc đánh giá bệnh hệ thống."));
                        if (row.Status == "REVIEW_SIGNAL")
                            recommendations.Add(new("REVIEW_ODIR_H_IMAGE", "Nhãn H · Đối chiếu ảnh và biểu hiện mạch võng mạc với bác sĩ; ghi riêng kết quả khám, không chuyển nhãn H thành chẩn đoán tăng huyết áp."));
                        break;
                    case "hypertension":
                        warnings.Add(new("HYPERTENSION_SIGNAL_LIMIT", row.Status == "REVIEW_SIGNAL"
                            ? "Tăng huyết áp · Có tín hiệu nghiên cứu cần xác minh bằng phép đo và hồ sơ; điểm mô hình không phải huyết áp hoặc xác suất bệnh đã hiệu chuẩn."
                            : "Tăng huyết áp · Chưa có tín hiệu vượt ngưỡng trên ảnh không loại trừ tăng huyết áp."));
                        recommendations.Add(row.Status == "REVIEW_SIGNAL"
                            ? new("VERIFY_BLOOD_PRESSURE", "Tăng huyết áp · Đo huyết áp bằng thiết bị phù hợp, đối chiếu các lần đo và tiền sử sẵn có để bác sĩ xác minh trước khi kết luận.")
                            : new("COMPARE_BP_HISTORY", "Tăng huyết áp · Đối chiếu huyết áp và tiền sử nếu có; tiếp tục đánh giá theo hồ sơ, không xem tín hiệu âm trên ảnh là lý do bỏ đo huyết áp."));
                        break;
                    case "coronary_artery_disease":
                        warnings.Add(new("CAD_V1_INSUFFICIENT_EVIDENCE", "Bệnh mạch vành · V1 chưa đủ bằng chứng để đưa nhận định; không coi trạng thái này là âm tính hoặc nguy cơ thấp."));
                        recommendations.Add(new("CAD_CLINICAL_CONTEXT", "Bệnh mạch vành · Bổ sung tiền sử, triệu chứng và thông tin khám tim mạch cho bác sĩ; đối chiếu riêng gợi ý CAD V2 nếu có nguồn hợp lệ."));
                        break;
                    case "stroke_history":
                        warnings.Add(new("STROKE_HISTORY_INSUFFICIENT_EVIDENCE", "Tiền sử đột quỵ · Mô hình chưa đủ bằng chứng; không dự báo được nguy cơ đột quỵ tương lai từ đầu ra này."));
                        recommendations.Add(new("VERIFY_STROKE_HISTORY", "Tiền sử đột quỵ · Đối chiếu tiền sử và hồ sơ điều trị nếu có; bác sĩ ghi nhận thông tin xác minh, không dùng ảnh để tự xác nhận hoặc loại trừ tiền sử đột quỵ."));
                        break;
                }
        else
        {
            warnings.Add(new("SYSTEMIC_EVIDENCE_UNAVAILABLE", "Bệnh hệ thống · Chưa có đầu ra V1 đã xác minh; chưa thể tạo khuyến nghị riêng từ các nhánh này."));
            recommendations.Add(new("COMPLETE_SYSTEMIC_CONTEXT", "Bệnh hệ thống · Bổ sung tiền sử, phép đo và thông tin khám; kiểm tra lại nhánh mô hình chưa khả dụng thay vì mặc định kết quả âm tính."));
        }
        recommendations.Add(new("PHYSICIAN_REVIEW", "Bác sĩ ghi kết luận và bước tiếp theo sau khi đối chiếu; khuyến nghị tự động không phải chỉ định điều trị."));
        return new(Version, "DR_SCREENING_RESEARCH", status,
            status == "POSITIVE" ? "PRIORITY_REVIEW" : "REVIEW_REQUIRED", summary,
            verified ? probability : null, verified ? BinaryThreshold : null,
            verified ? Text(dr, "model_version") : null, verified ? SelectedDrHash : null,
            false, null, findings, warnings, recommendations,
            ["HYPERTENSION", "STROKE", "CARDIOVASCULAR_RISK", "ICDR_GRADING", "OCT"])
            {
                Systemic = systemic,
                ClinicalRiskReasons = [
                    verified
                        ? new("DR_BINARY_NOT_SEVERITY", "DR · Kết quả nhị phân DR/NO_DR không xác định mức độ ICDR, nguy cơ biến chứng hoặc xác suất mắc bệnh đã hiệu chuẩn.")
                        : new("DR_OUTPUT_UNAVAILABLE", "DR · Chưa có đầu ra phân loại đã xác minh; không có cơ sở phát mức nguy cơ hoặc coi là âm tính."),
                    systemic?.Available == true
                        ? new("HYPERTENSION_NOT_CALIBRATED", "Tăng huyết áp · Tín hiệu theo nhãn nguồn chưa được hiệu chuẩn thành nguy cơ cá nhân; nhãn H của ODIR cũng không thay thế đo huyết áp.")
                        : new("HYPERTENSION_OUTPUT_UNAVAILABLE", "Tăng huyết áp · Chưa có đầu ra V1 đã xác minh; cần phép đo và thông tin lâm sàng, không suy ra nguy cơ thấp."),
                    new("CAD_RISK_NOT_VALIDATED", "Bệnh mạch vành · V1 chưa đủ bằng chứng để phát nhận định; gợi ý CAD V2 nếu có chỉ yêu cầu xem lại ca, không phải mức nguy cơ tim mạch."),
                    new("STROKE_FUTURE_RISK_NOT_VALIDATED", "Đột quỵ · Nhánh tiền sử hiện chưa đủ bằng chứng; nhãn tiền sử không phải dữ liệu dự báo biến cố đột quỵ tương lai.")
                ]
            };
    }

    public static IReadOnlyList<ClinicalSupportMessage> CadWarnings(string status) => status switch
    {
        "DISABLED" => [],
        "REVIEW_SUGGESTED" => [new("CAD_V2_REVIEW_SIGNAL", "CAD V2 · Có tín hiệu cần xem lại; đây là gợi ý nghiên cứu bổ sung, không phải chẩn đoán hoặc mức nguy cơ tim mạch.")],
        "NO_REVIEW_SIGNAL" => [new("CAD_V2_NO_SIGNAL_NOT_EXCLUSION", "CAD V2 · Chưa kích hoạt gợi ý xem lại không loại trừ bệnh mạch vành.")],
        _ => [new("CAD_V2_SOURCE_UNAVAILABLE", "CAD V2 · Chưa có đủ nguồn ảnh/phiên bản hợp lệ cho quy tắc đối chiếu; không suy ra âm tính.")]
    };

    public static IReadOnlyList<ClinicalSupportMessage> CadRecommendations(string status) => status switch
    {
        "DISABLED" => [],
        "REVIEW_SUGGESTED" => [new("REVIEW_CAD_V2_SOURCE", "CAD V2 · Xem ảnh kích hoạt và các ảnh cùng lượt khám đã xác minh, đối chiếu triệu chứng, tiền sử và thông tin khám; bác sĩ ghi nhận định riêng trước khi lưu đánh giá.")],
        "NO_REVIEW_SIGNAL" => [new("CAD_V2_CONTINUE_CONTEXT", "CAD V2 · Đối chiếu thông tin tim mạch sẵn có; không bỏ đánh giá lâm sàng vì gợi ý chưa kích hoạt.")],
        _ => [new("CAD_V2_COMPLETE_SOURCE", "CAD V2 · Hoàn tất phân tích ảnh nguồn; chỉ xác nhận các ảnh đúng bệnh nhân/cùng lượt khám, tải lại nguồn đối chiếu khi kết quả thay đổi.")]
    };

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
