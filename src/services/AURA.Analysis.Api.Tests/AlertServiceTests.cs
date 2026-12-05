using AURA.Analysis.Api.Alerts;
using AURA.Analysis.Api.Analytics;
using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class AlertServiceTests
{
    [Fact]
    public async Task Visible_alert_after_candidate_500_can_be_acknowledged_but_stale_source_cannot()
    {
        var tenant = Guid.NewGuid(); var clinic = Guid.NewGuid(); var patient = Guid.NewGuid();
        var candidates = Enumerable.Range(0, 501).Select(_ => new AlertCandidate(tenant, clinic, patient,
            Guid.NewGuid(), Guid.NewGuid(), 1, 1, "COMPLETED", "HIGH", null, true, "UNAVAILABLE", DateTimeOffset.UtcNow)).ToArray();
        var repository = new FakeAlerts { Candidates = candidates };
        var service = new AlertService(repository, new FakeAccess(_ => Task.FromResult(new AnalyticsAccessGrant(tenant, clinic, null, null, 1))));
        var target = candidates[^1];
        var source = Assert.Single(AlertSourceRules.Derive(target.Facts));
        var alertId = AlertSourceRules.ToAlertId(source);
        var ack = await service.ChangeStateAsync(Guid.NewGuid(), clinic, alertId, new("ACKNOWLEDGED", 1, "checked"), null, default);
        Assert.Equal("ACKNOWLEDGED", ack.Status);
        Assert.Equal(target.AnalysisId, ack.AnalysisId);
        repository.Candidates = [target with { ResultId = Guid.NewGuid(), ResultVersion = 2, HasCurrentReview = false, ReviewVersion = null }];
        var stale = await Assert.ThrowsAsync<UploadFailure>(() => service.ChangeStateAsync(Guid.NewGuid(), clinic, alertId,
            new("CLOSED", 2, "stale result"), null, default));
        Assert.Equal(404, stale.Status);
    }

    [Fact]
    public async Task Profile_dependency_error_does_not_fallback_to_doctor_scope_or_read_data()
    {
        var access = new FakeAccess(_ => Task.FromException<AnalyticsAccessGrant>(UploadFailure.Dependency("Profile")));
        var repository = new FakeAlerts();
        var service = new AlertService(repository, access);

        var failure = await Assert.ThrowsAsync<UploadFailure>(() => service.ListAsync(
            Guid.NewGuid(), Guid.NewGuid(), 20, null, "corr", CancellationToken.None));

        Assert.Equal(503, failure.Status);
        Assert.Equal(1, access.Calls);
        Assert.Equal(0, repository.ReadCandidatesCalls);
    }

    [Fact]
    public async Task Doctor_assignment_response_at_500_cap_fails_closed_before_querying_alert_data()
    {
        var access = new FakeAccess(request => request.ResourceScope == "CLINIC"
            ? Task.FromException<AnalyticsAccessGrant>(new UploadFailure(403, "ERR_FORBIDDEN", "denied", details: [new("authority", "ROLE_DENIED")]))
            : Task.FromResult(new AnalyticsAccessGrant(Guid.NewGuid(), request.ClinicId,
                null, Enumerable.Range(0, 500).Select(_ => Guid.NewGuid()).ToArray(), 1)));
        var repository = new FakeAlerts();
        var service = new AlertService(repository, access);

        var failure = await Assert.ThrowsAsync<UploadFailure>(() => service.ListAsync(
            Guid.NewGuid(), Guid.NewGuid(), 20, null, "corr", CancellationToken.None));

        Assert.Equal(503, failure.Status);
        Assert.Equal(2, access.Calls);
        Assert.Equal(0, repository.ReadCandidatesCalls);
    }

    private sealed class FakeAccess(Func<AnalyticsAccessRequest, Task<AnalyticsAccessGrant>> result) : IAnalyticsAccessResolver
    {
        public int Calls { get; private set; }
        public Task<AnalyticsAccessGrant> ResolveAsync(AnalyticsAccessRequest request, CancellationToken ct)
        {
            Calls++;
            return result(request);
        }
    }

    private sealed class FakeAlerts : IAlertRepository, IAlertScopeRepository
    {
        public IReadOnlyList<AlertCandidate> Candidates { get; set; } = [];
        public Task<AlertScope?> FindScopeAsync(Guid alertId, CancellationToken ct) => Task.FromResult<AlertScope?>(
            Candidates.LastOrDefault() is { } c ? new(c.TenantId, c.ClinicId, c.PatientId, c.AnalysisId) : null);
        public Task<AlertCandidate?> ReadCandidateAsync(Guid tenantId, Guid clinicId, Guid patientId, Guid analysisId, CancellationToken ct) =>
            Task.FromResult(Candidates.FirstOrDefault(c => c.TenantId == tenantId && c.ClinicId == clinicId && c.PatientId == patientId && c.AnalysisId == analysisId));
        public int ReadCandidatesCalls { get; private set; }
        public Task<IReadOnlyList<AlertCandidate>> ReadCandidatesAsync(Guid tenantId, Guid clinicId,
            IReadOnlyCollection<Guid>? patientIds, int limit, CancellationToken ct)
        {
            ReadCandidatesCalls++;
            return Task.FromResult<IReadOnlyList<AlertCandidate>>(Candidates.Take(limit).ToArray());
        }
        public Task MaterializeSourcesAsync(Guid clinicId, Guid actorId, IReadOnlyCollection<AlertSource> sources,
            string correlationId, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<AlertStateRecord>> ReadStatesAsync(Guid tenantId, Guid clinicId,
            IReadOnlyCollection<Guid> analysisIds, CancellationToken ct) => Task.FromResult<IReadOnlyList<AlertStateRecord>>([]);
        public Task<AlertStateRecord> ChangeStateAsync(Guid clinicId, Guid actorId, AlertSource source,
            int expectedVersion, string targetStatus, string reason, string correlationId, CancellationToken ct) =>
            Task.FromResult(new AlertStateRecord(source, targetStatus, expectedVersion + 1, reason));
    }
}
