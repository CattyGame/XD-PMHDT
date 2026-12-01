using AURA.Common.Audit;
using Npgsql;
using StackExchange.Redis;

namespace AURA.Billing.Api.Services;

public sealed record BillingPrivacyCommandRequest(Guid AccountId, Guid RequestId);

public sealed record BillingPrivacyExportResponse(
    string Service,
    Guid AccountId,
    int RecordCount,
    object Data,
    IReadOnlyList<string> RetentionReasons);

public sealed record BillingPrivacyEraseResponse(
    string Service,
    Guid AccountId,
    bool Retained,
    IReadOnlyList<string> RetentionReasons,
    int ErasedCount,
    int DeletedBlobs,
    int InvalidatedCaches,
    bool TombstoneRecorded);

public interface IBillingPrivacyService
{
    Task<BillingPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct);
    Task<BillingPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct);
}

public sealed class BillingPrivacyService(
    NpgsqlDataSource dataSource,
    IConnectionMultiplexer? redis = null,
    IAuditWriter? audit = null) : IBillingPrivacyService
{
    public async Task<BillingPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);

        var wallets = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT wallet_id, environment, available_credits, reserved_credits, updated_at
                FROM billing.credit_wallets
                WHERE owner_type = 'PERSONAL' AND owner_id = @accountId
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                wallets.Add(new
                {
                    walletId = reader.GetGuid(0),
                    environment = reader.GetString(1),
                    availableCredits = reader.GetInt32(2),
                    reservedCredits = reader.GetInt32(3),
                    updatedAt = reader.GetFieldValue<DateTimeOffset>(4)
                });
            }
        }

        var orders = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT order_id, package_code, amount_minor, currency, status, created_at
                FROM billing.orders
                WHERE owner_type = 'PERSONAL' AND owner_id = @accountId
                ORDER BY created_at DESC
                LIMIT 500
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                orders.Add(new
                {
                    orderId = reader.GetGuid(0),
                    packageCode = reader.GetString(1),
                    amountMinor = reader.GetInt64(2),
                    currency = reader.GetString(3),
                    status = reader.GetString(4),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(5)
                });
            }
        }

        var ledgerEntries = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT l.entry_id, l.wallet_id, l.entry_type, l.delta_credits, l.created_at
                FROM billing.credit_ledger_entries l
                JOIN billing.credit_wallets w ON w.wallet_id = l.wallet_id
                WHERE w.owner_type = 'PERSONAL' AND w.owner_id = @accountId
                ORDER BY l.created_at DESC
                LIMIT 500
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                ledgerEntries.Add(new
                {
                    entryId = reader.GetGuid(0),
                    walletId = reader.GetGuid(1),
                    entryType = reader.GetString(2),
                    deltaCredits = reader.GetInt32(3),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(4)
                });
            }
        }

        if (audit is not null)
        {
            await audit.AppendAsync(AuditEvent.Create(
                AuditSource.Billing,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        return new BillingPrivacyExportResponse(
            "billing",
            accountId,
            wallets.Count + orders.Count + ledgerEntries.Count,
            new { wallets, orders, ledgerEntries },
            Array.Empty<string>());
    }

    public async Task<BillingPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Append-only financial ledger, orders, and payments MUST be retained for accounting reconciliation.
        bool hasLedgerOrOrders;
        await using (var checkCmd = conn.CreateCommand())
        {
            checkCmd.Transaction = tx;
            checkCmd.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM billing.orders WHERE owner_type = 'PERSONAL' AND owner_id = @accountId
                    UNION ALL
                    SELECT 1 FROM billing.credit_ledger_entries l
                    JOIN billing.credit_wallets w ON w.wallet_id = l.wallet_id
                    WHERE w.owner_type = 'PERSONAL' AND w.owner_id = @accountId
                )
                """;
            checkCmd.Parameters.AddWithValue("accountId", accountId);
            hasLedgerOrOrders = (bool)(await checkCmd.ExecuteScalarAsync(ct) ?? false);
        }

        var retentionReasons = hasLedgerOrOrders
            ? new[] { "BILLING_LEDGER_RETENTION" }
            : Array.Empty<string>();

        await using (var tomb = conn.CreateCommand())
        {
            tomb.Transaction = tx;
            tomb.CommandText = """
                INSERT INTO billing.privacy_tombstones (account_id, request_id, retention_reason, erased_at)
                VALUES (@accountId, @requestId, @reason, now())
                ON CONFLICT (account_id) DO NOTHING
                """;
            tomb.Parameters.AddWithValue("accountId", accountId);
            tomb.Parameters.AddWithValue("requestId", requestId);
            tomb.Parameters.AddWithValue("reason", hasLedgerOrOrders ? "BILLING_LEDGER_RETENTION" : "NONE");
            await tomb.ExecuteNonQueryAsync(ct);
        }

        if (audit is not null)
        {
            await AuditStore.AppendAsync(conn, tx, AuditEvent.Create(
                AuditSource.Billing,
                accountId,
                AuditAction.AccountStatusChanged,
                AuditResource.Account,
                accountId.ToString("D"),
                requestId.ToString("D"),
                outcome: AuditOutcome.Succeeded), ct);
        }

        await tx.CommitAsync(ct);

        var invalidatedCaches = 0;
        if (redis is not null)
        {
            var db = redis.GetDatabase();
            if (await db.KeyDeleteAsync($"billing:idempotency:{accountId:D}"))
                invalidatedCaches++;
        }

        return new BillingPrivacyEraseResponse(
            "billing",
            accountId,
            hasLedgerOrOrders,
            retentionReasons,
            0,
            0,
            invalidatedCaches,
            true);
    }
}
