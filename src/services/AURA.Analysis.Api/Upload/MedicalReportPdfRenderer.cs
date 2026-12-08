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
            page.Margin(28);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(style => style.FontSize(9));

            page.Header().Column(header =>
            {
                header.Item().Row(row =>
                {
                    row.RelativeItem().Column(title =>
                    {
                        title.Item().Text("AURA | FUNDUS ANALYSIS REPORT").FontSize(17).Bold().FontColor(Colors.Blue.Darken2);
                        title.Item().PaddingTop(3).Text($"Report {data.ReportId:D}  ·  Analysis {data.AnalysisId:D}").FontSize(8).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(58).Height(58).Image(qrPng).FitArea();
                });
                header.Item().PaddingTop(6).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            });

            page.Content().PaddingVertical(10).Column(content =>
            {
                content.Spacing(data.Research is null ? 8 : 5);
                content.Item().Text("CASE INFORMATION").Bold().FontSize(10);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });
                    AddInfo(table, "Clinic ID", data.ClinicId?.ToString("D") ?? "Not provided");
                    AddInfo(table, "Patient ID", data.PatientId.ToString("D"));
                    AddInfo(table, "Doctor ID", data.DoctorId?.ToString("D") ?? "No doctor review recorded");
                    AddInfo(table, "Examination date (UTC)", data.ExamDateUtc.ToString("yyyy-MM-dd HH:mm 'UTC'"));
                    AddInfo(table, "Batch ID", data.BatchId.ToString("D"));
                    AddInfo(table, "Review status", data.ReviewStatus);
                    AddInfo(table, "Result ID / version", $"{data.ResultId:D} / {data.ResultVersion}");
                    AddInfo(table, "Review ID / version", data.ReviewId is {} r?$"{r:D} / {data.ReviewVersion}":"Not reviewed");
                    AddInfo(table, "Config / thresholds", $"{data.ConfigVersion} / {data.ThresholdVersion}");
                });

                content.Item().PaddingTop(2).Text("FUNDUS IMAGES").Bold().FontSize(10);
                content.Item().Row(row =>
                {
                    row.Spacing(10);
                    AddImagePanel(row.RelativeItem(), "Original color fundus", original);
                    AddImagePanel(row.RelativeItem(), "Vessel mask / overlay", mask);
                });

                content.Item().PaddingTop(2).Text("QUANTITATIVE MEASUREMENTS").Bold().FontSize(10);
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.8f);
                    });
                    table.Header(header =>
                    {
                        HeaderCell(header.Cell(), "Measurement");
                        HeaderCell(header.Cell(), "Value");
                        HeaderCell(header.Cell(), "Source");
                    });
                    MetricRow(table, "vessel_density", data.VesselDensity, data.ModelVersion);
                    MetricRow(table, "tortuosity_index", data.TortuosityIndex, data.ModelVersion);
                    var avrModel = data.Research?.GetProperty("avr").GetProperty("model_version").GetString() ?? data.ModelVersion;
                    MetricRow(table, "av_ratio", data.AvRatio, avrModel);
                    if (data.Research is { } research)
                    {
                        var avr = research.GetProperty("avr");
                        MetricRow(table, "CRAE (native px)", avr.GetProperty("crae_px").ValueKind == JsonValueKind.Number ? avr.GetProperty("crae_px").GetDouble() : null, avrModel);
                        MetricRow(table, "CRVE (native px)", avr.GetProperty("crve_px").ValueKind == JsonValueKind.Number ? avr.GetProperty("crve_px").GetDouble() : null, avrModel);
                    }
                });

                if (data.Research is { } researchResult)
                {
                    var avr = researchResult.GetProperty("avr");
                    var dr = researchResult.GetProperty("dr");
                    content.Item().Text("RESEARCH OUTPUTS - NOT A CLINICAL DIAGNOSIS").Bold().FontSize(10);
                    if (!avr.GetProperty("measurement_available").GetBoolean())
                        content.Item().Text($"AVR unavailable: {avr.GetProperty("unavailable_reason").GetString()}");
                    content.Item().Text(FormattableString.Invariant($"Binary DR probability: {dr.GetProperty("probability_dr").GetDouble():P1} | Model: {dr.GetProperty("model_version").GetString()} (not ICDR grading)"));
                    var padded384 = dr.TryGetProperty("gradcam_geometry", out var geometry) && geometry.GetString() == "FUNDUS_FOV_PAD_384_V1";
                    content.Item().Text(padded384
                        ? "Grad-CAM uses full-FOV square padding -> Resize 384x384, not native lesion localization. NO_DR does not mean healthy or low risk."
                        : "Grad-CAM uses an ImageNet center crop (Resize 256 -> Crop 224x224), not full-image lesion localization or ICDR grading.").FontSize(8);
                    var avrSha = avr.TryGetProperty("model_sha256", out var aSha) && aSha.ValueKind == JsonValueKind.String ? aSha.GetString() : null;
                    var drSha = dr.TryGetProperty("checkpoint_sha256", out var dSha) && dSha.ValueKind == JsonValueKind.String ? dSha.GetString() : null;
                    if (!string.IsNullOrWhiteSpace(avrSha) || !string.IsNullOrWhiteSpace(drSha))
                        content.Item().Text($"Research artifact hashes: AVR={avrSha ?? "N/A"} | DR={drSha ?? "N/A"}").FontSize(6);
                }

                if (data.DecisionSupport is { } support)
                {
                    content.Item().PaddingTop(2).Text("AI SUGGESTION - PHYSICIAN CONFIRMATION REQUIRED").Bold().FontSize(10);
                    content.Item().Text($"DR screening: {support.ScreeningStatus} | Workflow: {support.ReviewPriority} | Rule: {support.Version}");
                    content.Item().Text(support.Summary);
                    if (support.Systemic is { } systemic)
                    {
                        content.Item().Text($"Systemic V1: {(systemic.Available ? systemic.ModelVersion : "UNAVAILABLE")} | Research source-label findings, not personal disease risk.").Bold();
                        foreach (var finding in systemic.Findings)
                            content.Item().Text($"{finding.Label}: {finding.Status} | Score: {finding.Score?.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) ?? "WITHHELD"}. {finding.Summary}");
                        if (systemic.ModelSha256 is not null) content.Item().Text($"Systemic model SHA-256: {systemic.ModelSha256}").FontSize(6);
                    }
                    content.Item().Text("Clinical disease risk: UNAVAILABLE. Workflow priority is not a clinical risk grade.");
                    foreach (var warning in support.Warnings)
                        content.Item().Text($"Warning [{warning.Code}]: {warning.Message}").FontSize(8);
                    foreach (var recommendation in support.Recommendations)
                        content.Item().Text($"Suggested next step [{recommendation.Code}]: {recommendation.Message}").FontSize(8);
                }
                content.Item().PaddingTop(2).Text("CLINICAL REVIEW").Bold().FontSize(10);
                if (data.ClinicalReview is { } clinical)
                {
                    content.Item().Text($"Physician DR finding: {clinical.DrFinding} | AI result: v{clinical.AiResultVersion} | CDS rule: {clinical.CdsVersion}");
                    content.Item().Text("Physician conclusion: " + clinical.Conclusion);
                    content.Item().Text("Physician recommendation: " + clinical.Recommendation);
                    if (clinical.CadV2Review is { Source: { } cad } review)
                    {
                        content.Item().Text("CAD V2 RESEARCH REVIEW SUGGESTION").Bold();
                        content.Item().Text($"Rule: {cad.Version}; band 0.03; status: {cad.Status}; same encounter attested: {cad.SameEncounter}");
                        content.Item().Text($"Checkpoint: {CadV2Review.ModelSha256}").FontSize(6);
                        foreach (var view in cad.Views)
                            content.Item().Text($"Source image: {view.FileName}; AI v{view.ResultVersion}; trigger: {view.AnalysisId == cad.TriggerAnalysisId}");
                        content.Item().Text($"Physician CAD review: {review.Decision}. {review.Conclusion}");
                        content.Item().Text("Research review signal. No personal CAD probability or clinical risk grade. Absence of a signal does not exclude disease.");
                    }
                    if (clinical.SystemicReview is { } systemic)
                    {
                        content.Item().Text($"Physician systemic review | Model: {systemic.ModelVersion}").Bold();
                        foreach (var finding in systemic.Findings)
                            content.Item().Text($"{finding.Label}: AI={finding.AiStatus ?? "NOT_RECORDED"}; physician={finding.Decision}. {finding.Conclusion ?? "No separate clinical conclusion."}");
                        content.Item().Text("CONFIRMED retains the source AI output, including insufficient evidence; it does not confirm disease.").FontSize(8);
                    }
                }
                content.Item().Text($"Doctor clinical risk: {data.CorrectedRiskLevel ?? (data.DoctorApproved?data.AiRiskLevel:null) ?? (data.ClinicalReview is null?"Not reviewed":"Not assessed; see physician finding above")}");
                content.Item().Text($"Snapshot SHA-256: {data.SnapshotDigest}").FontSize(6);
                content.Item().Text(text =>
                {
                    text.Span("AI model version: ").SemiBold();
                    text.Span(data.ModelVersion);
                    text.Span("  |  AI clinical risk: ").SemiBold();
                    text.Span(data.AiRiskLevel ?? "Not assessed");
                });
                content.Item().Text(text =>
                {
                    text.Span("ICDR grade: ").SemiBold();
                    text.Span(data.DoctorApproved
                        ? data.IcdrLevel ?? "Not recorded by approving doctor"
                        : "Not assigned; no approved doctor review");
                });
                content.Item().Text(text =>
                {
                    text.Span("Doctor revision note: ").SemiBold();
                    text.Span(string.IsNullOrWhiteSpace(data.DoctorNotes) ? "No note recorded." : data.DoctorNotes);
                });
                if (!string.IsNullOrWhiteSpace(data.DoctorReason))
                    content.Item().Text(text => { text.Span("Correction reason: ").SemiBold(); text.Span(data.DoctorReason); });
                content.Item().PaddingTop(2).Text(data.Disclaimer).FontSize(8).FontColor(Colors.Grey.Darken2);
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.Span("Secure case record · scan QR to open the authenticated analysis endpoint · Page ").FontSize(7);
                text.CurrentPageNumber().FontSize(7);
            });
        })).GeneratePdf();

    private static void AddInfo(TableDescriptor table, string label, string value)
    {
        table.Cell().Element(InfoCell).Text(label).SemiBold();
        table.Cell().Element(InfoCell).Text(value);
    }

    private static IContainer InfoCell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(4);

    private static void HeaderCell(IContainer cell, string text) =>
        cell.Background(Colors.Blue.Darken2).Padding(5).Text(text).FontColor(Colors.White).Bold();

    private static void MetricRow(TableDescriptor table, string name, double? value, string modelVersion)
    {
        var formatted = value is { } number && double.IsFinite(number)
            ? number.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
            : "Not available";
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
