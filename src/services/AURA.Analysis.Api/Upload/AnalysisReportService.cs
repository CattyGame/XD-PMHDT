using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.IO.Compression;
using System.Text;
using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Campaign;
using Microsoft.AspNetCore.Http;
using Npgsql;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AURA.Analysis.Api.Upload;

public sealed record MedicalReportExportRequest(string Format);
public sealed record ReportDownloadResponse(Guid ReportId, string Format, string DownloadUrl, DateTime ExpiresAt);
public sealed record DoctorReportReview(Guid DoctorId, bool IsApproved, string? CorrectedRiskLevel,
    string? IcdrLevel, string? Reason, string? Notes, DateTime CreatedAt)
{
    public Guid ReviewId { get; init; }
    public int ReviewVersion { get; init; }
    public ClinicalReviewData? ClinicalReview { get; init; }
}

public sealed record BatchArchiveManifestItem(string CaseCode, Guid AnalysisId, string ProcessingStatus,
    string? ErrorCode, Guid? ResultId, int? ResultVersion, Guid? ReviewId, int? ReviewVersion,
    Guid? ReportId, string? SnapshotSha256, string? PdfEntry, string? PdfSha256);

public sealed class AnalysisReportOptions
{
    public string PublicApiBaseUrl { get; set; } = "http://localhost:5000";

    public string AnalysisUrl(Guid analysisId, Guid? clinicId)
    {
        if (!Uri.TryCreate(PublicApiBaseUrl, UriKind.Absolute, out var origin)
            || !(origin.Scheme == "https" || origin.Scheme == "http" && origin.IsLoopback)
            || origin.UserInfo.Length != 0 || origin.Query.Length != 0 || origin.Fragment.Length != 0)
            throw new InvalidOperationException("Report public URL must be HTTPS (or loopback HTTP) without credentials, query or fragment.");
        var path = $"api/v1/analyses/{analysisId:D}";
        if (clinicId is { } clinic) path += $"?clinicContextId={clinic:D}";
        return new Uri(new Uri(origin.AbsoluteUri.TrimEnd('/') + "/"), path).AbsoluteUri;
    }
}

/// <summary>Generates authorized, de-identified batch exports and single-case PDF reports in private Blob storage.</summary>
public sealed class AnalysisReportService(
    AnalysisQueryService analyses,
    BatchStatusService batches,
    IFileAccessRepository files,
    IPrivateFileStorage storage,
    StorageOptions storageOptions,
    AnalysisReportOptions reportOptions,
    NpgsqlDataSource dataSource,
    TimeProvider clock)
{
    public const long MaximumBatchExportBytes = 64 * 1024 * 1024;
    private static readonly TimeSpan LinkLifetime = TimeSpan.FromMinutes(15);
    private static readonly JsonSerializerOptions ManifestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
    };

    public async Task<ReportDownloadResponse> CreateAnalysisPdfAsync(Guid requesterId, Guid? clinicId, Guid analysisId,
        string? correlationId, CancellationToken ct, SimulatedConclusionView? simulatedConclusion = null)
    {
        var detail = await analyses.GetAsync(requesterId, clinicId, analysisId, ct, correlationId);
        if (detail.ProcessingStatus != "COMPLETED" || detail.Result is null)
            throw new UploadFailure(409, "ERR_INVALID_STATE", "Chỉ có thể xuất báo cáo khi phân tích đã hoàn tất.");

        if(simulatedConclusion is not null)SimulatedConclusions.RequireSource(simulatedConclusion,detail);
        var original = await files.FindAsync(detail.AnalysisId, detail.Image.FileId, ct)
            ?? throw UploadFailure.Dependency("Analysis image metadata");
        var overlayRef = detail.Result.Annotations.FirstOrDefault(x => x.Kind == "overlay")
            ?? throw new UploadFailure(409, "ERR_REPORT_SOURCE_MISSING", "Chưa có ảnh overlay để tạo báo cáo.");
        var overlay = await files.FindAsync(detail.AnalysisId, overlayRef.FileId, ct)
            ?? throw UploadFailure.Dependency("Analysis overlay metadata");
        var review = await ReadReviewAsync(detail.AnalysisId, original.TenantId,detail.Result.ResultId,detail.ReviewVersion, ct);

        await using var originalStream = await storage.OpenReadAsync(storageOptions.OriginalContainer, original.ObjectKey, ct);
        await using var overlayStream = await storage.OpenReadAsync(storageOptions.AnnotationContainer, overlay.ObjectKey, ct);
        var originalBytes = await ReadImageBytesAsync(originalStream, ct);
        var overlayBytes = await ReadImageBytesAsync(overlayStream, ct);
        if(original.Sha256 is not {Length:64} || overlay.Sha256 is not {Length:64}
            || Hash(originalBytes)!=original.Sha256 || Hash(overlayBytes)!=overlay.Sha256)
            throw new UploadFailure(409,"ERR_REPORT_SOURCE_MISSING","Nguồn ảnh báo cáo không khớp metadata đã lưu.");

        var reportId = Guid.NewGuid();
        object snapshot=simulatedConclusion is null ? new{reportId,detail.AnalysisId,detail.PatientId,detail.BatchId,detail.Image,detail.Result,review,
            originalSha256=Hash(originalBytes),overlaySha256=Hash(overlayBytes)} : new{reportId,detail.AnalysisId,detail.PatientId,detail.BatchId,detail.Image,detail.Result,review,
            originalSha256=Hash(originalBytes),overlaySha256=Hash(overlayBytes),simulatedConclusion};
        var snapshotJson=JsonSerializer.Serialize(snapshot,UploadJson.Options);
        var digest=ReportSnapshotDigest.Compute(snapshotJson);
        var metrics = detail.Result.Metrics;
        var secureAnalysisUrl = reportOptions.AnalysisUrl(detail.AnalysisId, clinicId);
        var pdfBytes = MedicalReportPdfRenderer.Render(new MedicalReportPdfData(
            reportId, detail.AnalysisId, detail.BatchId, detail.PatientId, clinicId,
            review?.DoctorId, DateTime.SpecifyKind(detail.CreatedAt, DateTimeKind.Utc), review is null?"PENDING":review.IsApproved?"REVIEWED":"CORRECTION_REQUIRED",
            detail.Result.ModelVersion, detail.Result.RiskLevel, review?.IsApproved == true,
            review?.IsApproved == true ? review.IcdrLevel : null, review?.Notes, review?.Reason,
            metrics.VesselDensity, metrics.TortuosityIndex, metrics.AvRatio, detail.Result.Disclaimer,
            secureAnalysisUrl, originalBytes, overlayBytes)
            {ResultId=detail.Result.ResultId,ResultVersion=detail.Result.Version,ReviewId=review?.ReviewId,
                ReviewVersion=review?.ReviewVersion,ConfigVersion=detail.Result.ConfigVersion,ThresholdVersion=detail.Result.ThresholdVersion,
                CorrectedRiskLevel=review?.CorrectedRiskLevel,SnapshotDigest=digest,Research=detail.Result.Research,
                DecisionSupport=detail.Result.DecisionSupport,ClinicalReview=review?.ClinicalReview,SimulatedConclusion=simulatedConclusion});
        await using var pdf = new MemoryStream(pdfBytes, writable: false);
        return await StoreAndSignAsync(reportId, "pdf", original.TenantId, detail.BatchId, detail.AnalysisId,
            "application/pdf", pdf,requesterId,clinicId,snapshotJson,ct);
    }

    private static async Task<byte[]> ReadImageBytesAsync(Stream stream, CancellationToken ct)
    {
        await using var output = new MemoryStream();
        var buffer=new byte[65536];
        while(true)
        {
            var count=await stream.ReadAsync(buffer,ct);if(count==0)break;
            if(output.Length+count>10_485_760)throw UploadFailure.Dependency("Report image size");
            await output.WriteAsync(buffer.AsMemory(0,count),ct);
        }
        if (output.Length is < 1 or > 10_485_760)
            throw UploadFailure.Dependency("Report image size");
        return output.ToArray();
    }

    public async Task<ReportDownloadResponse> CreateBatchReportAsync(Guid requesterId, Guid? clinicId, Guid batchId,
        string format, string? correlationId, CancellationToken ct)
    {
        var status = await batches.GetAsync(requesterId, clinicId, batchId, ct, correlationId);
        if(status.BatchStatus=="IN_PROGRESS")throw new UploadFailure(409,"ERR_INVALID_STATE","Chỉ xuất tổng kết khi tiếp nhận và xử lý đã hoàn tất.");
        var normalized = (format ?? "").Trim().ToLowerInvariant();
        if (normalized is not ("pdf" or "csv" or "zip"))
            throw UploadFailure.Validation(new ErrorDetail("format", "must_be_pdf_csv_or_zip"));

        byte[] bytes;
        var reportId = Guid.NewGuid();
        var tenantId = await ReadTenantIdAsync(batchId, ct);
        var sources=new List<object>();var pinned=new List<BatchPublicItem>();
        var expectedSources=new Dictionary<Guid,(Guid ResultId,int ResultVersion,Guid? ReviewId)>();
        var doctorReviews=new Dictionary<Guid,DoctorReportReview?>();
        var decisionSupports=new Dictionary<Guid,AiDecisionSupport>();
        foreach(var item in status.Items)
        {
            if(item.ProcessingStatus!="COMPLETED"){pinned.Add(item);continue;}
            var detail=await analyses.GetAsync(requesterId,clinicId,item.AnalysisId,ct,correlationId);
            if(detail.ProcessingStatus!="COMPLETED" || detail.Result is null)throw new UploadFailure(409,"ERR_INVALID_STATE","Trạng thái ca bệnh đã thay đổi.");
            var review=await ReadReviewAsync(item.AnalysisId,tenantId,detail.Result.ResultId,detail.ReviewVersion,ct);
            sources.Add(new{detail.AnalysisId,detail.Image,detail.Result,review});
            expectedSources.Add(item.AnalysisId,(detail.Result.ResultId,detail.Result.Version,review?.ReviewId));
            doctorReviews.Add(item.AnalysisId,review);
            if(detail.Result.DecisionSupport is { } support)decisionSupports.Add(item.AnalysisId,support);
            pinned.Add(item with{RiskLevel=detail.Result.RiskLevel,ReviewStatus=review is null?"PENDING":review.IsApproved?"REVIEWED":"CORRECTION_REQUIRED"});
        }
        status=status with{Items=pinned};
        if(normalized=="zip")
        {
            using var archiveBytes=new MemoryStream();
            var manifestItems=new List<BatchArchiveManifestItem>();
            using(var zip=new ZipArchive(archiveBytes,ZipArchiveMode.Create,true))
            {
                for(var itemIndex=0;itemIndex<status.Items.Count;itemIndex++)
                {
                    var item=status.Items[itemIndex];
                    var caseCode=$"CASE-{itemIndex+1:D4}";
                    if(item.ProcessingStatus!="COMPLETED")
                    {
                        manifestItems.Add(new(caseCode,item.AnalysisId,item.ProcessingStatus,item.Error?.Code,
                            null,null,null,null,null,null,null,null));
                        continue;
                    }
                    var report=await CreateAnalysisPdfAsync(requesterId,clinicId,item.AnalysisId,correlationId,ct);
                    Guid resultId;
                    Guid? reviewId;
                    string snapshotSha256;
                    await using(var source=dataSource.CreateCommand("SELECT (snapshot#>>'{result,resultId}')::uuid,(snapshot#>>'{review,reviewId}')::uuid,snapshot_sha256 FROM analysis.report_snapshots WHERE id=$1"))
                    {
                        source.Parameters.AddWithValue(report.ReportId);await using var reader=await source.ExecuteReaderAsync(ct);
                        var expected=expectedSources[item.AnalysisId];
                        if(!await reader.ReadAsync(ct) || reader.GetGuid(0)!=expected.ResultId || (reader.IsDBNull(1)?(Guid?)null:reader.GetGuid(1))!=expected.ReviewId)
                            throw new UploadFailure(409,"ERR_INVALID_STATE","Nguồn báo cáo thay đổi trong lúc xuất. Hãy tạo snapshot mới.");
                        resultId=reader.GetGuid(0);
                        reviewId=reader.IsDBNull(1)?null:reader.GetGuid(1);
                        snapshotSha256=reader.GetString(2);
                    }
                    await using var input=await ReadDownloadAsync(requesterId,clinicId,report.ReportId,correlationId,ct);
                    var pdfEntry=$"case-{item.AnalysisId:D}.pdf";
                    await using var output=zip.CreateEntry(pdfEntry,CompressionLevel.Fastest).Open();
                    var pdfSha256=await CopyAndHashAsync(input,output,ct);
                    if (archiveBytes.Length > MaximumBatchExportBytes) throw ReportTooLarge();
                    var sourceReview=doctorReviews.GetValueOrDefault(item.AnalysisId);
                    manifestItems.Add(new(caseCode,item.AnalysisId,item.ProcessingStatus,item.Error?.Code,
                        resultId,expectedSources[item.AnalysisId].ResultVersion,reviewId,sourceReview?.ReviewVersion,
                        report.ReportId,snapshotSha256,pdfEntry,pdfSha256));
                    sources.Add(new{item.AnalysisId,report.ReportId,snapshotDigest=snapshotSha256});
                }
                await using (var summary = zip.CreateEntry("summary.csv").Open())
                {
                    await summary.WriteAsync(RenderBatchCsv(status, clock.GetUtcNow(), doctorReviews, decisionSupports), ct);
                }
                var manifest=JsonSerializer.SerializeToUtf8Bytes(new
                {
                    schemaVersion="1.0",
                    batchId,
                    reportId,
                    generatedAtUtc=clock.GetUtcNow(),
                    batchStatus=status.BatchStatus,
                    summary=status.Summary,
                    items=manifestItems
                },ManifestJsonOptions);
                await using(var manifestStream=zip.CreateEntry("manifest.json",CompressionLevel.Fastest).Open())
                    await manifestStream.WriteAsync(manifest,ct);
            }
            bytes=archiveBytes.ToArray();
        }
        else if (normalized == "csv")
            bytes = RenderBatchCsv(status, clock.GetUtcNow(),doctorReviews,decisionSupports);
        else
            bytes = RenderBatchPdf(status, reportId, clock.GetUtcNow(),doctorReviews,decisionSupports);

        if (bytes.LongLength > MaximumBatchExportBytes) throw ReportTooLarge();
        await using var content = new MemoryStream(bytes, writable: false);
        return await StoreAndSignAsync(reportId, normalized, tenantId, batchId, batchId,
            normalized == "csv" ? "text/csv" : normalized=="zip"?"application/zip":"application/pdf", content,
            requesterId,clinicId,JsonSerializer.Serialize(new{reportId,status,sources},UploadJson.Options),ct);
    }

    private async Task<Guid> ReadTenantIdAsync(Guid batchId, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand(
            "SELECT tenant_id FROM analysis.batches WHERE id=$1;");
        command.Parameters.AddWithValue(batchId);
        var value = await command.ExecuteScalarAsync(ct);
        if (value is Guid tenant && tenant != Guid.Empty) return tenant;
        throw new UploadFailure(404, "ERR_NOT_FOUND", "Không tìm thấy tài nguyên.");
    }

    private async Task<DoctorReportReview?> ReadReviewAsync(Guid analysisId, Guid tenantId,Guid resultId,int reviewVersion, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT doctor_id,is_approved,corrected_risk_level,icdr_level,reason,doctor_notes,created_at,id,version,clinical_review::text
            FROM analysis.doctor_reviews
            WHERE tenant_id=$1 AND image_id=$2 AND analysis_result_id=$3 AND version<=$4
            ORDER BY version DESC LIMIT 1;
            """);
        command.Parameters.AddWithValue(tenantId);
        command.Parameters.AddWithValue(analysisId);
        command.Parameters.AddWithValue(resultId);command.Parameters.AddWithValue(reviewVersion);
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return new(reader.GetGuid(0), reader.GetBoolean(1), reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5), reader.GetDateTime(6)){ReviewId=reader.GetGuid(7),ReviewVersion=reader.GetInt32(8),
            ClinicalReview=reader.IsDBNull(9)?null:JsonSerializer.Deserialize<ClinicalReviewData>(reader.GetString(9),UploadJson.Options)};
    }

    private async Task<ReportDownloadResponse> StoreAndSignAsync(Guid reportId, string format, Guid tenantId,
        Guid batchId, Guid resourceId, string contentType, Stream content,Guid requesterId,Guid? clinicId,string snapshot,CancellationToken ct)
    {
        var key = $"{tenantId:D}/{batchId:D}/{resourceId:D}/{reportId:D}";
        await storage.PutAsync(storageOptions.ReportContainer, key, content, contentType, ct);
        try
        {
            var expiry=clock.GetUtcNow().Add(LinkLifetime).UtcDateTime;
            await using var command=dataSource.CreateCommand("""
                INSERT INTO analysis.report_snapshots(id,tenant_id,batch_id,analysis_id,requester_id,clinic_id,format,object_key,content_type,snapshot,snapshot_sha256,expires_at)
                VALUES($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12)
                """);
            command.Parameters.AddWithValue(reportId);command.Parameters.AddWithValue(tenantId);command.Parameters.AddWithValue(batchId);
            command.Parameters.AddWithValue(NpgsqlTypes.NpgsqlDbType.Uuid,resourceId==batchId?DBNull.Value:resourceId);
            command.Parameters.AddWithValue(requesterId);command.Parameters.AddWithValue(NpgsqlTypes.NpgsqlDbType.Uuid,(object?)clinicId??DBNull.Value);
            command.Parameters.AddWithValue(format);command.Parameters.AddWithValue(key);command.Parameters.AddWithValue(contentType);
            command.Parameters.AddWithValue(NpgsqlTypes.NpgsqlDbType.Jsonb,snapshot);command.Parameters.AddWithValue(ReportSnapshotDigest.Compute(snapshot));command.Parameters.AddWithValue(expiry);
            await command.ExecuteNonQueryAsync(ct);
            var selector=clinicId is {} clinic?$"?clinicContextId={clinic:D}":"";
            return new(reportId,format,$"/api/v1/reports/{reportId:D}/content{selector}",expiry);
        }
        catch { throw; } // An ambiguous DB acknowledgement must never delete a possibly referenced private report.
    }
    private static string Hash(byte[] value)=>Convert.ToHexString(SHA256.HashData(value)).ToLowerInvariant();
    private static async Task<string> CopyAndHashAsync(Stream input,Stream output,CancellationToken ct)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer=new byte[64*1024];
        long length = 0;
        while(true)
        {
            var count=await input.ReadAsync(buffer,ct);
            if(count==0)break;
            length += count;
            if (length >= MedicalReportPdfRenderer.MaximumPdfBytes) throw ReportTooLarge();
            hash.AppendData(buffer,0,count);
            await output.WriteAsync(buffer.AsMemory(0,count),ct);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
    private static UploadFailure ReportTooLarge() => new(413,"ERR_REPORT_TOO_LARGE","Báo cáo vượt giới hạn dung lượng; hãy tải PDF từng ca riêng lẻ.");
    public async Task<Stream> ReadDownloadAsync(Guid requesterId,Guid? clinicId,Guid reportId,string? correlation,CancellationToken ct)
    {
        await using var command=dataSource.CreateCommand("SELECT tenant_id,batch_id,analysis_id,requester_id,clinic_id,object_key,expires_at,snapshot::text,snapshot_sha256 FROM analysis.report_snapshots WHERE id=$1");
        command.Parameters.AddWithValue(reportId);await using var reader=await command.ExecuteReaderAsync(ct);
        if(!await reader.ReadAsync(ct) || reader.GetGuid(3)!=requesterId || (reader.IsDBNull(4)?(Guid?)null:reader.GetGuid(4))!=clinicId
            || reader.GetDateTime(6)<=clock.GetUtcNow().UtcDateTime)throw new UploadFailure(404,"ERR_NOT_FOUND","Không tìm thấy báo cáo hoặc đã hết hạn.");
        var tenant=reader.GetGuid(0);var batch=reader.GetGuid(1);var analysis=reader.IsDBNull(2)?(Guid?)null:reader.GetGuid(2);var key=reader.GetString(5);
        var snapshot=reader.GetString(7);var digest=reader.GetString(8);await reader.CloseAsync();
        if(ReportSnapshotDigest.Compute(snapshot)!=digest)throw UploadFailure.Dependency("Report snapshot integrity");
        if(analysis is {} id)await analyses.RequireSourceAccessAsync(requesterId,clinicId,[id],ct,correlation);
        else await batches.GetAsync(requesterId,clinicId,batch,ct,correlation);
        using var document=JsonDocument.Parse(snapshot);
        var sources=EncounterReview.SnapshotSourceIds(document.RootElement).ToHashSet();
        if(document.RootElement.TryGetProperty("sources",out var sourceRows) && sourceRows.ValueKind==JsonValueKind.Array)
            foreach(var row in sourceRows.EnumerateArray())
            {
                if(!row.TryGetProperty("reportId",out var childId) || !Guid.TryParse(childId.GetString(),out var child))continue;
                await using var childCommand=dataSource.CreateCommand("SELECT snapshot::text,snapshot_sha256 FROM analysis.report_snapshots WHERE id=$1 AND tenant_id=$2");
                childCommand.Parameters.AddWithValue(child);childCommand.Parameters.AddWithValue(tenant);
                await using var childReader=await childCommand.ExecuteReaderAsync(ct);
                if(!await childReader.ReadAsync(ct))throw UploadFailure.Dependency("Report archive source");
                var childSnapshot=childReader.GetString(0);var childDigest=childReader.GetString(1);
                if(ReportSnapshotDigest.Compute(childSnapshot)!=childDigest
                    || !row.TryGetProperty("snapshotDigest",out var pinned) || pinned.GetString()!=childDigest)
                    throw UploadFailure.Dependency("Report archive source integrity");
                using var childDocument=JsonDocument.Parse(childSnapshot);
                sources.UnionWith(EncounterReview.SnapshotSourceIds(childDocument.RootElement));
            }
        await analyses.RequireSourceAccessAsync(requesterId,clinicId,sources,ct,correlation);
        return await storage.OpenReadAsync(storageOptions.ReportContainer,key,ct);
    }
    public async Task<PrivateContent> ReadDownloadContentAsync(Guid requesterId,Guid? clinicId,Guid reportId,string? correlation,CancellationToken ct)
    {
        var stream=await ReadDownloadAsync(requesterId,clinicId,reportId,correlation,ct);
        try
        {
            await using var command=dataSource.CreateCommand("SELECT content_type,tenant_id FROM analysis.report_snapshots WHERE id=$1");command.Parameters.AddWithValue(reportId);
            await using var reader=await command.ExecuteReaderAsync(ct);
            if(!await reader.ReadAsync(ct))throw UploadFailure.Dependency("Report metadata");
            var type=reader.GetString(0);
            if(type is not ("application/pdf" or "text/csv" or "application/zip"))throw UploadFailure.Dependency("Report metadata");
            return new(stream,type){TenantId=reader.GetGuid(1),ResourceVersion=1};
        }
        catch{await stream.DisposeAsync();throw;}
    }

    public static byte[] RenderBatchCsv(BatchStatusResponse report, DateTimeOffset generatedAt,IReadOnlyDictionary<Guid,DoctorReportReview?> reviews,
        IReadOnlyDictionary<Guid,AiDecisionSupport>? decisionSupports=null)
    {
        var suspicious = report.Items.Count(x => x.ProcessingStatus == "COMPLETED" && x.RiskLevel is "MODERATE" or "HIGH");
        var denominator = report.Items.Count(x => x.ProcessingStatus == "COMPLETED" && x.RiskLevel is not null);
        var rate = Rate(suspicious,denominator);
        var reviewed=report.Items.Where(i=>reviews.GetValueOrDefault(i.AnalysisId) is not null).ToArray();
        var reviewedAvailable=reviewed.Where(i=>DoctorConclusion(i,reviews.GetValueOrDefault(i.AnalysisId)) is not null).ToArray();
        var reviewedRate=Rate(reviewedAvailable.Count(i=>DoctorConclusion(i,reviews.GetValueOrDefault(i.AnalysisId)) is "HIGH" or "MODERATE"),reviewedAvailable.Length);
        using var output = new MemoryStream();
        using (var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        {
            writer.WriteLine("recordType,caseCode,processingStatus,reviewStatus,aiRiskLevel,doctorConclusion,reviewId,reviewVersion,errorCode,totalAccepted,completed,failed,aiAtypicalRate,aiAvailableCount,doctorAtypicalRate,doctorAvailableCount,generatedAtUtc,drScreeningStatus,screeningPriority,cdsVersion,doctorDrFinding,doctorClinicalConclusion,doctorRecommendation,systemicModelVersion,systemicAiFindings,doctorSystemicReview,clinicalRiskStatus,clinicalRiskReasons");
            writer.WriteLine(CsvRow("summary", "", report.BatchStatus, "", "", "", "", "", "", report.Summary.Total,
                report.Summary.Succeeded, report.Summary.Failed, rate,denominator,reviewedRate,reviewedAvailable.Length, generatedAt.ToString("O", CultureInfo.InvariantCulture),"","","","","","","","","","",""));
            var index = 0;
            foreach (var item in report.Items)
            {
                index++;
                var review=reviews.GetValueOrDefault(item.AnalysisId);
                var support=decisionSupports?.GetValueOrDefault(item.AnalysisId);
                writer.WriteLine(CsvRow("case", $"CASE-{index:D4}", item.ProcessingStatus, item.ReviewStatus,
                    item.RiskLevel ?? "UNAVAILABLE",DoctorConclusion(item,review)??(review is null?"NOT_REVIEWED":"UNAVAILABLE"),review?.ReviewId,review?.ReviewVersion,
                    item.Error?.Code ?? "", "", "", "", "", "", "", "", "",
                    support?.ScreeningStatus??"UNAVAILABLE",support?.ReviewPriority??"",support?.Version??"",
                    review?.ClinicalReview?.DrFinding??"",review?.ClinicalReview?.Conclusion??"",review?.ClinicalReview?.Recommendation??"",
                    support?.Systemic?.ModelVersion??"",
                    support?.Systemic is { } systemic ? JsonSerializer.Serialize(systemic,UploadJson.Options) : "",
                    review?.ClinicalReview?.SystemicReview is { } systemicReview ? JsonSerializer.Serialize(systemicReview,UploadJson.Options) : "",
                    support?.ClinicalRiskStatus ?? "UNAVAILABLE",
                    support is null ? "" : JsonSerializer.Serialize(support.ClinicalRiskReasons,UploadJson.Options)));
            }
            writer.Flush();
        }
        return output.ToArray();
    }

    private static string CsvRow(params object?[] values) => CampaignCsvWriter.Row(values);
    private static string Rate(int count,int denominator)=>denominator==0?"N/A":(100d*count/denominator).ToString("F2",CultureInfo.InvariantCulture)+"%";
    private static string? DoctorConclusion(BatchPublicItem item,DoctorReportReview? review)=>review is null?null:review.CorrectedRiskLevel??(review.IsApproved?item.RiskLevel:null);

    public static byte[] RenderBatchPdf(BatchStatusResponse report, Guid reportId, DateTimeOffset generatedAt,
        IReadOnlyDictionary<Guid,DoctorReportReview?> reviews,IReadOnlyDictionary<Guid,AiDecisionSupport>? decisionSupports=null)
    {
        var suspicious = report.Items.Count(x => x.ProcessingStatus == "COMPLETED" && x.RiskLevel is "MODERATE" or "HIGH");
        var denominator = report.Items.Count(x => x.ProcessingStatus == "COMPLETED" && x.RiskLevel is not null);
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(style => style.FontSize(8));
            page.Header().Column(header =>
            {
                header.Item().Text("AURA | BÁO CÁO LƯỢT PHÂN TÍCH").FontSize(17).Bold();
                header.Item().Text($"Mã lượt tải · {report.BatchId:D}");
                header.Item().Text($"Mã báo cáo · {reportId:D} | UTC · {generatedAt.UtcDateTime:yyyy-MM-dd HH:mm:ss}");
            });
            page.Content().PaddingVertical(10).Column(content =>
            {
                content.Spacing(8);
                content.Item().Text($"Trạng thái · {ClinicalDisplayText.ProcessingStatus(report.BatchStatus)} | Tổng số · {report.Summary.Total} | Hoàn tất · {report.Summary.Succeeded} | Thất bại · {report.Summary.Failed}");
                content.Item().Text($"Chỉ báo nghiên cứu AI · {Rate(suspicious,denominator)} ({suspicious}/{denominator} ca có dữ liệu khả dụng). Cần bác sĩ đối chiếu lâm sàng.");
                content.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.3f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(.9f);
                        columns.RelativeColumn(1.2f);
                    });
                    table.Header(header =>
                    {
                        foreach (var title in new[] { "Ca", "Xử lý", "Đánh giá", "Nguy cơ AI", "Bác sĩ ghi nhận" })
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(title).Bold();
                    });
                    for (var index = 0; index < report.Items.Count; index++)
                    {
                        var item = report.Items[index];
                        foreach (var value in new[] { $"CASE-{index+1:D4}", ClinicalDisplayText.ProcessingStatus(item.ProcessingStatus), ClinicalDisplayText.ReviewStatus(item.ReviewStatus),
                            ClinicalDisplayText.Risk(item.RiskLevel), ClinicalDisplayText.Risk(DoctorConclusion(item,reviews.GetValueOrDefault(item.AnalysisId))) })
                            table.Cell().BorderBottom(.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(value);
                    }
                });
                for(var index=0;index<report.Items.Count;index++)
                {
                    var item=report.Items[index];var support=decisionSupports?.GetValueOrDefault(item.AnalysisId);
                    var clinical=reviews.GetValueOrDefault(item.AnalysisId)?.ClinicalReview;
                    if(support is null && clinical is null)continue;
                    content.Item().Text($"CASE-{index+1:D4} · {ClinicalDisplayText.DrScreening(support?.ScreeningStatus)}").Bold();
                    if(support?.Systemic is { } systemic)
                    {
                        content.Item().Text("Nhận định bệnh hệ thống · V1. Bác sĩ đối chiếu cùng thông tin khám.");
                        foreach(var row in systemic.Findings)
                            content.Item().Text($"{ClinicalDisplayText.SystemicLabel(row.Label)} · {ClinicalDisplayText.SystemicStatus(row.Status)}");
                    }
                    if(clinical is not null)
                    {
                        content.Item().Text($"Bác sĩ · {ClinicalDisplayText.DrFinding(clinical.DrFinding)}. {clinical.Conclusion}");
                        content.Item().Text("Khuyến nghị của bác sĩ · "+clinical.Recommendation);
                        if(clinical.ClinicalContext is { } context)
                        {
                            if(context.History is {Length:>0})content.Item().Text("Tiền sử do bác sĩ ghi nhận · "+context.History);
                            if(context.ExamFindings is {Length:>0})content.Item().Text("Khám lâm sàng do bác sĩ ghi nhận · "+context.ExamFindings);
                            if(context.AdditionalInformation is {Length:>0})content.Item().Text("Thông tin bổ sung của bác sĩ · "+context.AdditionalInformation);
                        }
                        if(clinical.EncounterReview is {Source:var encounter})
                            foreach(var view in encounter.Views)
                                content.Item().Text($"Nguồn cùng lượt khám: {view.FileName} · mắt {view.EyeSide} · {view.ProcessingStatus} · AI v{view.Result?.Version}");
                        if (clinical.CadV2Review is { Source: { } cad } cadReview)
                            content.Item().Text($"CAD V2 bổ sung · {ClinicalDisplayText.CadStatus(cad.Status)}. Bác sĩ · {ClinicalDisplayText.PhysicianDecision(cadReview.Decision)}. {cadReview.Conclusion}");
                        if(clinical.SystemicReview is { } review)
                            foreach(var row in review.Findings)
                                content.Item().Text($"{ClinicalDisplayText.SystemicLabel(row.Label)} · AI {ClinicalDisplayText.SystemicStatus(row.AiStatus)}. Bác sĩ {ClinicalDisplayText.PhysicianDecision(row.Decision)}. {row.Conclusion}");
                    }
                }
            });
            page.Footer().AlignRight().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();
    }
}
