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
                SELECT request_id, status, retention_reasons::text, payload_sha256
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
                    request_id, account_id, kind, reason, status, retention_reasons, idempotency_key, payload_sha256, owner_progress, next_attempt_at
                )
                VALUES (@requestId, @accountId, @kind, @reason, 'PENDING', '[]'::jsonb, @key, @hash, '{}'::jsonb, now())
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
                   export_bundle::text, idempotency_key, payload_sha256, created_at, updated_at, completed_at,
                   lease_id, attempts, owner_progress::text, last_error_code, export_expires_at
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
                WHERE (status = 'PENDING' AND next_attempt_at <= now())
                   OR (status = 'PROCESSING' AND (lease_until IS NULL OR lease_until <= now()))
                ORDER BY next_attempt_at ASC, created_at ASC, request_id ASC
                LIMIT 1
                FOR UPDATE SKIP LOCKED
            )
            UPDATE profile.privacy_requests pr
            SET status = 'PROCESSING',
                lease_id = gen_random_uuid(),
                lease_until = now() + interval '45 seconds',
                attempts = pr.attempts + 1,
                updated_at = now()
            FROM next_req
            WHERE pr.request_id = next_req.request_id
            RETURNING pr.request_id, pr.account_id, pr.kind, pr.reason, pr.status, pr.retention_reasons::text,
                      pr.export_bundle::text, pr.idempotency_key, pr.payload_sha256, pr.created_at, pr.updated_at, pr.completed_at,
                      pr.lease_id, pr.attempts, pr.owner_progress::text, pr.last_error_code, pr.export_expires_at
            """;
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;
        return ReadRecord(reader);
    }

    public async Task SaveOwnerProgressAsync(Guid requestId, Guid leaseId, string ownerProgressJson, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE profile.privacy_requests
            SET owner_progress = @progress::jsonb,
                lease_until = now() + interval '45 seconds',
                updated_at = now()
            WHERE request_id = @requestId AND lease_id = @leaseId AND status = 'PROCESSING'
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("leaseId", leaseId);
        cmd.Parameters.AddWithValue("progress", ownerProgressJson);
        if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            throw new InvalidOperationException($"Lost lease while updating progress for privacy request {requestId}.");
    }

    public async Task ScheduleRetryAsync(Guid requestId, Guid leaseId, int attempts, string errorCode, CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(Math.Min(300, Math.Pow(2, Math.Clamp(attempts, 1, 8))));
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE profile.privacy_requests
            SET status = 'PROCESSING',
                lease_id = NULL,
                lease_until = NULL,
                next_attempt_at = now() + @delay,
                last_error_code = @errorCode,
                updated_at = now()
            WHERE request_id = @requestId AND lease_id = @leaseId AND status = 'PROCESSING'
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("leaseId", leaseId);
        cmd.Parameters.AddWithValue("delay", delay);
        cmd.Parameters.AddWithValue("errorCode", errorCode.Length > 64 ? errorCode[..64] : errorCode);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task ReleaseLeaseAsync(Guid requestId, Guid leaseId, CancellationToken ct)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE profile.privacy_requests
            SET lease_id = NULL,
                lease_until = NULL,
                next_attempt_at = now(),
                updated_at = now()
            WHERE request_id = @requestId AND lease_id = @leaseId AND status = 'PROCESSING'
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("leaseId", leaseId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task CompleteRequestAsync(
        Guid requestId,
        Guid? leaseId,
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
                export_expires_at = CASE WHEN @bundle::text IS NOT NULL THEN now() + interval '7 days' ELSE NULL END,
                lease_id = NULL,
                lease_until = NULL,
                updated_at = now(),
                completed_at = now()
            WHERE request_id = @requestId
              AND (@leaseId::uuid IS NULL OR lease_id = @leaseId)
            """;
        cmd.Parameters.AddWithValue("requestId", requestId);
        cmd.Parameters.AddWithValue("leaseId", (object?)leaseId ?? DBNull.Value);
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
                SELECT patient_id, tenant_id, patient_type, owner_principal_id, full_name, status,
                       date_of_birth, gender, medical_history::text
                FROM profile.patients
                WHERE owner_principal_id = @accountId OR linked_account_id = @accountId
                ORDER BY created_at DESC, patient_id ASC
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                patients.Add(new
                {
                    patientId = r.GetGuid(0),
                    tenantId = r.GetGuid(1),
                    patientType = r.GetString(2),
                    ownerPrincipalId = r.GetGuid(3),
                    fullName = r.IsDBNull(4) ? null : r.GetString(4),
                    status = r.GetString(5),
                    dateOfBirth = r.IsDBNull(6) ? (DateOnly?)null : r.GetFieldValue<DateOnly>(6),
                    gender = r.IsDBNull(7) ? null : r.GetString(7),
                    medicalHistory = r.IsDBNull(8) ? (System.Text.Json.JsonElement?)null : System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(r.GetString(8))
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
                ORDER BY created_at DESC, membership_id ASC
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
                SELECT g.grant_id, g.patient_id, g.device_id, g.status, g.expires_at
                FROM profile.camera_grants g
                JOIN profile.patients p ON p.patient_id = g.patient_id AND p.tenant_id = g.tenant_id
                JOIN profile.tenants t ON t.tenant_id = g.tenant_id
                WHERE t.tenant_kind = 'PERSONAL'
                  AND (g.actor_account_id = @accountId OR p.owner_principal_id = @accountId)
                ORDER BY g.created_at DESC, g.grant_id ASC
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
                ORDER BY created_at DESC, assignment_id ASC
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

        // Serialize self-service edits with erasure before touching either patient or profile PHI.
        await using (var profileLock = new NpgsqlCommand("SELECT account_id FROM profile.profiles WHERE account_id=@accountId FOR UPDATE", conn, tx))
        {
            profileLock.Parameters.AddWithValue("accountId", accountId);
            await profileLock.ExecuteScalarAsync(ct);
        }

        // Record durable account tombstone first inside the transaction.
        await InsertTombstoneAsync(conn, tx, accountId, "ACCOUNT", accountId, requestId, "PRIVACY_ERASE", ct);

        // Revoke only PERSONAL camera grants owned by or bound to this self account; never revoke clinic cameras.
        var revokedGrantIds = new List<Guid>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.camera_grants g
                SET status = 'REVOKED', updated_at = now()
                FROM profile.patients p
                JOIN profile.tenants t ON t.tenant_id = p.tenant_id
                WHERE g.patient_id = p.patient_id
                  AND g.tenant_id = p.tenant_id
                  AND t.tenant_kind = 'PERSONAL'
                  AND (g.actor_account_id = @accountId OR p.owner_principal_id = @accountId)
                  AND g.status <> 'REVOKED'
                RETURNING g.grant_id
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
                SET status = 'REVOKED',
                    invited_email = NULL,
                    updated_at = now()
                WHERE account_id = @accountId AND status <> 'REVOKED'
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            revokedMemberships = await cmd.ExecuteNonQueryAsync(ct);
        }

        int revokedAssignments;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.doctor_assignments
                SET status = 'REVOKED',
                    revoked_at = now(),
                    updated_at = now()
                WHERE doctor_account_id = @accountId AND status = 'ACTIVE'
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            revokedAssignments = await cmd.ExecuteNonQueryAsync(ct);
        }

        // Erase personal patient PHI and tombstone personal patient records.
        var erasedPersonalPatientIds = new List<Guid>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.patients
                SET full_name = 'ERASED_USER',
                    date_of_birth = NULL,
                    gender = NULL,
                    phone = NULL,
                    health_insurance_number = NULL,
                    medical_history = NULL,
                    status = 'ERASED',
                    updated_at = now()
                WHERE owner_principal_id = @accountId AND status <> 'ERASED'
                RETURNING patient_id
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                erasedPersonalPatientIds.Add(reader.GetGuid(0));
        }

        // Unlink from clinic-managed patient records without deleting clinic-owned clinical records.
        int unlinkedClinicPatients;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.patients
                SET linked_account_id = NULL,
                    updated_at = now()
                WHERE linked_account_id = @accountId
                  AND owner_principal_id <> @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            unlinkedClinicPatients = await cmd.ExecuteNonQueryAsync(ct);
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

        // Clear any previously cached export bundles for this account so old PHI snapshots are purged.
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE profile.privacy_requests
                SET export_bundle = NULL,
                    export_expires_at = now(),
                    updated_at = now()
                WHERE account_id = @accountId
                  AND kind = 'ACCESS_EXPORT'
                  AND export_bundle IS NOT NULL
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        foreach (var grantId in revokedGrantIds)
        {
            await InsertTombstoneAsync(conn, tx, accountId, "CAMERA_GRANT", grantId, requestId, "PRIVACY_ERASE", ct);
        }
        foreach (var patientId in erasedPersonalPatientIds)
        {
            await InsertTombstoneAsync(conn, tx, accountId, "PATIENT", patientId, requestId, "PRIVACY_ERASE", ct);
        }

        bool hasRetainedAudit;
        await using (var auditCheck = conn.CreateCommand())
        {
            auditCheck.Transaction = tx;
            auditCheck.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM profile.audit_events WHERE payload->>'actorAccountId' = @accountText
                    UNION ALL
                    SELECT 1 FROM profile.clinic_lifecycle_audit_events WHERE actor_account_id = @accountId
                )
                """;
            auditCheck.Parameters.AddWithValue("accountId", accountId);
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
        return new LocalProfileEraseOutcome(
            revokedGrantIds.Count,
            revokedMemberships,
            hasRetainedAudit,
            true,
            revokedAssignments,
            erasedPersonalPatientIds.Count,
            unlinkedClinicPatients > 0);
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
            reader.IsDBNull(11) ? null : reader.GetFieldValue<DateTimeOffset>(11),
            reader.IsDBNull(12) ? null : reader.GetGuid(12),
            reader.GetInt32(13),
            reader.IsDBNull(14) ? "{}" : reader.GetString(14),
            reader.IsDBNull(15) ? null : reader.GetString(15),
            reader.IsDBNull(16) ? null : reader.GetFieldValue<DateTimeOffset>(16));
    }
}
