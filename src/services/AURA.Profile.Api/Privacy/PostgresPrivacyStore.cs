using System.Text.Json;
using AURA.Common.Audit;
using Npgsql;

namespace AURA.Profile.Api.Privacy;

public sealed class PostgresPrivacyStore(NpgsqlDataSource dataSource, IAuditWriter? audit = null) : IPrivacyStore
{
    public async Task<CreatePrivacyRequestOutcome> CreateRequestAsync(
        Guid accountId,
        string kind,
        string reason,
        string? idempotencyKey,
        string payloadSha256,
        CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        bool profileExists;
        await using (var checkProfile = conn.CreateCommand())
        {
            checkProfile.Transaction = tx;
            checkProfile.CommandText = "SELECT EXISTS(SELECT 1 FROM profile.profiles WHERE account_id = @accountId)";
            checkProfile.Parameters.AddWithValue("accountId", accountId);
            profileExists = (bool)(await checkProfile.ExecuteScalarAsync(ct) ?? false);
        }

        if (!profileExists)
        {
            return new CreatePrivacyRequestOutcome(
                false,
                404,
                "ERR_PROFILE_NOT_FOUND",
                "Không tìm thấy hồ sơ cá nhân tương ứng.",
                null);
        }

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            await using var idemCmd = conn.CreateCommand();
            idemCmd.Transaction = tx;
            idemCmd.CommandText = """
                SELECT request_id, status, retention_reasons, payload_sha256
                FROM profile.privacy_requests
                WHERE account_id = @accountId AND kind = @kind AND idempotency_key = @key
                LIMIT 1
                """;
            idemCmd.Parameters.AddWithValue("accountId", accountId);
            idemCmd.Parameters.AddWithValue("kind", kind);
            idemCmd.Parameters.AddWithValue("key", idempotencyKey);
            await using var reader = await idemCmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                var existingId = reader.GetGuid(0);
                var existingStatus = reader.GetString(1);
                var reasonsJson = reader.GetString(2);
                var existingHash = reader.IsDBNull(3) ? null : reader.GetString(3);
                if (!string.Equals(existingHash, payloadSha256, StringComparison.Ordinal))
                {
                    return new CreatePrivacyRequestOutcome(
                        false,
                        409,
                        "ERR_IDEMPOTENCY_CONFLICT",
                        "Idempotency-Key đã được sử dụng với payload khác.",
                        null);
                }

                var reasons = JsonSerializer.Deserialize<string[]>(reasonsJson) ?? Array.Empty<string>();
                return new CreatePrivacyRequestOutcome(
                    true,
                    202,
                    string.Empty,
                    string.Empty,
                    new PrivacyReceipt(existingId, existingStatus, reasons, $"/api/v1/privacy/requests/{existingId:D}"));
            }
        }

        var requestId = Guid.NewGuid();
        await using (var insert = conn.CreateCommand())
        {
            insert.Transaction = tx;
            insert.CommandText = """
                INSERT INTO profile.privacy_requests (
                    request_id, account_id, kind, reason, status, retention_reasons, idempotency_key, payload_sha256
                )
                VALUES (@requestId, @accountId, @kind, @reason, 'PENDING', '[]'::jsonb, @key, @hash)
                """;
            insert.Parameters.AddWithValue("requestId", requestId);
            insert.Parameters.AddWithValue("accountId", accountId);
            insert.Parameters.AddWithValue("kind", kind);
            insert.Parameters.AddWithValue("reason", reason);
            insert.Parameters.AddWithValue("key", (object?)idempotencyKey ?? DBNull.Value);
            insert.Parameters.AddWithValue("hash", payloadSha256);
            await insert.ExecuteNonQueryAsync(ct);
        }

        if (audit is not null)
        {
            await AuditStore.AppendAsync(conn, tx, AuditEvent.Create(
                AuditSource.Profile,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        await tx.CommitAsync(ct);

        return new CreatePrivacyRequestOutcome(
            true,
            202,
            string.Empty,
            string.Empty,
            new PrivacyReceipt(requestId, "PENDING", Array.Empty<string>(), $"/api/v1/privacy/requests/{requestId:D}"));
    }

    public async Task<PrivacyRequestRecord?> GetRequestForOwnerAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT request_id, account_id, kind, reason, status, retention_reasons::text,
                   export_bundle::text, idempotency_key, payload_sha256, created_at, updated_at, completed_at
            FROM profile.privacy_requests
            WHERE request_id = @requestId AND account_id = @accountId
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("accountId", accountId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return ReadRecord(reader);
    }

    public async Task<PrivacyRequestRecord?> ClaimNextPendingAsync(CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            WITH next_req AS (
                SELECT request_id
                FROM profile.privacy_requests
                WHERE status = 'PENDING'
                ORDER BY created_at ASC, request_id ASC
                LIMIT 1
                FOR UPDATE SKIP LOCKED
            )
            UPDATE profile.privacy_requests pr
            SET status = 'PROCESSING', updated_at = now()
            FROM next_req
            WHERE pr.request_id = next_req.request_id
            RETURNING pr.request_id, pr.account_id, pr.kind, pr.reason, pr.status, pr.retention_reasons::text,
                      pr.export_bundle::text, pr.idempotency_key, pr.payload_sha256, pr.created_at, pr.updated_at, pr.completed_at
            """;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return ReadRecord(reader);
    }

    public async Task CompleteRequestAsync(
        Guid requestId,
        string status,
        IReadOnlyList<string> retentionReasons,
        string? exportBundleJson,
        CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE profile.privacy_requests
            SET status = @status,
                retention_reasons = @reasons::jsonb,
                export_bundle = @bundle::jsonb,
                updated_at = now(),
                completed_at = now()
            WHERE request_id = @requestId
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("status", status);
        cmd.Parameters.AddWithValue("reasons", JsonSerializer.Serialize(retentionReasons));
        cmd.Parameters.AddWithValue("bundle", (object?)exportBundleJson ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<ProfileSelfExportData> ExportLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);

        object? profileObj = null;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT account_id, display_name, email, phone, profile_version, updated_at
                FROM profile.profiles
                WHERE account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                profileObj = new
                {
                    accountId = r.GetGuid(0),
                    displayName = r.IsDBNull(1) ? null : r.GetString(1),
                    email = r.IsDBNull(2) ? null : r.GetString(2),
                    phone = r.IsDBNull(3) ? null : r.GetString(3),
                    profileVersion = r.GetInt32(4),
                    updatedAt = r.GetFieldValue<DateTimeOffset>(5)
                };
            }
        }

        var patients = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT patient_id, tenant_id, full_name
                FROM profile.patients
                WHERE owner_principal_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                patients.Add(new
                {
                    patientId = r.GetGuid(0),
                    tenantId = r.GetGuid(1),
                    fullName = r.IsDBNull(2) ? null : r.GetString(2)
                });
            }
        }

        var memberships = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT membership_id, clinic_id, role, status
                FROM profile.memberships
                WHERE account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                memberships.Add(new
                {
                    membershipId = r.GetGuid(0),
                    clinicId = r.GetGuid(1),
                    role = r.GetString(2),
                    status = r.GetString(3)
                });
            }
        }

        var grants = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT grant_id, patient_id, device_id, status, expires_at
                FROM profile.camera_grants
                WHERE account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                grants.Add(new
                {
                    grantId = r.GetGuid(0),
                    patientId = r.GetGuid(1),
                    deviceId = r.GetString(2),
                    status = r.GetString(3),
                    expiresAt = r.GetFieldValue<DateTimeOffset>(4)
                });
            }
        }

        var assignments = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT assignment_id, clinic_id, patient_id, analysis_id, status
                FROM profile.doctor_assignments
                WHERE doctor_account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                assignments.Add(new
                {
                    assignmentId = r.GetGuid(0),
                    clinicId = r.GetGuid(1),
                    patientId = r.GetGuid(2),
                    analysisId = r.IsDBNull(3) ? (Guid?)null : r.GetGuid(3),
                    status = r.GetString(4)
                });
            }
        }

        return new ProfileSelfExportData(accountId, profileObj, patients, memberships, grants, assignments);
    }

    public async Task<LocalProfileEraseOutcome> EraseLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        var revokedGrantIds = new List<Guid>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.camera_grants
                SET status = 'REVOKED', revoked_at = now()
                WHERE account_id = @accountId AND status <> 'REVOKED'
                RETURNING grant_id
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                revokedGrantIds.Add(reader.GetGuid(0));
        }

        int revokedMemberships;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.memberships
                SET status = 'REVOKED'
                WHERE account_id = @accountId AND status <> 'REVOKED'
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            revokedMemberships = await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.profiles
                SET display_name = 'ERASED_USER',
                    phone = NULL,
                    email = NULL,
                    profile_version = profile_version + 1,
                    updated_at = now()
                WHERE account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await InsertTombstoneAsync(conn, tx, accountId, "ACCOUNT", accountId, requestId, "PRIVACY_ERASE", ct);
        foreach (var grantId in revokedGrantIds)
        {
            await InsertTombstoneAsync(conn, tx, accountId, "CAMERA_GRANT", grantId, requestId, "PRIVACY_ERASE", ct);
        }

        bool hasRetainedAudit;
        await using (var auditCheck = conn.CreateCommand())
        {
            auditCheck.Transaction = tx;
            auditCheck.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM profile.audit_events WHERE payload->>'actorAccountId' = @accountText
                )
                """;
            auditCheck.Parameters.AddWithValue("accountText", accountId.ToString("D"));
            hasRetainedAudit = (bool)(await auditCheck.ExecuteScalarAsync(ct) ?? false);
        }

        if (audit is not null)
        {
            await AuditStore.AppendAsync(conn, tx, AuditEvent.Create(
                AuditSource.Profile,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        await tx.CommitAsync(ct);
        return new LocalProfileEraseOutcome(revokedGrantIds.Count, revokedMemberships, hasRetainedAudit, true);
    }

    public async Task<bool> IsTombstonedAsync(string subjectKind, Guid subjectId, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT EXISTS (
                SELECT 1 FROM profile.privacy_tombstones
                WHERE subject_kind = @kind AND subject_id = @id
            )
            """;
        cmd.Parameters.AddWithValue("kind", subjectKind);
        cmd.Parameters.AddWithValue("id", subjectId);
        return (bool)(await cmd.ExecuteScalarAsync(ct) ?? false);
    }

    private static async Task InsertTombstoneAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        Guid accountId,
        string subjectKind,
        Guid subjectId,
        Guid requestId,
        string reason,
        CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO profile.privacy_tombstones (tombstone_id, account_id, subject_kind, subject_id, request_id, reason)
            VALUES (@tombstoneId, @accountId, @kind, @subjectId, @requestId, @reason)
            ON CONFLICT (subject_kind, subject_id) DO NOTHING
            """;
        cmd.Parameters.AddWithValue("tombstoneId", Guid.NewGuid());
        cmd.Parameters.AddWithValue("accountId", accountId);
        cmd.Parameters.AddWithValue("kind", subjectKind);
        cmd.Parameters.AddWithValue("subjectId", subjectId);
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("reason", reason);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static PrivacyRequestRecord ReadRecord(NpgsqlDataReader reader)
    {
        var reasons = JsonSerializer.Deserialize<string[]>(reader.GetString(5)) ?? Array.Empty<string>();
        return new PrivacyRequestRecord(
            reader.GetGuid(0),
            reader.GetGuid(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reasons,
            reader.IsDBNull(6) ? null : reader.GetString(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.IsDBNull(8) ? null : reader.GetString(8),
            reader.GetFieldValue<DateTimeOffset>(9),
            reader.GetFieldValue<DateTimeOffset>(10),
            reader.IsDBNull(11) ? null : reader.GetFieldValue<DateTimeOffset>(11));
    }
}
