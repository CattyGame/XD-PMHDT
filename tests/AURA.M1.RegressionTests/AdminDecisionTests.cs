using AURA.Common.Audit;
using AURA.Identity.Api;
using AURA.Profile.Api;
using Npgsql;
using AURA.Notification.Api;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AURA.M1.RegressionTests;

public class AdminDecisionTests
{
    [M1PostgresFact]
    public async Task Bootstrap_replay_preserves_new_decision_rows_and_existing_tenant_boundaries()
    {
        await using var db = await Database.CreateAsync();
        var inbox = new NotificationInboxRepository(db.Notification, NullLogger<NotificationInboxRepository>.Instance);
        var account = Guid.NewGuid();
        var saved = await inbox.SaveAsync(new(account, null, Guid.NewGuid(), null, "ADMIN_DECISION", AdminDecisionStore.Titles[0], "/notifications"), default);
        Assert.Equal(SaveInboxOutcome.Created, saved.Outcome);
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !Directory.Exists(Path.Combine(root.FullName, "infra/postgres/migrations"))) root = root.Parent;
        Assert.NotNull(root);
        foreach (var migration in new[] {"017_notification_payment_and_delivery_jobs.sql", "020_notification_consultations.sql", "023_admin_decision_notifications.sql"})
        {
            var sql = await File.ReadAllTextAsync(Path.Combine(root!.FullName, "infra/postgres/migrations", migration));
            // Only this uniquely owned clone is allowed; production migration keeps its aura_dev guard.
            await db.SqlAsync(sql.Replace("current_database() <> 'aura_dev'", "current_database() NOT LIKE 'aura_m1_test_%'"));
        }
        Assert.Single((await inbox.GetInboxAsync(account, 20, null, false, default)).Items);
        await Assert.ThrowsAsync<PostgresException>(() => inbox.SaveAsync(new(account, null, Guid.NewGuid(), Guid.NewGuid(), "ANALYSIS_COMPLETED", "analysis", "/notifications"), default));
    }
    [M1PostgresFact]
    public async Task Account_status_decision_commits_a_redacted_durable_source_event()
    {
        await using var db = await Database.CreateAsync();
        var identities = new IdentityRepository(db.Identity);
        var actor = await identities.CreateAccountAsync("decision-admin-" + Guid.NewGuid());
        var target = await identities.CreateAccountAsync("decision-target-" + Guid.NewGuid());
        await db.SqlAsync("INSERT INTO identity.account_roles(account_id,role_name) VALUES($1,'SYSTEM_ADMIN')", actor.AccountId);
        var changed = await identities.UpdateAccountStatusAdminAsync(actor.AccountId, target.AccountId, "DISABLED", 1, "private administrative reason", "decision-test");
        Assert.True(changed.Success);
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM identity.audit_events WHERE payload->>'resourceId'=$1", target.AccountId.ToString("D")));
        Assert.DoesNotContain("private administrative reason", await db.ScalarAsync<string>("SELECT payload::text FROM identity.audit_events"));
        await db.SqlAsync("""
            CREATE FUNCTION identity.decision_audit_failure() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'test-only audit outage'; END $$;
            CREATE TRIGGER decision_audit_failure BEFORE INSERT ON identity.audit_outbox FOR EACH ROW EXECUTE FUNCTION identity.decision_audit_failure();
            """);
        await Assert.ThrowsAsync<PostgresException>(() => identities.UpdateAccountStatusAdminAsync(actor.AccountId, target.AccountId, "ACTIVE", 2, "restore", "decision-retry"));
        Assert.Equal("DISABLED", (await identities.GetAccountByIdAsync(target.AccountId))!.AccountStatus);
        Assert.Equal(1L, await db.ScalarAsync<long>("SELECT count(*) FROM identity.audit_events"));
    }

    [M1PostgresFact]
    public async Task Clinic_decision_targets_current_admins_and_projection_rollback_preserves_delivery()
    {
        await using var db = await Database.CreateAsync();
        var owner = Guid.NewGuid(); var staff = Guid.NewGuid();
        await db.SqlAsync("INSERT INTO profile.profiles(account_id,display_name) VALUES($1,'owner'),($2,'staff')", owner, staff);
        var profile = new ProfileRepository(db.Profile);
        var clinic = await profile.RegisterClinicAsync(owner, new("Decision clinic", null, null, null, null));
        await profile.AddOrReactivateClinicMemberAsync(clinic.ClinicId, staff, "STAFF", owner);
        var changed = await profile.UpdateClinicStatusWithVersionAsync(owner, clinic.ClinicId, "SUSPENDED", "private reason", 1, "clinic-decision");
        Assert.NotNull(changed.Clinic);
        var source = new AuditStore(db.Profile, AuditSource.Profile);
        var projection = new AuditProjection(db.Profile);
        while (await source.ClaimAsync(default) is { } claim)
        {
            await projection.AcceptAsync(claim.Event, default);
            await projection.AcceptAsync(claim.Event, default);
            Assert.True(await source.CompleteAsync(claim, default));
        }
        var store = new AdminDecisionStore(db.Profile);
        var decision = Assert.Single(await store.PendingAsync(default));
        Assert.Equal(owner, decision.AccountId); Assert.Equal(clinic.TenantId, decision.TenantId);
        Assert.DoesNotContain("private reason", decision.Title);
        var stale = await profile.UpdateClinicStatusWithVersionAsync(owner, clinic.ClinicId, "ACTIVE", "stale", 1, "stale");
        Assert.True(stale.VersionConflict);
        Assert.Single(await store.PendingAsync(default));

        var e = AuditEvent.Create(AuditSource.Identity, owner, AuditAction.AccountStatusChanged, AuditResource.Account, staff.ToString("D"), "rollback", resourceVersion: 2);
        await db.SqlAsync("""
            CREATE FUNCTION profile.decision_outage() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN RAISE EXCEPTION 'test-only notification outbox outage'; END $$;
            CREATE TRIGGER decision_outage BEFORE INSERT ON profile.admin_decision_notifications FOR EACH ROW EXECUTE FUNCTION profile.decision_outage();
            """);
        await Assert.ThrowsAsync<PostgresException>(() => projection.AcceptAsync(e, default));
        Assert.Equal(0L, await db.ScalarAsync<long>("SELECT count(*) FROM profile.audit_inbox WHERE event_id=$1", e.EventId));
        await db.SqlAsync("DROP TRIGGER decision_outage ON profile.admin_decision_notifications");
        await projection.AcceptAsync(e, default);
        Assert.Equal(2, (await store.PendingAsync(default)).Count);
        Assert.False(await db.ScalarAsync<bool>("SELECT has_column_privilege('aura_profile_app','profile.admin_decision_notifications','account_id','UPDATE')"));
        Assert.False(await db.ScalarAsync<bool>("SELECT has_table_privilege('aura_notification_app','profile.admin_decision_notifications','SELECT')"));
    }
}
