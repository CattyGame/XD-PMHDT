using AURA.Analysis.Api.Upload;
using AURA.Analysis.Api.Analytics;
using Npgsql;
using Xunit;
using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AURA.Analysis.Api.Tests;

public sealed class DoctorReviewTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("AURA_SCRUM345_TEST_CONNECTION_STRING");

    private static string VerifiedMetrics(double probability = .8) => JsonSerializer.Serialize(new
    {
        research = new
        {
            dr = new { probability_dr = probability, model_version = "resnet34-aptos-25e2fb41f73539e9",
                checkpoint_sha256 = "25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494",
                gradcam_method = "GRAD_CAM", gradcam_geometry = "FUNDUS_FOV_PAD_384_V1" }
        }
    });

    [PostgresFact]
    public async Task Systemic_review_is_explicit_versioned_audited_and_does_not_modify_AI()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid(); var result = Guid.NewGuid();
        var metrics = System.Text.Json.Nodes.JsonNode.Parse(VerifiedMetrics())!;
        metrics["research"]!["systemic"] = System.Text.Json.Nodes.JsonNode.Parse(SystemicDecisionSupportTests.Evidence().GetRawText())!["systemic"]!.DeepClone();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image,
            Guid.NewGuid(), result, metrics.ToJsonString(), false);
        var repository = new PostgresDoctorReviewRepository(db);
        await using var ai = db.CreateCommand("SELECT row_to_json(r)::text FROM analysis.analysis_results r WHERE id=$1");
        ai.Parameters.AddWithValue(result);
        var before = await ai.ExecuteScalarAsync();
        var clinical = new ClinicalReviewData("DR", "Synthetic physician finding", "Synthetic follow-up", 1, ClinicalDecisionSupport.Version);
        var command = new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(), 0, true, null, null, null, null, "systemic-test") { ClinicalReview = clinical };
        Assert.Equal(400, (await Assert.ThrowsAsync<UploadFailure>(() => repository.SubmitAsync(command, default))).Status);
        var review = SystemicDecisionSupportTests.Review();
        var forged = review with { Findings = review.Findings.Select(r => r with { AiStatus = "NO_MODEL_SIGNAL" }).ToArray() };
        Assert.Equal(400, (await Assert.ThrowsAsync<UploadFailure>(() => repository.SubmitAsync(command with
            { ClinicalReview = clinical with { SystemicReview = forged } }, default))).Status);
        var saved = await repository.SubmitAsync(command with { ClinicalReview = clinical with { SystemicReview = review } }, default);
        Assert.Equal(1, saved.Version);
        Assert.Equal("INSUFFICIENT_EVIDENCE", saved.ClinicalReview!.SystemicReview!.Findings.Single(r => r.Label == "stroke_history").AiStatus);
        var adjusted = review with { Findings = review.Findings.Select(r => r.Label == "hypertension"
            ? r with { Decision = "ADJUSTED", Conclusion = "Synthetic physician assessment after examination" }
            : r with { Decision = "NOT_ASSESSED" }).ToArray() };
        var correction = command with { BaseVersion = 1, IsApproved = false, Reason = "Synthetic physician correction",
            ClinicalReview = clinical with { SystemicReview = adjusted } };
        Assert.Equal(409, (await Assert.ThrowsAsync<UploadFailure>(() => repository.SubmitAsync(correction with
            { ClinicalReview = clinical with { SystemicReview = adjusted with { ModelSha256 = "old" } } }, default))).Status);
        var revised = await repository.SubmitAsync(correction, default);
        Assert.Equal(2, revised.Version);
        Assert.Null(revised.CorrectedRiskLevel);
        Assert.Equal(409, (await Assert.ThrowsAsync<UploadFailure>(() => repository.SubmitAsync(correction, default))).Status);
        Assert.Equal(before, await ai.ExecuteScalarAsync());
        await using var audit = db.CreateCommand("SELECT metadata->'clinicalReview' FROM analysis.audit_logs WHERE requested_target_id=$1");
        audit.Parameters.AddWithValue(revised.ReviewId.ToString("D"));
        var audited = JsonSerializer.Deserialize<ClinicalReviewData>((string)(await audit.ExecuteScalarAsync())!, UploadJson.Options)!;
        Assert.Equal("ADJUSTED", audited.SystemicReview!.Findings.Single(r => r.Label == "hypertension").Decision);
        var projection = new PostgresAnalysisQueryRepository(db);
        var identity = (await projection.FindIdentityAsync(image, default))!;
        var reloaded = (await projection.ReadAsync(identity, null, default))!;
        Assert.True(reloaded.Result!.DecisionSupport!.Systemic!.Available);
        Assert.Equal(SystemicDecisionSupport.ModelSha256, reloaded.LatestReview!.ClinicalReview!.SystemicReview!.ModelSha256);
        Assert.Equal("ADJUSTED", reloaded.LatestReview.ClinicalReview.SystemicReview.Findings.Single(r => r.Label == "hypertension").Decision);
    }

    [PostgresFact]
    public async Task Analytics_structured_correction_without_clinical_risk_never_reuses_legacy_AI_risk()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var owner = Guid.NewGuid(); var image = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, owner, Guid.NewGuid(), image,
            Guid.NewGuid(), Guid.NewGuid(), riskLevel: "HIGH");
        var repository = new PostgresDoctorReviewRepository(db);
        var analytics = new PostgresAnalyticsRepository(db);
        var scope = new AnalyticsDataScope(tenant, owner, patient);
        var window = AnalyticsWindow.Create(DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1));
        var correction = new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(), 0, false,
            null, "Đã đối chiếu ảnh gốc.", null, null, "cds-analytics-test")
        {
            ClinicalReview = new("UNDETERMINED", "Cần đánh giá thêm.", "Đối chiếu khám.", 1, "aura-cds-dr-v1")
        };

        var unreviewed = await analytics.ReadSummaryAsync(scope, window, default);
        Assert.Equal(1, unreviewed.RiskUnreviewed);
        Assert.Equal(0, unreviewed.RiskHigh);
        await repository.SubmitAsync(correction, default);
        var summary = await analytics.ReadSummaryAsync(scope, window, default);

        Assert.Equal(1, summary.RiskUnavailable);
        Assert.Equal(0, summary.RiskHigh);
        await repository.SubmitAsync(correction with { BaseVersion = 1, IsApproved = true, Reason = null, ClinicalReview = null }, default);
        var approved = await analytics.ReadSummaryAsync(scope, window, default);
        // Approval alone supplies no clinical risk; never revive the legacy AI HIGH value.
        Assert.Equal(0, approved.RiskHigh);
        Assert.Equal(1, approved.RiskUnavailable);
        await repository.SubmitAsync(correction with { BaseVersion = 2, CorrectedRiskLevel = "LOW", ClinicalReview = null }, default);
        var explicitlyCorrected = await analytics.ReadSummaryAsync(scope, window, default);
        Assert.Equal(1, explicitlyCorrected.RiskLow);
        Assert.Equal(0, explicitlyCorrected.RiskHigh);
    }

    [PostgresFact]
    public async Task Structured_correction_persists_conclusion_and_audit_without_changing_AI_or_assigning_risk()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid();
        var result = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image, Guid.NewGuid(), result);
        var reviewData = new ClinicalReviewData("UNDETERMINED", "Cần đánh giá thêm.", "Đối chiếu ảnh gốc.", 1, "aura-cds-dr-v1");
        var repository = new PostgresDoctorReviewRepository(db);
        await using var ai = db.CreateCommand("SELECT row_to_json(r)::text FROM analysis.analysis_results r WHERE id=$1");
        ai.Parameters.AddWithValue(result);
        var before = await ai.ExecuteScalarAsync();

        var saved = await repository.SubmitAsync(new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(),
            0, false, null, "Đã đối chiếu ảnh gốc.", null, null, "cds-review-test") { ClinicalReview = reviewData }, default);

        Assert.Null(saved.CorrectedRiskLevel);
        Assert.Equal(reviewData, saved.ClinicalReview);
        Assert.Equal(before, await ai.ExecuteScalarAsync());
        await using var query = db.CreateCommand("""
            SELECT r.clinical_review::text, a.metadata->'clinicalReview' AS audited_review
            FROM analysis.doctor_reviews r JOIN analysis.audit_logs a ON a.requested_target_id=r.id::text
            WHERE r.id=$1;
            """);
        query.Parameters.AddWithValue(saved.ReviewId);
        await using (var reader = await query.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.Equal(reviewData, JsonSerializer.Deserialize<ClinicalReviewData>(reader.GetString(0), UploadJson.Options));
            Assert.Equal(reviewData, JsonSerializer.Deserialize<ClinicalReviewData>(reader.GetString(1), UploadJson.Options));
        }
        var projections = new PostgresAnalysisQueryRepository(db);
        var identity = (await projections.FindIdentityAsync(image, default))!;
        Assert.Equal(reviewData, (await projections.ReadAsync(identity, null, default))!.LatestReview!.ClinicalReview);
        Assert.Equal(reviewData, Assert.Single(await projections.ReadManyAsync([identity], null, default)).LatestReview!.ClinicalReview);

        await ExecuteAsync(db, "UPDATE analysis.images SET row_version=0 WHERE id=$1", image);
        Assert.Null((await projections.ReadAsync(identity, null, default))!.LatestReview);
        Assert.Null(Assert.Single(await projections.ReadManyAsync([identity], null, default)).LatestReview);
        await ExecuteAsync(db, "UPDATE analysis.images SET row_version=1 WHERE id=$1", image);
        var nextJob = Guid.NewGuid();
        await ExecuteAsync(db, """
            INSERT INTO analysis.jobs(id,tenant_id,image_id,message_id,attempt_no,status,correlation_id)
            VALUES ($1,$2,$3,$4,2,'SUCCEEDED','cds-review-test');
            """, nextJob, tenant, image, Guid.NewGuid());
        await ExecuteAsync(db, """
            INSERT INTO analysis.analysis_results
                (id,tenant_id,image_id,job_id,version,result_schema_version,risk_assessment,metrics,warnings,
                 is_mock,model_version,config_version,threshold_version,processing_time_ms,limitations)
            SELECT $1,tenant_id,image_id,$2,2,result_schema_version,risk_assessment,metrics,warnings,
                   is_mock,model_version,config_version,threshold_version,processing_time_ms,limitations
            FROM analysis.analysis_results WHERE id=$3;
            """, Guid.NewGuid(), nextJob, result);
        Assert.Null((await projections.ReadAsync(identity, null, default))!.LatestReview);
        Assert.Null(Assert.Single(await projections.ReadManyAsync([identity], null, default)).LatestReview);
        Assert.Equal(before, await ai.ExecuteScalarAsync());
    }

    [PostgresFact]
    public async Task Structured_approval_requires_current_verified_matching_evidence_and_rule()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image,
            Guid.NewGuid(), Guid.NewGuid(), VerifiedMetrics(), false);
        var repository = new PostgresDoctorReviewRepository(db);
        var data = new ClinicalReviewData("DR", "Có nhận định DR.", "Đối chiếu khám chuyên khoa.", 1, "aura-cds-dr-v1");
        var command = new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(), 0, true, null, null, null, null, "cds-review-test");
        foreach (var invalid in new[]
        {
            (Data: data with { DrFinding = "NO_DR" }, Status: 400),
            (Data: data with { DrFinding = "UNDETERMINED" }, Status: 400),
            (Data: data with { AiResultVersion = 2 }, Status: 409),
            (Data: data with { CdsVersion = "aura-cds-dr-v0" }, Status: 409)
        })
        {
            var error = await Assert.ThrowsAsync<UploadFailure>(() => repository.SubmitAsync(
                command with { ClinicalReview = invalid.Data }, default));
            Assert.Equal(invalid.Status, error.Status);
        }

        var saved = await repository.SubmitAsync(command with { ClinicalReview = data }, default);
        Assert.Equal(1, saved.Version);
        Assert.Equal(data, saved.ClinicalReview);
        await using var count = db.CreateCommand("SELECT count(*) FROM analysis.doctor_reviews WHERE image_id=$1");
        count.Parameters.AddWithValue(image);
        Assert.Equal(1L, await count.ExecuteScalarAsync());
    }

    [PostgresFact]
    public async Task Structured_approval_rejects_unavailable_AI_evidence_without_writing_a_review()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image, Guid.NewGuid(), Guid.NewGuid());
        var command = new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(), 0, true, null, null, null, null, "cds-review-test")
        {
            ClinicalReview = new("NO_DR", "Chưa thấy DR.", "Đối chiếu ảnh gốc.", 1, "aura-cds-dr-v1")
        };

        var error = await Assert.ThrowsAsync<UploadFailure>(() => new PostgresDoctorReviewRepository(db).SubmitAsync(command, default));

        Assert.Equal(400, error.Status);
        await using var count = db.CreateCommand("SELECT count(*) FROM analysis.doctor_reviews WHERE image_id=$1");
        count.Parameters.AddWithValue(image);
        Assert.Equal(0L, await count.ExecuteScalarAsync());
    }

    [PostgresFact]
    public async Task Structured_negative_approval_accepts_NO_DR_without_assigning_clinical_risk()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image,
            Guid.NewGuid(), Guid.NewGuid(), VerifiedMetrics(.2), false);
        var command = new DoctorReviewCommand(image, tenant, patient, Guid.NewGuid(), 0, true, null, null, null, null, "cds-review-test")
        {
            ClinicalReview = new("NO_DR", "Chưa thấy DR.", "Đối chiếu ảnh gốc.", 1, "aura-cds-dr-v1")
        };

        var saved = await new PostgresDoctorReviewRepository(db).SubmitAsync(command, default);

        Assert.Equal("NO_DR", saved.ClinicalReview!.DrFinding);
        Assert.Null(saved.CorrectedRiskLevel);
    }

    [PostgresFact]
    public async Task Clinical_review_database_constraint_rejects_incomplete_json()
    {
        await using var db = NpgsqlDataSource.Create(ConnectionString!);
        var tenant = Guid.NewGuid(); var patient = Guid.NewGuid(); var image = Guid.NewGuid(); var result = Guid.NewGuid();
        await SeedCompletedAnalysis(db, tenant, patient, Guid.NewGuid(), Guid.NewGuid(), image, Guid.NewGuid(), result);

        var error = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(db, """
            INSERT INTO analysis.doctor_reviews
                (id,tenant_id,image_id,analysis_result_id,doctor_id,version,base_version,is_approved,clinical_review)
            VALUES ($1,$2,$3,$4,$5,1,0,true,'{}'::jsonb);
            """, Guid.NewGuid(), tenant, image, result, Guid.NewGuid()));

        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [PostgresFact]
    public async Task Twenty_HTTP_reviews_use_real_endpoint_and_database_with_one_winner_and_immutable_AI()
    {
        await using var db=NpgsqlDataSource.Create(ConnectionString!);
        var tenant=Guid.NewGuid();var clinic=Guid.NewGuid();var patient=Guid.NewGuid();var doctor=Guid.NewGuid();
        var requestId=Guid.NewGuid();var image=Guid.NewGuid();var resultId=Guid.NewGuid();
        await SeedCompletedAnalysis(db,tenant,patient,clinic,requestId,image,Guid.NewGuid(),resultId);
        async Task<string> ResultJson()
        {
            await using var sql=db.CreateCommand("SELECT row_to_json(r)::text FROM analysis.analysis_results r WHERE id=$1");
            sql.Parameters.AddWithValue(resultId);return (string)(await sql.ExecuteScalarAsync())!;
        }
        var before=await ResultJson();
        var policy=new ReviewAccess(tenant,clinic,patient,doctor);
        var query=new PostgresAnalysisQueryRepository(db);
        var builder=WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();builder.Logging.ClearProviders();
        builder.Services.AddSingleton<IAnalysisUserIdentityResolver>(new ReviewIdentity(doctor));
        builder.Services.AddSingleton(new DoctorReviewService(query,policy,new PostgresDoctorReviewRepository(db)));
        await using var app=builder.Build();app.MapAnalysisEndpoints();await app.StartAsync();
        using var client=app.GetTestClient();client.DefaultRequestHeaders.Authorization=new("Bearer","review-fixture");
        var url=$"/api/v1/doctor/analyses/{image:D}/reviews?clinicContextId={clinic:D}";
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var responses=await Task.WhenAll(Enumerable.Range(0,20).Select(_=>client.PostAsJsonAsync(url,
            new DoctorReviewRequest(true,0,DoctorNotes:"HTTP concurrency fixture"),deadline.Token)));
        try
        {
            Assert.Single(responses,r=>r.StatusCode==HttpStatusCode.Created);
            Assert.Equal(19,responses.Count(r=>r.StatusCode==HttpStatusCode.Conflict));
            foreach(var response in responses.Where(r=>r.StatusCode==HttpStatusCode.Conflict))
                Assert.Contains("ERR_CONCURRENT_REVIEW",await response.Content.ReadAsStringAsync());
        }
        finally {foreach(var response in responses)response.Dispose();}
        Assert.Equal(before,await ResultJson());
        await using var count=db.CreateCommand("SELECT count(*) FROM analysis.doctor_reviews WHERE image_id=$1");
        count.Parameters.AddWithValue(image);Assert.Equal(1L,await count.ExecuteScalarAsync());
        policy.Allowed=false;
        using var denied=await client.PostAsJsonAsync(url,new DoctorReviewRequest(true,1),deadline.Token);
        Assert.Equal(HttpStatusCode.Forbidden,denied.StatusCode);
        Assert.Equal(1L,await count.ExecuteScalarAsync());
    }

    // Only external identity/Profile authority are fixtures; routing, review service and PostgreSQL are real.
    private sealed class ReviewIdentity(Guid doctor):IAnalysisUserIdentityResolver
    {
        public Task<AnalysisUserContext> ResolveAsync(HttpRequest request,CancellationToken ct)
            =>request.Headers.Authorization=="Bearer review-fixture"
                ?Task.FromResult(new AnalysisUserContext(doctor,["DOCTOR"]))
                :throw new UploadFailure(401,"ERR_UNAUTHORIZED","Fixture bearer required.");
    }
    private sealed class ReviewAccess(Guid tenant,Guid clinic,Guid patient,Guid doctor):IPatientAccessResolver
    {
        public bool Allowed=true;
        public Task<AccessDecision> ResolveAsync(PatientAccessRequest request,CancellationToken ct)
            =>Task.FromResult(new AccessDecision(Allowed && request.RequesterId==doctor && request.ClinicId==clinic && request.PatientId==patient,
                tenant,"CLINIC",clinic,$"CLINIC:{clinic:D}",1));
    }

    [PostgresFact]
    public async Task Concurrent_reviews_commit_once_and_reject_stale_versions_without_deadlock()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        await using var dataSource = NpgsqlDataSource.Create(ConnectionString);
        var tenant = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var analysisId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var resultId = Guid.NewGuid();
        await SeedCompletedAnalysis(dataSource, tenant, patient, owner, requestId, analysisId, jobId, resultId);

        var repository = new PostgresDoctorReviewRepository(dataSource);
        var worklist = new PostgresAnalysisQueryRepository(dataSource);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var worklists = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ =>
            worklist.ListDoctorWorklistAsync(owner, new[] { patient }, null, null, 100, timeout.Token)));
        Assert.All(worklists, rows => Assert.Contains(rows, row => row.Identity.AnalysisId == analysisId));
        var attempts = Enumerable.Range(0, 20).Select(i => Task.Run(async () =>
        {
            try
            {
                var response = await repository.SubmitAsync(new DoctorReviewCommand(analysisId, tenant, patient,
                    Guid.NewGuid(), 0, true, null, null, $"concurrent review {i}", null, $"scrum345-{requestId:N}"), timeout.Token);
                return (Success: true, Error: (string?)null, Version: response.Version);
            }
            catch (UploadFailure error) when (error.Status == 409)
            {
                return (Success: false, Error: error.Code, Version: -1);
            }
        }, timeout.Token)).ToArray();

        var outcomes = await Task.WhenAll(attempts);
        Assert.Single(outcomes, x => x.Success);
        Assert.Equal(19, outcomes.Count(x => x.Error == "ERR_CONCURRENT_REVIEW"));
        Assert.All(outcomes.Where(x => x.Success), x => Assert.Equal(1, x.Version));

        await using var check = dataSource.CreateCommand("""
            SELECT i.row_version,
                   (SELECT count(*) FROM analysis.doctor_reviews r WHERE r.image_id=i.id),
                   (SELECT count(*) FROM analysis.audit_logs a WHERE a.image_id=i.id)
            FROM analysis.images i WHERE i.id=$1;
            """);
        check.Parameters.AddWithValue(analysisId);
        await using var reader = await check.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal(1L, reader.GetInt64(1));
        Assert.Equal(1L, reader.GetInt64(2));
    }

    [PostgresFact]
    public async Task Approved_review_persists_only_the_doctor_supplied_icdr_grade()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        await using var dataSource = NpgsqlDataSource.Create(ConnectionString);
        var tenant = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var doctor = Guid.NewGuid();
        var requestId = Guid.NewGuid();
        var analysisId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var resultId = Guid.NewGuid();
        await SeedCompletedAnalysis(dataSource, tenant, patient, owner, requestId, analysisId, jobId, resultId);

        var review = await new PostgresDoctorReviewRepository(dataSource).SubmitAsync(new DoctorReviewCommand(
            analysisId, tenant, patient, doctor, 0, true, null, null, "approved note", "MILD_NPDR", "scrum368-test"), default);

        Assert.Equal("MILD_NPDR", review.IcdrLevel);
        await using var command = dataSource.CreateCommand("SELECT icdr_level FROM analysis.doctor_reviews WHERE id=$1;");
        command.Parameters.AddWithValue(review.ReviewId);
        Assert.Equal("MILD_NPDR", await command.ExecuteScalarAsync());
    }

    internal static async Task SeedCompletedAnalysis(NpgsqlDataSource dataSource, Guid tenant, Guid patient,
        Guid owner, Guid requestId, Guid analysisId, Guid jobId, Guid resultId, string? metrics = null, bool isMock = true,
        string riskLevel = "LOW")
    {
        var accepted = System.Text.Json.JsonSerializer.Serialize(new
        {
            batchId = requestId,
            items = new[] { new { analysisId, fileName = "scrum345.png", processingStatus = "COMPLETED" } },
            createdAt = DateTime.UtcNow,
            statusUrl = $"/api/v1/batches/{requestId:D}"
        });
        await ExecuteAsync(dataSource, """
            INSERT INTO analysis.analysis_requests
                (id,tenant_id,owner_id,requester_id,patient_id,idempotency_key,request_fingerprint,
                 request_schema_version,accepted_response,correlation_id,clinic_context_id)
            VALUES ($1,$2,$3,$3,$4,$5,repeat('a',64),'0.8.0',$6::jsonb,$7,$3);
            """, requestId, tenant, owner, patient, Guid.NewGuid(), accepted, $"scrum345-{requestId:N}");
        await ExecuteAsync(dataSource, """
            INSERT INTO analysis.images
                (id,tenant_id,analysis_request_id,file_id,modality,eye_side,object_key,mime_type,size_bytes,
                 width,height,sha256,processing_status,review_status)
            VALUES ($1,$2,$3,$4,'FUNDUS','left',$5,'image/png',64,8,8,repeat('b',64),'COMPLETED','PENDING');
            """, analysisId, tenant, requestId, Guid.NewGuid(), $"scrum345/{requestId:N}/image.png");
        await ExecuteAsync(dataSource, """
            INSERT INTO analysis.jobs (id,tenant_id,image_id,message_id,attempt_no,status,correlation_id)
            VALUES ($1,$2,$3,$4,1,'SUCCEEDED',$5);
            """, jobId, tenant, analysisId, Guid.NewGuid(), $"scrum345-{requestId:N}");
        await ExecuteAsync(dataSource, """
            INSERT INTO analysis.analysis_results
                (id,tenant_id,image_id,job_id,version,result_schema_version,risk_assessment,metrics,warnings,
                 is_mock,model_version,config_version,threshold_version,processing_time_ms,limitations)
            VALUES ($1,$2,$3,$4,1,'0.8.0',jsonb_build_object('riskLevel',$8::text),$5::jsonb,'[]'::jsonb,
                    $6,'test',$7,'test',1,'synthetic integration fixture');
            """, resultId, tenant, analysisId, jobId, metrics ?? "{}", isMock,
            isMock ? "test" : "s45-frangi-1.3.0-integrated-research-aptos-a-v1", riskLevel);
    }

    private static async Task ExecuteAsync(NpgsqlDataSource dataSource, string sql, params object[] values)
    {
        await using var command = dataSource.CreateCommand(sql);
        foreach (var value in values) command.Parameters.AddWithValue(value);
        await command.ExecuteNonQueryAsync();
    }
}
