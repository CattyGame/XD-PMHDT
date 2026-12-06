using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api;
using AURA.Profile.Api.Privacy;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

internal static class SelfMedicalProfileChecks
{
    public static async Task RunInCloneAsync(string connectionString)
    {
        var settings = DatabaseChecks.FixtureSettings(connectionString);
        var template = settings.Database!;
        var clone = "aura_profile_medical_test_" + Guid.NewGuid().ToString("N");
        settings.Database = "postgres";
        settings.Options = null;
        settings.Pooling = false;
        await using var cluster = NpgsqlDataSource.Create(settings.ConnectionString);
        using var identifiers = new NpgsqlCommandBuilder();
        // Preserve the fixture template; self-medical writes run only in our disposable clone.
        await using (var create = cluster.CreateCommand($"CREATE DATABASE {clone} TEMPLATE {identifiers.QuoteIdentifier(template)}"))
            await create.ExecuteNonQueryAsync();
        try
        {
            settings.Database = clone;
            settings.Pooling = true;
            await RunAsync(settings.ConnectionString);
        }
        finally
        {
            await using var drop = cluster.CreateCommand($"DROP DATABASE {clone} WITH (FORCE)");
            await drop.ExecuteNonQueryAsync();
        }
        Console.WriteLine("Self medical isolation PASS: disposable database removed; source fixture preserved.");
    }

    public static async Task RunAsync(string connectionString)
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = 4 };
        if (!settings.Database!.Contains("test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Self medical checks require an isolated test database.");
        await using var admin = NpgsqlDataSource.Create(settings.ConnectionString);
        settings.Options = "-c role=aura_profile_app";
        await using var runtime = NpgsqlDataSource.Create(settings.ConnectionString);
        var repository = new ProfileRepository(runtime);
        var account = Guid.NewGuid();
        var tenant = Guid.NewGuid();
        var personalPatient = Guid.NewGuid();
        var clinicPatient = Guid.NewGuid();
        var clinic = Guid.NewGuid();
        var clinicTenant = Guid.NewGuid();
        var stranger = Guid.NewGuid();
        var passed = 0;
        void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("SELF MEDICAL FAIL: " + name);
            Console.WriteLine("SELF MEDICAL PASS: " + name);
            passed++;
        }
        async Task Sql(string sql, params object[] values)
        {
            await using var command = admin.CreateCommand(sql);
            foreach (var value in values) command.Parameters.AddWithValue(value);
            await command.ExecuteNonQueryAsync();
        }
        await Sql("INSERT INTO profile.tenants(tenant_id,tenant_kind,owner_principal_id) VALUES($1,'PERSONAL',$2),($3,'CLINIC',$4)", tenant, account, clinicTenant, clinic);
        await Sql("INSERT INTO profile.clinics(clinic_id,tenant_id,name,status) VALUES($1,$2,'self medical fixture','ACTIVE')", clinic, clinicTenant);
        await Sql("INSERT INTO profile.profiles(account_id,display_name,personal_tenant_id,profile_version) VALUES($1,'Self Medical',$2,1)", account, tenant);
        // Insert clinic row first: a linked account alone must never choose the self medical source.
        await Sql("""
            INSERT INTO profile.patients(patient_id,tenant_id,linked_account_id,owner_principal_id,patient_type,full_name,medical_history)
            VALUES($1,$2,$3,$4,'CLINIC_MANAGED','Clinic Patient','{"hasDiabetes":false,"notes":"clinic unchanged"}');
            """, clinicPatient, clinicTenant, account, clinic);
        await Sql("INSERT INTO profile.patients(patient_id,tenant_id,linked_account_id,owner_principal_id,patient_type,full_name) VALUES($1,$2,$3,$3,'PERSONAL','Self Patient')", personalPatient, tenant, account);

        var transport = new IdentityTransport { AccountId = account };
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api", ["ServiceAuth:ClientSecret"] = "self-medical-test-only"
        });
        builder.Services.AddSingleton(repository);
        builder.Services.AddSingleton<ServiceTokenValidator>();
        builder.Services.AddSingleton(new UserIdentityResolver(new Clients(transport), builder.Configuration));
        await using var app = builder.Build();
        app.Use((context, next) => { context.Items["CorrelationId"] = "self-medical-check"; return next(); });
        app.MapProfileCoreEndpoints();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "verified-fixture-token");

        async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, object? payload = null, int version = 1)
        {
            using var request = new HttpRequestMessage(method, "/api/v1/profiles/me");
            if (method == HttpMethod.Patch)
            {
                request.Headers.IfMatch.ParseAdd($"\"{version}\"");
                request.Content = JsonContent.Create(payload);
            }
            using var response = await client.SendAsync(request);
            var raw = await response.Content.ReadAsStringAsync();
            var json = JsonSerializer.Deserialize<JsonElement>(string.IsNullOrEmpty(raw) ? "{}" : raw);
            if (response.IsSuccessStatusCode)
                Check(response.Headers.ETag?.Tag == $"\"{json.GetProperty("profileVersion").GetInt32()}\"", "ETag matches committed profile version");
            return (response.StatusCode, json);
        }
        var initial = await Send(HttpMethod.Get);
        Check(initial.Status == HttpStatusCode.OK
              && initial.Body.GetProperty("patientId").GetGuid() == personalPatient
              && initial.Body.GetProperty("medicalDetails").GetProperty("dateOfBirth").ValueKind == JsonValueKind.Null,
            "GET selects personal patient and never linked clinic medical details");

        await Sql("UPDATE profile.patients SET medical_history='{\"notes\":\"legacy self history\"}'::jsonb WHERE patient_id=$1", personalPatient);
        var legacy = await Send(HttpMethod.Get);
        Check(legacy.Status == HttpStatusCode.OK
              && legacy.Body.GetProperty("medicalDetails").GetProperty("medicalHistory").GetProperty("hasDiabetes").ValueKind == JsonValueKind.Null
              && legacy.Body.GetProperty("medicalDetails").GetProperty("medicalHistory").GetProperty("notes").GetString() == "legacy self history",
            "Legacy missing disease flags remain unknown and preserve self notes");

        var details = new
        {
            dateOfBirth = "1984-02-29", gender = "FEMALE",
            medicalHistory = new { hasDiabetes = true, hasHypertension = false, notes = "self history", otherConditions = "asthma" }
        };
        var saved = await Send(HttpMethod.Patch, new { displayName = "Self Updated", phone = "+84912345678", medicalDetails = details });
        Check(saved.Status == HttpStatusCode.OK && saved.Body.GetProperty("profileVersion").GetInt32() == 2
              && saved.Body.GetProperty("medicalDetails").GetProperty("medicalHistory").GetProperty("hasDiabetes").GetBoolean(),
            "PATCH stores personal medical details with profile version atomically");
        var reread = await Send(HttpMethod.Get);
        Check(reread.Body.GetProperty("medicalDetails").GetProperty("dateOfBirth").GetString() == "1984-02-29"
              && reread.Body.GetProperty("medicalDetails").GetProperty("gender").GetString() == "FEMALE",
            "GET roundtrip reads date/gender and medical history");
        await using (var command = admin.CreateCommand("SELECT medical_history->>'notes' FROM profile.patients WHERE patient_id=$1"))
        {
            command.Parameters.AddWithValue(clinicPatient);
            Check((string?)await command.ExecuteScalarAsync() == "clinic unchanged", "Self update leaves clinic medical record untouched");
        }
        var stale = await Send(HttpMethod.Patch, new { displayName = "Stale", medicalDetails = new { gender = "MALE" } });
        Check(stale.Status == HttpStatusCode.Conflict, "Stale If-Match rejects medical update");
        var preserved = await Send(HttpMethod.Patch, new { displayName = "Contact only", phone = "0912345678" }, 2);
        Check(preserved.Status == HttpStatusCode.OK && preserved.Body.GetProperty("medicalDetails").GetProperty("gender").GetString() == "FEMALE",
            "Omitted medicalDetails preserves stored values after conflict");

        object[] invalidDetails = [
            new { dateOfBirth = "1899-12-31" }, new { dateOfBirth = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd") },
            new { dateOfBirth = "not-a-date" }, new { gender = "INVALID" },
            new { medicalHistory = new { hasDiabetes = false, hasHypertension = true, notes = new string('x', 2001) } },
            new { medicalHistory = new { hasDiabetes = false, hasHypertension = true, otherConditions = new string('x', 2001) } },
            new { patientId = clinicPatient }, new { roles = new[] { "SYSTEM_ADMIN" } }
        ];
        foreach (var invalid in invalidDetails)
        {
            var response = await Send(HttpMethod.Patch, new { displayName = "Invalid", medicalDetails = invalid }, 3);
            Check(response.Status == HttpStatusCode.BadRequest, "Invalid medical date/gender/length/identity field denied");
        }
        var forbidden = await Send(HttpMethod.Patch, new { displayName = "Role injection", roles = new[] { "SYSTEM_ADMIN" } }, 3);
        Check(forbidden.Status == HttpStatusCode.BadRequest, "Self profile rejects injected authority fields");

        var store = new PostgresPrivacyStore(runtime);
        var export = JsonSerializer.SerializeToElement(await store.ExportLocalProfileAsync(account, Guid.NewGuid(), default));
        var exportedSelf = export.GetProperty("Patients").EnumerateArray().Single(p => p.GetProperty("patientId").GetGuid() == personalPatient);
        Check(exportedSelf.GetProperty("dateOfBirth").GetString() == "1984-02-29"
              && exportedSelf.GetProperty("medicalHistory").GetProperty("notes").GetString() == "self history",
            "Own privacy export includes personal medical details");

        transport.AccountId = stranger;
        Check((await Send(HttpMethod.Get)).Status == HttpStatusCode.Conflict, "Other account cannot read self profile by bearer substitution");
        transport.AccountId = account;
        var cleared = await Send(HttpMethod.Patch, new { displayName = "Clear self", medicalDetails = new { dateOfBirth = (string?)null, gender = (string?)null, medicalHistory = (object?)null } }, 3);
        Check(cleared.Status == HttpStatusCode.OK && cleared.Body.GetProperty("profileVersion").GetInt32() == 4
              && cleared.Body.GetProperty("medicalDetails").GetProperty("medicalHistory").ValueKind == JsonValueKind.Null,
            "Explicit null medical fields clear personal values");
        var resaved = await Send(HttpMethod.Patch, new { displayName = "Before erase", medicalDetails = details }, 4);
        Check(resaved.Status == HttpStatusCode.OK, "Medical values re-saved before erase positive control");
        await store.EraseLocalProfileAsync(account, Guid.NewGuid(), default);
        var blocked = await Send(HttpMethod.Patch, new { displayName = "Resurrection", medicalDetails = details }, 6);
        Check(blocked.Status is HttpStatusCode.NotFound or HttpStatusCode.Forbidden, "Erased account cannot restore medical details");
        await using (var command = admin.CreateCommand("SELECT date_of_birth IS NULL AND gender IS NULL AND medical_history IS NULL FROM profile.patients WHERE patient_id=$1"))
        {
            command.Parameters.AddWithValue(personalPatient);
            Check((bool)(await command.ExecuteScalarAsync())!, "Privacy erase clears all self medical values");
        }
        await using (var command = admin.CreateCommand("SELECT medical_history->>'notes' FROM profile.patients WHERE patient_id=$1"))
        {
            command.Parameters.AddWithValue(clinicPatient);
            Check((string?)await command.ExecuteScalarAsync() == "clinic unchanged", "Privacy erase preserves clinic-owned medical history");
        }
        for (var iteration = 0; iteration < 3; iteration++)
        {
            var raceAccount = Guid.NewGuid(); var raceTenant = Guid.NewGuid(); var racePatient = Guid.NewGuid();
            await Sql("INSERT INTO profile.tenants(tenant_id,tenant_kind,owner_principal_id) VALUES($1,'PERSONAL',$2)", raceTenant, raceAccount);
            await Sql("INSERT INTO profile.profiles(account_id,display_name,personal_tenant_id,profile_version) VALUES($1,'Race Self',$2,1)", raceAccount, raceTenant);
            await Sql("INSERT INTO profile.patients(patient_id,tenant_id,linked_account_id,owner_principal_id,patient_type) VALUES($1,$2,$3,$3,'PERSONAL')", racePatient, raceTenant, raceAccount);
            var edit = repository.UpdateProfileAsync(raceAccount, "Concurrent edit", null, 1, default,
                new AURA.Profile.Api.Models.SelfMedicalDetailsDto(new DateOnly(1984, 2, 29), "FEMALE",
                    new AURA.Profile.Api.Models.SelfMedicalHistoryDto(true, false, "self reported")));
            var erase = store.EraseLocalProfileAsync(raceAccount, Guid.NewGuid(), default);
            await Task.WhenAll(edit, erase);
            await using var check = admin.CreateCommand("SELECT p.date_of_birth IS NULL AND p.gender IS NULL AND p.medical_history IS NULL AND p.status='ERASED' FROM profile.patients p WHERE patient_id=$1");
            check.Parameters.AddWithValue(racePatient);
            Check((bool)(await check.ExecuteScalarAsync())! && await repository.GetProfileByAccountIdAsync(raceAccount) is null,
                "Concurrent self edit/erase cannot resurrect personal PHI");
        }
        Console.WriteLine($"Self medical Profile HTTP/PostgreSQL checks: {passed}/{passed} PASS.");
    }

    private sealed class Clients(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, false) { BaseAddress = new Uri("https://identity.test") };
    }
    private sealed class IdentityTransport : HttpMessageHandler
    {
        public Guid AccountId { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            object body = request.RequestUri!.AbsolutePath.EndsWith("/service-tokens", StringComparison.Ordinal)
                ? new { accessToken = "self-test-service-token", tokenType = "Bearer", expiresIn = 300 }
                : new { accountId = AccountId, accountStatus = "ACTIVE", roles = new[] { "PATIENT" } };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            });
        }
    }
}
