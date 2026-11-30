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

public interface INotificationPrivacyService
{
    Task<NotificationPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<NotificationPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct);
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
    IAuditWriter? audit = null) : INotificationPrivacyService
{
    public async Task<NotificationPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var devices = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT device_id, registered_at, updated_at
                FROM notification.device_registrations
                WHERE account_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                devices.Add(new
                {
                    deviceId = reader.GetGuid(0),
                    registeredAt = reader.GetFieldValue<DateTimeOffset>(1),
                    updatedAt = reader.GetFieldValue<DateTimeOffset>(2)
                });
            }
        }

        var inboxItems = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT notification_id, type, title, created_at, read_at
                FROM notification.inbox_items
                WHERE account_id = @accountId
                ORDER BY created_at DESC
                LIMIT 500
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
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
            devices.Count + inboxItems.Count,
            new { devices, inboxItems },
            Array.Empty<string>());
    }

    public async Task<NotificationPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        int deletedTokens;
        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = "DELETE FROM notification.device_registrations WHERE account_id = @accountId";
            cmd.Parameters.AddWithValue("accountId", accountId);
            deletedTokens = await cmd.ExecuteNonQueryAsync(ct);
        }

        var erasedCount = 0;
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

        await using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = """
                UPDATE notification.consultation_messages
                SET body = '[ERASED]'
                WHERE sender_account_id = @accountId AND body <> '[ERASED]'
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            erasedCount += await cmd.ExecuteNonQueryAsync(ct);
        }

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

        return new NotificationPrivacyEraseResponse(
            "notification",
            accountId,
            false,
            Array.Empty<string>(),
            erasedCount,
            0,
            deletedTokens,
            true);
    }
}
