using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QRCoder;
using SkiaSharp;
using System.Text.Json;

namespace AURA.Analysis.Api.Upload;

public sealed record MedicalReportPdfData(
    Guid ReportId,
    Guid AnalysisId,
    Guid BatchId,
    Guid PatientId,
    Guid? ClinicId,
    Guid? DoctorId,
    DateTime ExamDateUtc,
    string ReviewStatus,
    string ModelVersion,
    string? AiRiskLevel,
    bool DoctorApproved,
    string? IcdrLevel,
    string? DoctorNotes,
    string? DoctorReason,
    double? VesselDensity,
    double? TortuosityIndex,
    double? AvRatio,
    string Disclaimer,
    string SecureAnalysisUrl,
    byte[] OriginalImage,
    byte[] VesselMaskImage)
{
    public SimulatedConclusionView? SimulatedConclusion { get; init; }
    public string SnapshotDigest { get; init; } = "";
    public Guid ResultId { get; init; }
    public int ResultVersion { get; init; }
    public Guid? ReviewId { get; init; }
    public int? ReviewVersion { get; init; }
    public string ConfigVersion { get; init; } = "";
    public string ThresholdVersion { get; init; } = "";
    public string? CorrectedRiskLevel { get; init; }
    public JsonElement? Research { get; init; }
    public AiDecisionSupport? DecisionSupport { get; init; }
    public ClinicalReviewData? ClinicalReview { get; init; }
}

/// <summary>Renders one case as a compressed A4 clinical report. ICDR is only shown when stored on an approved review.</summary>
public static class MedicalReportPdfRenderer
{
    public const int MaximumPdfBytes = 1_200_000;

    public static byte[] Render(MedicalReportPdfData data)
    {
        if (data.ReportId == Guid.Empty || data.AnalysisId == Guid.Empty || data.BatchId == Guid.Empty
            || data.PatientId == Guid.Empty || data.ExamDateUtc.Kind != DateTimeKind.Utc
            || string.IsNullOrWhiteSpace(data.ModelVersion) || string.IsNullOrWhiteSpace(data.SecureAnalysisUrl)
            || data.OriginalImage is not { Length: > 0 } || data.VesselMaskImage is not { Length: > 0 })
            throw new ArgumentException("Invalid medical report data.", nameof(data));

        if(data.SimulatedConclusion is { } simulated &&
            (!simulated.IsSimulated || simulated.Label!=SimulatedConclusions.Label ||
             simulated.AnalysisId!=data.AnalysisId || simulated.SourceResultId!=data.ResultId ||
             simulated.SourceResultVersion!=data.ResultVersion))
            throw new ArgumentException("Simulation must be bound to the real report source.",nameof(data));

        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(data.SecureAnalysisUrl, QRCodeGenerator.ECCLevel.M);
        using var qrRenderer = new PngByteQRCode(qrData);
        var qrPng = qrRenderer.GetGraphic(5);

        foreach (var (maxDimension, quality) in new[] { (1600, 82), (1200, 72), (960, 60) })
        {
            var original = OptimizeJpeg(data.OriginalImage, maxDimension, quality);
            var mask = OptimizeJpeg(data.VesselMaskImage, maxDimension, quality);
            var pdf = RenderPdf(data, original, mask, qrPng);
            if (pdf.Length < MaximumPdfBytes) return pdf;
        }

        throw new InvalidOperationException("The compressed medical report exceeds the 1.2 MB limit.");
    }

    private static byte[] OptimizeJpeg(byte[] bytes, int maxDimension, int quality)
    {
        using var bitmap = SKBitmap.Decode(bytes)
            ?? throw new InvalidDataException("The report image could not be decoded.");
        var scale = Math.Min(1d, (double)maxDimension / Math.Max(bitmap.Width, bitmap.Height));
        var width = Math.Max(1, (int)Math.Round(bitmap.Width * scale));
        var height = Math.Max(1, (int)Math.Round(bitmap.Height * scale));
        using var resized = width == bitmap.Width && height == bitmap.Height
            ? null
            : bitmap.Resize(new SKImageInfo(width, height), new SKSamplingOptions());
        using var image = SKImage.FromBitmap(resized ?? bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, quality)
            ?? throw new InvalidOperationException("The report image could not be compressed.");
        return encoded.ToArray();
    }

    private static byte[] RenderPdf(MedicalReportPdfData data, byte[] original, byte[] mask, byte[] qrPng) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(style => style.FontSize(9).FontColor("#18323B"));
            page.Header().Column(header =>
            {
                if(data.SimulatedConclusion is not null)
                    header.Item().PaddingBottom(5).Text("Kết quả giả lập · Chỉ kết luận bệnh theo kịch bản; số đo và đầu ra mô hình là AI thật.")
                        .FontSize(8).SemiBold().FontColor("#885B12");
                header.Item().Row(row =>
                {
                    row.RelativeItem().Column(title =>
                    {
                        title.Item().Text("AURA | PHÂN TÍCH ẢNH ĐÁY MẮT").FontSize(17).Bold().FontColor("#0C5875");
                        title.Item().PaddingTop(5).Text("Gợi ý AI và đánh giá của bác sĩ").FontSize(10);
                        title.Item().PaddingTop(4).Text($"Mã ca {data.AnalysisId.ToString("N")[..8].ToUpperInvariant()} · {data.ExamDateUtc:dd/MM/yyyy HH:mm} UTC")
                            .FontSize(8).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(54).Height(54).Image(qrPng).FitArea();
                });
                header.Item().PaddingTop(9).LineHorizontal(1).LineColor("#CBDDE2");
            });
            page.Content().PaddingVertical(14).Column(content =>
            {
                content.Spacing(data.ClinicalReview?.EncounterReview is null ? 10 : 6);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.RelativeColumn(1); columns.RelativeColumn(3); });
                    AddInfo(table, "Mã người bệnh", data.PatientId.ToString("D"));
                    AddInfo(table, "Trạng thái", ClinicalDisplayText.ReviewStatus(data.ReviewStatus));
                });

                if(data.SimulatedConclusion is { } simulation)
                    content.Item().Background("#FFF7E8").Padding(12).Column(section=>
                    {
                        section.Spacing(6);
                        section.Item().Text("KẾT LUẬN BỆNH · KẾT QUẢ GIẢ LẬP").Bold().FontSize(12);
                        section.Item().Text("Kịch bản "+simulation.ScenarioCode+" · Không phải kết luận suy ra từ ảnh hoặc bằng chứng lâm sàng.").FontSize(8);
                        foreach(var finding in simulation.Findings)
                        {
                            section.Item().Text(finding.Name+": "+finding.Conclusion).SemiBold();
                            section.Item().Text("Đối chiếu: "+finding.Recommendation).FontSize(8);
                        }
                        if(simulation.Review is { } simulatedReview)
                        {
                            section.Item().Text("Bác sĩ "+(simulatedReview.Decision=="AMENDED"?"chỉnh sửa":"xác nhận")+" kết luận giả lập · v"+simulatedReview.Version).Bold();
                            section.Item().Text(simulatedReview.Conclusion);
                            section.Item().Text(simulatedReview.Recommendation);
                        }
                        else section.Item().Text("Chưa có xác nhận/chỉnh sửa cho kết luận giả lập.").Italic();
                    });
                var encounter=data.ClinicalReview?.EncounterReview?.Source;
                if(encounter is not null)
                    content.Item().Text($"Đối chiếu {encounter.Views.Count} ảnh cùng lượt khám; kết luận lưu cho ca hiện tại. Nguồn từng mắt ở phần tổng hợp lượt khám.").FontSize(9);
                content.Item().PaddingTop(4).Text("AI GHI NHẬN GÌ?").FontSize(12).Bold().FontColor("#0C5875");
                if(encounter is null)content.Item().Text("Các đầu ra sàng lọc sau đây giúp bác sĩ xác định phần cần đối chiếu trên ảnh và hồ sơ.")
                    .FontSize(9).FontColor(Colors.Grey.Darken2);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.RelativeColumn(1.3f); columns.RelativeColumn(2.2f); columns.RelativeColumn(1.5f); });
                    table.Header(header =>
                    {
                        HeaderCell(header.Cell(), "Phần phân tích");
                        HeaderCell(header.Cell(), "Nhận định / kết quả AI");
                        HeaderCell(header.Cell(), "Bác sĩ đối chiếu");
                    });
                    FindingRow(table, "Võng mạc đái tháo đường (DR)", encounter is null ? ClinicalDisplayText.DrScreening(data.DecisionSupport?.ScreeningStatus)
                        : Summarize(encounter.Views.Select(view=>view.Result?.DecisionSupport?.ScreeningStatus)),
                        "Ảnh gốc, lớp giải thích và thông tin khám", data.DecisionSupport?.ScreeningStatus == "POSITIVE");
                    FindingRow(table, "Đo mạch võng mạc (AVR)", data.AvRatio is { } avr
                        ? avr.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) : "Chưa đo được",
                        data.AvRatio is null ? "Chất lượng ảnh và vị trí đo mạch" : "Chỉ số hình thái mạch máu");
                    if(encounter is not null || data.DecisionSupport?.Systemic?.Available==true)
                        foreach(var label in SystemicDecisionSupport.Labels.Keys)
                        {
                            var finding=data.DecisionSupport?.Systemic?.Findings.FirstOrDefault(row=>row.Label==label);
                            var statuses=encounter?.Views.Select(view=>view.Result?.DecisionSupport?.Systemic?.Findings.FirstOrDefault(row=>row.Label==label)?.Status).ToArray();
                            var summary=statuses is null?ClinicalDisplayText.SystemicStatus(finding?.Status):Summarize(statuses);
                            if(label=="coronary_artery_disease")summary="V1: "+summary+"\n"+CadSummary(data);
                            FindingRow(table,ClinicalDisplayText.SystemicLabel(label),summary,
                                "Ảnh nguồn, tiền sử và thông tin khám",statuses?.Contains("REVIEW_SIGNAL") ?? finding?.Status=="REVIEW_SIGNAL");
                        }
                    else
                    {
                        FindingRow(table,"Bệnh hệ thống (V1)","Chưa có đầu ra đã xác minh","Đánh giá lâm sàng riêng");
                        FindingRow(table,"Bệnh mạch vành",CadSummary(data),"Ảnh nguồn và thông tin khám");
                    }
                });
                if (data.ClinicalReview?.CadV2Review?.Source is { } source)
                {
                    var trigger = source.Views.FirstOrDefault(view => view.AnalysisId == source.TriggerAnalysisId);
                    if (trigger is not null)
                        content.Item().Background("#FFF7E8").Padding(10).Text($"Ảnh kích hoạt gợi ý CAD V2 · {trigger.FileName}").SemiBold();
                }
                content.Item().Background("#EFF6F8").Padding(10).Column(scope =>
                {
                    scope.Spacing(4);
                    scope.Item().Text("NGUY CƠ LÂM SÀNG · CHƯA ĐƯỢC KIỂM ĐỊNH").FontSize(9).SemiBold();
                    scope.Item().Text("Không phát mức thấp / trung bình / cao hoặc xác suất bệnh cá nhân. Thứ tự ưu tiên xem xét và xác nhận của bác sĩ không tạo mức nguy cơ AI.").FontSize(8);
                    if (data.DecisionSupport is { } evidence)
                        foreach (var reason in evidence.ClinicalRiskReasons)
                            scope.Item().Text("• " + reason.Message).FontSize(8);
                });

                content.Item().EnsureSpace(75).PaddingTop(6).Text("KẾT LUẬN CỦA BÁC SĨ").FontSize(12).Bold().FontColor("#0C5875");
                if (data.ClinicalReview is { } clinical)
                {
                    if(clinical.ClinicalContext is { } context)
                    {
                        content.Item().Text("THÔNG TIN DO BÁC SĨ GHI NHẬN").Bold().FontColor("#0C5875");
                        if(context.History is {Length:>0})content.Item().Text("Tiền sử · "+context.History);
                        if(context.ExamFindings is {Length:>0})content.Item().Text("Khám lâm sàng · "+context.ExamFindings);
                        if(context.AdditionalInformation is {Length:>0})content.Item().Text("Thông tin bổ sung · "+context.AdditionalInformation);
                        content.Item().Text("Nguồn: bác sĩ nhập; nội dung này không do AI suy ra.").FontSize(8);
                    }
                    content.Item().Text("Nhận định DR · " + ClinicalDisplayText.DrFinding(clinical.DrFinding)).SemiBold();
                    content.Item().BorderLeft(3).BorderColor("#0C5875").PaddingLeft(12).Column(doctor =>
                    {
                        doctor.Spacing(6);
                        doctor.Item().Text("Kết luận lâm sàng").SemiBold();
                        doctor.Item().Text(clinical.Conclusion);
                        doctor.Item().PaddingTop(3).Text("Khuyến nghị").SemiBold();
                        doctor.Item().Text(clinical.Recommendation);
                    });
                    if (clinical.CadV2Review is { } cadReview)
                    {
                        content.Item().Text("Bác sĩ xử lý gợi ý CAD V2 · " + ClinicalDisplayText.PhysicianDecision(cadReview.Decision)).SemiBold();
                        if (!string.IsNullOrWhiteSpace(cadReview.Conclusion)) content.Item().Text(cadReview.Conclusion);
                    }
                }
                else
                {
                    content.Item().Text("Chưa có kết luận có cấu trúc của bác sĩ cho phiên bản kết quả này.");
                    if (!string.IsNullOrWhiteSpace(data.DoctorNotes)) content.Item().Text(data.DoctorNotes);
                }
                if (data.CorrectedRiskLevel is not null)
                    content.Item().Text("Mức nguy cơ do bác sĩ ghi nhận · " + ClinicalDisplayText.Risk(data.CorrectedRiskLevel));
                if (data.DoctorApproved && data.IcdrLevel is not null)
                    content.Item().Text("Phân độ ICDR do bác sĩ ghi nhận · " + data.IcdrLevel);
                if (!string.IsNullOrWhiteSpace(data.DoctorReason)) content.Item().Text("Lý do điều chỉnh · " + data.DoctorReason);

                if (data.DecisionSupport is { } guidance)
                {
                    content.Item().PageBreak();
                    content.Item().Text("KHUYẾN NGHỊ VÀ CẢNH BÁO TỰ ĐỘNG").FontSize(12).Bold().FontColor("#0C5875");
                    content.Item().Text("Cho ảnh đang báo cáo; bác sĩ đối chiếu trước khi quyết định. Chính sách: " + guidance.GuidanceVersion).FontSize(8);
                    content.Item().Text("Việc cần đối chiếu tiếp theo").SemiBold();
                    foreach (var message in guidance.Recommendations)
                        content.Item().Text("• " + message.Message).FontSize(9);
                    if (data.ClinicalReview?.CadV2Review?.Source is { } cadGuidance)
                        foreach (var message in cadGuidance.Recommendations)
                            content.Item().Text("• " + message.Message).FontSize(9);
                    content.Item().PaddingTop(8).Text("Cảnh báo theo kết quả").SemiBold();
                    foreach (var message in guidance.Warnings)
                        content.Item().Text("• " + message.Message).FontSize(9);
                    if (data.ClinicalReview?.CadV2Review?.Source is { } cadWarnings)
                        foreach (var message in cadWarnings.Warnings)
                            content.Item().Text("• " + message.Message).FontSize(9);
                }

                content.Item().PageBreak();
                content.Item().Text("ẢNH VÀ SỐ ĐO ĐỐI CHIẾU").FontSize(12).Bold().FontColor("#0C5875");
                content.Item().Row(row =>
                {
                    row.Spacing(12);
                    AddImagePanel(row.RelativeItem(), "Ảnh đáy mắt đang báo cáo", original);
                    AddImagePanel(row.RelativeItem(), "Lớp mạch máu phục vụ phân tích", mask);
                });
                content.Item().Text("Lớp mạch máu thể hiện phần phân vùng của AI để đối chiếu hình thái mạch.").FontSize(8).FontColor(Colors.Grey.Darken2);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.RelativeColumn(1.8f); columns.RelativeColumn(1); columns.RelativeColumn(1.2f); });
                    table.Header(header =>
                    {
                        HeaderCell(header.Cell(), "Số đo"); HeaderCell(header.Cell(), "Giá trị"); HeaderCell(header.Cell(), "Nguồn");
                    });
                    MetricRow(table, "Mật độ mạch máu", data.VesselDensity, "Phân vùng mạch");
                    MetricRow(table, "Độ ngoằn ngoèo mạch", data.TortuosityIndex, "Frangi · cung/dây");
                    MetricRow(table, "Tỷ số động / tĩnh mạch (AVR)", data.AvRatio, "RRWNet");
                    if (data.Research is not null)
                    {
                        var crae = ResearchField(data.Research, "avr", "crae_px");
                        var crve = ResearchField(data.Research, "avr", "crve_px");
                        MetricRow(table, "Đường kính động mạch CRAE (px)", crae.ValueKind == JsonValueKind.Number ? crae.GetDouble() : null, "RRWNet");
                        MetricRow(table, "Đường kính tĩnh mạch CRVE (px)", crve.ValueKind == JsonValueKind.Number ? crve.GetDouble() : null, "RRWNet");
                    }
                });
                content.Item().Text("Độ ngoằn ngoèo dùng đường trung tâm mạch trên mask phân vùng; chỉ tính các đoạn đủ chiều dài và có hai đầu hợp lệ.").FontSize(8).FontColor(Colors.Grey.Darken2);
                if (data.ClinicalReview?.SystemicReview is { } reviewed)
                {
                    content.Item().EnsureSpace(60).PaddingTop(5).Text("BÁC SĨ ĐỐI CHIẾU TỪNG NHẬN ĐỊNH").Bold().FontColor("#0C5875");
                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns => { columns.RelativeColumn(1.2f); columns.RelativeColumn(1.5f); columns.RelativeColumn(1.8f); });
                        table.Header(header =>
                        {
                            HeaderCell(header.Cell(), "Nội dung"); HeaderCell(header.Cell(), "Trạng thái AI đã lưu"); HeaderCell(header.Cell(), "Đánh giá của bác sĩ");
                        });
                        foreach (var finding in reviewed.Findings)
                            FindingRow(table, ClinicalDisplayText.SystemicLabel(finding.Label), ClinicalDisplayText.SystemicStatus(finding.AiStatus),
                                ClinicalDisplayText.PhysicianDecision(finding.Decision) + (finding.Conclusion is null ? "" : "\n" + finding.Conclusion));
                    });
                    content.Item().Text("Giữ trạng thái gợi ý chưa đủ bằng chứng vẫn cần bác sĩ đánh giá lâm sàng riêng.").FontSize(8);
                }
                if (data.ClinicalReview?.CadV2Review?.Source is { } cadSource)
                {
                    content.Item().EnsureSpace(55).PaddingTop(5).Text("NGUỒN ẢNH CHO GỢI Ý CAD V2").Bold().FontColor("#0C5875");
                    foreach (var view in cadSource.Views)
                        content.Item().Text($"{view.FileName} · {(view.AnalysisId == cadSource.TriggerAnalysisId ? "Ảnh kích hoạt gợi ý" : "Ảnh đã đối chiếu")} · kết quả AI v{view.ResultVersion}").FontSize(8);
                    content.Item().Text(cadSource.SameEncounter ? "Bác sĩ đã xác nhận các ảnh cùng lượt khám." : "Gợi ý được xét riêng cho ảnh hiện tại.").FontSize(8);
                }

                if(encounter is not null)
                {
                    content.Item().PageBreak();
                    content.Item().Text("TỔNG HỢP ẢNH CÙNG LƯỢT KHÁM").Bold().FontColor("#0C5875");
                    content.Item().Text("Mỗi dòng là một ảnh/mắt riêng. Không cộng hoặc lấy trung bình số đo giữa hai mắt. Ảnh thiếu giữ nguyên trạng thái.").FontSize(8);
                    content.Item().DefaultTextStyle(style=>style.FontSize(8)).Table(table=>
                    {
                        table.ColumnsDefinition(columns=>{columns.RelativeColumn(2);columns.RelativeColumn();columns.RelativeColumn();columns.RelativeColumn();columns.RelativeColumn(1.3f);});
                        table.Header(header=>{foreach(var label in new[]{"Ảnh / mắt / trạng thái","Mật độ","Ngoằn ngoèo","AVR","CRAE / CRVE (px)"})HeaderCell(header.Cell(),label);});
                        foreach(var view in encounter.Views)
                        {
                            var crae=ResearchField(view.Result?.Research,"avr","crae_px");var crve=ResearchField(view.Result?.Research,"avr","crve_px");
                            var pair=crae.ValueKind!=JsonValueKind.Number && crve.ValueKind!=JsonValueKind.Number?"Chưa đo được"
                                :Measurement(crae.ValueKind==JsonValueKind.Number?crae.GetDouble():null)+" / "+Measurement(crve.ValueKind==JsonValueKind.Number?crve.GetDouble():null);
                            var cells=new[]{view.FileName+"\n"+Eye(view.EyeSide)+" · "+ClinicalDisplayText.ProcessingStatus(view.ProcessingStatus),
                                Measurement(view.Result?.Metrics.VesselDensity),Measurement(view.Result?.Metrics.TortuosityIndex),Measurement(view.Result?.Metrics.AvRatio),pair};
                            foreach(var cell in cells)table.Cell().BorderBottom(.5f).BorderColor("#D6E3E6").Padding(6).Text(cell);
                        }
                    });
                    content.Item().PaddingTop(4).Text("ĐẦU RA GỐC THEO TỪNG BỆNH VÀ ẢNH").SemiBold().FontColor("#0C5875");
                    content.Item().DefaultTextStyle(style=>style.FontSize(8)).Table(table=>
                    {
                        table.ColumnsDefinition(columns=>{columns.RelativeColumn(1.3f);columns.RelativeColumn(1.7f);columns.RelativeColumn(2);});
                        table.Header(header=>{HeaderCell(header.Cell(),"Phân tích");HeaderCell(header.Cell(),"Ảnh nguồn");HeaderCell(header.Cell(),"Đầu ra AI");});
                        foreach(var label in new[]{"dr"}.Concat(SystemicDecisionSupport.Labels.Keys))
                            foreach(var view in encounter.Views)
                            {
                                var status=label=="dr"?view.Result?.DecisionSupport?.ScreeningStatus
                                    :view.Result?.DecisionSupport?.Systemic?.Findings.FirstOrDefault(row=>row.Label==label)?.Status;
                                FindingRow(table,label=="dr"?"Võng mạc đái tháo đường (DR)":ClinicalDisplayText.SystemicLabel(label),
                                    view.FileName,label=="dr"?ClinicalDisplayText.DrScreening(status):"V1: "+ClinicalDisplayText.SystemicStatus(status),
                                    status is "POSITIVE" or "REVIEW_SIGNAL");
                            }
                    });
                    foreach(var view in encounter.Views)
                        if(view.Result is { } result)
                            foreach(var warning in result.Warnings.Where(w=>w.Code.Contains("QUALITY") || w.Code.Contains("BLUR") || w.Code.Contains("DARK")))
                                content.Item().Text(view.FileName+" · "+warning.Message).FontSize(8);
                    content.Item().Text("Snapshot nguồn lượt khám · "+encounter.SnapshotDigest).FontSize(7);
                }
                content.Item().PageBreak();
                content.Item().Text("THÔNG TIN KỸ THUẬT VÀ TRUY XUẤT").Bold().FontColor("#0C5875");
                content.Item().DefaultTextStyle(style => style.FontSize(7)).Table(table =>
                {
                    table.ColumnsDefinition(columns => { columns.RelativeColumn(1); columns.RelativeColumn(3.2f); });
                    AddInfo(table, "Mã báo cáo", data.ReportId.ToString("D"));
                    AddInfo(table, "Mã ca / lượt tải", $"{data.AnalysisId:D}\n{data.BatchId:D}");
                    AddInfo(table, "Phòng khám / bác sĩ", $"{data.ClinicId?.ToString("D") ?? "Chưa ghi nhận"}\n{data.DoctorId?.ToString("D") ?? "Chưa ghi nhận"}");
                    AddInfo(table, "Kết quả / đánh giá", $"{data.ResultId:D} · v{data.ResultVersion}\n{data.ReviewId?.ToString("D") ?? "Chưa có đánh giá"} · v{data.ReviewVersion?.ToString() ?? "—"}");
                    AddInfo(table, "Cấu hình / ngưỡng", $"{data.ConfigVersion}\n{data.ThresholdVersion}");
                    AddInfo(table, "Mô hình phân vùng", data.ModelVersion);
                    if (data.Research is not null)
                    {
                        AddInfo(table, "Mô hình AVR / SHA-256", $"{ResearchField(data.Research, "avr", "model_version")}\n{ResearchField(data.Research, "avr", "model_sha256")}");
                        AddInfo(table, "Mô hình DR / SHA-256", $"{ResearchField(data.Research, "dr", "model_version")}\n{ResearchField(data.Research, "dr", "checkpoint_sha256")}");
                        var score = ResearchField(data.Research, "dr", "probability_dr");
                        AddInfo(table, "Điểm nghiên cứu DR", score.ValueKind == JsonValueKind.Number ? score.GetDouble().ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + " · thang 0–1, chưa hiệu chuẩn" : "Chưa có");
                        AddInfo(table, "Lớp giải thích DR", $"{ResearchField(data.Research, "dr", "gradcam_method")} · {ResearchField(data.Research, "dr", "gradcam_geometry")}");
                        var reason = ResearchField(data.Research, "avr", "unavailable_reason");
                        if (reason.ValueKind == JsonValueKind.String) AddInfo(table, "Lý do thiếu AVR", reason.GetString()!);
                    }
                    if (data.DecisionSupport?.Systemic is { } systemic)
                    {
                        AddInfo(table, "Systemic V1 / SHA-256", $"{systemic.ModelVersion ?? "Chưa khả dụng"}\n{systemic.ModelSha256}");
                        foreach (var finding in systemic.Findings)
                            AddInfo(table, $"Điểm nguồn · {ClinicalDisplayText.SystemicLabel(finding.Label)}", finding.Score?.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) ?? "Không phát điểm vì chưa đủ bằng chứng");
                    }
                    if (data.ClinicalReview?.CadV2Review?.Source is { } cad)
                        AddInfo(table, "CAD V2 / SHA-256", $"{cad.Version} · khoảng 0,03\n{CadV2Review.ModelSha256}\nSnapshot {cad.SnapshotDigest}");
                    if(encounter is not null)
                        foreach(var view in encounter.Views)
                        {
                            var provenance=view.FileName+" · "+Eye(view.EyeSide)+" · AI v"+(view.Result?.Version.ToString()??"chưa có")
                                +"\nSHA-256 ảnh · "+view.Sha256;
                            if(view.Result is { } result)provenance+="\nCấu hình · "+result.ConfigVersion
                                +"\nAVR · "+ResearchField(result.Research,"avr","model_sha256")
                                +"\nDR · "+ResearchField(result.Research,"dr","checkpoint_sha256")
                                +"\nSystemic V1 · "+result.DecisionSupport?.Systemic?.ModelSha256;
                            AddInfo(table,"Nguồn ảnh lượt khám",provenance);
                        }
                    AddInfo(table, "Snapshot báo cáo", data.SnapshotDigest);
                    AddInfo(table, "Nguy cơ AI đã lưu", ClinicalDisplayText.Risk(data.AiRiskLevel));
                });
                if (!string.IsNullOrWhiteSpace(data.DoctorNotes) && data.ClinicalReview is not null)
                    content.Item().Text("Ghi chú bác sĩ · " + data.DoctorNotes).FontSize(8);
                content.Item().Text("Điểm mô hình phục vụ nghiên cứu; bác sĩ đối chiếu ảnh và khám trước khi kết luận.").FontSize(7).FontColor(Colors.Grey.Darken2);
                content.Item().Text(data.Disclaimer).FontSize(7).FontColor(Colors.Grey.Darken2);
            });
            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("AURA · Quét QR để mở hồ sơ có kiểm tra quyền truy cập · Trang ").FontSize(7);
                text.CurrentPageNumber().FontSize(7);
                text.Span(" / ").FontSize(7);
                text.TotalPages().FontSize(7);
            });
        })).GeneratePdf();

    private static string Measurement(double? value)=>value?.ToString("0.####",System.Globalization.CultureInfo.InvariantCulture)??"Chưa đo được";
    private static string Eye(string eye)=>eye=="left"?"Mắt trái":eye=="right"?"Mắt phải":"Chưa xác định mắt";
    private static string Summarize(IEnumerable<string?> statuses)
    {
        var rows=statuses.ToArray();var positive=rows.Count(x=>x is "POSITIVE" or "REVIEW_SIGNAL");
        var negative=rows.Count(x=>x is "NEGATIVE" or "NO_MODEL_SIGNAL");
        return $"Theo từng ảnh: {positive}/{rows.Length} có tín hiệu; {negative} chưa có; {rows.Length-positive-negative} thiếu bằng chứng.";
    }
    private static string CadSummary(MedicalReportPdfData data)
    {
        if(data.ClinicalReview?.CadV2Review?.Source is { } source)
            return "CAD V2 bổ sung: "+ClinicalDisplayText.CadStatus(source.Status);
        return ResearchField(data.Research,"cad_v2","status").ToString()=="AVAILABLE"
            && ResearchField(data.Research,"cad_v2","model_sha256").ToString()==CadV2Review.ModelSha256
            ?"CAD V2 bổ sung: Chờ bác sĩ đối chiếu đầu ra ảnh đơn":"CAD V2 bổ sung: Chưa có đầu ra khả dụng";
    }

    private static JsonElement ResearchField(JsonElement? research, string section, string field) =>
        research is { ValueKind: JsonValueKind.Object } root && root.TryGetProperty(section, out var group)
        && group.ValueKind == JsonValueKind.Object && group.TryGetProperty(field, out var value) ? value : default;

    private static void FindingRow(TableDescriptor table, string label, string finding, string nextStep, bool highlighted = false)
    {
        var color = highlighted ? "#FFF7E8" : "#FFFFFF";
        table.Cell().Background(color).Element(InfoCell).Text(label);
        table.Cell().Background(color).Element(InfoCell).Text(finding).SemiBold();
        table.Cell().Background(color).Element(InfoCell).Text(nextStep);
    }

    private static void AddInfo(TableDescriptor table, string label, string value)
    {
        table.Cell().Element(InfoCell).Text(label).SemiBold();
        table.Cell().Element(InfoCell).Text(value);
    }

    private static IContainer InfoCell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4).PaddingHorizontal(6);

    private static void HeaderCell(IContainer cell, string text) =>
        cell.Background("#0C5875").Padding(5).Text(text).FontColor(Colors.White).Bold();

    private static void MetricRow(TableDescriptor table, string name, double? value, string modelVersion)
    {
        var formatted = value is { } number && double.IsFinite(number)
            ? number.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
            : "Chưa đo được";
        table.Cell().Element(InfoCell).Text(name);
        table.Cell().Element(InfoCell).Text(formatted);
        table.Cell().Element(InfoCell).Text(modelVersion);
    }

    private static void AddImagePanel(IContainer container, string label, byte[] image) =>
        container.Border(0.75f).BorderColor(Colors.Grey.Lighten1).Padding(5).Column(column =>
        {
            column.Item().Text(label).SemiBold().FontSize(8);
            column.Item().PaddingTop(4).Height(150).Image(image).FitArea();
        });
}
