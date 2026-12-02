using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api;
using AURA.Profile.Api.Privacy;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

internal static class W7M603PrivacyDbChecks
{
    public static async Task RunAsync(NpgsqlDataSource admin, NpgsqlDataSource runtime)
    {
        Console.WriteLine("\n--- [TC-W7-M6-03] PostgreSQL Privacy Store, Lease Recovery & Tombstone Checks ---");

        async Task Sql(string sql, params object[] values)
        {
            await using var cmd = admin.CreateCommand(sql);
            foreach (var v in values) cmd.Parameters.AddWithValue(v);
            await cmd.ExecuteNonQueryAsync();
        }

        var passed = 0;
        void Verify(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("W7-M6-03 DB FAIL: " + name);
            Console.WriteLine("W7-M6-03 DB PASS: " + name);
            passed++;
        }

        var accountA = Guid.NewGuid();
        var accountOther = Guid.NewGuid();
        var personalTenantA = Guid.NewGuid();
        var personalPatientA = Guid.NewGuid();
        var clinicId = Guid.NewGuid();
        var clinicTenantId = Guid.NewGuid();
        var clinicPatientLinkedToA = Guid.NewGuid();
        var servicePrincipalId = Guid.NewGuid();
        var personalGrantId = Guid.NewGuid();
        var clinicGrantId = Guid.NewGuid();

        await Sql("INSERT INTO profile.tenants(tenant_id, tenant_kind, owner_principal_id) VALUES ($1, 'PERSONAL', $2), ($3, 'CLINIC', $4)",
            personalTenantA, accountA, clinicTenantId, clinicId);
        await Sql("INSERT INTO profile.clinics(clinic_id, tenant_id, name, status) VALUES ($1, $2, 'Privacy Clinic', 'ACTIVE')",
            clinicId, clinicTenantId);
        await Sql("INSERT INTO profile.profiles(account_id, display_name, email, phone, personal_tenant_id, profile_version) VALUES ($1, 'Privacy Self', 'self@privacy.test', '0901112222', $2, 1), ($3, 'Other User', 'other@privacy.test', NULL, NULL, 1)",
            accountA, personalTenantA, accountOther);
        await Sql("INSERT INTO profile.patients(patient_id, tenant_id, linked_account_id, owner_principal_id, patient_type, full_name, status) VALUES ($1, $2, $3, $3, 'PERSONAL', 'Self Patient', 'ACTIVE'), ($4, $5, $3, $6, 'CLINIC_MANAGED', 'Clinic Patient', 'ACTIVE')",
            personalPatientA, personalTenantA, accountA, clinicPatientLinkedToA, clinicTenantId, clinicId);
        await Sql("INSERT INTO profile.memberships(clinic_id, account_id, role, status) VALUES ($1, $2, 'DOCTOR', 'ACTIVE')",
            clinicId, accountA);
        await Sql("INSERT INTO profile.camera_grants(grant_id, service_principal_id, client_id, device_id, patient_id, tenant_id, status, expires_at, actor_account_id) VALUES ($1, $2, 'nifi-camera', $3, $4, $5, 'ACTIVE', now() + interval '1 day', $6), ($7, $2, 'nifi-camera', $8, $9, $10, 'ACTIVE', now() + interval '1 day', $6)",
            personalGrantId, servicePrincipalId, $"DEV-PERS-{accountA:N}"[..20], personalPatientA, personalTenantA, accountA,
            clinicGrantId, $"DEV-CLIN-{accountA:N}"[..20], clinicPatientLinkedToA, clinicTenantId);

        var store = new PostgresPrivacyStore(runtime);

        // 1. Export local profile (real schema SQL including camera_grants without account_id/revoked_at)
        var exportData = await store.ExportLocalProfileAsync(accountA, Guid.NewGuid(), CancellationToken.None);
        Verify(exportData.Patients.Count == 2 && exportData.Memberships.Count == 1 && exportData.CameraGrants.Count == 1,
            "ExportLocalProfileAsync queries real patients, memberships, and PERSONAL camera_grants only");

        // 2. Create ACCESS_EXPORT + ERASE requests and test expired lease reclaim
        var exportHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("ACCESS_EXPORT:export")));
        var createdExport = await store.CreateRequestAsync(accountA, "ACCESS_EXPORT", "export", $"k-{accountA:N}", exportHash, CancellationToken.None);
        Verify(createdExport.Succeeded && createdExport.Receipt is not null, "CreateRequestAsync persists ACCESS_EXPORT");

        var claimed = await store.ClaimNextPendingAsync(CancellationToken.None);
        Verify(claimed is not null && claimed.RequestId == createdExport.Receipt!.RequestId && claimed.LeaseId.HasValue && claimed.Attempts == 1,
            "ClaimNextPendingAsync sets lease_id and increments attempts");

        // Simulate worker crash (lease expired in DB)
        await Sql("UPDATE profile.privacy_requests SET lease_until = now() - interval '5 seconds' WHERE request_id = $1", claimed!.RequestId);
        var reclaimed = await store.ClaimNextPendingAsync(CancellationToken.None);
        Verify(reclaimed is not null && reclaimed.RequestId == claimed.RequestId && reclaimed.LeaseId != claimed.LeaseId && reclaimed.Attempts == 2,
            "ClaimNextPendingAsync reclaims expired PROCESSING request with new fencing lease_id");

        await store.CompleteRequestAsync(reclaimed!.RequestId, reclaimed.LeaseId, "COMPLETED", Array.Empty<string>(), "{\"ok\":true}", CancellationToken.None);

        // 3. EraseLocalProfileAsync: revokes personal grant & membership, masks personal patient, unlinks clinic patient without deleting clinic grant, clears export bundle
        var eraseOutcome = await store.EraseLocalProfileAsync(accountA, Guid.NewGuid(), CancellationToken.None);
        Verify(eraseOutcome.RevokedGrants == 1
            && eraseOutcome.RevokedMemberships == 1
            && eraseOutcome.ErasedPersonalPatients == 1
            && eraseOutcome.HasRetainedClinicRecords
            && eraseOutcome.TombstoneRecorded,
            "EraseLocalProfileAsync revokes personal grants/memberships, masks personal patient, unlinks clinic patient, preserves clinic grant");

        // Verify clinic grant remained ACTIVE and prior export_bundle was purged
        await using (var checkCmd = admin.CreateCommand("SELECT status FROM profile.camera_grants WHERE grant_id = $1"))
        {
            checkCmd.Parameters.AddWithValue(clinicGrantId);
            Verify((string?)await checkCmd.ExecuteScalarAsync() == "ACTIVE",
                "Clinic-owned camera_grant is NOT revoked during doctor/personal erase");
        }
        var postEraseExportRec = await store.GetRequestForOwnerAsync(accountA, createdExport.Receipt!.RequestId, CancellationToken.None);
        Verify(postEraseExportRec?.ExportBundleJson is null,
            "EraseLocalProfileAsync clears cached export_bundle on prior ACCESS_EXPORT");

        // 4. Tombstone anti-resurrection guards under aura_profile_app
        var repo = new ProfileRepository(runtime, new StaticAccounts(), new StaticBindings());
        var resurrectedProvision = false;
        try { await repo.ProvisionProfileAsync(accountA, "Resurrected", "r@privacy.test"); }
        catch (PrivacyTombstonedException) { resurrectedProvision = true; }
        Verify(resurrectedProvision, "ProvisionProfileAsync blocks tombstoned account from re-provisioning");

        var inviteRes = await repo.InviteClinicMemberAsync(clinicId, "self@privacy.test", "DOCTOR", accountOther);
        // profile.email was erased to NULL, so check direct AddOrReactivateClinicMemberAsync & ResolveCameraDelegationAsync
        var addMemberRes = await repo.AddOrReactivateClinicMemberAsync(clinicId, accountA, "DOCTOR", accountOther);
        Verify(!addMemberRes.Success && addMemberRes.ErrorCode == "ERR_ACCOUNT_ERASED",
            "AddOrReactivateClinicMemberAsync blocks tombstoned account");

        var assignRes = await repo.CreateOrReactivateDoctorAssignmentAsync(clinicId, accountA, clinicPatientLinkedToA);
        Verify(!assignRes.Success && assignRes.ErrorCode == "ERR_ACCOUNT_ERASED",
            "CreateOrReactivateDoctorAssignmentAsync blocks tombstoned doctor account");

        var camDecision = await repo.ResolveCameraDelegationAsync(
            new(accountA, personalPatientA, servicePrincipalId, "nifi-camera", $"DEV-PERS-{accountA:N}"[..20], personalTenantA, "ANALYSIS_CREATE"));
        Verify(!camDecision.Allowed, "ResolveCameraDelegationAsync denies tombstoned grant/patient/account");

        var accessDecision = await repo.ResolveAccessAsync(accountA, personalPatientA, null, "ANALYSIS_READ");
        Verify(!accessDecision.Allowed, "ResolveAccessAsync denies tombstoned personal patient/account");

        var clinicDecision = await repo.ResolveClinicAccessAsync(accountA, clinicId, "REGISTRY_READ");
        Verify(!clinicDecision.Allowed, "ResolveClinicAccessAsync denies tombstoned account");

        Verify(await store.IsTombstonedAsync("ACCOUNT", accountA, CancellationToken.None)
            && await store.IsTombstonedAsync("CAMERA_GRANT", personalGrantId, CancellationToken.None)
            && await store.IsTombstonedAsync("PATIENT", personalPatientA, CancellationToken.None),
            "ACCOUNT, CAMERA_GRANT, and PATIENT tombstones are persisted");

        Console.WriteLine($"W7-M6-03 DB checks: {passed}/{passed} PASS under aura_profile_app.");
    }

    private sealed class StaticAccounts : IAccountAuthority
    {
        public Task<AccountAuthoritySnapshot?> GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<AccountAuthoritySnapshot?>(new(id, "ACTIVE", new[] { "DOCTOR", "PATIENT" }));
    }

    private sealed class StaticBindings : IAnalysisBindingAuthority
    {
        public Task<AnalysisBinding?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult<AnalysisBinding?>(null);
    }
}
