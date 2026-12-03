using System.Net.Http.Json;
using AURA.Common.Audit;

namespace AURA.Notification.Api;

public sealed class AdminDecisionNotificationWorker(NotificationAuthorityClient authority, NotificationInboxRepository inbox,
    ILogger<AdminDecisionNotificationWorker> logger) : BackgroundService
{
    public async Task<int> DispatchOnceAsync(CancellationToken ct)
    {
        using var response = await authority.SendAsync("aura-profile", "profile:notify", "/internal/v1/profile/admin-decisions/pending", new { }, ct);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(32768, ct);
        var rows = await response.Content.ReadFromJsonAsync<AdminDecisionNotification[]>(AuditJson.Options, ct)
            ?? throw new HttpRequestException("Missing admin decision batch.");
        if (rows.Length > 25) throw new HttpRequestException("Oversized admin decision batch.");
        foreach (var row in rows)
        {
            if (row.EventId == Guid.Empty || row.AccountId == Guid.Empty || row.TenantId == Guid.Empty || !AdminDecisionStore.Titles.Contains(row.Title))
                throw new HttpRequestException("Invalid admin decision metadata.");
            if (!await inbox.IsTombstonedAsync(row.AccountId, ct))
            {
                // A lost ACK replays the same (recipient,event) into the existing durable inbox dedup key.
                await inbox.SaveAsync(new(row.AccountId, row.TenantId, row.EventId, null, "ADMIN_DECISION", row.Title, "/notifications"), ct);
            }
            using var ack = await authority.SendAsync("aura-profile", "profile:notify",
                $"/internal/v1/profile/admin-decisions/{row.EventId:D}/{row.AccountId:D}/ack", new { }, ct);
            ack.EnsureSuccessStatusCode();
            var receipt = await ack.Content.ReadFromJsonAsync<AdminDecisionReceipt>(AuditJson.Options, ct);
            if (receipt != new AdminDecisionReceipt(row.EventId, row.AccountId)) throw new HttpRequestException("Admin decision receipt mismatch.");
        }
        return rows.Length;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DispatchOnceAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception e) { logger.LogWarning("Admin decision inbox delivery will retry: {ErrorType}", e.GetType().Name); }
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }
}
