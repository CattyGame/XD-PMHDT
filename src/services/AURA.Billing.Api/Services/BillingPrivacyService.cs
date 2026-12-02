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
    private const int ExportLimit = 500;

    public async Task<BillingPrivacyExportResponse> ExportAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        var retentionReasons = new HashSet<string>(StringComparer.Ordinal);

        var wallets = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT w.id, w.environment, w.balance,
                       COALESCE((
                           SELECT SUM(r.units)::integer
                           FROM billing.credit_reservations r
                           WHERE r.wallet_id = w.id AND r.state = 'RESERVED'
                       ), 0) AS reserved_credits,
                       w.updated_at
                FROM billing.credit_wallets w
                WHERE w.owner_type = 'ACCOUNT' AND w.owner_id = @accountId
                ORDER BY w.environment ASC, w.id ASC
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
                SELECT id, package_id, package_name_snapshot, price_amount_snapshot,
                       currency_code_snapshot, credits_snapshot, environment, status, created_at
                FROM billing.orders
                WHERE billing_owner_type = 'ACCOUNT' AND billing_owner_id = @accountId
                ORDER BY created_at DESC, id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (orders.Count == ExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                orders.Add(new
                {
                    orderId = reader.GetGuid(0),
                    packageId = reader.GetInt32(1),
                    packageName = reader.GetString(2),
                    priceAmount = reader.GetDecimal(3),
                    currency = reader.GetString(4),
                    credits = reader.GetInt32(5),
                    environment = reader.GetString(6),
                    status = reader.GetString(7),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(8)
                });
            }
        }

        var ledgerEntries = new List<object>();
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                SELECT l.id, l.wallet_id, l.entry_type, l.amount, l.balance_after, l.created_at
                FROM billing.credit_ledger_entries l
                JOIN billing.credit_wallets w ON w.id = l.wallet_id
                WHERE w.owner_type = 'ACCOUNT' AND w.owner_id = @accountId
                ORDER BY l.created_at DESC, l.id DESC
                LIMIT @limitPlusOne
                """;
            cmd.Parameters.AddWithValue("accountId", accountId);
            cmd.Parameters.AddWithValue("limitPlusOne", ExportLimit + 1);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                if (ledgerEntries.Count == ExportLimit)
                {
                    retentionReasons.Add("EXPORT_TRUNCATED");
                    break;
                }
                ledgerEntries.Add(new
                {
                    entryId = reader.GetGuid(0),
                    walletId = reader.GetGuid(1),
                    entryType = reader.GetString(2),
                    amount = reader.GetInt32(3),
                    balanceAfter = reader.GetInt32(4),
                    createdAt = reader.GetFieldValue<DateTimeOffset>(5)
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
            retentionReasons.OrderBy(x => x, StringComparer.Ordinal).ToArray());
    }

    public async Task<BillingPrivacyEraseResponse> EraseAsync(Guid accountId, Guid requestId, CancellationToken ct)
    {
        if (accountId == Guid.Empty || requestId == Guid.Empty)
            throw new ArgumentException("Valid accountId and requestId are required.");

        await using var conn = await dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Append-only financial ledger, orders, and reservations MUST be retained for accounting reconciliation.
        bool hasLedgerOrOrders;
        await using (var checkCmd = conn.CreateCommand())
        {
            checkCmd.Transaction = tx;
            checkCmd.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM billing.orders
                    WHERE billing_owner_type = 'ACCOUNT' AND billing_owner_id = @accountId
                    UNION ALL
                    SELECT 1 FROM billing.credit_reservations
                    WHERE (billing_owner_type = 'ACCOUNT' AND billing_owner_id = @accountId)
                       OR actor_account_id = @accountId
                    UNION ALL
                    SELECT 1 FROM billing.credit_ledger_entries l
                    JOIN billing.credit_wallets w ON w.id = l.wallet_id
                    WHERE w.owner_type = 'ACCOUNT' AND w.owner_id = @accountId
                )
                """;
            checkCmd.Parameters.AddWithValue("accountId", accountId);
            hasLedgerOrOrders = (bool)(await checkCmd.ExecuteScalarAsync(ct) ?? false);
        }

        bool hasRetainedAudit;
        await using (var auditCheck = conn.CreateCommand())
        {
            auditCheck.Transaction = tx;
            auditCheck.CommandText = """
                SELECT EXISTS (
                    SELECT 1 FROM billing.audit_events
                    WHERE payload->>'actorAccountId' = @accountText
                )
                """;
            auditCheck.Parameters.AddWithValue("accountText", accountId.ToString("D"));
            hasRetainedAudit = (bool)(await auditCheck.ExecuteScalarAsync(ct) ?? false);
        }

        var retentionReasons = new List<string>();
        if (hasLedgerOrOrders) retentionReasons.Add("BILLING_LEDGER_RETENTION");
        if (hasRetainedAudit) retentionReasons.Add("AUDIT_LOG_RETENTION");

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
            tomb.Parameters.AddWithValue("reason",
                hasLedgerOrOrders ? "BILLING_LEDGER_RETENTION" : (hasRetainedAudit ? "AUDIT_LOG_RETENTION" : "NONE"));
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
            retentionReasons.Count > 0,
            retentionReasons,
            0,
            0,
            invalidatedCaches,
            true);
    }
}
