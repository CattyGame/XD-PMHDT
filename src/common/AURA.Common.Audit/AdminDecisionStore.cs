using Npgsql;

namespace AURA.Common.Audit;

public sealed record AdminDecisionNotification(Guid EventId, Guid AccountId, Guid? TenantId, string Title);
public sealed record AdminDecisionReceipt(Guid EventId, Guid AccountId);

public sealed class AdminDecisionStore(NpgsqlDataSource database)
{
    public static readonly string[] Titles = ["Trạng thái tài khoản đã được cập nhật", "Quyền tài khoản đã được cập nhật", "Trạng thái phòng khám đã được cập nhật"];

    internal static async Task EnqueueAsync(NpgsqlConnection connection, NpgsqlTransaction tx, AuditEvent e, CancellationToken ct)
    {
        if (e.Outcome != AuditOutcome.Succeeded || !Guid.TryParse(e.ResourceId, out var target)) return;
        string sql;
        string title;
        if (e.Source == AuditSource.Identity && e.ResourceType == AuditResource.Account &&
            e.Action is AuditAction.AccountStatusChanged or AuditAction.RoleChanged)
        {
            title = e.Action == AuditAction.AccountStatusChanged ? Titles[0] : Titles[1];
            sql = "INSERT INTO profile.admin_decision_notifications(event_id,account_id,title) VALUES($1,$2,$3) ON CONFLICT DO NOTHING";
        }
        else if (e.Source == AuditSource.Profile && e.ResourceType == AuditResource.Clinic && e.Action == AuditAction.ClinicStatusChanged)
        {
            title = Titles[2];
            sql = """
                INSERT INTO profile.admin_decision_notifications(event_id,account_id,tenant_id,title)
                SELECT $1,m.account_id,c.tenant_id,$3 FROM profile.clinics c JOIN profile.memberships m USING(clinic_id)
                WHERE c.clinic_id=$2 AND m.role='CLINIC_ADMIN' AND m.status='ACTIVE' ON CONFLICT DO NOTHING
                """;
        }
        else return;
        await using var cmd = new NpgsqlCommand(sql, connection, tx);
        cmd.Parameters.AddWithValue(e.EventId); cmd.Parameters.AddWithValue(target); cmd.Parameters.AddWithValue(title);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<AdminDecisionNotification>> PendingAsync(CancellationToken ct)
    {
        await using var cmd = database.CreateCommand("SELECT event_id,account_id,tenant_id,title FROM profile.admin_decision_notifications WHERE delivered_at IS NULL ORDER BY created_at,event_id,account_id LIMIT 25");
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var rows = new List<AdminDecisionNotification>();
        while (await reader.ReadAsync(ct)) rows.Add(new(reader.GetGuid(0), reader.GetGuid(1), reader.IsDBNull(2) ? null : reader.GetGuid(2), reader.GetString(3)));
        return rows;
    }

    public async Task<bool> CompleteAsync(AdminDecisionReceipt receipt, CancellationToken ct)
    {
        await using var cmd = database.CreateCommand("UPDATE profile.admin_decision_notifications SET delivered_at=COALESCE(delivered_at,now()) WHERE event_id=$1 AND account_id=$2");
        cmd.Parameters.AddWithValue(receipt.EventId); cmd.Parameters.AddWithValue(receipt.AccountId);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }
}
