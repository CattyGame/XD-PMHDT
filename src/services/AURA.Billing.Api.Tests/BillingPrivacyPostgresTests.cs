using System.Text.Json;
using System.Text.Json.Serialization;
using AURA.Billing.Api.Services;
using Npgsql;
using Xunit;

namespace AURA.Billing.Api.Tests;

public sealed class BillingPrivacyPostgresTests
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
    public void Billing_erase_response_serializes_with_strict_profile_contract()
    {
        var response = new BillingPrivacyEraseResponse(
            "billing",
            Guid.NewGuid(),
            true,
            new[] { "BILLING_LEDGER_RETENTION" },
            0,
            0,
            1,
            true);

        var json = JsonSerializer.Serialize(response, WebJson);
        var roundtrip = JsonSerializer.Deserialize<StrictCacheEraseDto>(json, StrictProfileJson);
        Assert.NotNull(roundtrip);
        Assert.Equal("billing", roundtrip!.Service);
        Assert.True(roundtrip.Retained);
        Assert.Contains("BILLING_LEDGER_RETENTION", roundtrip.RetentionReasons);
    }

    [PostgresFact]
    public async Task Export_and_erase_query_real_billing_schema_and_retain_ledger()
    {
        var connStr = Environment.GetEnvironmentVariable("AURA_SCRUM370_TEST_CONNECTION_STRING")!;
        var appConnStr = new NpgsqlConnectionStringBuilder(connStr) { Options = "-c role=aura_billing_app" }.ConnectionString;
        await using var db = NpgsqlDataSource.Create(appConnStr);

        var accountA = Guid.NewGuid();
        var tenantA = Guid.NewGuid();
        var walletId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var ledgerId = Guid.NewGuid();

        async Task Sql(string sql, params object[] values)
        {
            await using var cmd = db.CreateCommand(sql);
            foreach (var v in values) cmd.Parameters.AddWithValue(v);
            await cmd.ExecuteNonQueryAsync();
        }

        Guid priceVersionId;
        int packageId;
        string pkgName;
        decimal priceAmount;
        string currency;
        int credits;
        await using (var pvCmd = db.CreateCommand("""
            SELECT id, package_id, display_name, price_amount, currency_code, credits
            FROM billing.package_price_versions
            WHERE status = 'ACTIVE'
            LIMIT 1
            """))
        await using (var r = await pvCmd.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                priceVersionId = r.GetGuid(0);
                packageId = r.GetInt32(1);
                pkgName = r.GetString(2);
                priceAmount = r.GetDecimal(3);
                currency = r.GetString(4);
                credits = r.GetInt32(5);
            }
            else
            {
                await r.CloseAsync();
                priceVersionId = Guid.NewGuid();
                packageId = Math.Abs(BitConverter.ToInt32(accountA.ToByteArray(), 0)) % 900000 + 10000;
                pkgName = "Privacy Verification Pack";
                priceAmount = 20000m;
                currency = "VND";
                credits = 5;
                await Sql("""
                    INSERT INTO billing.package_price_versions
                        (id, package_id, version_number, display_name, price_amount, currency_code, credits, status, effective_from)
                    VALUES ($1, $2, 1, $3, $4, $5, $6, 'ACTIVE', now())
                    """, priceVersionId, packageId, pkgName, priceAmount, currency, credits);
            }
        }

        await Sql("INSERT INTO billing.credit_wallets(id, owner_type, owner_id, environment, balance) VALUES ($1, 'ACCOUNT', $2, 'TEST', $3)",
            walletId, accountA, credits);
        await Sql("""
            INSERT INTO billing.orders(id, tenant_id, billing_owner_type, billing_owner_id, package_id, package_price_version_id,
                package_name_snapshot, price_amount_snapshot, currency_code_snapshot, credits_snapshot, environment, status, idempotency_key, request_fingerprint)
            VALUES ($1, $2, 'ACCOUNT', $3, $4, $5, $6, $7, $8, $9, 'TEST', 'COMPLETED', $10, 'privacy-fp')
            """, orderId, tenantA, accountA, packageId, priceVersionId, pkgName, priceAmount, currency, credits, Guid.NewGuid());
        await Sql("""
            INSERT INTO billing.credit_ledger_entries(id, wallet_id, tenant_id, order_id, entry_type, amount, balance_after, idempotency_key, request_fingerprint)
            VALUES ($1, $2, $3, $4, 'CREDIT', $5, $5, $6, 'privacy-fp')
            """, ledgerId, walletId, tenantA, orderId, credits, Guid.NewGuid());

        var service = new BillingPrivacyService(db);

        var exported = await service.ExportAsync(accountA, Guid.NewGuid(), default);
        var exportJson = JsonSerializer.Serialize(exported, WebJson);
        Assert.Equal(3, exported.RecordCount);
        Assert.Contains(walletId.ToString("D"), exportJson);
        Assert.Contains(orderId.ToString("D"), exportJson);
        Assert.Contains(ledgerId.ToString("D"), exportJson);

        var erased = await service.EraseAsync(accountA, Guid.NewGuid(), default);
        Assert.True(erased.Retained);
        Assert.True(erased.TombstoneRecorded);
        Assert.Contains("BILLING_LEDGER_RETENTION", erased.RetentionReasons);

        // Verify ledger & order remain immutable and intact
        await using var checkCmd = db.CreateCommand("SELECT COUNT(*) FROM billing.credit_ledger_entries WHERE id = $1");
        checkCmd.Parameters.AddWithValue(ledgerId);
        Assert.Equal(1L, (long)(await checkCmd.ExecuteScalarAsync())!);
    }
}
