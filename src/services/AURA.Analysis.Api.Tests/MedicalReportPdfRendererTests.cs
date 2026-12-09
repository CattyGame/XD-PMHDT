using System.Text;
using System.Text.Json;
using AURA.Analysis.Api.Upload;
using QuestPDF.Infrastructure;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class MedicalReportPdfRendererTests
{
    public MedicalReportPdfRendererTests() => QuestPDF.Settings.License = LicenseType.Community;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FR5_guidance_renders_separately_from_the_saved_physician_decision(bool positive)
    {
        var id = Guid.NewGuid();
        var support = ClinicalDecisionSupport.Create(ContextualGuidanceTests.Evidence(positive ? .8 : .1,
            positive, positive ? null : "INSUFFICIENT_SIX_VESSEL_SETS"), false,
            "s45-frangi-1.3.0-integrated-research-aptos-a-v1");
        var cad = CadV2Review.Evaluate([new(id, "Synthetic.jpg", Guid.NewGuid(), 1, new string('a',64), positive ? .5 : .1)], false);
        var data = new MedicalReportPdfData(Guid.NewGuid(), id, Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(),
            DateTime.UtcNow, "CORRECTION_REQUIRED", "frangi-v0.2", null, false, null, null, "Synthetic",
            .03, 1.1, positive ? .7 : null, "Synthetic software test, not clinical approval.",
            $"https://aura.example/api/v1/analyses/{id}", TestImages.Png(128,128), TestImages.Png(128,128))
        {
            DecisionSupport = support,
            ClinicalReview = new("UNDETERMINED", "Kết luận riêng của bác sĩ kiểm thử.", "Khuyến nghị riêng đã lưu.", 1, ClinicalDecisionSupport.Version)
            { CadV2Review = new(false, cad.SnapshotDigest, "EDITED", "Nhận định CAD do bác sĩ nhập.") { Source = cad } }
        };
        var pdf = MedicalReportPdfRenderer.Render(data);
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact(positive ? "fr5-positive.pdf" : "fr5-negative-missing-avr.pdf", pdf);
    }

    [Fact]
    public void CDS_and_structured_physician_text_render_as_separate_versioned_sections()
    {
        var id=Guid.NewGuid();
        var data=new MedicalReportPdfData(Guid.NewGuid(),id,Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),
            DateTime.UtcNow,"CORRECTION_REQUIRED","frangi-v0.2",null,false,null,null,"Synthetic test",.3,1.1,null,
            "SYNTHETIC SOFTWARE TEST; not a clinical approval.",$"https://aura.example/api/v1/analyses/{id}",TestImages.Png(128,128),TestImages.Png(128,128))
        {
            DecisionSupport=ClinicalDecisionSupport.Create(SystemicDecisionSupportTests.Evidence(),false,"legacy"),
            ClinicalReview=new("UNDETERMINED","Kết luận kiểm thử tổng hợp. "+new string('x',1900),"Đối chiếu ảnh và khám trước khi kết luận.",1,ClinicalDecisionSupport.Version)
                {SystemicReview=SystemicDecisionSupportTests.Review("NOT_ASSESSED")},
            ResultVersion=1,ReviewVersion=1
        };
        var pdf=MedicalReportPdfRenderer.Render(data);
        Assert.StartsWith("%PDF-",Encoding.ASCII.GetString(pdf,0,8));
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact("cds-structured-review.pdf",pdf);
    }

    [Fact]
    public void Clinic_QR_keeps_context_without_embedding_authentication_tokens()
    {
        var image = Guid.NewGuid(); var clinic = Guid.NewGuid();
        var options = new AnalysisReportOptions { PublicApiBaseUrl = "https://aura.example" };
        Assert.Equal($"https://aura.example/api/v1/analyses/{image:D}?clinicContextId={clinic:D}", options.AnalysisUrl(image,clinic));
        Assert.Equal($"https://aura.example/api/v1/analyses/{image:D}", options.AnalysisUrl(image,null));
    }

    [Theory]
    [InlineData("https://user:password@aura.example")]
    [InlineData("https://aura.example?token=secret")]
    [InlineData("https://aura.example#secret")]
    [InlineData("http://aura.example")]
    public void QR_rejects_public_origins_with_credentials_or_insecure_transport(string origin)
        => Assert.Throws<InvalidOperationException>(() => new AnalysisReportOptions { PublicApiBaseUrl=origin }.AnalysisUrl(Guid.NewGuid(),null));

    [Fact]
    public void Batch_100_long_statuses_paginate_without_fixed_position_text()
    {
        var status = BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,
            Enumerable.Range(0,100).Select(_ => new BatchStatusRow(Guid.NewGuid(),"synthetic.png","COMPLETED","CORRECTION_REQUIRED",null,false,null,"MODERATE")).ToArray()));
        var pdf = AnalysisReportService.RenderBatchPdf(status,Guid.NewGuid(),DateTimeOffset.UtcNow,new Dictionary<Guid,DoctorReportReview?>());
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf,0,8));
        Assert.True(pdf.Length < AnalysisReportService.MaximumBatchExportBytes);
        SaveArtifact("batch100.pdf",pdf);
    }

    [Fact]
    public void Renders_a4_case_report_under_1_2_mb()
    {
        var analysisId = Guid.NewGuid();
        var report = new MedicalReportPdfData(Guid.NewGuid(), analysisId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            null, DateTime.UtcNow, "PENDING", "retina-model-7", "HIGH", false, null,
            "Review requested", "Needs second look", 0.42, 1.12, 0.73, "Research use only.",
            $"https://aura.example/api/v1/analyses/{analysisId:D}", TestImages.Png(128, 128), TestImages.Png(128, 128));

        var pdf = MedicalReportPdfRenderer.Render(report);
        var header = Encoding.ASCII.GetString(pdf, 0, 8);
        Assert.StartsWith("%PDF-", header);
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
    }

    [Fact]
    public void Vietnamese_notes_and_high_resolution_images_render_with_provenance()
    {
        var image = Guid.NewGuid();
        var data = new MedicalReportPdfData(Guid.NewGuid(),image,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
            Guid.NewGuid(),DateTime.UtcNow,"REVIEWED","research-fixture-v1","LOW",true,"NO_DR",
            "Bác sĩ đã kiểm tra ảnh đáy mắt. Mạch máu võng mạc cần được theo dõi định kỳ. Không dùng chỉ số AI thay thế chẩn đoán lâm sàng.",
            null,.42,1.12,null,"Dữ liệu tổng hợp dùng kiểm thử, không phải hồ sơ bệnh nhân.",
            $"https://aura.example/api/v1/analyses/{image:D}",TestImages.Png(2048,2048),TestImages.Png(2048,2048))
            {ResultId=Guid.NewGuid(),ResultVersion=1,ReviewId=Guid.NewGuid(),ReviewVersion=1,ConfigVersion="fixture-1",ThresholdVersion="fixture-1",SnapshotDigest=new string('a',64)};
        var pdf=MedicalReportPdfRenderer.Render(data);
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact("vietnamese-case.pdf",pdf);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Integrated_research_report_keeps_null_measurements_and_distinct_model_sources(bool measured)
    {
        var id = Guid.NewGuid();
        var research = JsonSerializer.SerializeToElement(new {
            avr = new { measurement_available=measured, avr=measured?(double?)0.67:null,
                crae_px=measured?(double?)13.4:null,crve_px=measured?(double?)20:null,
                unavailable_reason=measured?null:"INSUFFICIENT_SIX_VESSEL_SETS",model_version="avr-v8-test" },
            dr = new { probability_dr=0.61,model_version="resnet34-test" }
        });
        var data = new MedicalReportPdfData(Guid.NewGuid(),id,Guid.NewGuid(),Guid.NewGuid(),null,null,
            DateTime.UtcNow,"PENDING","frangi-v0.2",null,false,null,null,null,.42,1.12,
            measured?0.67:null,"Synthetic software test, not a patient record.",
            $"https://aura.example/api/v1/analyses/{id:D}",TestImages.Png(128,128),TestImages.Png(128,128))
            { Research=research };
        var pdf = MedicalReportPdfRenderer.Render(data);
        Assert.StartsWith("%PDF-",Encoding.ASCII.GetString(pdf,0,8));
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact(measured?"integrated-avr.pdf":"integrated-null-avr.pdf",pdf);
    }

    [Theory]
    [InlineData("IMAGENET_CENTER_CROP_224")]
    [InlineData("FUNDUS_FOV_PAD_384_V1")]
    public void Integrated_research_report_renders_artifact_hashes_when_present(string geometry)
    {
        var id = Guid.NewGuid();
        var research = JsonSerializer.SerializeToElement(new
        {
            avr = new
            {
                measurement_available = true,
                avr = 0.67,
                crae_px = 13.4,
                crve_px = 20.0,
                model_version = "avr-v8-rrwnet",
                model_sha256 = new string('a', 64)
            },
            dr = new
            {
                probability_dr = 0.61,
                model_version = "resnet34-hrf-v1",
                checkpoint_sha256 = new string('b', 64),
                gradcam_method = "GRAD_CAM",
                gradcam_geometry = geometry
            }
        });
        var data = new MedicalReportPdfData(Guid.NewGuid(), id, Guid.NewGuid(), Guid.NewGuid(), null, null,
            DateTime.UtcNow, "PENDING", "frangi-v0.2", null, false, null, null, null, .42, 1.12,
            0.67, "Synthetic software test, not a patient record.",
            $"https://aura.example/api/v1/analyses/{id:D}", TestImages.Png(128, 128), TestImages.Png(128, 128))
            { Research = research };

        var pdf = MedicalReportPdfRenderer.Render(data);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 8));
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact(geometry == "FUNDUS_FOV_PAD_384_V1" ? "aptos-pad384.pdf" : "hrf-crop224.pdf", pdf);
    }

    [Fact]
    public void Vietnamese_CAD_summary_keeps_source_images_and_physician_text()
    {
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        var source = CadV2Review.Evaluate([
            new(id, "first-fundus.jpg", Guid.NewGuid(), 1, new string('a',64), .380592),
            new(other, "second-fundus.jpg", Guid.NewGuid(), 1, new string('b',64), .414232)
        ], true);
        Assert.Equal("REVIEW_SUGGESTED", source.Status);
        var data = new MedicalReportPdfData(Guid.NewGuid(),id,Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),
            DateTime.UtcNow,"REVIEWED","frangi-v0.2",null,true,null,null,null,.3,null,null,
            "Hồ sơ tổng hợp kiểm thử phần mềm.",$"https://aura.example/analyses/{id}",TestImages.Png(128,128),TestImages.Png(128,128))
        {
            DecisionSupport = ClinicalDecisionSupport.Create(SystemicDecisionSupportTests.Evidence(),false,"legacy"),
            ClinicalReview = new("UNDETERMINED","Kết luận tổng hợp dùng kiểm thử bố cục.","Đối chiếu ảnh và thông tin khám.",1,ClinicalDecisionSupport.Version)
            {
                SystemicReview = SystemicDecisionSupportTests.Review("NOT_ASSESSED"),
                CadV2Review = new(true,source.SnapshotDigest,"EDITED","Nhận xét tổng hợp của bác sĩ trong kiểm thử.") { Source = source }
            }
        };
        var pdf = MedicalReportPdfRenderer.Render(data);
        Assert.StartsWith("%PDF-",Encoding.ASCII.GetString(pdf,0,8));
        Assert.True(pdf.Length < MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact("cad-review-vietnamese.pdf",pdf);
    }

    [Fact]
    public void Partial_batch_report_preserves_incomplete_processing_state()
    {
        var status = BatchStatusProjection.Create(new(Guid.NewGuid(),DateTime.UtcNow,[
            new BatchStatusRow(Guid.NewGuid(),"first.png","COMPLETED","PENDING",null,false,null,null),
            new BatchStatusRow(Guid.NewGuid(),"second.png","FAILED","NOT_REQUIRED",null,false,null,null)
        ]));
        Assert.Equal("PARTIAL_FAILED",status.BatchStatus);
        var pdf = AnalysisReportService.RenderBatchPdf(status,Guid.NewGuid(),DateTimeOffset.UtcNow,new Dictionary<Guid,DoctorReportReview?>());
        Assert.True(pdf.Length < AnalysisReportService.MaximumBatchExportBytes);
        SaveArtifact("batch-partial-vietnamese.pdf",pdf);
    }

    [Fact]
    public void Encounter_sources_and_physician_context_keep_partial_measurements()
    {
        var id=Guid.NewGuid();
        var result=AnalysisResultMapper.Map(1,"null","{\"vesselDensity\":0.037194,\"tortuosityIndex\":1.0866}","[]",false,
            "frangi-v0.2","s45-frangi-1.3.0-integrated-research-aptos-a-v1","threshold",20,"Research",[]);
        var source=EncounterReview.Create([
            new(id,"left-source.jpg","left",Guid.NewGuid(),new string('a',64),"COMPLETED",result),
            new(Guid.NewGuid(),"right-source.jpg","right",Guid.NewGuid(),new string('b',64),"LOW_QUALITY",null),
            new(Guid.NewGuid(),"third-source.jpg","right",Guid.NewGuid(),new string('c',64),"COMPLETED",
                AnalysisResultMapper.Map(1,"null","{\"research\":"+SystemicDecisionSupportTests.Evidence().GetRawText()+"}","[]",false,
                    "frangi-v0.2","s45-frangi-1.3.0-integrated-research-aptos-a-v1","threshold",20,"research",[]))
        ],true);
        var data=new MedicalReportPdfData(Guid.NewGuid(),id,Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),
            DateTime.UtcNow,"REVIEWED","frangi-v0.2",null,true,null,null,null,.037194,1.0866,null,
            "Synthetic software test only.",$"https://aura.example/analyses/{id}",TestImages.Png(128,128),TestImages.Png(128,128))
        {ClinicalReview=new("UNDETERMINED","Synthetic physician conclusion.","Synthetic follow-up.",1,ClinicalDecisionSupport.Version)
            {EncounterReview=new(source.SnapshotDigest,source),ClinicalContext=new("SYNTHETIC HISTORY CONTEXT","SYNTHETIC EXAM CONTEXT","SYNTHETIC ADDITIONAL CONTEXT")}};
        var pdf=MedicalReportPdfRenderer.Render(data);
        Assert.True(pdf.Length<MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact("encounter-context.pdf",pdf);
    }

    [Fact]
    public void Simulated_conclusions_are_labeled_and_bound_to_the_actual_AI_source()
    {
        var source=SimulatedConclusionsTests.Source();
        var simulated=SimulatedConclusions.Create(source,new(Guid.NewGuid(),source.Result!.ResultId,1,Guid.NewGuid(),
            "AMENDED","Kết luận giả lập đã được chỉnh sửa trong kiểm thử.","Đối chiếu bệnh án, không sử dụng để chẩn đoán.",DateTimeOffset.UtcNow));
        var data=new MedicalReportPdfData(Guid.NewGuid(),source.AnalysisId,source.BatchId,source.PatientId,null,null,
            DateTime.UtcNow,"PENDING","actual-model-version",null,false,null,null,null,.12,1.25,.65,
            "Research software test","https://aura.example/analyses/"+source.AnalysisId,TestImages.Png(128,128),TestImages.Png(128,128))
        {ResultId=source.Result.ResultId,ResultVersion=source.Result.Version,SimulatedConclusion=simulated};
        var pdf=MedicalReportPdfRenderer.Render(data);
        Assert.StartsWith("%PDF-",Encoding.ASCII.GetString(pdf,0,8));
        Assert.True(pdf.Length<MedicalReportPdfRenderer.MaximumPdfBytes);
        SaveArtifact("simulated-conclusions.pdf",pdf);
        SaveArtifact("real-model-report.pdf",MedicalReportPdfRenderer.Render(data with {SimulatedConclusion=null}));
        Assert.Throws<ArgumentException>(()=>MedicalReportPdfRenderer.Render(data with {ResultId=Guid.NewGuid()}));
    }

    private static void SaveArtifact(string name, byte[] bytes)
    {
        if (Environment.GetEnvironmentVariable("AURA_M2_ARTIFACTS") is not {Length:>0} root) return;
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root,name),bytes);
    }
}
