namespace AURA.Analysis.Api.Upload;

internal static class ClinicalDisplayText
{
    internal static string SystemicLabel(string value) => value switch
    {
        "odir_h_label" => "Dấu hiệu trên ảnh theo nhãn H (ODIR)",
        "hypertension" => "Tăng huyết áp",
        "coronary_artery_disease" => "Bệnh mạch vành",
        "stroke_history" => "Tiền sử đột quỵ",
        _ => value
    };

    internal static string SystemicStatus(string? value) => value switch
    {
        "REVIEW_SIGNAL" => "Có tín hiệu cần bác sĩ đối chiếu",
        "NO_MODEL_SIGNAL" => "Chưa có tín hiệu vượt ngưỡng",
        "INSUFFICIENT_EVIDENCE" => "Chưa đủ bằng chứng của mô hình",
        _ => "Chưa có đầu ra đã xác minh"
    };

    internal static string DrScreening(string? value) => value switch
    {
        "POSITIVE" => "Có tín hiệu DR cần bác sĩ đối chiếu",
        "NEGATIVE" => "Chưa có tín hiệu DR vượt ngưỡng",
        _ => "Chưa có nhận định DR đã xác minh"
    };

    internal static string DrFinding(string value) => value switch
    {
        "DR" => "Có dấu hiệu võng mạc đái tháo đường (DR)",
        "NO_DR" => "Không ghi nhận dấu hiệu DR",
        _ => "Chưa xác định"
    };

    internal static string PhysicianDecision(string value) => value switch
    {
        "ACKNOWLEDGED" => "Đã xem gợi ý",
        "CONFIRMED" => "Đã xem và giữ trạng thái gợi ý",
        "ADJUSTED" or "EDITED" => "Đã ghi nhận định riêng",
        "NOT_ASSESSED" => "Chưa đánh giá",
        _ => "Chưa ghi nhận"
    };

    internal static string CadStatus(string value) => value switch
    {
        "REVIEW_SUGGESTED" => "Có tín hiệu cần xem lại bệnh mạch vành",
        "NO_REVIEW_SIGNAL" => "Chưa kích hoạt gợi ý xem lại",
        _ => "Chưa đủ dữ liệu để đưa gợi ý CAD"
    };

    internal static string ReviewStatus(string value) => value switch
    {
        "REVIEWED" => "Bác sĩ đã lưu đánh giá",
        "CORRECTION_REQUIRED" => "Cần đối chiếu hoặc điều chỉnh",
        "IN_REVIEW" => "Bác sĩ đang xem xét",
        _ => "Chờ bác sĩ xem xét"
    };

    internal static string ProcessingStatus(string value) => value switch
    {
        "COMPLETED" => "Hoàn tất", "FAILED" => "Thất bại", "LOW_QUALITY" => "Ảnh chưa đủ chất lượng",
        "DUPLICATE" => "Ảnh trùng", "REJECTED" => "Chưa được tiếp nhận", "PROCESSING" or "IN_PROGRESS" => "Đang xử lý",
        "PARTIAL" or "PARTIAL_FAILED" or "PARTIAL_COMPLETED" => "Hoàn tất một phần",
        "PENDING" or "QUEUED" or "RETRY_READY" => "Đang chờ xử lý", _ => "Chưa xác định"
    };

    internal static string Risk(string? value) => value switch
    {
        "LOW" => "Thấp", "MODERATE" => "Trung bình", "HIGH" => "Cao", _ => "Chưa được đánh giá"
    };
}
