using AURA.Analysis.Api.Alerts;
using AURA.Analysis.Api.Analytics;
using AURA.Analysis.Api.Campaign;
using AURA.Analysis.Api.Exports;
using AURA.Analysis.Api.Upload;
using Npgsql;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class ExportAlertRepositoryPostgresTests
{
    [PostgresFact]
    public async Task Persisted_grouped_report_checks_second_patient_on_creation_replay_and_download()
    {
        await using var fixture = new Fixture();
        var group = await fixture.SeedGroupAsync(false);
        var repository = new PostgresExportRepository(fixture.Db);
        var authority = new Authority(fixture.Tenant, fixture.Clinic, group.Patients);
        var storage = new FakeStorage();
        var service = new ExportService(repository, new CampaignRepository(fixture.Db), authority, authority, storage, new(), TimeProvider.System);
        var report = await service.CreateCampaignReportAsync(fixture.Actor, fixture.Clinic, group.Campaign, new("CSV"), "group-report", null, default);
        Assert.Equal(group.Patients.Order(), (await repository.FindByIdAsync(report.ReportId, default))!.PatientScope.Order());
        await using (var content = (await service.OpenContentAsync(fixture.Actor, fixture.Clinic, report.ReportId, null, default)).Stream) { }
        authority.Patients = [group.Patients[0]];
        Assert.Equal(403, (await Assert.ThrowsAsync<UploadFailure>(() => service.OpenContentAsync(fixture.Actor, fixture.Clinic, report.ReportId, null, default))).Status);
        Assert.Equal(403, (await Assert.ThrowsAsync<UploadFailure>(() => service.CreateCampaignReportAsync(fixture.Actor, fixture.Clinic, group.Campaign, new("CSV"), "group-report", null, default))).Status);
        Assert.Equal(403, (await Assert.ThrowsAsync<UploadFailure>(() => service.CreateCampaignReportAsync(fixture.Actor, fixture.Clinic, group.Campaign, new("CSV"), "revoked-new-report", null, default))).Status);
        authority.Patients = group.Patients;
        authority.Tenant = Guid.NewGuid();
        Assert.Equal(403, (await Assert.ThrowsAsync<UploadFailure>(() => service.OpenContentAsync(fixture.Actor, fixture.Clinic, report.ReportId, null, default))).Status);
    }

    [PostgresFact]
    public async Task Persisted_alert_older_than_500_candidates_can_be_acknowledged_using_exact_current_source()
    {
        await using var fixture = new Fixture();
        var group = await fixture.SeedGroupAsync(false);
        await fixture.Sql("""
            WITH source AS (SELECT * FROM analysis.images WHERE id=$1),
            ids AS (SELECT gen_random_uuid() image,gen_random_uuid() job FROM generate_series(1,500)),
            images AS (INSERT INTO analysis.images(id,tenant_id,analysis_request_id,batch_id,file_id,modality,eye_side,object_key,mime_type,size_bytes,width,height,sha256,processing_status)
                SELECT ids.image,s.tenant_id,s.analysis_request_id,s.batch_id,gen_random_uuid(),'FUNDUS','left','regression/'||ids.image::text,'image/png',1,1,1,repeat('b',64),'COMPLETED' FROM ids CROSS JOIN source s RETURNING id),
            jobs AS (INSERT INTO analysis.jobs(id,tenant_id,image_id,message_id,attempt_no,status,correlation_id)
                SELECT ids.job,$2,ids.image,gen_random_uuid(),1,'SUCCEEDED','regression' FROM ids JOIN images ON images.id=ids.image RETURNING id,image_id)
            INSERT INTO analysis.analysis_results(id,tenant_id,image_id,job_id,version,result_schema_version,risk_assessment,metrics,is_mock,model_version,config_version,threshold_version,processing_time_ms,limitations)
                SELECT gen_random_uuid(),$2,image_id,id,1,'1.4','{}','{"research":{"avr":{"measurement_available":true}}}',false,'fixture','fixture','fixture',1,'Synthetic fixture' FROM jobs
            """, group.Images[0], fixture.Tenant);
        var repository = new PostgresAlertRepository(fixture.Db);
        Assert.DoesNotContain(await repository.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, null, 500, default), x => x.AnalysisId == group.Images[1]);
        var service = new AlertService(repository, new Authority(fixture.Tenant, fixture.Clinic, group.Patients));
        await service.ListAsync(fixture.Actor, fixture.Clinic, 100, null, null, default);
        var target = (await repository.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, [group.Patients[1]], 100, default)).Single();
        var id = AlertSourceRules.ToAlertId(Assert.Single(AlertSourceRules.Derive(target.Facts)));
        Assert.NotNull(await repository.FindScopeAsync(id, default));
        var ack = await service.ChangeStateAsync(fixture.Actor, fixture.Clinic, id, new("ACKNOWLEDGED", 1, "checked"), null, default);
        Assert.Equal("ACKNOWLEDGED", ack.Status);
        Assert.Equal(2, ack.Version);
        await fixture.AddResult(target.AnalysisId, 2);
        Assert.Equal(404, (await Assert.ThrowsAsync<UploadFailure>(() => service.ChangeStateAsync(fixture.Actor, fixture.Clinic, id, new("CLOSED", 2, "stale"), null, default))).Status);
    }

    [PostgresFact]
    public async Task Campaign_research_export_is_independent_of_parent_child_uuid_order()
    {
        await using var fixture = new Fixture();
        foreach (var parentFirst in new[] { false, true })
        {
            var group = await fixture.SeedGroupAsync(parentFirst);
            var rows = await new PostgresExportRepository(fixture.Db).ReadResearchRowsAsync(fixture.Tenant, fixture.Clinic, group.Campaign, group.Patients, default);
            Assert.Equal(group.Patients.Order(), rows.Select(x => x.PatientId).Order());
            Assert.All(rows,row=>Assert.Null(row.RiskLevel));
        }
    }

    [PostgresFact]
    public async Task Grouped_campaign_scope_and_research_rows_use_all_request_patients_in_both_uuid_orders()
    {
        await using var fixture = new Fixture();
        foreach (var parentFirst in new[] { false, true })
        {
            var group = await fixture.SeedGroupAsync(parentFirst);
            var exports = new PostgresExportRepository(fixture.Db);
            var scope = await exports.ReadCampaignPatientScopeAsync(fixture.Tenant, group.Campaign, default);
            Assert.Equal(group.Patients.Order(), scope.Order());
            Assert.Equal(2, (await new CampaignRepository(fixture.Db).GetCampaignSummaryAsync(fixture.Tenant, group.Campaign, default)).UniquePatients);
            var rows = await exports.ReadResearchRowsAsync(fixture.Tenant, fixture.Clinic, group.Campaign, group.Patients, default);
            Assert.Equal(group.Patients.Order(), rows.Select(x => x.PatientId).Order());
            Assert.Empty(await exports.ReadCampaignPatientScopeAsync(Guid.NewGuid(), group.Campaign, default));
            Assert.Empty(await exports.ReadResearchRowsAsync(Guid.NewGuid(), fixture.Clinic, group.Campaign, group.Patients, default));
            Assert.Single(await exports.ReadResearchRowsAsync(fixture.Tenant, fixture.Clinic, group.Campaign, [group.Patients[1]], default));
        }
    }

    [PostgresFact]
    public async Task Grouped_alerts_use_actual_patient_and_no_review_stale_review_and_current_review_are_safe()
    {
        await using var fixture = new Fixture();
        var group = await fixture.SeedGroupAsync(false);
        var alerts = new PostgresAlertRepository(fixture.Db);
        var unreviewed = await alerts.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, null, 100, default);
        Assert.All(unreviewed,row=>Assert.Null(row.ResultRiskLevel));
        Assert.Equal(2, unreviewed.Count);
        Assert.All(unreviewed, x => { Assert.False(x.HasCurrentReview); Assert.Null(x.ReviewVersion); });
        var second = Assert.Single(await alerts.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, [group.Patients[1]], 100, default));
        Assert.Equal(group.Images[1], second.AnalysisId);
        await alerts.MaterializeSourcesAsync(fixture.Clinic, fixture.Actor, AlertSourceRules.Derive(second.Facts), "regression", default);
        var source = Assert.Single(AlertSourceRules.Derive(second.Facts));
        var scope = await alerts.FindScopeAsync(AlertSourceRules.ToAlertId(source), default);
        Assert.Equal(group.Patients[1], scope!.PatientId);
        var doctor = new Authority(fixture.Tenant, fixture.Clinic, [group.Patients[0]]) { DoctorOnly = true };
        Assert.Equal(403, (await Assert.ThrowsAsync<UploadFailure>(() => new AlertService(alerts, doctor).ChangeStateAsync(
            fixture.Actor, fixture.Clinic, AlertSourceRules.ToAlertId(source), new("ACKNOWLEDGED", 1, "wrong patient"), null, default))).Status);
        Assert.Empty(await alerts.ReadCandidatesAsync(Guid.NewGuid(), fixture.Clinic, null, 100, default));
        Assert.Empty(await alerts.ReadCandidatesAsync(fixture.Tenant, Guid.NewGuid(), null, 100, default));

        await fixture.Sql("INSERT INTO analysis.doctor_reviews(id,tenant_id,image_id,analysis_result_id,doctor_id,version,base_version,is_approved,corrected_risk_level,reason) VALUES($1,$2,$3,$4,$5,1,0,false,'HIGH','fixture')",
            Guid.NewGuid(), fixture.Tenant, second.AnalysisId, second.ResultId, fixture.Actor);
        var current = Assert.Single(await alerts.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, [group.Patients[1]], 100, default));
        Assert.True(current.HasCurrentReview);
        Assert.Equal(1, current.ReviewVersion);
        var reviewedSource = AlertSourceRules.Derive(current.Facts).Single(x => x.Kind == AlertSourceRules.ClinicianReviewHigh);
        await alerts.MaterializeSourcesAsync(fixture.Clinic, fixture.Actor, [reviewedSource], "regression", default);
        await fixture.AddResult(second.AnalysisId, 2);
        var stale = Assert.Single(await alerts.ReadCandidatesAsync(fixture.Tenant, fixture.Clinic, [group.Patients[1]], 100, default));
        Assert.False(stale.HasCurrentReview);
        Assert.Null(stale.ReviewVersion);
        Assert.Null(stale.CorrectedRiskLevel);
        Assert.Equal(404, (await Assert.ThrowsAsync<UploadFailure>(() => new AlertService(alerts, new Authority(fixture.Tenant, fixture.Clinic, group.Patients)).ChangeStateAsync(
            fixture.Actor, fixture.Clinic, AlertSourceRules.ToAlertId(reviewedSource), new("ACKNOWLEDGED", 1, "stale review"), null, default))).Status);
    }

    private sealed record Group(Guid Campaign, Guid[] Patients, Guid[] Images);

    private sealed class Authority(Guid tenant, Guid clinic, IReadOnlyCollection<Guid> patients) : IAnalyticsAccessResolver, IClinicAccessResolver
    {
        public Guid Tenant = tenant;
        public IReadOnlyCollection<Guid> Patients = patients;
        public bool DoctorOnly;
        public Task<AnalyticsAccessGrant> ResolveAsync(AnalyticsAccessRequest request, CancellationToken ct) =>
            DoctorOnly && request.ResourceScope == "CLINIC"
                ? Task.FromException<AnalyticsAccessGrant>(new UploadFailure(403,"ERR_FORBIDDEN","Doctor fixture",details:[new("authority","ROLE_DENIED")]))
                : request.PatientId is {} patient && !Patients.Contains(patient)
                ? Task.FromException<AnalyticsAccessGrant>(new UploadFailure(403,"ERR_FORBIDDEN","Revoked fixture patient"))
                : Task.FromResult(new AnalyticsAccessGrant(Tenant, clinic, request.PatientId, request.PatientId is null ? null : Patients, 1));
        public Task<ClinicAccessDecision> ResolveAsync(ClinicAccessRequest request, CancellationToken ct) => Task.FromResult(new ClinicAccessDecision(true,Tenant,"CLINIC_ADMIN"));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public NpgsqlDataSource Db { get; } = NpgsqlDataSource.Create(Environment.GetEnvironmentVariable("AURA_SCRUM345_TEST_CONNECTION_STRING")!);
        public Guid Tenant { get; } = Guid.NewGuid();
        public Guid Clinic { get; } = Guid.NewGuid();
        public Guid Actor { get; } = Guid.NewGuid();

        public async Task<Group> SeedGroupAsync(bool parentFirst)
        {
            Guid OrderedId(bool first) => Guid.Parse((first ? "00000000-" : "ffffffff-") + Guid.NewGuid().ToString("D")[9..]);
            var campaign = Guid.NewGuid(); var parent = OrderedId(parentFirst);
            var patients = new[] { Guid.NewGuid(), Guid.NewGuid() };
            var images = new[] { Guid.NewGuid(), Guid.NewGuid() };
            await Sql("INSERT INTO analysis.campaigns(id,tenant_id,name,location,start_date,end_date) VALUES($1,$2,'Fixture','Synthetic',now(),now()+interval '1 day')", campaign, Tenant);
            await Sql("INSERT INTO analysis.batches(id,tenant_id,owner_id,requester_id,patient_id,clinic_id,total_images,campaign_id) VALUES($1,$2,$3,$4,$5,$3,2,$6)", parent, Tenant, Clinic, Actor, patients[0], campaign);
            for (var n = 0; n < 2; n++)
            {
                var child = OrderedId(!parentFirst);
                await Sql("INSERT INTO analysis.batches(id,tenant_id,owner_id,requester_id,patient_id,clinic_id,total_images) VALUES($1,$2,$3,$4,$5,$3,1)", child, Tenant, Clinic, Actor, patients[n]);
                await Sql("INSERT INTO analysis.analysis_requests(id,tenant_id,owner_id,requester_id,patient_id,idempotency_key,request_fingerprint,request_schema_version,accepted_response,correlation_id,clinic_context_id) VALUES($1,$2,$3,$4,$5,$6,repeat('a',64),'0.9','{}','regression',$3)", child, Tenant, Clinic, Actor, patients[n], Guid.NewGuid());
                await Sql("INSERT INTO analysis.images(id,tenant_id,analysis_request_id,batch_id,file_id,modality,eye_side,object_key,mime_type,size_bytes,width,height,sha256,processing_status,review_status) VALUES($1,$2,$3,$4,$5,'FUNDUS','left','regression/'||$1::text,'image/png',1,1,1,repeat('b',64),'COMPLETED','PENDING')", images[n], Tenant, child, parent, Guid.NewGuid());
                await AddResult(images[n], 1);
            }
            return new(campaign, patients, images);
        }

        public async Task AddResult(Guid image, int version)
        {
            var job = Guid.NewGuid();
            await Sql("INSERT INTO analysis.jobs(id,tenant_id,image_id,message_id,attempt_no,status,correlation_id) VALUES($1,$2,$3,$4,$5,'SUCCEEDED','regression')", job, Tenant, image, Guid.NewGuid(), version);
            await Sql("INSERT INTO analysis.analysis_results(id,tenant_id,image_id,job_id,version,result_schema_version,risk_assessment,metrics,warnings,is_mock,model_version,config_version,threshold_version,processing_time_ms,limitations) VALUES($1,$2,$3,$4,$5,'1.4','{\"riskLevel\":\"LOW\"}','{\"research\":{\"avr\":{\"measurement_available\":true,\"avr\":0.7}}}','[]',false,'fixture','fixture','fixture',1,'Synthetic fixture')", Guid.NewGuid(), Tenant, image, job, version);
        }

        public async Task Sql(string sql, params object[] values)
        {
            await using var cmd = Db.CreateCommand(sql);
            foreach (var value in values) cmd.Parameters.AddWithValue(value);
            await cmd.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            foreach (var table in new[] { "export_snapshots", "audit_logs", "alert_history", "alerts", "doctor_reviews", "analysis_results", "jobs", "images", "batches", "analysis_requests", "campaigns" })
                await Sql($"DELETE FROM analysis.{table} WHERE tenant_id=$1", Tenant);
            await Db.DisposeAsync();
        }
    }
}
