using AURA.Analysis.Api.Upload;
using AURA.Common.Audit;
using Npgsql;
using StackExchange.Redis;

namespace AURA.Analysis.Api.Privacy;

public sealed record AnalysisPrivacyCommandRequest(Guid AccountId, Guid RequestId);

public sealed record AnalysisPrivacyExportResponse(
    string Service,
    Guid AccountId,
    int RecordCount,
    object Data,
    IReadOnlyList<string> RetentionReasons);

public sealed record AnalysisPrivacyEraseResponse(
    string Service,
    Guid AccountId,
    bool Retained,
    IReadOnlyList<string> RetentionReasons,
    int ErasedCount,
    int DeletedBlobs,
    int InvalidatedCaches,
    bool TombstoneRecorded);

public interface IAnalysisPrivacyService
{
    Task<AnalysisPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<AnalysisPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct);
}

public sealed class AnalysisPrivacyService(
    NpgsqlDataSource dataSource,
    IPrivateFileStorage storage,
    UploadOptions uploadOptions,
    IConnectionMultiplexer? redis = null,
    IAuditWriter? audit = null) : IAnalysisPrivacyService
{
    private const string AnnotationsContainer = "aura-annotations";
    private const string ReportsContainer = "aura-reports";

    public async Task<AnalysisPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("accountId", "Valid accountId and requestId are required."));

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var analyses = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT analysis_id, tenant_id, patient_id, status, created_at, updated_at
                FROM analysis.analysis_requests
                WHERE account_id = @accountId
                ORDER BY created_at DESC
                LIMIT 500
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                analyses.Add(new
                {
                    analysisId = reader.GetGuid(0),
                    tenantId = reader.GetGuid(1),
                    patientId = reader.GetGuid(2),
                    status = reader.GetString(3),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(4),
                    updatedAt = reader.GetFieldValue<DateTimeOffset>(5)
                });
            }
        }

        var reports = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT r.report_id, r.analysis_id, r.format, r.created_at
                FROM analysis.report_snapshots r
                JOIN analysis.analysis_requests a ON a.analysis_id = r.analysis_id
                WHERE a.account_id = @accountId
                ORDER BY r.created_at DESC
                LIMIT 500
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                reports.Add(new
                {
                    reportId = reader.GetGuid(0),
                    analysisId = reader.GetGuid(1),
                    format = reader.GetString(2),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(3)
                });
            }
        }

        var exports = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT export_id, status, created_at
                FROM analysis.export_snapshots
                WHERE requested_by_account_id = @accountId
                ORDER BY created_at DESC
                LIMIT 200
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                exports.Add(new
                {
                    exportId = reader.GetGuid(0),
                    status = reader.GetString(1),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(2)
                });
            }
        }

        if (audit is not null)
        {
            await audit.AppendAsync(AuditEvent.Create(
                AuditSource.Analysis,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        return new AnalysisPrivacyExportResponse(
            "analysis",
            accountId,
            analyses.Count + reports.Count + exports.Count,
            new { analyses, reports, exports },
            Array.Empty<string>());
    }

    public async Task<AnalysisPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("accountId", "Valid accountId and requestId are required."));

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var blobTargets = new List<(string Container, string Key)>();
        var batchIds = new List<Guid>();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT i.storage_key
                FROM analysis.images i
                JOIN analysis.analysis_requests a ON a.analysis_id = i.analysis_id
                WHERE a.account_id = @accountId AND i.storage_key IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var key = reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(key))
                    blobTargets.Add((uploadOptions.OriginalsContainer, key));
            }
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT ann.storage_key
                FROM analysis.annotation_refs ann
                JOIN analysis.analysis_requests a ON a.analysis_id = ann.analysis_id
                WHERE a.account_id = @accountId AND ann.storage_key IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var key = reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(key))
                    blobTargets.Add((AnnotationsContainer, key));
            }
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT r.storage_key
                FROM analysis.report_snapshots r
                JOIN analysis.analysis_requests a ON a.analysis_id = r.analysis_id
                WHERE a.account_id = @accountId AND r.storage_key IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var key = reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(key))
                    blobTargets.Add((ReportsContainer, key));
            }
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT DISTINCT batch_id
                FROM analysis.analysis_requests
                WHERE account_id = @accountId AND batch_id IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                batchIds.Add(reader.GetGuid(0));
            }
        }

        var deletedBlobs = 0;
        foreach (var (container, key) in blobTargets)
        {
            await storage.DeleteAsync(container, key, ct);
            deletedBlobs++;
        }

        var invalidatedCaches = 0;
        if (redis is not null && batchIds.Count > 0)
        {
            var db = redis.GetDatabase();
            foreach (var batchId in batchIds)
            {
                if (await db.KeyDeleteAsync($"analysis:batch:{batchId:D}"))
                    invalidatedCaches++;
            }
        }

        await using var tx = await conn.BeginTransactionAsync(ct);
        var erasedCount = 0;

        async Task<int> ExecAsync(string sql)
        {
            await using var c = conn.CreateCommand();
            c.Transaction = tx;
            c.CommandText = sql;
            c.Parameters.AddWithValue("accountId", accountId);
            return await c.ExecuteNonQueryAsync(ct);
        }

        erasedCount += await ExecAsync("""
            DELETE FROM analysis.report_snapshots r
            USING analysis.analysis_requests a
            WHERE r.analysis_id = a.analysis_id AND a.account_id = @accountId
            """);
        erasedCount += await ExecAsync("DELETE FROM analysis.export_snapshots WHERE requested_by_account_id = @accountId");
        erasedCount += await ExecAsync("""
            DELETE FROM analysis.annotation_refs ann
            USING analysis.analysis_requests a
            WHERE ann.analysis_id = a.analysis_id AND a.account_id = @accountId
            """);
        erasedCount += await ExecAsync("""
            DELETE FROM analysis.analysis_results res
            USING analysis.analysis_requests a
            WHERE res.analysis_id = a.analysis_id AND a.account_id = @accountId
            """);
        erasedCount += await ExecAsync("""
            DELETE FROM analysis.images i
            USING analysis.analysis_requests a
            WHERE i.analysis_id = a.analysis_id AND a.account_id = @accountId
            """);
        erasedCount += await ExecAsync("""
            DELETE FROM analysis.jobs j
            USING analysis.analysis_requests a
            WHERE j.analysis_id = a.analysis_id AND a.account_id = @accountId
            """);
        erasedCount += await ExecAsync("DELETE FROM analysis.analysis_requests WHERE account_id = @accountId");

        await using (var tomb = conn.CreateCommand())
        {
            tomb.Transaction = tx;
            tomb.CommandText = """
                INSERT INTO analysis.privacy_tombstones (account_id, request_id, erased_at)
                VALUES (@accountId, @requestId, now())
                ON CONFLICT (account_id) DO NOTHING
                """;
            tomb.Parameters.AddWithValue("accountId", accountId);
            tomb.Parameters.AddWithValue("requestId", requestId);
            await tomb.ExecuteNonQueryAsync(ct);
        }

        var hasRetainedAudit = false;
        await using (var auditCheck = conn.CreateCommand())
        {
            auditCheck.Transaction = tx;
            auditCheck.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM analysis.audit_logs WHERE actor_account_id = @accountId
                    UNION ALL
                    SELECT 1 FROM analysis.audit_events WHERE payload->>'actorAccountId' = @accountText
                )
                """;
            auditCheck.Parameters.AddWithValue("accountId", accountId);
            auditCheck.Parameters.AddWithValue("accountText", accountId.ToString("D"));
            hasRetainedAudit = (bool)(await auditCheck.ExecuteScalarAsync(ct) ?? false);
        }

        if (audit is not null)
        {
            await AuditStore.AppendAsync(conn, tx, AuditEvent.Create(
                AuditSource.Analysis,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        await tx.CommitAsync(ct);

        var retentionReasons = hasRetainedAudit
            ? new[] { "AUDIT_LOG_RETENTION" }
            : Array.Empty<string>();

        return new AnalysisPrivacyEraseResponse(
            "analysis",
            accountId,
            hasRetainedAudit,
            retentionReasons,
            erasedCount,
            deletedBlobs,
            invalidatedCaches,
            true);
    }
}
