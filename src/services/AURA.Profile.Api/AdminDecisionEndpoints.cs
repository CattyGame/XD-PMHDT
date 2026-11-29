using System.Net.Http.Headers;
using AURA.Common.Audit;
using Npgsql;

namespace AURA.Profile.Api;

public static class AdminDecisionEndpoints
{
    public static void MapAdminDecisionEndpoints(this WebApplication app)
    {
        app.MapPost("/internal/v1/profile/admin-decisions/pending", async Task<IResult> (HttpContext c, ServiceTokenValidator tokens, AdminDecisionStore store) =>
        {
            if (!Authorized(c, tokens)) return Results.StatusCode(403);
            try { return Results.Ok(await store.PendingAsync(c.RequestAborted)); }
            catch (Exception e) when (e is NpgsqlException or TimeoutException) { return Results.StatusCode(503); }
        });
        app.MapPost("/internal/v1/profile/admin-decisions/{eventId:guid}/{accountId:guid}/ack", async Task<IResult> (
            Guid eventId, Guid accountId, HttpContext c, ServiceTokenValidator tokens, AdminDecisionStore store) =>
        {
            if (!Authorized(c, tokens)) return Results.StatusCode(403);
            var receipt = new AdminDecisionReceipt(eventId, accountId);
            try { return await store.CompleteAsync(receipt, c.RequestAborted) ? Results.Ok(receipt) : Results.NotFound(); }
            catch (Exception e) when (e is NpgsqlException or TimeoutException) { return Results.StatusCode(503); }
        });
    }

    public static bool Authorized(HttpContext c, ServiceTokenValidator tokens)
    {
        c.Response.Headers.CacheControl = "no-store";
        var values = c.Request.Headers.Authorization;
        if (values.Count != 1 || !AuthenticationHeaderValue.TryParse(values[0], out var bearer) || !bearer.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase)) return false;
        var (valid, principal, _, _) = tokens.ValidateToken(bearer.Parameter ?? "", "aura-profile", "profile:notify");
        return valid && principal?.FindFirst("client_id")?.Value == "notification-api";
    }
}
