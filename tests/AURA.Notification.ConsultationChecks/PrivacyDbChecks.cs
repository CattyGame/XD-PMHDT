using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AURA.Notification.Api;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace AURA.Notification.ConsultationChecks;

internal static class PrivacyDbChecks
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);
    private static readonly JsonSerializerOptions StrictProfileJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    private sealed record StrictTokenEraseDto(
        [property: JsonRequired] string Service,
        [property: JsonRequired] Guid AccountId,
        [property: JsonRequired] bool Retained,
        [property: JsonRequired] IReadOnlyList<string> RetentionReasons,
        [property: JsonRequired] int ErasedCount,
        [property: JsonRequired] int DeletedBlobs,
        [property: JsonRequired] int InvalidatedTokens,
        [property: JsonRequired] bool TombstoneRecorded);

    public static async Task RunAsync(string connectionString)
    {
        Console.WriteLine("\n--- [TC-W7-M6-03] Notification Privacy SQL, Consultation Redaction & Replay Tombstone Checks ---");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (builder.Host is not ("localhost" or "127.0.0.1") ||
            !(builder.Database?.Contains("test", StringComparison.OrdinalIgnoreCase) == true ||
              builder.Database == "aura_dev" && builder.Port == 55432 && Environment.GetEnvironmentVariable("AURA_TEST_ALLOW_DATABASE") == "aura_dev"))
            throw new InvalidOperationException("Refusing to run notification privacy checks against a non-test database.");

        builder.Options = "-c role=aura_notification_app";
        await using var db = NpgsqlDataSource.Create(builder.ConnectionString);

        var accountA = Guid.NewGuid();
        var doctorB = Guid.NewGuid();
        var firebaseUidA = $"fb-privacy-{accountA:N}";
        var projectId = "aura-dev-97716";
        var deviceId = Guid.NewGuid();
        var convId = Guid.NewGuid();
        var msgId = Guid.NewGuid();
        var inboxId = Guid.NewGuid();

        var keyBytes = RandomNumberGenerator.GetBytes(32);
        var cipherConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Notification:EncryptionKey"] = Convert.ToBase64String(keyBytes),
                ["Notification:EncryptionKeyId"] = "k1"
            })
            .Build();
        var cipher = new TokenCipher(cipherConfig);
        var deviceRepo = new DeviceRegistrationRepository(db, cipher);
        var regOutcome = await deviceRepo.RegisterAsync(projectId, firebaseUidA, deviceId, "fcm-secret-token-value", default);
        if (regOutcome != RegistrationOutcome.Registered)
            throw new InvalidOperationException("Failed to register device fixture.");

        await using (var cmd = db.CreateCommand("""
            INSERT INTO notification.inbox_items (id, account_id, tenant_id, event_id, analysis_id, type, title, is_read, target_path)
            VALUES ($1, $2, $3, $4, $5, 'ANALYSIS_COMPLETED', 'Test title', false, '/analyses/1')
            """))
        {
            cmd.Parameters.AddWithValue(inboxId);
            cmd.Parameters.AddWithValue(accountA);
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = db.CreateCommand("""
            INSERT INTO notification.consultation_conversations (conversation_id, analysis_id, clinic_context_id, tenant_id, patient_id, patient_account_id, doctor_account_id, assignment_id, status)
            VALUES ($1, $2, $3, $4, $5, $6, $7, $8, 'OPEN')
            """))
        {
            cmd.Parameters.AddWithValue(convId);
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(accountA);
            cmd.Parameters.AddWithValue(doctorB);
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = db.CreateCommand("""
            INSERT INTO notification.consultation_messages (message_id, conversation_id, client_message_id, sender_account_id, body_text, payload_fingerprint)
            VALUES ($1, $2, $3, $4, 'Sensitive patient message', repeat('a', 64))
            """))
        {
            cmd.Parameters.AddWithValue(msgId);
            cmd.Parameters.AddWithValue(convId);
            cmd.Parameters.AddWithValue(Guid.NewGuid());
            cmd.Parameters.AddWithValue(accountA);
            await cmd.ExecuteNonQueryAsync();
        }

        await using (var cmd = db.CreateCommand("""
            INSERT INTO notification.consultation_read_cursors (conversation_id, account_id, last_read_message_id)
            VALUES ($1, $2, $3)
            """))
        {
            cmd.Parameters.AddWithValue(convId);
            cmd.Parameters.AddWithValue(accountA);
            cmd.Parameters.AddWithValue(msgId);
            await cmd.ExecuteNonQueryAsync();
        }

        var resolver = new StaticAccountResolver(accountA, firebaseUidA);
        var service = new NotificationPrivacyService(db, resolver);

        // 1. Export queries real columns (created_at, id, body_text)
        var exported = await service.ExportAsync(accountA, Guid.NewGuid(), default);
        var exportJson = JsonSerializer.Serialize(exported, WebJson);
        if (exported.RecordCount != 3 || !exportJson.Contains(deviceId.ToString("D")) || !exportJson.Contains("Sensitive patient message"))
            throw new InvalidOperationException("Notification privacy export failed to return real device/inbox/message records.");

        // 2. Erase executes under aura_notification_app, deletes devices/inbox/cursors, redacts body_text while keeping payload_fingerprint
        var erased = await service.EraseAsync(accountA, Guid.NewGuid(), default);
        var eraseJson = JsonSerializer.Serialize(erased, WebJson);
        var strictParsed = JsonSerializer.Deserialize<StrictTokenEraseDto>(eraseJson, StrictProfileJson)
            ?? throw new InvalidOperationException("Strict contract parse failed.");
        if (!strictParsed.TombstoneRecorded || strictParsed.InvalidatedTokens != 1 || strictParsed.ErasedCount < 3)
            throw new InvalidOperationException($"Unexpected Notification erase counts: tokens={strictParsed.InvalidatedTokens}, erased={strictParsed.ErasedCount}");

        await using (var checkCmd = db.CreateCommand("""
            SELECT m.body_text, m.payload_fingerprint,
                   (SELECT COUNT(*) FROM notification.device_registrations WHERE firebase_uid = $2),
                   (SELECT COUNT(*) FROM notification.inbox_items WHERE account_id = $3),
                   (SELECT COUNT(*) FROM notification.consultation_read_cursors WHERE account_id = $3)
            FROM notification.consultation_messages m
            WHERE m.message_id = $1
            """))
        {
            checkCmd.Parameters.AddWithValue(msgId);
            checkCmd.Parameters.AddWithValue(firebaseUidA);
            checkCmd.Parameters.AddWithValue(accountA);
            await using var r = await checkCmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()
                || r.GetString(0) != "[ERASED]"
                || r.GetString(1) != new string('a', 64)
                || r.GetInt64(2) != 0
                || r.GetInt64(3) != 0
                || r.GetInt64(4) != 0)
                throw new InvalidOperationException("Notification erase did not properly redact body_text or purge devices/inbox/cursors.");
        }

        // 3. Tombstone check blocks event replay resurrection
        var inboxRepo = new NotificationInboxRepository(db, NullLogger<NotificationInboxRepository>.Instance);
        if (!await inboxRepo.IsTombstonedAsync(accountA, default))
            throw new InvalidOperationException("NotificationInboxRepository.IsTombstonedAsync must return true after erase.");

        // 4. Unresolved UID during EraseAsync keeps token deletion pending and marks DEVICE_TOKEN_CLEANUP_PENDING
        var accountUnresolved = Guid.NewGuid();
        var firebaseUidUnresolved = $"fb-restore-{accountUnresolved:N}";
        var otherAccount = Guid.NewGuid();
        var otherUid = $"fb-other-{otherAccount:N}";
        await deviceRepo.RegisterAsync(projectId, firebaseUidUnresolved, Guid.NewGuid(), "fcm-restore-token-1", default);
        await deviceRepo.RegisterAsync(projectId, otherUid, Guid.NewGuid(), "fcm-other-token-keep", default);

        var mutableResolver = new MutableAccountResolver(accountUnresolved, firebaseUidUnresolved) { ReturnNullUid = true };
        var pendingService = new NotificationPrivacyService(db, mutableResolver);
        var pendingReqId = Guid.NewGuid();
        var pendingErase = await pendingService.EraseAsync(accountUnresolved, pendingReqId, default);
        if (!pendingErase.Retained || !pendingErase.RetentionReasons.Contains("DEVICE_TOKEN_CLEANUP_PENDING"))
            throw new InvalidOperationException("Null UID during Notification erase must remain pending with DEVICE_TOKEN_CLEANUP_PENDING.");

        // Resolver outage during ReconcilePendingTokenDeletionsAsync keeps row pending and increments attempts
        mutableResolver.ReturnNullUid = false;
        mutableResolver.ThrowOutage = true;
        var outageReconcile = await pendingService.ReconcilePendingTokenDeletionsAsync(default);
        if (outageReconcile.PendingAccounts != 1 || outageReconcile.CompletedAccounts != 0)
            throw new InvalidOperationException("Resolver outage must keep pending device token deletion unresolved.");

        // Recovery: resolver succeeds -> device token is deleted, pending count becomes 0, idempotent re-run is a no-op, other account preserved
        mutableResolver.ThrowOutage = false;
        var resolvedReconcile = await pendingService.ReconcilePendingTokenDeletionsAsync(default);
        if (resolvedReconcile.DeletedTokens != 1 || resolvedReconcile.CompletedAccounts != 1 || resolvedReconcile.PendingAccounts != 0)
            throw new InvalidOperationException($"Expected 1 token deleted and 0 pending, got deleted={resolvedReconcile.DeletedTokens}, pending={resolvedReconcile.PendingAccounts}.");

        var secondReconcile = await pendingService.ReconcilePendingTokenDeletionsAsync(default);
        if (secondReconcile.DeletedTokens != 0 || secondReconcile.CompletedAccounts != 0 || secondReconcile.PendingAccounts != 0)
            throw new InvalidOperationException("ReconcilePendingTokenDeletionsAsync must be idempotent on re-run.");

        await using (var tokenCheck = db.CreateCommand("""
            SELECT
                (SELECT COUNT(*) FROM notification.device_registrations WHERE firebase_uid = $1),
                (SELECT COUNT(*) FROM notification.device_registrations WHERE firebase_uid = $2),
                (SELECT completed_at IS NOT NULL FROM notification.privacy_token_deletions WHERE account_id = $3)
            """))
        {
            tokenCheck.Parameters.AddWithValue(firebaseUidUnresolved);
            tokenCheck.Parameters.AddWithValue(otherUid);
            tokenCheck.Parameters.AddWithValue(accountUnresolved);
            await using var tr = await tokenCheck.ExecuteReaderAsync();
            if (!await tr.ReadAsync() || tr.GetInt64(0) != 0 || tr.GetInt64(1) != 1 || !tr.GetBoolean(2))
                throw new InvalidOperationException("Post-restore token cleanup did not delete target tokens cleanly or touched another account.");
        }

        Console.WriteLine("PASS: TC-W7-M6-03 Notification privacy SQL, consultation body_text redaction, pending token reconcile, and tombstone checks passed.");
    }

    private sealed class MutableAccountResolver(Guid accountId, string firebaseUid) : IAccountResolver
    {
        public bool ReturnNullUid { get; set; }
        public bool ThrowOutage { get; set; }

        public Task<Guid?> ResolveAccountIdAsync(string uid, CancellationToken ct) =>
            Task.FromResult<Guid?>(uid == firebaseUid ? accountId : null);

        public Task<string?> ResolveFirebaseUidAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<string?>(id == accountId ? firebaseUid : null);

        public Task<string?> ResolveFirebaseUidForPrivacyAsync(Guid id, CancellationToken ct)
        {
            if (ThrowOutage) throw new HttpRequestException("Simulated Identity directory outage");
            if (ReturnNullUid) return Task.FromResult<string?>(null);
            return Task.FromResult<string?>(id == accountId ? firebaseUid : null);
        }
    }

    private sealed class StaticAccountResolver(Guid accountId, string firebaseUid) : IAccountResolver
    {
        public Task<Guid?> ResolveAccountIdAsync(string uid, CancellationToken ct) =>
            Task.FromResult<Guid?>(uid == firebaseUid ? accountId : null);

        public Task<string?> ResolveFirebaseUidAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<string?>(id == accountId ? firebaseUid : null);

        public Task<string?> ResolveFirebaseUidForPrivacyAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<string?>(id == accountId ? firebaseUid : null);
    }
}
