using System.Text;
using System.Text.Json;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class BatchReportProjectionTests
{
    [Fact]
    public void Systemic_CSV_preserves_doctor_decisions_null_scores_and_column_counts()
    {
        var id = Guid.NewGuid();
        var batch = BatchStatusProjection.Create(new(Guid.NewGuid(), DateTime.UtcNow,
            [new(id,"synthetic.png","COMPLETED","REVIEWED",null,false,null,null)]));
        var support = ClinicalDecisionSupport.Create(SystemicDecisionSupportTests.Evidence(), false, "legacy");
        var clinical = new ClinicalReviewData("UNDETERMINED","Synthetic finding","Synthetic follow-up",1,ClinicalDecisionSupport.Version)
            {SystemicReview=SystemicDecisionSupportTests.Review("NOT_ASSESSED")};
        var reviews = new Dictionary<Guid,DoctorReportReview?>{[id]=new(Guid.NewGuid(),false,null,null,"Synthetic",null,DateTime.UtcNow){ClinicalReview=clinical}};
        var csv = Encoding.UTF8.GetString(AnalysisReportService.RenderBatchCsv(batch,DateTimeOffset.UtcNow,reviews,
            new Dictionary<Guid,AiDecisionSupport>{[id]=support}));
        using var parser = new Microsoft.VisualBasic.FileIO.TextFieldParser(new StringReader(csv));
        parser.SetDelimiters(","); parser.HasFieldsEnclosedInQuotes=true;
        var header = parser.ReadFields()!; var summary = parser.ReadFields()!; var row = parser.ReadFields()!;
        Assert.Equal(28, header.Length); Assert.Equal(header.Length, summary.Length); Assert.Equal(header.Length, row.Length);
        Assert.Equal("NOT_VALIDATED",row[26]);
        Assert.Contains("CAD_RISK_NOT_VALIDATED",row[27]);
        Assert.Equal(4,JsonDocument.Parse(row[27]).RootElement.GetArrayLength());
        Assert.Contains("systemicAiFindings",header);
        Assert.Contains("INSUFFICIENT_EVIDENCE",row[24]); Assert.Contains("\"score\":null",row[24]);
        Assert.Contains("NOT_ASSESSED",row[25]); Assert.DoesNotContain("\"LOW\"",row[24]);
    }
    [Fact]
    public void Structured_doctor_conclusion_exports_without_inventing_AI_risk()
    {
        var id=Guid.NewGuid();
        var report=BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,
            [new(id,"case.png","COMPLETED","REVIEWED",null,false,null,null)]));
        var clinical=new ClinicalReviewData("UNDETERMINED","Cần đối chiếu ảnh.","Đề nghị bác sĩ đánh giá thêm.",1,"aura-cds-dr-v1");
        var reviews=new Dictionary<Guid,DoctorReportReview?> { [id]=new(Guid.NewGuid(),false,null,null,"Reason",null,DateTime.UtcNow) { ClinicalReview=clinical } };
        var csv=Encoding.UTF8.GetString(AnalysisReportService.RenderBatchCsv(report,DateTimeOffset.UtcNow,reviews));
        Assert.Contains("doctorDrFinding,doctorClinicalConclusion,doctorRecommendation",csv);
        Assert.Contains("\"UNDETERMINED\",\"Cần đối chiếu ảnh.\",\"Đề nghị bác sĩ đánh giá thêm.\"",csv);
        Assert.Contains("\"UNAVAILABLE\",\"UNAVAILABLE\"",csv);
        Assert.DoesNotContain("\"LOW\"",csv);
    }

    [Fact]
    public void Snapshot_pins_both_the_AI_rule_and_doctor_conclusion()
    {
        var original="{\"result\":{\"decisionSupport\":{\"version\":\"aura-cds-dr-v1\",\"screeningStatus\":\"NEGATIVE\"}},\"review\":{\"clinicalReview\":{\"drFinding\":\"NO_DR\",\"conclusion\":\"Đã đối chiếu\"}}}";
        Assert.NotEqual(ReportSnapshotDigest.Compute(original),ReportSnapshotDigest.Compute(original.Replace("NO_DR","UNDETERMINED")));
        Assert.NotEqual(ReportSnapshotDigest.Compute(original),ReportSnapshotDigest.Compute(original.Replace("aura-cds-dr-v1","aura-cds-dr-v2")));
    }

    [Fact]
    public void Batch_summary_uses_the_pinned_CDS_status_instead_of_fabricating_clinical_risk()
    {
        var id=Guid.NewGuid();var report=BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,
            [new(id,"case.png","COMPLETED","PENDING",null,false,null,null)]));
        var support=ClinicalDecisionSupport.Create(null,false,"legacy");
        var csv=Encoding.UTF8.GetString(AnalysisReportService.RenderBatchCsv(report,DateTimeOffset.UtcNow,
            new Dictionary<Guid,DoctorReportReview?>(),new Dictionary<Guid,AiDecisionSupport>{[id]=support}));
        Assert.Contains("drScreeningStatus,screeningPriority,cdsVersion",csv);
        Assert.Contains("\"UNAVAILABLE\",\"REVIEW_REQUIRED\",\"aura-cds-dr-v1\"",csv);
    }
    [Fact]
    public void Export_keeps_doctor_correction_separate_from_AI_and_counts_only_available_values()
    {
        var image=Guid.NewGuid();var reviewId=Guid.NewGuid();
        var snapshot=BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,
            [new(image,"case.png","COMPLETED","CORRECTION_REQUIRED",null,false,null,"LOW"),
             new(Guid.NewGuid(),"unavailable.png","COMPLETED","PENDING",null,false,null,null)]));
        var reviews=new Dictionary<Guid,DoctorReportReview?>{[image]=new(Guid.NewGuid(),false,"HIGH",null,"Correction","Review",DateTime.UtcNow){ReviewId=reviewId,ReviewVersion=3}};
        var csv=Encoding.UTF8.GetString(AnalysisReportService.RenderBatchCsv(snapshot,DateTimeOffset.UtcNow,reviews));
        Assert.Contains("aiRiskLevel,doctorConclusion,reviewId,reviewVersion",csv);
        Assert.Contains($"\"LOW\",\"HIGH\",\"{reviewId:D}\",\"3\"",csv);
        Assert.Contains("\"0.00%\",\"1\",\"100.00%\",\"1\"",csv);
        Assert.Contains("\"UNAVAILABLE\",\"NOT_REVIEWED\"",csv);
    }
    [Fact]
    public void No_available_measurements_is_NA_instead_of_a_claimed_zero_percent()
    {
        var snapshot=BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,
            [new(Guid.NewGuid(),null,"COMPLETED","PENDING",null,false,null,null)]));
        var csv=Encoding.UTF8.GetString(AnalysisReportService.RenderBatchCsv(snapshot,DateTimeOffset.UtcNow,new Dictionary<Guid,DoctorReportReview?>()));
        Assert.Contains("\"N/A\",\"0\",\"N/A\",\"0\"",csv);
        Assert.DoesNotContain("0.00%",csv);
    }
    [Fact]
    public void Snapshot_digest_survives_jsonb_property_order_and_numeric_notation()
        =>Assert.Equal(ReportSnapshotDigest.Compute("{\"b\":1e-3,\"a\":[2,3]}"),
            ReportSnapshotDigest.Compute("{\"a\":[2,3],\"b\":0.001}"));
}
