using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

internal static class PendingClinicDiscoveryChecks
{
    public static async Task RunAsync()
    {
        var passed = 0;
        void Verify(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("PendingClinicDiscovery FAIL: " + name);
            Console.WriteLine("PendingClinicDiscovery PASS: " + name);
            passed++;
        }

        var defaultClinic = new ActorClinic(Guid.NewGuid(), "Clinic Active", "CLINIC_ADMIN", "ACTIVE");
        Verify(defaultClinic.ClinicStatus == "ACTIVE", "ActorClinic defaults ClinicStatus to ACTIVE for backward compatibility");

        var pendingClinic = new ActorClinic(Guid.NewGuid(), "Clinic Pending", "CLINIC_ADMIN", "ACTIVE", "PENDING");
        Verify(pendingClinic.ClinicStatus == "PENDING", "ActorClinic preserves explicit ClinicStatus=PENDING");

        var transport = new IdentityTransport { AccountId = Guid.NewGuid() };
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "pending-clinic-check-secret"
        }).Build();

        // Unused connection string: these HTTP boundary checks validate auth and query parsing before DB access.
        await using var placeholderDataSource = NpgsqlDataSource.Create("Host=127.0.0.1;Port=5432;Database=unused_placeholder;Username=unused");
        var repository = new ProfileRepository(placeholderDataSource, new StubAccountAuthority(), new StubAnalysisBindingAuthority());

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton(repository);
        builder.Services.AddSingleton(new UserIdentityResolver(new Clients(transport), config));
        await using var app = builder.Build();
        app.Use((context, next) =>
        {
            context.Items["CorrelationId"] = "pending-clinic-http-check";
            return next();
        });
        app.MapProfilePublicMembershipEndpoints();
        await app.StartAsync();
        var client = app.GetTestClient();

        using (var unauth = await client.GetAsync("/api/v1/clinics?includePending=true"))
        {
            Verify(unauth.StatusCode == HttpStatusCode.Unauthorized, "GET /api/v1/clinics?includePending=true without bearer returns 401");
        }

        using (var invalidQuery = new HttpRequestMessage(HttpMethod.Get, "/api/v1/clinics?includePending=not-a-bool"))
        {
            invalidQuery.Headers.Authorization = new("Bearer", "verified-fixture-token");
            using var response = await client.SendAsync(invalidQuery);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Verify(response.StatusCode == HttpStatusCode.BadRequest
                && body.GetProperty("error").GetProperty("code").GetString() == "ERR_VALIDATION",
                "GET /api/v1/clinics?includePending=not-a-bool returns 400 ERR_VALIDATION");
        }

        using (var duplicateQuery = new HttpRequestMessage(HttpMethod.Get, "/api/v1/clinics?includePending=true&includePending=false"))
        {
            duplicateQuery.Headers.Authorization = new("Bearer", "verified-fixture-token");
            using var response = await client.SendAsync(duplicateQuery);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Verify(response.StatusCode == HttpStatusCode.BadRequest
                && body.GetProperty("error").GetProperty("code").GetString() == "ERR_VALIDATION",
                "GET /api/v1/clinics with duplicate includePending returns 400 ERR_VALIDATION");
        }

        transport.Outage = true;
        using (var outageReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/clinics?includePending=true"))
        {
            outageReq.Headers.Authorization = new("Bearer", "verified-fixture-token");
            using var response = await client.SendAsync(outageReq);
            Verify(response.StatusCode == HttpStatusCode.ServiceUnavailable,
                "GET /api/v1/clinics?includePending=true fails closed (503) on Identity outage");
        }

        Console.WriteLine($"Pending clinic HTTP contract checks: {passed}/{passed} PASS.");
    }

    private sealed class StubAccountAuthority : IAccountAuthority
    {
        public Task<AccountAuthoritySnapshot?> GetAsync(Guid accountId, CancellationToken ct) =>
            Task.FromResult<AccountAuthoritySnapshot?>(null);
    }

    private sealed class StubAnalysisBindingAuthority : IAnalysisBindingAuthority
    {
        public Task<AnalysisBinding?> GetAsync(Guid analysisId, CancellationToken ct) =>
            Task.FromResult<AnalysisBinding?>(null);
    }

    private sealed class Clients(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, false)
        {
            BaseAddress = new Uri("https://identity.test"),
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    private sealed class IdentityTransport : HttpMessageHandler
    {
        public Guid AccountId { get; set; }
        public bool Outage { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (Outage)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

            object payload = request.RequestUri!.AbsolutePath.EndsWith("/service-tokens", StringComparison.Ordinal)
                ? new { accessToken = "test-scoped-service-token", tokenType = "Bearer", expiresIn = 300 }
                : new { accountId = AccountId, accountStatus = "ACTIVE", roles = new[] { "PATIENT" }, email = "creator@example.test", emailVerified = true };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
            });
        }
    }
}
