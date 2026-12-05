using AURA.Analysis.Api.Upload;
using AURA.Common.Audit;
using AURA.Common.Cache;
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

public sealed record AnalysisPrivacyReconcileResult(
    int DeletedBlobs,
    int PendingBlobs,
    int InvalidatedCaches,
    int PendingCaches);

public interface IAnalysisPrivacyService
{
    Task<AnalysisPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<AnalysisPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<AnalysisPrivacyReconcileResult> ReconcilePendingAsync(CancellationToken ct = default);
}

public sealed class AnalysisPrivacyService(
    NpgsqlDataSource dataSource,
    IPrivateFileStorage storage,
    StorageOptions? storageOptions = null,
    IConnectionMultiplexer? redis = null,
    IAuditWriter? audit = null) : IAnalysisPrivacyService
{
    private const int AnalysisExportLimit = 500;
    private const int ExportSnapshotLimit = 200;

    private readonly StorageOptions _storageOptions = storageOptions ?? new StorageOptions();

    public async Task<AnalysisPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("accountId", "Valid accountId and requestId are required."));

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        var retentionReasons = new HashSet<string>(StringComparer.Ordinal);

        var analyses = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT i.id, i.analysis_request_id, i.batch_id, i.tenant_id, r.patient_id,
                       i.processing_status, i.review_status, i.created_at, i.updated_at
                FROM analysis.images i
                JOIN analysis.analysis_requests r
                  ON r.tenant_id = i.tenant_id AND r.id = i.analysis_request_id
                WHERE r.owner_id = @accountId
                  AND r.clinic_context_id IS NULL
                ORDER BY i.created_at DESC, i.id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", AnalysisExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (analyses.Count == AnalysisExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                analyses.Add(new
                {
                    analysisId = reader.GetGuid(0),
                    requestId = reader.GetGuid(1),
                    batchId = reader.IsDBNull(2) ? (Guid?)null : reader.GetGuid(2),
                    tenantId = reader.GetGuid(3),
                    patientId = reader.GetGuid(4),
                    processingStatus = reader.GetString(5),
                    reviewStatus = reader.GetString(6),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(7),
                    updatedAt = reader.GetFieldValue<DateTimeOffset>(8)
                });
            }
        }

        var reports = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT rs.id, rs.batch_id, rs.analysis_id, rs.format, rs.created_at, rs.expires_at
                FROM analysis.report_snapshots rs
                LEFT JOIN analysis.batches b
                  ON b.tenant_id = rs.tenant_id AND b.id = rs.batch_id
                WHERE rs.clinic_id IS NULL
                  AND (rs.requester_id = @accountId OR b.owner_id = @accountId)
                ORDER BY rs.created_at DESC, rs.id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", AnalysisExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (reports.Count == AnalysisExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                reports.Add(new
                {
                    reportId = reader.GetGuid(0),
                    batchId = reader.GetGuid(1),
                    analysisId = reader.IsDBNull(2) ? (Guid?)null : reader.GetGuid(2),
                    format = reader.GetString(3),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(4),
                    expiresAt = reader.GetFieldValue<DateTimeOffset>(5)
                });
            }
        }

        var exports = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT id, clinic_id, kind, format, created_at, expires_at
                FROM analysis.export_snapshots
                WHERE actor_id = @accountId
                ORDER BY created_at DESC, id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportSnapshotLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (exports.Count == ExportSnapshotLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                exports.Add(new
                {
                    exportId = reader.GetGuid(0),
                    clinicId = reader.GetGuid(1),
                    kind = reader.GetString(2),
                    format = reader.GetString(3),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(4),
                    expiresAt = reader.GetFieldValue<DateTimeOffset>(5)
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
            retentionReasons.OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    public async Task<AnalysisPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("accountId", "Valid accountId and requestId are required."));

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var batchIds = new HashSet<Guid>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                SELECT id FROM analysis.batches
                WHERE owner_id = @accountId AND clinic_id IS NULL
                UNION
                SELECT id FROM analysis.analysis_requests
                WHERE owner_id = @accountId AND clinic_context_id IS NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                batchIds.Add(reader.GetGuid(0));
            }
        }

        int erasedCount;
        bool hasRetainedAudit;
        bool hasRetainedOther;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                SELECT erased_count, has_retained_audit, has_retained_clinic_or_recovery
                FROM analysis.erase_personal_account_data(
                    @accountId,
                    @requestId,
                    @originalsContainer,
                    @annotationsContainer,
                    @reportsContainer
                )
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("requestId", requestId);
            cmd.Parameters.AddWithValue("originalsContainer", _storageOptions.OriginalContainer);
            cmd.Parameters.AddWithValue("annotationsContainer", _storageOptions.AnnotationContainer);
            cmd.Parameters.AddWithValue("reportsContainer", _storageOptions.ReportContainer);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
                throw new InvalidOperationException("Analysis privacy purge procedure returned no result.");
            erasedCount = reader.GetInt32(0);
            hasRetainedAudit = reader.GetBoolean(1);
            hasRetainedOther = reader.GetBoolean(2);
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

        // Commit tombstone + deletion outbox + DB purge BEFORE deleting physical blobs so active metadata never points at missing bytes.
        await tx.CommitAsync(ct);

        var (deletedBlobs, _) = await DrainBlobDeletionsAsync(conn, requestId, throwOnFailure: true, ct);
        var (invalidatedCaches, _) = await DrainCacheInvalidationsAsync(conn, requestId, ct);
        if (redis is not null && batchIds.Count > 0)
        {
            var db = redis.GetDatabase();
            foreach (var batchId in batchIds)
            {
                if (await DeleteBatchCachesAsync(db, batchId) > 0)
                    invalidatedCaches++;
            }
        }

        var reasons = new List<string>();
        if (hasRetainedAudit) reasons.Add("AUDIT_LOG_RETENTION");
        if (hasRetainedOther) reasons.Add("CLINIC_OR_RECOVERY_RETENTION");

        return new AnalysisPrivacyEraseResponse(
            "analysis",
            accountId,
            reasons.Count > 0,
            reasons,
            erasedCount,
            deletedBlobs,
            invalidatedCaches,
            true);
    }

    public async Task<AnalysisPrivacyReconcileResult> ReconcilePendingAsync(CancellationToken ct = default)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        var (deletedBlobs, pendingBlobs) = await DrainBlobDeletionsAsync(conn, requestId: null, throwOnFailure: false, ct);
        var (invalidatedCaches, pendingCaches) = await DrainCacheInvalidationsAsync(conn, requestId: null, ct);
        return new AnalysisPrivacyReconcileResult(deletedBlobs, pendingBlobs, invalidatedCaches, pendingCaches);
    }

    private async Task<(int Deleted, int Pending)> DrainBlobDeletionsAsync(
        NpgsqlConnection conn,
        Guid? requestId,
        bool throwOnFailure,
        CancellationToken ct)
    {
        var pendingBlobs = new List<(Guid Id, string Container, string ObjectKey)>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT id, container, object_key
                FROM analysis.privacy_blob_deletions
                WHERE deleted_at IS NULL
                  AND (@requestId IS NULL OR request_id = @requestId)
                ORDER BY created_at ASC, id ASC
                """;
            cmd.Parameters.Add("requestId", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)requestId ?? DBNull.Value;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                pendingBlobs.Add((reader.GetGuid(0), reader.GetString(1), reader.GetString(2)));
            }
        }

        var deleted = 0;
        var remaining = 0;
        foreach (var (blobId, container, key) in pendingBlobs)
        {
            try
            {
                await storage.DeleteAsync(container, key, ct);
                await using var mark = conn.CreateCommand();
                mark.CommandText = """
                    UPDATE analysis.privacy_blob_deletions
                    SET deleted_at = now(), attempts = attempts + 1, last_error = NULL
                    WHERE id = @id
                    """;
                mark.Parameters.AddWithValue("id", blobId);
                await mark.ExecuteNonQueryAsync(ct);
                deleted++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                await using var fail = conn.CreateCommand();
                fail.CommandText = """
                    UPDATE analysis.privacy_blob_deletions
                    SET attempts = attempts + 1, last_error = @err
                    WHERE id = @id
                    """;
                fail.Parameters.AddWithValue("id", blobId);
                fail.Parameters.AddWithValue("err", ex.GetType().Name);
                await fail.ExecuteNonQueryAsync(CancellationToken.None);
                remaining++;
                if (throwOnFailure)
                    throw;
            }
        }

        return (deleted, remaining);
    }

    private async Task<(int Invalidated, int Pending)> DrainCacheInvalidationsAsync(
        NpgsqlConnection conn,
        Guid? requestId,
        CancellationToken ct)
    {
        var pendingCaches = new List<(Guid RequestId, Guid BatchId)>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT request_id, batch_id
                FROM analysis.privacy_cache_invalidations
                WHERE invalidated_at IS NULL
                  AND (@requestId IS NULL OR request_id = @requestId)
                ORDER BY created_at ASC, request_id ASC, batch_id ASC
                """;
            cmd.Parameters.Add("requestId", NpgsqlTypes.NpgsqlDbType.Uuid).Value = (object?)requestId ?? DBNull.Value;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                pendingCaches.Add((reader.GetGuid(0), reader.GetGuid(1)));
            }
        }

        if (pendingCaches.Count == 0)
            return (0, 0);

        if (redis is null)
            return (0, pendingCaches.Count);

        var db = redis.GetDatabase();
        var invalidated = 0;
        var remaining = 0;
        foreach (var (reqId, batchId) in pendingCaches)
        {
            try
            {
                if (await DeleteBatchCachesAsync(db, batchId) > 0)
                    invalidated++;

                await using var mark = conn.CreateCommand();
                mark.CommandText = """
                    UPDATE analysis.privacy_cache_invalidations
                    SET invalidated_at = now(), attempts = attempts + 1, last_error = NULL
                    WHERE request_id = @requestId AND batch_id = @batchId
                    """;
                mark.Parameters.AddWithValue("requestId", reqId);
                mark.Parameters.AddWithValue("batchId", batchId);
                await mark.ExecuteNonQueryAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                await using var fail = conn.CreateCommand();
                fail.CommandText = """
                    UPDATE analysis.privacy_cache_invalidations
                    SET attempts = attempts + 1, last_error = @err
                    WHERE request_id = @requestId AND batch_id = @batchId
                    """;
                fail.Parameters.AddWithValue("requestId", reqId);
                fail.Parameters.AddWithValue("batchId", batchId);
                fail.Parameters.AddWithValue("err", ex.GetType().Name);
                await fail.ExecuteNonQueryAsync(CancellationToken.None);
                remaining++;
            }
        }

        return (invalidated, remaining);
    }

    private static Task<long> DeleteBatchCachesAsync(IDatabase db, Guid batchId) => db.KeyDeleteAsync([
        AuraCacheNamespaces.BuildKey(AuraCacheNamespaces.AnalysisBatch, batchId.ToString("D")),
        BatchRedisProgressService.GetKey(batchId),
        BatchRedisProgressService.CompletedImagesKey(batchId)
    ]);
}

public sealed class AnalysisPrivacyDrainWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<AnalysisPrivacyDrainWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var privacy = scope.ServiceProvider.GetRequiredService<IAnalysisPrivacyService>();
                var result = await privacy.ReconcilePendingAsync(stoppingToken);
                if (result.PendingBlobs == 0 && result.PendingCaches == 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
                else
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning("AnalysisPrivacyDrainWorker iteration failed: {ErrorType}", ex.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
