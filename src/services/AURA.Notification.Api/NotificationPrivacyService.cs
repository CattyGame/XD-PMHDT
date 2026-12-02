using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AURA.Common.Audit;
using Npgsql;

namespace AURA.Notification.Api;

public sealed record NotificationPrivacyCommandRequest(Guid AccountId, Guid RequestId);

public sealed record NotificationPrivacyExportResponse(
    string Service,
    Guid AccountId,
    int RecordCount,
    object Data,
    IReadOnlyList<string> RetentionReasons);

public sealed record NotificationPrivacyEraseResponse(
    string Service,
    Guid AccountId,
    bool Retained,
    IReadOnlyList<string> RetentionReasons,
    int ErasedCount,
    int DeletedBlobs,
    int InvalidatedTokens,
    bool TombstoneRecorded);

public sealed record NotificationTokenReconcileResult(
    int DeletedTokens,
    int CompletedAccounts,
    int PendingAccounts);

public interface INotificationPrivacyService
{
    Task<NotificationPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<NotificationPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<NotificationTokenReconcileResult> ReconcilePendingTokenDeletionsAsync(CancellationToken ct = default);
}

public sealed class NotificationServiceTokenValidator(
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory)
{
    private readonly string _issuer = configuration["ServiceAuth:Issuer"] ?? "aura-identity-local";
    private readonly string _audience = configuration["ServiceAuth:Audience"] ?? "aura-notification";
    private readonly string? _publicKeyPath = configuration["ServiceAuth:PublicKeyPath"];
    private readonly string? _publicKeyPem = configuration["ServiceAuth:PublicKeyPem"];
    private readonly SemaphoreSlim _keyLock = new(1, 1);
    private RSA? _cachedRsa;

    public async Task<(bool Succeeded, int StatusCode, string Code, string Message)> ValidateAsync(
        HttpRequest request,
        string expectedScope,
        string? expectedClientId,
        CancellationToken ct)
    {
        var values = request.Headers.Authorization;
        if (values.Count != 1
            || !AuthenticationHeaderValue.TryParse(values[0], out var bearer)
            || !string.Equals(bearer.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(bearer.Parameter))
        {
            return (false, 401, "ERR_UNAUTHORIZED", "Missing service bearer token.");
        }

        var parts = bearer.Parameter.Split('.');
        if (parts.Length != 3)
            return (false, 401, "ERR_UNAUTHORIZED", "Invalid service token format.");

        RSA rsa;
        try
        {
            rsa = await GetPublicKeyAsync(ct);
        }
        catch
        {
            return (false, 503, "ERR_SERVICE_AUTH_UNAVAILABLE", "Service public key unavailable.");
        }

        try
        {
            var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
            var signature = Base64UrlDecode(parts[2]);
            if (!rsa.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return (false, 401, "ERR_UNAUTHORIZED", "Invalid service token signature.");

            using var doc = JsonDocument.Parse(Base64UrlDecode(parts[1]));
            var root = doc.RootElement;

            var iss = root.TryGetProperty("iss", out var issProp) ? issProp.GetString() : null;
            if (!string.Equals(iss, _issuer, StringComparison.Ordinal))
                return (false, 401, "ERR_UNAUTHORIZED", "Invalid service token issuer.");

            if (!root.TryGetProperty("exp", out var expProp) || !expProp.TryGetInt64(out var expSec)
                || DateTimeOffset.FromUnixTimeSeconds(expSec) < DateTimeOffset.UtcNow.AddSeconds(-15))
            {
                return (false, 401, "ERR_UNAUTHORIZED", "Service token expired.");
            }

            var audValid = false;
            if (root.TryGetProperty("aud", out var audProp))
            {
                if (audProp.ValueKind == JsonValueKind.String)
                    audValid = string.Equals(audProp.GetString(), _audience, StringComparison.Ordinal);
                else if (audProp.ValueKind == JsonValueKind.Array)
                    audValid = audProp.EnumerateArray().Any(a => string.Equals(a.GetString(), _audience, StringComparison.Ordinal));
            }
            if (!audValid)
                return (false, 403, "ERR_FORBIDDEN", "Invalid service token audience.");

            if (!string.IsNullOrWhiteSpace(expectedClientId))
            {
                var clientId = root.TryGetProperty("client_id", out var cidProp) ? cidProp.GetString() : null;
                if (!string.Equals(clientId, expectedClientId, StringComparison.Ordinal))
                    return (false, 403, "ERR_FORBIDDEN", "Caller client_id is not authorized.");
            }

            var scopes = new HashSet<string>(StringComparer.Ordinal);
            if (root.TryGetProperty("scope", out var scopeProp))
            {
                if (scopeProp.ValueKind == JsonValueKind.String)
                {
                    foreach (var s in (scopeProp.GetString() ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                        scopes.Add(s);
                }
                else if (scopeProp.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in scopeProp.EnumerateArray())
                    {
                        if (item.GetString() is { Length: > 0 } s) scopes.Add(s);
                    }
                }
            }

            if (!scopes.Contains(expectedScope))
                return (false, 403, "ERR_FORBIDDEN", $"Missing required scope: {expectedScope}.");

            return (true, 200, string.Empty, string.Empty);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or CryptographicException)
        {
            return (false, 401, "ERR_UNAUTHORIZED", "Invalid service token payload.");
        }
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private async Task<RSA> GetPublicKeyAsync(CancellationToken ct)
    {
        if (_cachedRsa is not null) return _cachedRsa;
        await _keyLock.WaitAsync(ct);
        try
        {
            if (_cachedRsa is not null) return _cachedRsa;
            string pem;
            if (!string.IsNullOrWhiteSpace(_publicKeyPem))
            {
                pem = _publicKeyPem;
            }
            else if (!string.IsNullOrWhiteSpace(_publicKeyPath) && File.Exists(_publicKeyPath))
            {
                pem = await File.ReadAllTextAsync(_publicKeyPath, ct);
            }
            else
            {
                var client = httpClientFactory.CreateClient("IdentityAuthority");
                using var resp = await client.GetAsync("/internal/v1/identity/public-key", ct);
                resp.EnsureSuccessStatusCode();
                var json = await resp.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                pem = json.GetProperty("publicKeyPem").GetString() ?? throw new InvalidOperationException();
            }

            var rsa = RSA.Create();
            rsa.ImportFromPem(pem);
            _cachedRsa = rsa;
            return _cachedRsa;
        }
        finally
        {
            _keyLock.Release();
        }
    }
}

public sealed class NotificationPrivacyService(
    NpgsqlDataSource dataSource,
    IAccountResolver? accountResolver = null,
    IAuditWriter? audit = null) : INotificationPrivacyService
{
    private const int ExportLimit = 500;

    public async Task<NotificationPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        string? firebaseUid = null;
        if (accountResolver is not null)
        {
            firebaseUid = await accountResolver.ResolveFirebaseUidForPrivacyAsync(accountId, ct);
        }

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        var retentionReasons = new HashSet<string>(StringComparer.Ordinal);

        var devices = new List<object>();
        if (!string.IsNullOrWhiteSpace(firebaseUid))
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT project_id, device_id, platform, created_at, updated_at
                FROM notification.device_registrations
                WHERE firebase_uid = @firebaseUid
                ORDER BY created_at DESC, device_id ASC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("firebaseUid", firebaseUid);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (devices.Count == ExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                devices.Add(new
                {
                    projectId = reader.GetString(0),
                    deviceId = reader.GetGuid(1),
                    platform = reader.GetString(2),
                    registeredAt = reader.GetFieldValue<DateTimeOffset>(3),
                    updatedAt = reader.GetFieldValue<DateTimeOffset>(4)
                });
            }
        }

        var inboxItems = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT id, type, title, created_at, read_at
                FROM notification.inbox_items
                WHERE account_id = @accountId
                ORDER BY created_at DESC, id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (inboxItems.Count == ExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                inboxItems.Add(new
                {
                    notificationId = reader.GetGuid(0),
                    type = reader.GetString(1),
                    title = reader.GetString(2),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(3),
                    readAt = reader.IsDBNull(4) ? (DateTimeOffset?)null : reader.GetFieldValue<DateTimeOffset>(4)
                });
            }
        }

        var consultationMessages = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT message_id, conversation_id, sent_at, body_text
                FROM notification.consultation_messages
                WHERE sender_account_id = @accountId
                ORDER BY sent_at DESC, message_id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (consultationMessages.Count == ExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                consultationMessages.Add(new
                {
                    messageId = reader.GetGuid(0),
                    conversationId = reader.GetGuid(1),
                    sentAt = reader.GetFieldValue<DateTimeOffset>(2),
                    bodyText = reader.GetString(3)
                });
            }
        }

        if (audit is not null)
        {
            await audit.AppendAsync(AuditEvent.Create(
                AuditSource.Notification,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        return new NotificationPrivacyExportResponse(
            "notification",
            accountId,
            devices.Count + inboxItems.Count + consultationMessages.Count,
            new { devices, inboxItems, consultationMessages },
            retentionReasons.OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    public async Task<NotificationPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        string? firebaseUid = null;
        if (accountResolver is not null)
        {
            firebaseUid = await accountResolver.ResolveFirebaseUidForPrivacyAsync(accountId, ct);
        }

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // 1. Durable tombstone first inside the transaction so consumers/registrations fail closed immediately.
        await using (var tomb = conn.CreateCommand())
        {
            tomb.Transaction = tx;
            tomb.CommandText = """
                INSERT INTO notification.privacy_tombstones (account_id, request_id, erased_at)
                VALUES (@accountId, @requestId, now())
                ON CONFLICT (account_id) DO NOTHING
                """;
            tomb.Parameters.AddWithValue("accountId", accountId);
            tomb.Parameters.AddWithValue("requestId", requestId);
            await tomb.ExecuteNonQueryAsync(ct);
        }

        var deletedTokens = 0;
        var tokenCleanupPending = string.IsNullOrWhiteSpace(firebaseUid);
        if (!tokenCleanupPending)
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM notification.device_registrations WHERE firebase_uid = @firebaseUid";
            cmd.Parameters.AddWithValue("firebaseUid", firebaseUid!);
            deletedTokens = await cmd.ExecuteNonQueryAsync(ct);

            await using var doneCmd = conn.CreateCommand();
            doneCmd.Transaction = tx;
            doneCmd.CommandText = """
                INSERT INTO notification.privacy_token_deletions (account_id, request_id, completed_at, attempts, last_error)
                VALUES (@accountId, @requestId, now(), 1, NULL)
                ON CONFLICT (account_id) DO UPDATE
                SET request_id = EXCLUDED.request_id,
                    completed_at = now(),
                    attempts = notification.privacy_token_deletions.attempts + 1,
                    last_error = NULL
                """;
            doneCmd.Parameters.AddWithValue("accountId", accountId);
            doneCmd.Parameters.AddWithValue("requestId", requestId);
            await doneCmd.ExecuteNonQueryAsync(ct);
        }
        else
        {
            await using var pendingCmd = conn.CreateCommand();
            pendingCmd.Transaction = tx;
            pendingCmd.CommandText = """
                INSERT INTO notification.privacy_token_deletions (account_id, request_id, completed_at, attempts, last_error)
                VALUES (@accountId, @requestId, NULL, 1, 'FIREBASE_UID_UNRESOLVED')
                ON CONFLICT (account_id) DO UPDATE
                SET request_id = EXCLUDED.request_id,
                    completed_at = NULL,
                    attempts = notification.privacy_token_deletions.attempts + 1,
                    last_error = 'FIREBASE_UID_UNRESOLVED'
                """;
            pendingCmd.Parameters.AddWithValue("accountId", accountId);
            pendingCmd.Parameters.AddWithValue("requestId", requestId);
            await pendingCmd.ExecuteNonQueryAsync(ct);
        }

        var erasedCount = 0;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM notification.delivery_jobs WHERE account_id = @accountId";
            cmd.Parameters.AddWithValue("accountId", accountId);
            erasedCount += await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM notification.inbox_items WHERE account_id = @accountId";
            cmd.Parameters.AddWithValue("accountId", accountId);
            erasedCount += await cmd.ExecuteNonQueryAsync(ct);
        }

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM notification.consultation_read_cursors WHERE account_id = @accountId";
            cmd.Parameters.AddWithValue("accountId", accountId);
            erasedCount += await cmd.ExecuteNonQueryAsync(ct);
        }

        // Redact body_text via owner-controlled SECURITY DEFINER function while preserving payload_fingerprint & client_message_id.
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "SELECT notification.erase_account_consultation_messages(@accountId)";
            cmd.Parameters.AddWithValue("accountId", accountId);
            erasedCount += Convert.ToInt32(await cmd.ExecuteScalarAsync(ct) ?? 0);
        }

        bool hasRetainedAudit;
        await using (var auditCheck = conn.CreateCommand())
        {
            auditCheck.Transaction = tx;
            auditCheck.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM notification.audit_events
                    WHERE payload->>'actorAccountId' = @accountText
                )
                """;
            auditCheck.Parameters.AddWithValue("accountText", accountId.ToString("D"));
            hasRetainedAudit = (bool)(await auditCheck.ExecuteScalarAsync(ct) ?? false);
        }

        if (audit is not null)
        {
            await AuditStore.AppendAsync(conn, tx, AuditEvent.Create(
                AuditSource.Notification,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        await tx.CommitAsync(ct);

        var retentionReasons = new List<string>();
        if (hasRetainedAudit) retentionReasons.Add("AUDIT_LOG_RETENTION");
        if (tokenCleanupPending) retentionReasons.Add("DEVICE_TOKEN_CLEANUP_PENDING");

        return new NotificationPrivacyEraseResponse(
            "notification",
            accountId,
            retentionReasons.Count > 0,
            retentionReasons,
            erasedCount,
            0,
            deletedTokens,
            true);
    }

    public async Task<NotificationTokenReconcileResult> ReconcilePendingTokenDeletionsAsync(CancellationToken ct = default)
    {
        await using var conn = await dataSource.OpenConnectionAsync(ct);
        var pendingRows = new List<(Guid AccountId, Guid RequestId)>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT account_id, request_id
                FROM notification.privacy_token_deletions
                WHERE completed_at IS NULL
                ORDER BY created_at ASC, account_id ASC
                """;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                pendingRows.Add((reader.GetGuid(0), reader.GetGuid(1)));
            }
        }

        var deletedTokens = 0;
        var completedAccounts = 0;
        var pendingAccounts = 0;

        foreach (var (accountId, _) in pendingRows)
        {
            try
            {
                if (accountResolver is null)
                {
                    await MarkPendingFailureAsync(conn, accountId, "ACCOUNT_RESOLVER_UNAVAILABLE");
                    pendingAccounts++;
                    continue;
                }

                var firebaseUid = await accountResolver.ResolveFirebaseUidForPrivacyAsync(accountId, ct);
                if (string.IsNullOrWhiteSpace(firebaseUid))
                {
                    await MarkPendingFailureAsync(conn, accountId, "FIREBASE_UID_UNRESOLVED");
                    pendingAccounts++;
                    continue;
                }

                await using var tx = await conn.BeginTransactionAsync(ct);
                await using (var delCmd = conn.CreateCommand())
                {
                    delCmd.Transaction = tx;
                    delCmd.CommandText = "DELETE FROM notification.device_registrations WHERE firebase_uid = @firebaseUid";
                    delCmd.Parameters.AddWithValue("firebaseUid", firebaseUid);
                    deletedTokens += await delCmd.ExecuteNonQueryAsync(ct);
                }

                await using (var markCmd = conn.CreateCommand())
                {
                    markCmd.Transaction = tx;
                    markCmd.CommandText = """
                        UPDATE notification.privacy_token_deletions
                        SET completed_at = now(), attempts = attempts + 1, last_error = NULL
                        WHERE account_id = @accountId
                        """;
                    markCmd.Parameters.AddWithValue("accountId", accountId);
                    await markCmd.ExecuteNonQueryAsync(ct);
                }

                await tx.CommitAsync(ct);
                completedAccounts++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                await MarkPendingFailureAsync(conn, accountId, ex.GetType().Name);
                pendingAccounts++;
            }
        }

        return new NotificationTokenReconcileResult(deletedTokens, completedAccounts, pendingAccounts);
    }

    private static async Task MarkPendingFailureAsync(NpgsqlConnection conn, Guid accountId, string error)
    {
        await using var failCmd = conn.CreateCommand();
        failCmd.CommandText = """
            UPDATE notification.privacy_token_deletions
            SET attempts = attempts + 1, last_error = @err
            WHERE account_id = @accountId
            """;
        failCmd.Parameters.AddWithValue("accountId", accountId);
        failCmd.Parameters.AddWithValue("err", error);
        await failCmd.ExecuteNonQueryAsync(CancellationToken.None);
    }
}

public sealed class NotificationPrivacyDrainWorker(
    INotificationPrivacyService privacyService,
    ILogger<NotificationPrivacyDrainWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = await privacyService.ReconcilePendingTokenDeletionsAsync(stoppingToken);
                await Task.Delay(
                    result.PendingAccounts == 0 ? TimeSpan.FromSeconds(15) : TimeSpan.FromSeconds(5),
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning("NotificationPrivacyDrainWorker iteration failed: {ErrorType}", ex.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
