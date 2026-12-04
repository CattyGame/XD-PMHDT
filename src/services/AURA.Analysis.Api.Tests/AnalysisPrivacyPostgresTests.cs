using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AURA.Analysis.Api.Privacy;
using AURA.Analysis.Api.Upload;
using Npgsql;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class AnalysisPrivacyPostgresTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions StrictProfileJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private sealed record StrictCacheEraseDto(
        [property: JsonRequired] string Service,
        [property: JsonRequired] Guid AccountId,
        [property: JsonRequired] bool Retained,
        [property: JsonRequired] IReadOnlyList<string> RetentionReasons,
        [property: JsonRequired] int ErasedCount,
        [property: JsonRequired] int DeletedBlobs,
        [property: JsonRequired] int InvalidatedCaches,
        [property: JsonRequired] bool TombstoneRecorded);

    [Fact]
    public void Analysis_erase_response_serializes_with_strict_profile_contract()
    {
        var response = new AnalysisPrivacyEraseResponse(
            "analysis",
            Guid.NewGuid(),
            true,
            new[] { "AUDIT_LOG_RETENTION" },
            5,
            2,
            1,
            true);

        var json = JsonSerializer.Serialize(response, WebJson);
        var roundtrip = JsonSerializer.Deserialize<StrictCacheEraseDto>(json, StrictProfileJson);
        Assert.NotNull(roundtrip);
        Assert.Equal("analysis", roundtrip!.Service);
        Assert.Equal(1, roundtrip.InvalidatedCaches);
        Assert.True(roundtrip.TombstoneRecorded);
    }

    [PostgresFact]
    public async Task Export_and_erase_work_under_app_role_preserve_clinic_and_audit_and_recover_from_blob_delete_failure()
    {
        var connStr = Environment.GetEnvironmentVariable("AURA_SCRUM345_TEST_CONNECTION_STRING")!;
        var appConnStr = new NpgsqlConnectionStringBuilder(connStr) { Options = "-c role=aura_analysis_app" }.ConnectionString;
        await using var db = NpgsqlDataSource.Create(appConnStr);

        var accountA = Guid.NewGuid();
        var accountB = Guid.NewGuid();
        var clinicId = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var tenantClinic = Guid.NewGuid();
        var patientA = Guid.NewGuid();
        var patientB = Guid.NewGuid();
        var patientClinic = Guid.NewGuid();

        var batchA = Guid.NewGuid();
        var imageA = Guid.NewGuid();
        var jobA = Guid.NewGuid();
        var resultA = Guid.NewGuid();
        var reportA = Guid.NewGuid();

        var batchClinic = Guid.NewGuid();
        var imageClinic = Guid.NewGuid();
        var batchB = Guid.NewGuid();
        var imageB = Guid.NewGuid();

        async Task Sql(string sql, params object[] values)
        {
            await using var cmd = db.CreateCommand(sql);
            foreach (var v in values) cmd.Parameters.AddWithValue(v);
            await cmd.ExecuteNonQueryAsync();
        }

        // Seed personal data for accountA
        await Sql("INSERT INTO analysis.batches(id, tenant_id, owner_id, requester_id, patient_id, clinic_id, total_images, completed_images, status) VALUES ($1, $2, $3, $3, $4, NULL, 1, 1, 'COMPLETED')",
            batchA, tenantA, accountA, patientA);
        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $3, $4, $5, repeat('a', 64), '0.9', '{}', 'privacy-a', NULL)
            """, batchA, tenantA, accountA, patientA, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, batch_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $3, $4, 'FUNDUS', 'left', $5, 'image/png', 100, 100, 100, repeat('b', 64), 'COMPLETED', 'PENDING')
            """, imageA, tenantA, batchA, Guid.NewGuid(), $"privacy/orig-{imageA:N}.png");
        await Sql("""
            INSERT INTO analysis.jobs(id, tenant_id, image_id, message_id, attempt_no, status, correlation_id)
            VALUES ($1, $2, $3, $4, 1, 'SUCCEEDED', 'privacy-a')
            """, jobA, tenantA, imageA, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.analysis_results(id, tenant_id, image_id, job_id, version, result_schema_version, risk_assessment, metrics, warnings, is_mock, model_version, config_version, threshold_version, processing_time_ms, limitations)
            VALUES ($1, $2, $3, $4, 1, '1.3', '{"riskLevel":"LOW"}'::jsonb, '{}'::jsonb, '[]'::jsonb, false, 'm1', 'c1', 't1', 12.5, 'none')
            """, resultA, tenantA, imageA, jobA);
        await Sql("""
            INSERT INTO analysis.report_snapshots(id, tenant_id, batch_id, analysis_id, requester_id, clinic_id, format, object_key, content_type, snapshot, snapshot_sha256, expires_at)
            VALUES ($1, $2, $3, $4, $5, NULL, 'pdf', $6, 'application/pdf', '{}'::jsonb, repeat('c', 64), now() + interval '1 day')
            """, reportA, tenantA, batchA, imageA, accountA, $"privacy/report-{reportA:N}.pdf");
        await Sql("""
            INSERT INTO analysis.audit_logs(id, tenant_id, analysis_request_id, image_id, actor_id, actor_type, action, target_type, requested_target_id, outcome, correlation_id)
            VALUES ($1, $2, $3, $4, $5, 'USER', 'UPLOAD', 'IMAGE', $4::text, 'ALLOWED', 'privacy-a')
            """, Guid.NewGuid(), tenantA, batchA, imageA, accountA);

        // Seed clinic data requested by accountA (requester_id = accountA, owner_id = clinicId, clinic_context_id = clinicId)
        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $4, $5, $6, repeat('d', 64), '0.9', '{}', 'privacy-clinic', $3)
            """, batchClinic, tenantClinic, clinicId, accountA, patientClinic, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $4, 'FUNDUS', 'right', $5, 'image/png', 100, 100, 100, repeat('e', 64), 'COMPLETED', 'PENDING')
            """, imageClinic, tenantClinic, batchClinic, Guid.NewGuid(), $"privacy/clinic-{imageClinic:N}.png");

        // Seed another personal accountB
        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $3, $4, $5, repeat('f', 64), '0.9', '{}', 'privacy-b', NULL)
            """, batchB, tenantB, accountB, patientB, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $4, 'FUNDUS', 'left', $5, 'image/png', 100, 100, 100, repeat('0', 64), 'COMPLETED', 'PENDING')
            """, imageB, tenantB, batchB, Guid.NewGuid(), $"privacy/other-{imageB:N}.png");

        var tempDir = Path.Combine(Path.GetTempPath(), "aura-privacy-storage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var localStorage = new LocalPrivateFileStorage(tempDir);
            var storageOpts = new StorageOptions();
            await localStorage.PutAsync(storageOpts.OriginalContainer, $"privacy/orig-{imageA:N}.png", new MemoryStream(Encoding.UTF8.GetBytes("origA")), "image/png", default);
            await localStorage.PutAsync(storageOpts.ReportContainer, $"privacy/report-{reportA:N}.pdf", new MemoryStream(Encoding.UTF8.GetBytes("repA")), "application/pdf", default);
            await localStorage.PutAsync(storageOpts.OriginalContainer, $"privacy/clinic-{imageClinic:N}.png", new MemoryStream(Encoding.UTF8.GetBytes("clinic")), "image/png", default);

            var flakyStorage = new FlakyDeleteStorage(localStorage) { FailNextDelete = true };
            var service = new AnalysisPrivacyService(db, flakyStorage, storageOpts);

            // 1. Export only personal records of accountA
            var exported = await service.ExportAsync(accountA, Guid.NewGuid(), default);
            var exportJson = JsonSerializer.Serialize(exported, WebJson);
            Assert.Contains(imageA.ToString("D"), exportJson);
            Assert.DoesNotContain(imageClinic.ToString("D"), exportJson);
            Assert.DoesNotContain(imageB.ToString("D"), exportJson);

            // 2. First EraseAsync: DB purge commits & tombstone is recorded, then first blob delete fails transiently
            var eraseRequestId = Guid.NewGuid();
            await Assert.ThrowsAsync<IOException>(() => service.EraseAsync(accountA, eraseRequestId, default));

            // Verify tombstone and DB purge are committed even though blob delete failed
            await using (var cmd = db.CreateCommand("SELECT EXISTS(SELECT 1 FROM analysis.privacy_tombstones WHERE account_id = $1)"))
            {
                cmd.Parameters.AddWithValue(accountA);
                Assert.True((bool)(await cmd.ExecuteScalarAsync())!);
            }

            // 3. Retry EraseAsync: converges idempotently, deletes remaining blobs, preserves audit & clinic & accountB
            var erased = await service.EraseAsync(accountA, eraseRequestId, default);
            Assert.True(erased.TombstoneRecorded);
            Assert.True(erased.Retained);
            Assert.Contains("AUDIT_LOG_RETENTION", erased.RetentionReasons);
            Assert.Equal(2, erased.DeletedBlobs);

            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                localStorage.OpenReadAsync(storageOpts.OriginalContainer, $"privacy/orig-{imageA:N}.png", default));
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                localStorage.OpenReadAsync(storageOpts.ReportContainer, $"privacy/report-{reportA:N}.pdf", default));

            // Clinic and accountB data & blobs are untouched
            await using (var s = await localStorage.OpenReadAsync(storageOpts.OriginalContainer, $"privacy/clinic-{imageClinic:N}.png", default))
            {
                Assert.True(s.Length > 0);
            }
            await using (var checkOther = db.CreateCommand("SELECT COUNT(*) FROM analysis.images WHERE id = ANY($1)"))
            {
                checkOther.Parameters.AddWithValue(new[] { imageClinic, imageB });
                Assert.Equal(2L, (long)(await checkOther.ExecuteScalarAsync())!);
            }

            // 4. Tombstone blocks new upload sessions for accountA
            var uploadRepo = new PostgresUploadRepository(db);
            var uploadFailure = await Assert.ThrowsAsync<UploadFailure>(() =>
                uploadRepo.BeginAsync(new IdempotencyScope(tenantA, accountA, Guid.NewGuid()), new string('a', 64), default));
            Assert.Equal(403, uploadFailure.Status);
            Assert.Equal("ERR_ACCOUNT_ERASED", uploadFailure.Code);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [PostgresFact]
    public async Task ReconcilePendingAsync_drains_post_restore_blob_and_cache_outbox_idempotently_and_preserves_clinic_and_other()
    {
        var connStr = Environment.GetEnvironmentVariable("AURA_SCRUM345_TEST_CONNECTION_STRING")!;
        var appConnStr = new NpgsqlConnectionStringBuilder(connStr) { Options = "-c role=aura_analysis_app" }.ConnectionString;
        await using var db = NpgsqlDataSource.Create(appConnStr);

        var accountA = Guid.NewGuid();
        var accountB = Guid.NewGuid();
        var clinicId = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var tenantClinic = Guid.NewGuid();
        var patientA = Guid.NewGuid();
        var patientB = Guid.NewGuid();
        var patientClinic = Guid.NewGuid();

        var batchA = Guid.NewGuid();
        var imageA = Guid.NewGuid();
        var reportA = Guid.NewGuid();
        var batchClinic = Guid.NewGuid();
        var imageClinic = Guid.NewGuid();
        var batchB = Guid.NewGuid();
        var imageB = Guid.NewGuid();

        async Task Sql(string sql, params object[] values)
        {
            await using var cmd = db.CreateCommand(sql);
            foreach (var v in values) cmd.Parameters.AddWithValue(v);
            await cmd.ExecuteNonQueryAsync();
        }

        await Sql("INSERT INTO analysis.batches(id, tenant_id, owner_id, requester_id, patient_id, clinic_id, total_images, completed_images, status) VALUES ($1, $2, $3, $3, $4, NULL, 1, 1, 'COMPLETED')",
            batchA, tenantA, accountA, patientA);
        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $3, $4, $5, repeat('a', 64), '0.9', '{}', 'restore-a', NULL)
            """, batchA, tenantA, accountA, patientA, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, batch_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $3, $4, 'FUNDUS', 'left', $5, 'image/png', 100, 100, 100, repeat('b', 64), 'COMPLETED', 'PENDING')
            """, imageA, tenantA, batchA, Guid.NewGuid(), $"restore/orig-{imageA:N}.png");
        await Sql("""
            INSERT INTO analysis.report_snapshots(id, tenant_id, batch_id, analysis_id, requester_id, clinic_id, format, object_key, content_type, snapshot, snapshot_sha256, expires_at)
            VALUES ($1, $2, $3, $4, $5, NULL, 'pdf', $6, 'application/pdf', '{}'::jsonb, repeat('c', 64), now() + interval '1 day')
            """, reportA, tenantA, batchA, imageA, accountA, $"restore/report-{reportA:N}.pdf");

        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $4, $5, $6, repeat('d', 64), '0.9', '{}', 'restore-clinic', $3)
            """, batchClinic, tenantClinic, clinicId, accountA, patientClinic, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $4, 'FUNDUS', 'right', $5, 'image/png', 100, 100, 100, repeat('e', 64), 'COMPLETED', 'PENDING')
            """, imageClinic, tenantClinic, batchClinic, Guid.NewGuid(), $"restore/clinic-{imageClinic:N}.png");

        await Sql("""
            INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id)
            VALUES ($1, $2, $3, $3, $4, $5, repeat('f', 64), '0.9', '{}', 'restore-b', NULL)
            """, batchB, tenantB, accountB, patientB, Guid.NewGuid());
        await Sql("""
            INSERT INTO analysis.images(id, tenant_id, analysis_request_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status)
            VALUES ($1, $2, $3, $4, 'FUNDUS', 'left', $5, 'image/png', 100, 100, 100, repeat('0', 64), 'COMPLETED', 'PENDING')
            """, imageB, tenantB, batchB, Guid.NewGuid(), $"restore/other-{imageB:N}.png");

        var tempDir = Path.Combine(Path.GetTempPath(), "aura-restore-reconcile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var localStorage = new LocalPrivateFileStorage(tempDir);
            var storageOpts = new StorageOptions();
            await localStorage.PutAsync(storageOpts.OriginalContainer, $"restore/orig-{imageA:N}.png", new MemoryStream(Encoding.UTF8.GetBytes("origA")), "image/png", default);
            await localStorage.PutAsync(storageOpts.ReportContainer, $"restore/report-{reportA:N}.pdf", new MemoryStream(Encoding.UTF8.GetBytes("repA")), "application/pdf", default);
            await localStorage.PutAsync(storageOpts.OriginalContainer, $"restore/clinic-{imageClinic:N}.png", new MemoryStream(Encoding.UTF8.GetBytes("clinic")), "image/png", default);
            await localStorage.PutAsync(storageOpts.OriginalContainer, $"restore/other-{imageB:N}.png", new MemoryStream(Encoding.UTF8.GetBytes("other")), "image/png", default);

            // Simulate Reconcile-PrivacyTombstones.ps1 -Mode Apply invoked twice against a restored pre-erase DB/storage snapshot.
            var eraseRequestId = Guid.NewGuid();
            for (var i = 0; i < 2; i++)
            {
                await Sql("SELECT * FROM analysis.erase_personal_account_data($1, $2)", accountA, eraseRequestId);
            }

            // Before owner reconcile runs, blobs are still present and outbox entries are pending.
            await using (var pendingCmd = db.CreateCommand("""
                SELECT (SELECT COUNT(*) FROM analysis.privacy_blob_deletions WHERE request_id = $1 AND deleted_at IS NULL),
                       (SELECT COUNT(*) FROM analysis.privacy_cache_invalidations WHERE request_id = $1 AND invalidated_at IS NULL)
                """))
            {
                pendingCmd.Parameters.AddWithValue(eraseRequestId);
                await using var r = await pendingCmd.ExecuteReaderAsync();
                Assert.True(await r.ReadAsync());
                Assert.Equal(2L, r.GetInt64(0));
                Assert.Equal(1L, r.GetInt64(1));
            }

            // First reconcile with transient failure on 1st blob: leaves failed blob pending while deleting the 2nd.
            var flakyStorage = new FlakyDeleteStorage(localStorage) { FailNextDelete = true };
            var flakyService = new AnalysisPrivacyService(db, flakyStorage, storageOpts);
            var partialReconcile = await flakyService.ReconcilePendingAsync(default);
            Assert.Equal(1, partialReconcile.DeletedBlobs);
            Assert.True(partialReconcile.PendingBlobs >= 1);
            Assert.True(partialReconcile.PendingCaches >= 1);

            // Second reconcile with healthy storage converges remaining blob deletion without touching clinic or accountB.
            var healthyService = new AnalysisPrivacyService(db, localStorage, storageOpts);
            var finalReconcile = await healthyService.ReconcilePendingAsync(default);
            Assert.Equal(1, finalReconcile.DeletedBlobs);
            Assert.Equal(0, finalReconcile.PendingBlobs);

            // Idempotent re-run performs zero extra deletions.
            var idempotentReconcile = await healthyService.ReconcilePendingAsync(default);
            Assert.Equal(0, idempotentReconcile.DeletedBlobs);
            Assert.Equal(0, idempotentReconcile.PendingBlobs);

            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                localStorage.OpenReadAsync(storageOpts.OriginalContainer, $"restore/orig-{imageA:N}.png", default));
            await Assert.ThrowsAsync<FileNotFoundException>(() =>
                localStorage.OpenReadAsync(storageOpts.ReportContainer, $"restore/report-{reportA:N}.pdf", default));
            await using (var sClinic = await localStorage.OpenReadAsync(storageOpts.OriginalContainer, $"restore/clinic-{imageClinic:N}.png", default))
            {
                Assert.True(sClinic.Length > 0);
            }
            await using (var sOther = await localStorage.OpenReadAsync(storageOpts.OriginalContainer, $"restore/other-{imageB:N}.png", default))
            {
                Assert.True(sOther.Length > 0);
            }
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    private sealed class FlakyDeleteStorage(IPrivateFileStorage inner) : IPrivateFileStorage
    {
        public bool FailNextDelete { get; set; }

        public Task PutAsync(string container, string key, Stream content, string contentType, CancellationToken ct) =>
            inner.PutAsync(container, key, content, contentType, ct);

        public Task<Stream> OpenReadAsync(string container, string key, CancellationToken ct) =>
            inner.OpenReadAsync(container, key, ct);

        public Task DeleteAsync(string container, string key, CancellationToken ct)
        {
            if (FailNextDelete)
            {
                FailNextDelete = false;
                throw new IOException("Simulated transient blob storage outage");
            }
            return inner.DeleteAsync(container, key, ct);
        }

        public Task<FileReadAccess> CreateReadAccessAsync(string container, string key, TimeSpan ttl, CancellationToken ct) =>
            inner.CreateReadAccessAsync(container, key, ttl, ct);
    }
}
