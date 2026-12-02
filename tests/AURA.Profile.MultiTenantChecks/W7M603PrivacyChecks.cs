using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api;
using AURA.Profile.Api.Privacy;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

internal static class W7M603PrivacyChecks
{
    public static async Task RunAsync()
    {
        Console.WriteLine("====================================================================");
        Console.WriteLine("AURA Task W7-M6-03 (TC-W7-M6-03): Privacy Export/Erase Orchestration");
        Console.WriteLine("====================================================================");

        var accountA = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000001");
        var accountB = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000002");
        var accountDisabled = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000003");
        var accountClean = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000004");
        var accountCrash = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000005");
        var accountExhaust = Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-000000000006");
        var grantA = Guid.Parse("bbbbbbbb-bbbb-4bbb-8bbb-000000000001");

        var store = new InMemoryPrivacyStore();
        store.SeedProfile(accountA, "User A", grantA);
        store.SeedProfile(accountB, "User B", null);
        store.SeedProfile(accountClean, "User Clean", null);
        store.SeedProfile(accountCrash, "User Crash", null);
        store.SeedProfile(accountExhaust, "User Exhaust", null);

        var ownerClient = new FakePrivacyOwnerClient(accountA);
        var orchestrator = new PrivacyOrchestrator(store, ownerClient, NullLogger<PrivacyOrchestrator>.Instance, maxAttempts: 2);

        var identityHandler = new FakeIdentityHandler(new Dictionary<string, (Guid AccountId, string Status)>
        {
            ["token-a"] = (accountA, "ACTIVE"),
            ["token-b"] = (accountB, "ACTIVE"),
            ["token-disabled"] = (accountDisabled, "DISABLED"),
            ["token-clean"] = (accountClean, "ACTIVE"),
            ["token-crash"] = (accountCrash, "ACTIVE"),
            ["token-exhaust"] = (accountExhaust, "ACTIVE")
        });

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IPrivacyStore>(store);
        builder.Services.AddSingleton<IPrivacyOwnerClient>(ownerClient);
        builder.Services.AddSingleton(orchestrator);
        builder.Services.AddSingleton<UserIdentityResolver>();
        builder.Services.AddHttpClient("IdentityClient", c => c.BaseAddress = new Uri("http://identity.test"))
            .ConfigurePrimaryHttpMessageHandler(() => identityHandler);
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "test-secret"
        });

        await using var app = builder.Build();
        app.Use(async (ctx, next) =>
        {
            ctx.Items["CorrelationId"] = Guid.NewGuid().ToString("D");
            await next();
        });
        app.MapPrivacyEndpoints();
        await app.StartAsync();

        var client = app.GetTestClient();

        void Assert(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("TC-W7-M6-03 FAIL: " + name);
            Console.WriteLine($"PASS: TC-W7-M6-03: {name}");
        }

        // 1. Positive ACCESS_EXPORT + Idempotency + Self-only isolation
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests"))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            req.Headers.Add("Idempotency-Key", "idem-export-1");
            req.Content = JsonContent.Create(new { kind = "ACCESS_EXPORT", reason = "Download my records" });
            using var resp = await client.SendAsync(req);
            var receipt = await resp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(resp.StatusCode == HttpStatusCode.Accepted && receipt is { Status: "PENDING" } && receipt.RetentionReasons.Count == 0,
                "POST /api/v1/privacy/requests (ACCESS_EXPORT) returns 202 PENDING");

            // Idempotent replay with same payload returns same requestId
            using var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            replay.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            replay.Headers.Add("Idempotency-Key", "idem-export-1");
            replay.Content = JsonContent.Create(new { kind = "ACCESS_EXPORT", reason = "Download my records" });
            using var replayResp = await client.SendAsync(replay);
            var replayReceipt = await replayResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(replayResp.StatusCode == HttpStatusCode.Accepted && replayReceipt?.RequestId == receipt!.RequestId,
                "Idempotent replay with identical payload returns same requestId");

            // Idempotent replay with different payload -> 409 Conflict
            using var conflict = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            conflict.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            conflict.Headers.Add("Idempotency-Key", "idem-export-1");
            conflict.Content = JsonContent.Create(new { kind = "ACCESS_EXPORT", reason = "Different reason" });
            using var conflictResp = await client.SendAsync(conflict);
            Assert(conflictResp.StatusCode == HttpStatusCode.Conflict,
                "Idempotent replay with different payload returns 409 Conflict");

            // Process async export
            var processed = await orchestrator.ProcessNextAsync(CancellationToken.None);
            Assert(processed, "Orchestrator claims and processes pending ACCESS_EXPORT");

            // Owner polls GET /api/v1/privacy/requests/{requestId}
            using var getReq = new HttpRequestMessage(HttpMethod.Get, receipt!.StatusUrl);
            getReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            using var getResp = await client.SendAsync(getReq);
            var doneReceipt = await getResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(getResp.StatusCode == HttpStatusCode.OK && doneReceipt?.Status == "COMPLETED"
                && getResp.Headers.CacheControl?.NoStore == true,
                "GET /api/v1/privacy/requests/{id} returns 200 COMPLETED with Cache-Control: no-store");

            // Owner downloads export bundle and verifies no cross-user data & explicit non-compliance notice
            using var dlReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/privacy/requests/{receipt.RequestId:D}/export");
            dlReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            using var dlResp = await client.SendAsync(dlReq);
            var bundleText = await dlResp.Content.ReadAsStringAsync();
            Assert(dlResp.StatusCode == HttpStatusCode.OK
                && bundleText.Contains(accountA.ToString("D"), StringComparison.OrdinalIgnoreCase)
                && !bundleText.Contains(accountB.ToString("D"), StringComparison.OrdinalIgnoreCase)
                && bundleText.Contains("not a legal HIPAA or GDPR compliance certification", StringComparison.OrdinalIgnoreCase),
                "Export bundle contains only self-account data and explicit non-compliance-certification notice");

            // Cross-account anti-probing: Account B cannot read Account A's request or export
            using var otherGet = new HttpRequestMessage(HttpMethod.Get, receipt.StatusUrl);
            otherGet.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-b");
            using var otherGetResp = await client.SendAsync(otherGet);
            Assert(otherGetResp.StatusCode == HttpStatusCode.NotFound,
                "Cross-account GET /api/v1/privacy/requests/{id} returns 404 (anti-probing)");
        }

        // 2. Negative controls: unauthenticated, disabled account, spoofed extra fields
        {
            using var unauth = await client.PostAsJsonAsync("/api/v1/privacy/requests", new { kind = "ACCESS_EXPORT", reason = "test" });
            Assert(unauth.StatusCode == HttpStatusCode.Unauthorized, "Unauthenticated POST returns 401");

            using var disabled = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            disabled.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-disabled");
            disabled.Content = JsonContent.Create(new { kind = "ACCESS_EXPORT", reason = "test" });
            using var disabledResp = await client.SendAsync(disabled);
            Assert(disabledResp.StatusCode == HttpStatusCode.Forbidden, "Disabled account returns 403");

            using var extra = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            extra.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            extra.Content = new StringContent(
                $"{{\"kind\":\"ERASE\",\"reason\":\"x\",\"accountId\":\"{accountB:D}\"}}",
                Encoding.UTF8,
                "application/json");
            using var extraResp = await client.SendAsync(extra);
            Assert(extraResp.StatusCode == HttpStatusCode.BadRequest, "Extra/spoofed accountId field rejected with 400");
        }

        // 3. ERASE with Billing ledger + Audit retention -> PARTIAL + retentionReasons + tombstones
        {
            using var eraseReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            eraseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            eraseReq.Content = JsonContent.Create(new { kind = "ERASE", reason = "Delete my personal data" });
            using var eraseResp = await client.SendAsync(eraseReq);
            var eraseReceipt = await eraseResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(eraseResp.StatusCode == HttpStatusCode.Accepted && eraseReceipt is not null,
                "POST /api/v1/privacy/requests (ERASE) returns 202");

            await orchestrator.ProcessNextAsync(CancellationToken.None);

            using var statusReq = new HttpRequestMessage(HttpMethod.Get, eraseReceipt!.StatusUrl);
            statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-a");
            using var statusResp = await client.SendAsync(statusReq);
            var done = await statusResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(done?.Status == "PARTIAL"
                && done.RetentionReasons.Contains("BILLING_LEDGER_RETENTION")
                && done.RetentionReasons.Contains("AUDIT_LOG_RETENTION")
                && ownerClient.DeletedBlobsFor(accountA) > 0
                && ownerClient.InvalidatedTokensFor(accountA) > 0
                && await store.IsTombstonedAsync("ACCOUNT", accountA, CancellationToken.None)
                && await store.IsTombstonedAsync("CAMERA_GRANT", grantA, CancellationToken.None),
                "ERASE returns PARTIAL with retentionReasons, deletes blobs/tokens, and records anti-replay tombstones");
        }

        // 4. Clean ERASE without retained ledger -> COMPLETED
        {
            using var cleanReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            cleanReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-clean");
            cleanReq.Content = JsonContent.Create(new { kind = "ERASE", reason = "Clean erase" });
            using var cleanResp = await client.SendAsync(cleanReq);
            var cleanReceipt = await cleanResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            await orchestrator.ProcessNextAsync(CancellationToken.None);

            using var statusReq = new HttpRequestMessage(HttpMethod.Get, cleanReceipt!.StatusUrl);
            statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-clean");
            using var statusResp = await client.SendAsync(statusReq);
            var done = await statusResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(done?.Status == "COMPLETED" && done.RetentionReasons.Count == 0,
                "Clean ERASE without retained ledger/audit completes with COMPLETED");
        }

        // 5. Real HttpPrivacyOwnerClient contract compatibility (real owner JSON shapes + fail-closed invalid payloads)
        await RunHttpOwnerClientContractChecksAsync(accountA, accountB, Assert);

        // 6. Crash / transient outage mid-ERASE preserves per-owner progress and retries without duplicating prior owners
        {
            ownerClient.FailNotificationOnce = true;
            using var crashReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            crashReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-crash");
            crashReq.Content = JsonContent.Create(new { kind = "ERASE", reason = "Mid-flight transient failure" });
            using var crashResp = await client.SendAsync(crashReq);
            var crashReceipt = await crashResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);

            // Attempt 1: analysis & billing succeed, notification throws transient 503 -> remains PROCESSING with progress saved
            await orchestrator.ProcessNextAsync(CancellationToken.None);
            using var midReq = new HttpRequestMessage(HttpMethod.Get, crashReceipt!.StatusUrl);
            midReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-crash");
            using var midResp = await client.SendAsync(midReq);
            var midDone = await midResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(midDone?.Status == "PROCESSING"
                && ownerClient.EraseCallsFor(accountCrash, "analysis") == 1
                && ownerClient.EraseCallsFor(accountCrash, "billing") == 1,
                "Transient owner failure keeps request PROCESSING with saved owner progress");

            // Attempt 2: resumes at notification only (does NOT re-call analysis or billing) and converges to COMPLETED
            await orchestrator.ProcessNextAsync(CancellationToken.None);
            using var endReq = new HttpRequestMessage(HttpMethod.Get, crashReceipt.StatusUrl);
            endReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-crash");
            using var endResp = await client.SendAsync(endReq);
            var endDone = await endResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(endDone?.Status == "COMPLETED"
                && ownerClient.EraseCallsFor(accountCrash, "analysis") == 1
                && ownerClient.EraseCallsFor(accountCrash, "billing") == 1
                && ownerClient.EraseCallsFor(accountCrash, "notification") == 2,
                "Retry resumes from saved per-owner progress without repeating committed analysis/billing erase");
        }

        // 7. Partial side-effects followed by exhausted retries reports PARTIAL + OWNER_ERASURE_INCOMPLETE (never REJECTED/COMPLETED)
        {
            ownerClient.AlwaysFailNotification = true;
            using var exhaustReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            exhaustReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-exhaust");
            exhaustReq.Content = JsonContent.Create(new { kind = "ERASE", reason = "Partial side-effects then exhaust" });
            using var exhaustResp = await client.SendAsync(exhaustReq);
            var exhaustReceipt = await exhaustResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);

            await orchestrator.ProcessNextAsync(CancellationToken.None); // attempt 1 -> PROCESSING
            await orchestrator.ProcessNextAsync(CancellationToken.None); // attempt 2 (max) -> PARTIAL
            ownerClient.AlwaysFailNotification = false;

            using var statusReq = new HttpRequestMessage(HttpMethod.Get, exhaustReceipt!.StatusUrl);
            statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-exhaust");
            using var statusResp = await client.SendAsync(statusReq);
            var done = await statusResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(done?.Status == "PARTIAL" && done.RetentionReasons.Contains("OWNER_ERASURE_INCOMPLETE"),
                "Exhausted retries after partial owner erase records PARTIAL with OWNER_ERASURE_INCOMPLETE");
        }

        // 8. Total owner outage from first owner -> exhausts retries -> REJECTED with OWNER_SERVICE_UNAVAILABLE
        {
            ownerClient.SimulateOutage = true;
            using var outageReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/privacy/requests");
            outageReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-b");
            outageReq.Content = JsonContent.Create(new { kind = "ERASE", reason = "Outage test" });
            using var outageResp = await client.SendAsync(outageReq);
            var outageReceipt = await outageResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            await orchestrator.ProcessNextAsync(CancellationToken.None); // attempt 1 -> retry scheduled
            await orchestrator.ProcessNextAsync(CancellationToken.None); // attempt 2 (max) -> REJECTED

            using var statusReq = new HttpRequestMessage(HttpMethod.Get, outageReceipt!.StatusUrl);
            statusReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "token-b");
            using var statusResp = await client.SendAsync(statusReq);
            var done = await statusResp.Content.ReadFromJsonAsync<PrivacyReceipt>(PrivacyJson.Options);
            Assert(done?.Status == "REJECTED" && done.RetentionReasons.Contains("OWNER_SERVICE_UNAVAILABLE"),
                "Owner service outage from start marks request REJECTED with OWNER_SERVICE_UNAVAILABLE after retries");
        }
    }

    private static async Task RunHttpOwnerClientContractChecksAsync(
        Guid accountA,
        Guid accountB,
        Action<bool, string> assert)
    {
        var reqId = Guid.NewGuid();
        var handler = new OwnerContractHttpHandler(accountA);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "test-secret"
        }).Build();

        var client = new HttpPrivacyOwnerClient(new OwnerClientFactory(handler), config);

        // Positive real JSON contracts for all 3 owners (Analysis/Billing emit invalidatedCaches; Notification emits invalidatedTokens)
        var analysisExport = await client.ExportAsync("analysis", accountA, reqId, CancellationToken.None);
        var billingExport = await client.ExportAsync("billing", accountA, reqId, CancellationToken.None);
        var notifExport = await client.ExportAsync("notification", accountA, reqId, CancellationToken.None);
        assert(analysisExport.Service == "analysis" && billingExport.Service == "billing" && notifExport.Service == "notification",
            "HttpPrivacyOwnerClient deserializes real export JSON for Analysis, Billing, and Notification");

        var analysisErase = await client.EraseAsync("analysis", accountA, reqId, CancellationToken.None);
        var billingErase = await client.EraseAsync("billing", accountA, reqId, CancellationToken.None);
        var notifErase = await client.EraseAsync("notification", accountA, reqId, CancellationToken.None);
        assert(analysisErase.InvalidatedCaches == 3 && analysisErase.InvalidatedTokens == 0
            && billingErase.Retained && billingErase.InvalidatedCaches == 1
            && notifErase.InvalidatedTokens == 2 && notifErase.InvalidatedCaches == 0,
            "HttpPrivacyOwnerClient deserializes real owner erase JSON (invalidatedCaches vs invalidatedTokens)");

        // Negative: unmapped extra member must fail closed (UnmappedMemberHandling.Disallow)
        handler.OverrideBody = JsonSerializer.Serialize(new
        {
            service = "analysis",
            accountId = accountA,
            retained = false,
            retentionReasons = Array.Empty<string>(),
            erasedCount = 1,
            deletedBlobs = 0,
            invalidatedCaches = 0,
            tombstoneRecorded = true,
            unexpectedExtra = "spoof"
        });
        var rejectedExtra = false;
        try { await client.EraseAsync("analysis", accountA, reqId, CancellationToken.None); }
        catch (PrivacyOwnerCallException ex) when (!ex.IsTransient && ex.ErrorCode == "OWNER_CONTRACT_INVALID") { rejectedExtra = true; }
        assert(rejectedExtra, "HttpPrivacyOwnerClient rejects unmapped extra JSON fields fail-closed");

        // Negative: tombstoneRecorded = false must fail closed
        handler.OverrideBody = JsonSerializer.Serialize(new
        {
            service = "notification",
            accountId = accountA,
            retained = false,
            retentionReasons = Array.Empty<string>(),
            erasedCount = 1,
            deletedBlobs = 0,
            invalidatedTokens = 1,
            tombstoneRecorded = false
        });
        var rejectedNoTombstone = false;
        try { await client.EraseAsync("notification", accountA, reqId, CancellationToken.None); }
        catch (PrivacyOwnerCallException ex) when (!ex.IsTransient && ex.ErrorCode == "OWNER_CONTRACT_INVALID") { rejectedNoTombstone = true; }
        assert(rejectedNoTombstone, "HttpPrivacyOwnerClient fails closed when tombstoneRecorded=false");

        // Negative: mismatched accountId in owner response must fail closed
        handler.OverrideBody = JsonSerializer.Serialize(new
        {
            service = "billing",
            accountId = accountB,
            retained = true,
            retentionReasons = new[] { "BILLING_LEDGER_RETENTION" },
            erasedCount = 0,
            deletedBlobs = 0,
            invalidatedCaches = 0,
            tombstoneRecorded = true
        });
        var rejectedMismatch = false;
        try { await client.EraseAsync("billing", accountA, reqId, CancellationToken.None); }
        catch (PrivacyOwnerCallException ex) when (!ex.IsTransient && ex.ErrorCode == "OWNER_CONTRACT_INVALID") { rejectedMismatch = true; }
        assert(rejectedMismatch, "HttpPrivacyOwnerClient fails closed on mismatched accountId");
    }

    private sealed class OwnerClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, false) { BaseAddress = new Uri($"http://{name.ToLowerInvariant()}.test") };
    }

    private sealed class OwnerContractHttpHandler(Guid accountId) : HttpMessageHandler
    {
        public string? OverrideBody { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/internal/v1/identity/service-tokens")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { accessToken = "svc-token", tokenType = "Bearer", expiresIn = 300 })
                });
            }

            if (OverrideBody is not null)
            {
                var body = OverrideBody;
                OverrideBody = null;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                });
            }

            var service = path.Contains("/analysis/") ? "analysis" : path.Contains("/billing/") ? "billing" : "notification";
            if (path.EndsWith("/export", StringComparison.Ordinal))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new
                    {
                        service,
                        accountId,
                        recordCount = 1,
                        data = new { items = new[] { new { id = Guid.NewGuid() } } },
                        retentionReasons = Array.Empty<string>()
                    })
                });
            }

            object erasePayload = service switch
            {
                "analysis" => new
                {
                    service = "analysis",
                    accountId,
                    retained = false,
                    retentionReasons = Array.Empty<string>(),
                    erasedCount = 4,
                    deletedBlobs = 2,
                    invalidatedCaches = 3,
                    tombstoneRecorded = true
                },
                "billing" => new
                {
                    service = "billing",
                    accountId,
                    retained = true,
                    retentionReasons = new[] { "BILLING_LEDGER_RETENTION" },
                    erasedCount = 0,
                    deletedBlobs = 0,
                    invalidatedCaches = 1,
                    tombstoneRecorded = true
                },
                _ => new
                {
                    service = "notification",
                    accountId,
                    retained = false,
                    retentionReasons = Array.Empty<string>(),
                    erasedCount = 3,
                    deletedBlobs = 0,
                    invalidatedTokens = 2,
                    tombstoneRecorded = true
                }
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(erasePayload)
            });
        }
    }

    private sealed class InMemoryPrivacyStore : IPrivacyStore
    {
        private readonly ConcurrentDictionary<Guid, (string Name, Guid? GrantId, bool HasAudit)> _profiles = new();
        private readonly ConcurrentDictionary<Guid, PrivacyRequestRecord> _requests = new();
        private readonly ConcurrentDictionary<(string Kind, Guid Id), bool> _tombstones = new();

        public void SeedProfile(Guid accountId, string name, Guid? grantId) =>
            _profiles[accountId] = (name, grantId, grantId.HasValue);

        public Task<CreatePrivacyRequestOutcome> CreateRequestAsync(
            Guid accountId, string kind, string reason, string? idempotencyKey, string payloadSha256, CancellationToken ct)
        {
            if (!_profiles.ContainsKey(accountId))
                return Task.FromResult(new CreatePrivacyRequestOutcome(false, 404, "ERR_PROFILE_NOT_FOUND", "Not found", null));

            if (idempotencyKey is not null)
            {
                var existing = _requests.Values.FirstOrDefault(r =>
                    r.AccountId == accountId && r.Kind == kind && r.IdempotencyKey == idempotencyKey);
                if (existing is not null)
                {
                    if (!string.Equals(existing.PayloadSha256, payloadSha256, StringComparison.Ordinal))
                        return Task.FromResult(new CreatePrivacyRequestOutcome(false, 409, "ERR_IDEMPOTENCY_CONFLICT", "Conflict", null));

                    return Task.FromResult(new CreatePrivacyRequestOutcome(true, 202, "", "",
                        new PrivacyReceipt(existing.RequestId, existing.Status, existing.RetentionReasons, $"/api/v1/privacy/requests/{existing.RequestId:D}")));
                }
            }

            var id = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;
            var rec = new PrivacyRequestRecord(id, accountId, kind, reason, "PENDING", Array.Empty<string>(), null,
                idempotencyKey, payloadSha256, now, now, null, null, 0, "{}", null, null);
            _requests[id] = rec;
            return Task.FromResult(new CreatePrivacyRequestOutcome(true, 202, "", "",
                new PrivacyReceipt(id, "PENDING", Array.Empty<string>(), $"/api/v1/privacy/requests/{id:D}")));
        }

        public Task<PrivacyRequestRecord?> GetRequestForOwnerAsync(Guid accountId, Guid requestId, CancellationToken ct) =>
            Task.FromResult(_requests.TryGetValue(requestId, out var r) && r.AccountId == accountId ? r : null);

        public Task<PrivacyRequestRecord?> ClaimNextPendingAsync(CancellationToken ct)
        {
            var next = _requests.Values
                .OrderBy(r => r.CreatedAt)
                .FirstOrDefault(r => r.Status == "PENDING" || (r.Status == "PROCESSING" && r.LeaseId == null));
            if (next is null) return Task.FromResult<PrivacyRequestRecord?>(null);
            var claimed = next with
            {
                Status = "PROCESSING",
                LeaseId = Guid.NewGuid(),
                Attempts = next.Attempts + 1,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            _requests[next.RequestId] = claimed;
            return Task.FromResult<PrivacyRequestRecord?>(claimed);
        }

        public Task SaveOwnerProgressAsync(Guid requestId, Guid leaseId, string ownerProgressJson, CancellationToken ct)
        {
            if (_requests.TryGetValue(requestId, out var r) && r.LeaseId == leaseId)
            {
                _requests[requestId] = r with { OwnerProgressJson = ownerProgressJson, UpdatedAt = DateTimeOffset.UtcNow };
            }
            return Task.CompletedTask;
        }

        public Task ScheduleRetryAsync(Guid requestId, Guid leaseId, int attempts, string errorCode, CancellationToken ct)
        {
            if (_requests.TryGetValue(requestId, out var r) && r.LeaseId == leaseId)
            {
                _requests[requestId] = r with
                {
                    Status = "PROCESSING",
                    LeaseId = null,
                    LastErrorCode = errorCode,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
            }
            return Task.CompletedTask;
        }

        public Task ReleaseLeaseAsync(Guid requestId, Guid leaseId, CancellationToken ct)
        {
            if (_requests.TryGetValue(requestId, out var r) && r.LeaseId == leaseId)
            {
                _requests[requestId] = r with { LeaseId = null, UpdatedAt = DateTimeOffset.UtcNow };
            }
            return Task.CompletedTask;
        }

        public Task CompleteRequestAsync(Guid requestId, Guid? leaseId, string status, IReadOnlyList<string> retentionReasons, string? exportBundleJson, CancellationToken ct)
        {
            if (_requests.TryGetValue(requestId, out var r) && (!leaseId.HasValue || r.LeaseId == leaseId))
            {
                _requests[requestId] = r with
                {
                    Status = status,
                    RetentionReasons = retentionReasons,
                    ExportBundleJson = exportBundleJson,
                    LeaseId = null,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    CompletedAt = DateTimeOffset.UtcNow,
                    ExportExpiresAt = exportBundleJson is not null ? DateTimeOffset.UtcNow.AddDays(7) : null
                };
            }
            return Task.CompletedTask;
        }

        public Task<ProfileSelfExportData> ExportLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct)
        {
            _profiles.TryGetValue(accountId, out var p);
            return Task.FromResult(new ProfileSelfExportData(
                accountId,
                new { accountId, displayName = p.Name },
                Array.Empty<object>(),
                Array.Empty<object>(),
                p.GrantId.HasValue ? new object[] { new { grantId = p.GrantId.Value } } : Array.Empty<object>(),
                Array.Empty<object>()));
        }

        public Task<LocalProfileEraseOutcome> EraseLocalProfileAsync(Guid accountId, Guid requestId, CancellationToken ct)
        {
            _profiles.TryGetValue(accountId, out var p);
            _tombstones[("ACCOUNT", accountId)] = true;
            var grants = 0;
            if (p.GrantId.HasValue)
            {
                _tombstones[("CAMERA_GRANT", p.GrantId.Value)] = true;
                grants = 1;
            }
            return Task.FromResult(new LocalProfileEraseOutcome(grants, 0, p.HasAudit, true));
        }

        public Task<bool> IsTombstonedAsync(string subjectKind, Guid subjectId, CancellationToken ct) =>
            Task.FromResult(_tombstones.ContainsKey((subjectKind, subjectId)));
    }

    private sealed class FakePrivacyOwnerClient(Guid accountWithLedger) : IPrivacyOwnerClient
    {
        private readonly Dictionary<Guid, int> _deletedBlobs = new();
        private readonly Dictionary<Guid, int> _invalidatedTokens = new();
        private readonly Dictionary<(Guid AccountId, string Service), int> _eraseCalls = new();
        public bool SimulateOutage { get; set; }
        public bool FailNotificationOnce { get; set; }
        public bool AlwaysFailNotification { get; set; }

        public int DeletedBlobsFor(Guid accountId) => _deletedBlobs.GetValueOrDefault(accountId);
        public int InvalidatedTokensFor(Guid accountId) => _invalidatedTokens.GetValueOrDefault(accountId);
        public int EraseCallsFor(Guid accountId, string service) => _eraseCalls.GetValueOrDefault((accountId, service));

        public Task<OwnerPrivacyExportResult> ExportAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
        {
            if (SimulateOutage)
                throw new PrivacyOwnerCallException(service, 503, true, "OWNER_SERVICE_UNAVAILABLE", "Simulated 503");
            var payload = JsonSerializer.SerializeToElement(new { service, owner = accountId, other = (string?)null });
            return Task.FromResult(new OwnerPrivacyExportResult(service, accountId, 1, payload, Array.Empty<string>()));
        }

        public Task<OwnerPrivacyEraseResult> EraseAsync(string service, Guid accountId, Guid requestId, CancellationToken ct)
        {
            _eraseCalls[(accountId, service)] = _eraseCalls.GetValueOrDefault((accountId, service)) + 1;
            if (SimulateOutage)
                throw new PrivacyOwnerCallException(service, 503, true, "OWNER_SERVICE_UNAVAILABLE", "Simulated 503");
            if (service == "notification" && (FailNotificationOnce || AlwaysFailNotification))
            {
                FailNotificationOnce = false;
                throw new PrivacyOwnerCallException(service, 503, true, "OWNER_SERVICE_UNAVAILABLE", "Simulated notification 503");
            }

            if (service == "analysis")
            {
                _deletedBlobs[accountId] = accountId == accountWithLedger ? 2 : 0;
                return Task.FromResult(new OwnerPrivacyEraseResult(service, accountId, false, Array.Empty<string>(), 2, _deletedBlobs[accountId], 1, 0, true));
            }
            if (service == "billing")
            {
                var retained = accountId == accountWithLedger;
                var reasons = retained ? new[] { "BILLING_LEDGER_RETENTION" } : Array.Empty<string>();
                return Task.FromResult(new OwnerPrivacyEraseResult(service, accountId, retained, reasons, 0, 0, 0, 0, true));
            }
            _invalidatedTokens[accountId] = accountId == accountWithLedger ? 1 : 0;
            return Task.FromResult(new OwnerPrivacyEraseResult(service, accountId, false, Array.Empty<string>(), 1, 0, 0, _invalidatedTokens[accountId], true));
        }
    }

    private sealed class FakeIdentityHandler(Dictionary<string, (Guid AccountId, string Status)> users) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsolutePath == "/internal/v1/identity/service-tokens")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { accessToken = "svc-token", tokenType = "Bearer", expiresIn = 300 })
                });
            }

            if (request.RequestUri?.AbsolutePath == "/internal/v1/identity/context")
            {
                var userAuth = request.Headers.TryGetValues("X-User-Authorization", out var vals) ? vals.FirstOrDefault() : null;
                var token = userAuth?.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase).Trim() ?? "";
                if (!users.TryGetValue(token, out var user))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new
                    {
                        accountId = user.AccountId,
                        accountStatus = user.Status,
                        roles = new[] { "PATIENT" },
                        email = "user@example.test",
                        emailVerified = true
                    })
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
