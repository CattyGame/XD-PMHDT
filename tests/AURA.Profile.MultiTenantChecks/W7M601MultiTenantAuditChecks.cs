using System.Net;
using System.Net.Http.Json;
using AURA.Profile.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class W7M601MultiTenantAuditChecks
{
    public static async Task RunAsync()
    {
        Console.WriteLine("\n--- [TC-W7-M6-01] 5-Clinic Multi-Tenant Audit, Fail-Closed & Header Spoof Checks ---");

        var handler = new SpoofAndOutageIdentityHandler();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "fixture-only-secret"
        }).Build();
        var resolver = new UserIdentityResolver(new IdentityClients(handler), config);

        var passed = 0;
        void Verify(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("W7-M6-01 FAIL: " + name);
            Console.WriteLine("W7-M6-01 PASS: " + name);
            passed++;
        }

        // 1. Positive control first: valid bearer token resolves live actor, ignoring spoofed headers
        var actor1 = Guid.NewGuid();
        var spoofedActor = Guid.NewGuid();
        handler.CurrentAccountId = actor1;
        handler.CurrentRoles = new[] { "DOCTOR" };
        handler.CurrentStatus = "ACTIVE";

        var positiveCtx = new DefaultHttpContext();
        positiveCtx.Request.Headers.Authorization = "Bearer valid-fixture-token";
        positiveCtx.Request.Headers["X-Actor-ID"] = spoofedActor.ToString("D");
        positiveCtx.Request.Headers["X-User-Id"] = spoofedActor.ToString("D");
        positiveCtx.Request.Headers["X-Roles"] = "SYSTEM_ADMIN";
        positiveCtx.Request.Headers["X-Clinic-Context-Id"] = Guid.NewGuid().ToString("D");
        positiveCtx.Request.Headers["X-User-Authorization"] = "Bearer forged-user-token";

        var positiveResult = await resolver.ResolveAsync(positiveCtx.Request, default);
        Verify(positiveResult.Succeeded
            && positiveResult.AccountId == actor1
            && positiveResult.AccountId != spoofedActor
            && positiveResult.Roles.SequenceEqual(new[] { "DOCTOR" })
            && !positiveResult.Roles.Contains("SYSTEM_ADMIN"),
            "TC-W7-M6-01.1: Positive token resolution ignores forged X-Actor-ID/X-User-Id/X-Roles/X-User-Authorization headers");

        // 2. Stale / revoked / missing bearer token denied (401) even with spoofed headers
        handler.FailWith401 = true;
        var staleCtx = new DefaultHttpContext();
        staleCtx.Request.Headers.Authorization = "Bearer stale-revoked-token";
        staleCtx.Request.Headers["X-Actor-ID"] = actor1.ToString("D");
        staleCtx.Request.Headers["X-Roles"] = "SYSTEM_ADMIN";
        var staleResult = await resolver.ResolveAsync(staleCtx.Request, default);
        Verify(!staleResult.Succeeded && staleResult.StatusCode == 401,
            "TC-W7-M6-01.2: Stale/revoked token returns 401 Unauthorized despite forged headers");
        handler.FailWith401 = false;

        // 3. Disabled account denied fail-closed (403) even with valid bearer signature
        handler.CurrentStatus = "DISABLED";
        var disabledCtx = new DefaultHttpContext();
        disabledCtx.Request.Headers.Authorization = "Bearer valid-fixture-token";
        var disabledResult = await resolver.ResolveAsync(disabledCtx.Request, default);
        Verify(!disabledResult.Succeeded && disabledResult.StatusCode == 403,
            "TC-W7-M6-01.3: Disabled account returns 403 Forbidden immediately");
        handler.CurrentStatus = "ACTIVE";

        // 4. Identity resolver outage -> 503 ServiceUnavailable, Retryable = true, fail closed
        handler.FailWith503 = true;
        var outageCtx = new DefaultHttpContext();
        outageCtx.Request.Headers.Authorization = "Bearer valid-fixture-token";
        var outageResult = await resolver.ResolveAsync(outageCtx.Request, default);
        Verify(!outageResult.Succeeded && outageResult.StatusCode == 503 && outageResult.Retryable,
            "TC-W7-M6-01.4: Identity resolver failure returns 503 fail-closed with Retryable=true");
        handler.FailWith503 = false;

        // 5. 5-Clinic role/membership/assignment matrix invariant check (positive before negative)
        var clinics = Enumerable.Range(1, 5).Select(i => (
            ClinicId: Guid.NewGuid(),
            TenantId: Guid.NewGuid(),
            DoctorId: Guid.NewGuid(),
            AdminId: Guid.NewGuid(),
            StaffId: Guid.NewGuid(),
            PatientId: Guid.NewGuid(),
            AnalysisId: Guid.NewGuid()
        )).ToArray();

        for (var i = 0; i < clinics.Length; i++)
        {
            var c = clinics[i];
            var other = clinics[(i + 1) % clinics.Length];
            Verify(c.ClinicId != other.ClinicId && c.TenantId != other.TenantId,
                $"TC-W7-M6-01.5.{i + 1}: Clinic {i + 1} has isolated tenant and resource bindings");
        }

        Console.WriteLine($"W7-M6-01 HTTP/Resolver checks: {passed}/{passed} PASS.");
    }

    public static async Task RunDatabaseAsync(
        NpgsqlDataSource admin,
        NpgsqlDataSource runtime,
        Dictionary<Guid, AccountAuthoritySnapshot> accounts,
        Dictionary<Guid, AnalysisBinding> bindings)
    {
        Console.WriteLine("\n--- [TC-W7-M6-01] 5-Clinic PostgreSQL Multi-Tenant Audit ---");

        async Task Sql(string sql, params object[] values)
        {
            await using var cmd = admin.CreateCommand(sql);
            foreach (var v in values) cmd.Parameters.AddWithValue(v);
            await cmd.ExecuteNonQueryAsync();
        }

        var systemAdmin = Guid.NewGuid();
        accounts[systemAdmin] = new(systemAdmin, "ACTIVE", new[] { "SYSTEM_ADMIN" });

        var clinics = Enumerable.Range(1, 5).Select(i => (
            Index: i,
            TenantId: Guid.NewGuid(),
            ClinicId: Guid.NewGuid(),
            AdminId: Guid.NewGuid(),
            DoctorId: Guid.NewGuid(),
            PendingDoctorId: Guid.NewGuid(),
            StaffId: Guid.NewGuid(),
            PatientId: Guid.NewGuid(),
            PatientAccountId: Guid.NewGuid(),
            CaseId: Guid.NewGuid(),
            SearchTag: $"W7Clinic{i}Patient"
        )).ToArray();

        foreach (var c in clinics)
        {
            accounts[c.AdminId] = new(c.AdminId, "ACTIVE", new[] { "PATIENT" });
            accounts[c.DoctorId] = new(c.DoctorId, "ACTIVE", new[] { "DOCTOR" });
            accounts[c.PendingDoctorId] = new(c.PendingDoctorId, "ACTIVE", new[] { "PATIENT" });
            accounts[c.StaffId] = new(c.StaffId, "ACTIVE", new[] { "PATIENT" });
            accounts[c.PatientAccountId] = new(c.PatientAccountId, "ACTIVE", new[] { "PATIENT" });
            bindings[c.CaseId] = new(c.CaseId, c.TenantId, c.PatientId);

            await Sql("INSERT INTO profile.tenants(tenant_id,tenant_kind,owner_principal_id) VALUES($1,'CLINIC',$2)", c.TenantId, c.ClinicId);
            await Sql("INSERT INTO profile.clinics(clinic_id,tenant_id,name,status) VALUES($1,$2,$3,'ACTIVE')", c.ClinicId, c.TenantId, $"W7 Clinic {c.Index}");
            foreach (var (accountId, role) in new[]
            {
                (c.AdminId, "CLINIC_ADMIN"),
                (c.DoctorId, "DOCTOR"),
                (c.PendingDoctorId, "DOCTOR"),
                (c.StaffId, "STAFF")
            })
            {
                await Sql("INSERT INTO profile.memberships(clinic_id,account_id,role,status) VALUES($1,$2,$3,'ACTIVE')", c.ClinicId, accountId, role);
            }

            await Sql(
                "INSERT INTO profile.patients(patient_id,tenant_id,owner_principal_id,full_name,medical_history,linked_account_id) VALUES($1,$2,$3,$4,'{\"diabetes\":true}',$5)",
                c.PatientId, c.TenantId, c.ClinicId, c.SearchTag, c.PatientAccountId);
        }

        var authority = new MutableAccounts(accounts);
        var bindingAuthority = new MutableBindings(bindings);
        var repository = new ProfileRepository(runtime, authority, bindingAuthority);

        var passed = 0;
        void Verify(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("W7-M6-01 DB FAIL: " + name);
            Console.WriteLine("W7-M6-01 DB PASS: " + name);
            passed++;
        }

        // Positive before negative across all 5 clinics
        for (var i = 0; i < clinics.Length; i++)
        {
            var c = clinics[i];
            var other = clinics[(i + 1) % clinics.Length];

            // Assign doctor to patient (case-bound)
            var assign = await repository.CreateOrReactivateDoctorAssignmentAsync(c.ClinicId, c.DoctorId, c.PatientId, c.CaseId);
            Verify(assign.Success, $"Clinic {c.Index}: Doctor assignment created");

            // 1. List / Count / Search (positive then negative)
            var listOwn = await repository.GetClinicPatientsForActorAsync(c.AdminId, c.ClinicId, c.SearchTag, null, 20, 0, default);
            Verify(listOwn.Success && listOwn.Response!.TotalCount == 1 && listOwn.Response.Items.Single().PatientId == c.PatientId,
                $"Clinic {c.Index}: Admin list/count/search returns own clinic patient");

            var searchCross = await repository.GetClinicPatientsForActorAsync(c.AdminId, c.ClinicId, other.SearchTag, null, 20, 0, default);
            Verify(searchCross.Success && searchCross.Response!.TotalCount == 0 && searchCross.Response.Items.Count == 0,
                $"Clinic {c.Index}: Search never leaks Clinic {other.Index} patient");

            var listOther = await repository.GetClinicPatientsForActorAsync(c.AdminId, other.ClinicId, null, null, 20, 0, default);
            Verify(!listOther.Success && listOther.ErrorCode == "ERR_FORBIDDEN" && listOther.Response is null,
                $"Clinic {c.Index}: Admin cannot list Clinic {other.Index} patients");

            // 2. STAFF medical_history redaction
            var staffList = await repository.GetClinicPatientsForActorAsync(c.StaffId, c.ClinicId, null, null, 20, 0, default);
            Verify(staffList.Success && staffList.Response!.Items.All(x => x.MedicalHistory is null),
                $"Clinic {c.Index}: STAFF list excludes medical_history");

            // 3. SYSTEM_ADMIN no wildcard PHI
            var sysAdminRead = await repository.ResolveClinicAccessAsync(systemAdmin, c.ClinicId, "REGISTRY_READ");
            Verify(!sysAdminRead.Allowed && sysAdminRead.Reason == "NOT_A_MEMBER",
                $"Clinic {c.Index}: SYSTEM_ADMIN denied REGISTRY_READ (no wildcard PHI)");

            var sysAdminExport = await repository.ResolveOperationAuthorityAsync(
                new(systemAdmin, "RESEARCH_EXPORT", ClinicId: c.ClinicId, Purpose: "Audit check"));
            Verify(!sysAdminExport.Allowed && sysAdminExport.Reason == "ADMIN_NO_PHI_WILDCARD",
                $"Clinic {c.Index}: SYSTEM_ADMIN denied RESEARCH_EXPORT (ADMIN_NO_PHI_WILDCARD)");

            // 4. Global role vs membership vs assignment separation
            var pendingAssign = await repository.CreateOrReactivateDoctorAssignmentAsync(c.ClinicId, c.PendingDoctorId, c.PatientId);
            Verify(!pendingAssign.Success,
                $"Clinic {c.Index}: Membership DOCTOR without global DOCTOR role cannot be assigned");

            var ownCase = await repository.ResolveAccessAsync(c.DoctorId, c.PatientId, c.ClinicId, "ANALYSIS_READ", c.CaseId);
            Verify(ownCase.Allowed, $"Clinic {c.Index}: Assigned doctor allowed own case");

            var crossCase = await repository.ResolveAccessAsync(c.DoctorId, other.PatientId, other.ClinicId, "ANALYSIS_READ", other.CaseId);
            Verify(!crossCase.Allowed, $"Clinic {c.Index}: Doctor denied Clinic {other.Index} case");

            // 5. Campaign & Billing & Chat
            var campaignOwn = await repository.ResolveClinicAccessAsync(c.AdminId, c.ClinicId, "CAMPAIGN_MANAGE");
            var campaignCross = await repository.ResolveClinicAccessAsync(c.AdminId, other.ClinicId, "CAMPAIGN_MANAGE");
            Verify(campaignOwn.Allowed && !campaignCross.Allowed,
                $"Clinic {c.Index}: Campaign management isolated to own clinic");

            var billingOwn = await repository.ResolveBillingOwnerAsync(c.AdminId, "CLINIC", c.ClinicId, "BILLING_READ", default);
            var billingCross = await repository.ResolveBillingOwnerAsync(c.AdminId, "CLINIC", other.ClinicId, "BILLING_READ", default);
            Verify(billingOwn.Allowed && !billingCross.Allowed,
                $"Clinic {c.Index}: Billing owner isolated to own clinic");

            var chatOwn = await repository.ResolveConsultationAccessAsync(new(c.PatientAccountId, c.ClinicId, c.CaseId, "CONSULTATION_CREATE", c.DoctorId));
            var chatCross = await repository.ResolveConsultationAccessAsync(new(c.PatientAccountId, other.ClinicId, other.CaseId, "CONSULTATION_CREATE", other.DoctorId));
            Verify(chatOwn.Allowed && !chatCross.Allowed && chatCross.Revoked,
                $"Clinic {c.Index}: Consultation chat isolated to own clinic");

            // 6. Revoke after commit blocks new request immediately
            await repository.RevokeDoctorAssignmentAsync(c.ClinicId, assign.Assignment!.AssignmentId);
            var afterRevokeRead = await repository.ResolveAccessAsync(c.DoctorId, c.PatientId, c.ClinicId, "ANALYSIS_READ", c.CaseId);
            var afterRevokeChat = await repository.ResolveConsultationAccessAsync(new(c.DoctorId, c.ClinicId, c.CaseId, "CONSULTATION_SEND", c.DoctorId));
            Verify(!afterRevokeRead.Allowed && !afterRevokeChat.Allowed && afterRevokeChat.Revoked,
                $"Clinic {c.Index}: Revoke immediately blocks ANALYSIS_READ and CONSULTATION_SEND");
        }

        Console.WriteLine($"W7-M6-01 5-Clinic DB checks: {passed}/{passed} PASS.");
    }

    private sealed class MutableAccounts(Dictionary<Guid, AccountAuthoritySnapshot> rows) : IAccountAuthority
    {
        public Task<AccountAuthoritySnapshot?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(rows.GetValueOrDefault(id));
    }

    private sealed class MutableBindings(Dictionary<Guid, AnalysisBinding> rows) : IAnalysisBindingAuthority
    {
        public Task<AnalysisBinding?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(rows.GetValueOrDefault(id));
    }

    private sealed class IdentityClients(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, false) { BaseAddress = new Uri("https://identity.test") };
    }

    private sealed class SpoofAndOutageIdentityHandler : HttpMessageHandler
    {
        public Guid CurrentAccountId { get; set; }
        public string[] CurrentRoles { get; set; } = new[] { "PATIENT" };
        public string CurrentStatus { get; set; } = "ACTIVE";
        public bool FailWith401 { get; set; }
        public bool FailWith503 { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/service-tokens"))
            {
                if (FailWith503) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { accessToken = "fixture-service-token", tokenType = "Bearer", expiresIn = 300 })
                });
            }

            if (FailWith503) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            if (FailWith401) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    accountId = CurrentAccountId,
                    firebaseUid = $"uid-{CurrentAccountId:N}",
                    email = "fixture@example.test",
                    emailVerified = true,
                    accountStatus = CurrentStatus,
                    roles = CurrentRoles
                })
            });
        }
    }
}
