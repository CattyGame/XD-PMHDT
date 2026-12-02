using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class W7M602ResolverBenchmark
{
    private const double TargetP95Ms = 5.0;

    public static async Task RunAsync(string? connectionString)
    {
        Console.WriteLine("\n--- [W7-M6-02] Profile Identity & Security Resolver Microbenchmark ---");
        Console.WriteLine("NOTE: HTTP checks below use in-process FastIdentityHandler (excludes real network/Identity latency).");
        Console.WriteLine("NOTE: Live loaded SLO remains KNOWN_LIMITATION / DEFERRED_REMEASUREMENT (see docs/testing/m1_sprint7_acceptance_20261202.md).");
        await RunHttpIdentityBenchmarkAsync();

        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            await RunPostgresAccessBenchmarkAsync(connectionString);
        }
        else
        {
            Console.WriteLine("INFO: PostgreSQL resolver benchmark skipped (--database / AURA_TEST_POSTGRES not provided).");
        }
    }

    private static async Task RunHttpIdentityBenchmarkAsync()
    {
        var accountId = Guid.NewGuid();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "benchmark-secret"
        }).Build();

        // 1. Measure cold resolution separately on fresh instances (no shared service-token cache)
        var coldLatencies = new double[10];
        for (var i = 0; i < coldLatencies.Length; i++)
        {
            using var handler = new FastIdentityHandler(accountId);
            using var http = new HttpClient(handler) { BaseAddress = new Uri("http://identity.test") };
            var resolver = new UserIdentityResolver(new SingleClientFactory(http), config);
            var ctx = BuildAuthContext("Bearer user-cold");
            var sw = Stopwatch.StartNew();
            var res = await resolver.ResolveAsync(ctx.Request, CancellationToken.None);
            sw.Stop();
            if (!res.Succeeded) throw new InvalidOperationException("Cold identity resolution unexpectedly failed.");
            coldLatencies[i] = sw.Elapsed.TotalMilliseconds;
        }
        Report("identity.resolve.cold", coldLatencies, errors: 0);

        // 2. Warm-up on shared singleton resolver (mimics live DI singleton)
        using var warmHandler = new FastIdentityHandler(accountId);
        using var warmHttp = new HttpClient(warmHandler) { BaseAddress = new Uri("http://identity.test") };
        var sharedResolver = new UserIdentityResolver(new SingleClientFactory(warmHttp), config);

        for (var i = 0; i < 50; i++)
        {
            var ctx = BuildAuthContext("Bearer user-warmup");
            var res = await sharedResolver.ResolveAsync(ctx.Request, CancellationToken.None);
            if (!res.Succeeded) throw new InvalidOperationException("Warm-up identity resolution failed.");
        }

        // 3. Single-worker warm latency (1,200 requests)
        const int singleCount = 1200;
        var singleLatencies = new double[singleCount];
        var singleErrors = 0;
        for (var i = 0; i < singleCount; i++)
        {
            var ctx = BuildAuthContext("Bearer user-warm");
            var sw = Stopwatch.StartNew();
            var res = await sharedResolver.ResolveAsync(ctx.Request, CancellationToken.None);
            sw.Stop();
            singleLatencies[i] = sw.Elapsed.TotalMilliseconds;
            if (!res.Succeeded) singleErrors++;
        }
        var singleSummary = Report("identity.resolve.warm_single", singleLatencies, singleErrors);

        // 4. Multi-worker concurrent warm latency (8 workers x 250 requests = 2,000)
        const int workers = 8;
        const int perWorker = 250;
        var workerResults = await Task.WhenAll(Enumerable.Range(0, workers).Select(async _ =>
        {
            var local = new double[perWorker];
            var errors = 0;
            for (var i = 0; i < perWorker; i++)
            {
                var ctx = BuildAuthContext("Bearer user-concurrent");
                var sw = Stopwatch.StartNew();
                var res = await sharedResolver.ResolveAsync(ctx.Request, CancellationToken.None);
                sw.Stop();
                local[i] = sw.Elapsed.TotalMilliseconds;
                if (!res.Succeeded) errors++;
            }
            return (local, errors);
        }));

        var multiLatencies = workerResults.SelectMany(x => x.local).ToArray();
        var multiErrors = workerResults.Sum(x => x.errors);
        var multiSummary = Report("identity.resolve.warm_multi", multiLatencies, multiErrors);

        // Verify token caching actually eliminated redundant token mint calls (1 mint across 50 + 1200 + 2000)
        if (warmHandler.TokenRequests != 1 || warmHandler.ContextRequests != 50 + singleCount + (workers * perWorker))
        {
            throw new InvalidOperationException(
                $"Expected 1 cached service-token request, observed {warmHandler.TokenRequests}.");
        }

        // 5. Security fail-closed immediately after warm run: disabled account & Identity outage
        warmHandler.AccountStatus = "DISABLED";
        var disabledRes = await sharedResolver.ResolveAsync(BuildAuthContext("Bearer user-disabled").Request, CancellationToken.None);
        if (disabledRes.Succeeded || disabledRes.StatusCode != 403 || disabledRes.Code != "ERR_ACCOUNT_DISABLED")
        {
            throw new InvalidOperationException("Security FAIL: disabled account accepted after service-token cache warm-up.");
        }

        warmHandler.AccountStatus = "ACTIVE";
        warmHandler.SimulateOutage = true;
        var outageRes = await sharedResolver.ResolveAsync(BuildAuthContext("Bearer user-outage").Request, CancellationToken.None);
        if (outageRes.Succeeded || outageRes.StatusCode != 503 || outageRes.Code != "ERR_IDENTITY_DEPENDENCY_UNAVAILABLE")
        {
            throw new InvalidOperationException("Security FAIL: Identity outage did not fail closed with 503.");
        }
        Console.WriteLine("PASS: Identity resolver benchmark security checks (disabled account 403, outage 503, single token mint).");

        if (singleErrors > 0 || multiErrors > 0)
        {
            throw new InvalidOperationException($"Benchmark errors detected: single={singleErrors}, multi={multiErrors}");
        }
        if (singleSummary.P95Ms >= TargetP95Ms || multiSummary.P95Ms >= TargetP95Ms)
        {
            throw new InvalidOperationException(
                $"W7-M6-02 SLA FAIL: p95 exceeded {TargetP95Ms}ms (single={singleSummary.P95Ms:F3}ms, multi={multiSummary.P95Ms:F3}ms).");
        }
    }

    private static async Task RunPostgresAccessBenchmarkAsync(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (builder.Host is not ("localhost" or "127.0.0.1") ||
            !(builder.Database?.Contains("test", StringComparison.OrdinalIgnoreCase) == true ||
              builder.Database == "aura_dev" && builder.Port == 55432 && Environment.GetEnvironmentVariable("AURA_TEST_ALLOW_DATABASE") == "aura_dev"))
        {
            throw new InvalidOperationException("Refusing to run W7-M6-02 DB benchmark against a non-test database.");
        }

        await using var admin = NpgsqlDataSource.Create(builder.ConnectionString);
        builder.Options = "-c role=aura_profile_app";
        await using var runtime = NpgsqlDataSource.Create(builder.ConnectionString);

        var clinicId = Guid.NewGuid();
        var clinicTenantId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        async Task ExecAsync(string sql, params object[] args)
        {
            await using var cmd = admin.CreateCommand(sql);
            foreach (var a in args) cmd.Parameters.AddWithValue(a);
            await cmd.ExecuteNonQueryAsync();
        }

        await ExecAsync("INSERT INTO profile.tenants(tenant_id, tenant_kind, owner_principal_id) VALUES ($1, 'CLINIC', $2)",
            clinicTenantId, clinicId);
        await ExecAsync("INSERT INTO profile.clinics(clinic_id, tenant_id, name, status) VALUES ($1, $2, 'Bench Clinic', 'ACTIVE')",
            clinicId, clinicTenantId);
        await ExecAsync("INSERT INTO profile.profiles(account_id, display_name, profile_version) VALUES ($1, 'Bench Doctor', 1)",
            doctorId);
        await ExecAsync("INSERT INTO profile.memberships(clinic_id, account_id, role, status) VALUES ($1, $2, 'DOCTOR', 'ACTIVE')",
            clinicId, doctorId);
        await ExecAsync("INSERT INTO profile.patients(patient_id, tenant_id, owner_principal_id, patient_type, full_name, status) VALUES ($1, $2, $3, 'CLINIC_MANAGED', 'Bench Patient', 'ACTIVE')",
            patientId, clinicTenantId, clinicId);
        await ExecAsync("INSERT INTO profile.doctor_assignments(assignment_id, clinic_id, doctor_account_id, patient_id, status) VALUES ($1, $2, $3, $4, 'ACTIVE')",
            assignmentId, clinicId, doctorId, patientId);

        var accounts = new MutableAccountAuthority(doctorId, "ACTIVE", ["DOCTOR"]);
        var repo = new ProfileRepository(runtime, accounts, new NullAnalysisBindingAuthority());

        // Cold samples
        var cold = new double[10];
        for (var i = 0; i < cold.Length; i++)
        {
            var sw = Stopwatch.StartNew();
            var d = await repo.ResolveAccessAsync(doctorId, patientId, clinicId, "ANALYSIS_READ");
            sw.Stop();
            if (!d.Allowed) throw new InvalidOperationException("Cold DB ResolveAccessAsync failed.");
            cold[i] = sw.Elapsed.TotalMilliseconds;
        }
        Report("pg.access_and_clinic.cold", cold, 0);

        // Warm single-worker (1,000 iterations)
        for (var i = 0; i < 50; i++)
        {
            await repo.ResolveClinicAccessAsync(doctorId, clinicId, "ASSIGNMENT_READ");
            await repo.ResolveAccessAsync(doctorId, patientId, clinicId, "ANALYSIS_READ");
        }

        const int warmSingleCount = 1000;
        var warmSingle = new double[warmSingleCount];
        var errors = 0;
        for (var i = 0; i < warmSingleCount; i++)
        {
            var sw = Stopwatch.StartNew();
            var ok = (i & 1) == 0
                ? (await repo.ResolveClinicAccessAsync(doctorId, clinicId, "ASSIGNMENT_READ")).Allowed
                : (await repo.ResolveAccessAsync(doctorId, patientId, clinicId, "ANALYSIS_READ")).Allowed;
            sw.Stop();
            warmSingle[i] = sw.Elapsed.TotalMilliseconds;
            if (!ok) errors++;
        }
        var dbSingle = Report("pg.access_and_clinic.warm_single", warmSingle, errors);

        // Warm multi-worker (4 workers x 250 iterations)
        var multiTasks = await Task.WhenAll(Enumerable.Range(0, 4).Select(async w =>
        {
            var arr = new double[250];
            var errs = 0;
            for (var i = 0; i < arr.Length; i++)
            {
                var sw = Stopwatch.StartNew();
                var ok = ((i + w) & 1) == 0
                    ? (await repo.ResolveClinicAccessAsync(doctorId, clinicId, "ASSIGNMENT_READ")).Allowed
                    : (await repo.ResolveAccessAsync(doctorId, patientId, clinicId, "ANALYSIS_READ")).Allowed;
                sw.Stop();
                arr[i] = sw.Elapsed.TotalMilliseconds;
                if (!ok) errs++;
            }
            return (arr, errs);
        }));
        var dbMultiLat = multiTasks.SelectMany(x => x.arr).ToArray();
        var dbMultiErr = multiTasks.Sum(x => x.errs);
        var dbMulti = Report("pg.access_and_clinic.warm_multi", dbMultiLat, dbMultiErr);

        // Post-optimization immediate revocation checks
        await ExecAsync("UPDATE profile.doctor_assignments SET status = 'REVOKED' WHERE assignment_id = $1", assignmentId);
        var afterAssignmentRevoke = await repo.ResolveAccessAsync(doctorId, patientId, clinicId, "ANALYSIS_READ");
        if (afterAssignmentRevoke.Allowed)
            throw new InvalidOperationException("Security FAIL: revoked assignment remained allowed in PG resolver.");

        await ExecAsync("UPDATE profile.memberships SET status = 'REVOKED' WHERE clinic_id = $1 AND account_id = $2", clinicId, doctorId);
        var afterMemberRevoke = await repo.ResolveClinicAccessAsync(doctorId, clinicId, "ASSIGNMENT_READ");
        if (afterMemberRevoke.Allowed)
            throw new InvalidOperationException("Security FAIL: revoked membership remained allowed in PG resolver.");

        accounts.Status = "DISABLED";
        var afterDisable = await repo.ResolveClinicAccessAsync(doctorId, clinicId, "ASSIGNMENT_READ");
        if (afterDisable.Allowed)
            throw new InvalidOperationException("Security FAIL: disabled account remained allowed in PG resolver.");

        Console.WriteLine("PASS: PostgreSQL resolver immediate revocation & account disable checks passed.");

        if (errors > 0 || dbMultiErr > 0)
            throw new InvalidOperationException($"PG benchmark errors detected: single={errors}, multi={dbMultiErr}");
        if (dbSingle.P95Ms >= TargetP95Ms || dbMulti.P95Ms >= TargetP95Ms)
            throw new InvalidOperationException(
                $"W7-M6-02 PG SLA FAIL: p95 exceeded {TargetP95Ms}ms (single={dbSingle.P95Ms:F3}ms, multi={dbMulti.P95Ms:F3}ms).");
    }

    private static DefaultHttpContext BuildAuthContext(string authorization)
    {
        var ctx = new DefaultHttpContext();
        ctx.Items["CorrelationId"] = "w7m602-bench";
        ctx.Request.Headers.Authorization = authorization;
        return ctx;
    }

    private static LatencySummary Report(string label, double[] samples, int errors)
    {
        var sorted = (double[])samples.Clone();
        Array.Sort(sorted);
        var min = sorted[0];
        var p50 = Percentile(sorted, 0.50);
        var p95 = Percentile(sorted, 0.95);
        var p99 = Percentile(sorted, 0.99);
        var max = sorted[^1];
        var errorRate = samples.Length == 0 ? 0.0 : (double)errors / samples.Length;
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            metric = label,
            count = samples.Length,
            errorCount = errors,
            errorRate = Math.Round(errorRate, 6),
            minMs = Math.Round(min, 4),
            p50Ms = Math.Round(p50, 4),
            p95Ms = Math.Round(p95, 4),
            p99Ms = Math.Round(p99, 4),
            maxMs = Math.Round(max, 4)
        }));
        return new(min, p50, p95, p99, max);
    }

    private static double Percentile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0;
        var idx = (int)Math.Ceiling(p * sorted.Length) - 1;
        idx = Math.Clamp(idx, 0, sorted.Length - 1);
        return sorted[idx];
    }

    private sealed record LatencySummary(double MinMs, double P50Ms, double P95Ms, double P99Ms, double MaxMs);

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class FastIdentityHandler(Guid accountId) : HttpMessageHandler
    {
        private int _tokenRequests;
        private int _contextRequests;

        public int TokenRequests => Volatile.Read(ref _tokenRequests);
        public int ContextRequests => Volatile.Read(ref _contextRequests);
        public string AccountStatus { get; set; } = "ACTIVE";
        public bool SimulateOutage { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (SimulateOutage)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            if (request.RequestUri!.AbsolutePath == "/internal/v1/identity/service-tokens")
            {
                Interlocked.Increment(ref _tokenRequests);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"accessToken\":\"bench-svc-token\",\"tokenType\":\"Bearer\",\"expiresIn\":300}", Encoding.UTF8, "application/json")
                });
            }

            Interlocked.Increment(ref _contextRequests);
            var payload = $$"""{"accountId":"{{accountId}}","accountStatus":"{{AccountStatus}}","roles":["DOCTOR","PATIENT"]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class MutableAccountAuthority(Guid accountId, string status, string[] roles) : IAccountAuthority
    {
        public string Status { get; set; } = status;

        public Task<AccountAuthoritySnapshot?> GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<AccountAuthoritySnapshot?>(
                id == accountId ? new(accountId, Status, roles) : null);
    }

    private sealed class NullAnalysisBindingAuthority : IAnalysisBindingAuthority
    {
        public Task<AnalysisBinding?> GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<AnalysisBinding?>(null);
    }
}
