using AURA.Analysis.Api.Upload;
using System.Text.Json;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class DoctorReviewServiceTests
{
    [Fact]
    public async Task SubmitAsync_StructuredCorrectionDoesNotInventClinicalRisk()
    {
        var clinic = Guid.NewGuid();
        var analysisId = Guid.NewGuid();
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(analysisId, Guid.NewGuid(), FakeAccess.Tenant, Guid.NewGuid(), clinic)),
            new AccessResolver(true), repo);
        var request = JsonSerializer.Deserialize<DoctorReviewRequest>("""
            {"isApproved":false,"baseVersion":0,"reason":"  Review original image  ","clinicalReview":{
                "drFinding":"UNDETERMINED","conclusion":"  Needs further evaluation.  ",
                "recommendation":"  Compare original image.  ","aiResultVersion":1,"cdsVersion":"aura-cds-dr-v1"}}
            """, UploadJson.Options)!;

        var response = await service.SubmitAsync(Guid.NewGuid(), clinic, analysisId, request, "cds-review", default);

        Assert.Null(response.CorrectedRiskLevel);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(repo.LastCommand, UploadJson.Options));
        var saved = json.RootElement.GetProperty("clinicalReview");
        Assert.Equal("UNDETERMINED", saved.GetProperty("drFinding").GetString());
        Assert.Equal("Needs further evaluation.", saved.GetProperty("conclusion").GetString());
        Assert.Equal("Compare original image.", saved.GetProperty("recommendation").GetString());
    }

    [Theory]
    [InlineData("{\"drFinding\":\"LOW\",\"conclusion\":\"Finding\",\"recommendation\":\"Review\",\"aiResultVersion\":1,\"cdsVersion\":\"aura-cds-dr-v1\"}")]
    [InlineData("{\"drFinding\":\"DR\",\"conclusion\":\"  \",\"recommendation\":\"Review\",\"aiResultVersion\":1,\"cdsVersion\":\"aura-cds-dr-v1\"}")]
    [InlineData("{\"drFinding\":\"DR\",\"conclusion\":\"Finding\",\"recommendation\":null,\"aiResultVersion\":1,\"cdsVersion\":\"aura-cds-dr-v1\"}")]
    [InlineData("{\"drFinding\":null,\"conclusion\":\"Finding\",\"recommendation\":\"Review\",\"aiResultVersion\":1,\"cdsVersion\":\"aura-cds-dr-v1\"}")]
    [InlineData("{\"drFinding\":\"DR\",\"conclusion\":\"Finding\",\"recommendation\":\"Review\",\"aiResultVersion\":0,\"cdsVersion\":\"aura-cds-dr-v1\"}")]
    public async Task SubmitAsync_InvalidStructuredApprovalIsRejectedBeforePersistence(string clinicalJson)
    {
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(new AnalysisRepository(null), new AccessResolver(true), repo);
        var request = JsonSerializer.Deserialize<DoctorReviewRequest>(
            "{\"isApproved\":true,\"baseVersion\":0,\"clinicalReview\":" + clinicalJson + "}", UploadJson.Options)!;

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request, "cds-review", default));

        Assert.Equal(400, error.Status);
        Assert.Null(repo.LastCommand);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, " ")]
    [InlineData("CRITICAL", "Compared image")]
    public async Task SubmitAsync_StructuredCorrectionStillValidatesReasonAndOptionalRisk(string? risk, string? reason)
    {
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(new AnalysisRepository(null), new AccessResolver(true), repo);
        var request = new DoctorReviewRequest(false, 0, risk, reason)
        {
            ClinicalReview = new("UNDETERMINED", "Need evaluation", "Compare image", 1, "aura-cds-dr-v1")
        };

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request, "cds-review", default));

        Assert.Equal(400, error.Status);
        Assert.Null(repo.LastCommand);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SubmitAsync_StructuredReviewRejectsOverlongText(bool conclusion)
    {
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(new AnalysisRepository(null), new AccessResolver(true), repo);
        var request = new DoctorReviewRequest(true, 0)
        {
            ClinicalReview = new("DR", conclusion ? new string('a', 2001) : "Finding",
                conclusion ? "Review" : new string('a', 2001), 1, "aura-cds-dr-v1")
        };

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request, "cds-review", default));

        Assert.Equal(400, error.Status);
        Assert.Null(repo.LastCommand);
    }

    private sealed class AnalysisRepository(AnalysisIdentity? identity) : IAnalysisQueryRepository
    {
        public Task<AnalysisIdentity?> FindIdentityAsync(Guid analysisId, CancellationToken ct) => Task.FromResult(identity);
        public Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity value, string? correlationId, CancellationToken ct) =>
            Task.FromResult<AnalysisDetailResponse?>(null);
    }

    private sealed class AccessResolver(bool allowed) : IPatientAccessResolver
    {
        public PatientAccessRequest? LastRequest { get; private set; }
        public Task<AccessDecision> ResolveAsync(PatientAccessRequest request, CancellationToken ct)
        {
            LastRequest = request;
            return Task.FromResult(new AccessDecision(allowed, FakeAccess.Tenant, "CLINIC", request.ClinicId!.Value,
                "CLINIC:" + request.ClinicId.Value, 1));
        }
    }

    private sealed class ReviewRepository : IDoctorReviewRepository
    {
        public DoctorReviewCommand? LastCommand { get; private set; }
        public UploadFailure? Failure { get; set; }
        public Task<DoctorReviewDto> SubmitAsync(DoctorReviewCommand command, CancellationToken ct)
        {
            LastCommand = command;
            if (Failure is not null) throw Failure;
            return Task.FromResult(new DoctorReviewDto(Guid.NewGuid(), command.AnalysisId,
                command.BaseVersion + 1, command.IsApproved, command.CorrectedRiskLevel, command.DoctorNotes,
                command.DoctorId, DateTimeOffset.UtcNow, command.Reason, 1, command.IcdrLevel));
        }
    }

    [Fact]
    public async Task SubmitAsync_AuthorizedDoctor_PersistsSeparateRevisionWithExpectedVersion()
    {
        var doctor = Guid.NewGuid();
        var clinic = Guid.NewGuid();
        var analysisId = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var repo = new ReviewRepository();
        var access = new AccessResolver(true);
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(analysisId, Guid.NewGuid(), FakeAccess.Tenant, patient, clinic)),
            access,
            repo);

        var result = await service.SubmitAsync(doctor, clinic, analysisId,
            new DoctorReviewRequest(false, 3, " high ", "  Reconcile fundus image  ", "  Clinical note  "),
            "corr-342", CancellationToken.None);

        Assert.Equal("DOCTOR_REVIEW", access.LastRequest!.Action);
        Assert.Equal(analysisId, access.LastRequest.AnalysisId);
        Assert.Equal(4, result.Version);
        Assert.Equal(3, repo.LastCommand!.BaseVersion);
        Assert.Equal("HIGH", repo.LastCommand.CorrectedRiskLevel);
        Assert.Equal("Reconcile fundus image", repo.LastCommand.Reason);
        Assert.Equal("Clinical note", repo.LastCommand.DoctorNotes);
        Assert.Null(repo.LastCommand.IcdrLevel);
        Assert.Equal(doctor, repo.LastCommand.DoctorId);
    }

    [Fact]
    public async Task SubmitAsync_ApprovedDoctorReviewStoresExplicitIcdrGrade()
    {
        var doctor = Guid.NewGuid();
        var clinic = Guid.NewGuid();
        var analysisId = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(analysisId, Guid.NewGuid(), FakeAccess.Tenant, patient, clinic)),
            new AccessResolver(true), repo);

        var response = await service.SubmitAsync(doctor, clinic, analysisId,
            new DoctorReviewRequest(true, 0, DoctorNotes: "Reviewed by ophthalmologist", IcdrLevel: "mild_npdr"),
            "scrum368", CancellationToken.None);

        Assert.Equal("MILD_NPDR", repo.LastCommand!.IcdrLevel);
        Assert.Equal("MILD_NPDR", response.IcdrLevel);
    }

    [Fact]
    public async Task SubmitAsync_NeverAcceptsIcdrGradeWithoutDoctorApproval()
    {
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(Guid.NewGuid(), Guid.NewGuid(), FakeAccess.Tenant, Guid.NewGuid(), Guid.NewGuid())),
            new AccessResolver(true), repo);

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new DoctorReviewRequest(false, 0, "HIGH", "reason", IcdrLevel: "MILD_NPDR"), "scrum368", CancellationToken.None));

        Assert.Equal(400, error.Status);
        Assert.Null(repo.LastCommand);
    }

    [Fact]
    public async Task SubmitAsync_UnassignedDoctor_IsForbiddenAndDoesNotWriteRevision()
    {
        var analysisId = Guid.NewGuid();
        var clinic = Guid.NewGuid();
        var doctor = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(analysisId, Guid.NewGuid(), FakeAccess.Tenant, patient, clinic)),
            new AccessResolver(false),
            repo);

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(doctor, clinic, analysisId,
            new DoctorReviewRequest(true, 0), "corr-342", CancellationToken.None));

        Assert.Equal(403, error.Status);
        Assert.Null(repo.LastCommand);
    }

    [Theory]
    [InlineData(null, "reason")]
    [InlineData("HIGH", "  ")]
    public async Task SubmitAsync_CorrectionRequiresRiskLevelAndReason(string? risk, string reason)
    {
        var repo = new ReviewRepository();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(Guid.NewGuid(), Guid.NewGuid(), FakeAccess.Tenant, Guid.NewGuid(), Guid.NewGuid())),
            new AccessResolver(true),
            repo);

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), new DoctorReviewRequest(false, 0, risk, reason), "corr-342", CancellationToken.None));

        Assert.Equal(400, error.Status);
        Assert.Null(repo.LastCommand);
    }

    [Fact]
    public async Task SubmitAsync_RepositoryVersionConflict_IsReturnedAsHttp409()
    {
        var repo = new ReviewRepository
        {
            Failure = new UploadFailure(409, "ERR_CONCURRENT_REVIEW", "Stale review version.")
        };
        var clinic = Guid.NewGuid();
        var patient = Guid.NewGuid();
        var service = new DoctorReviewService(
            new AnalysisRepository(new AnalysisIdentity(Guid.NewGuid(), Guid.NewGuid(), FakeAccess.Tenant, patient, clinic)),
            new AccessResolver(true),
            repo);

        var error = await Assert.ThrowsAsync<UploadFailure>(() => service.SubmitAsync(Guid.NewGuid(), clinic,
            Guid.NewGuid(), new DoctorReviewRequest(true, 0), "corr-342", CancellationToken.None));

        Assert.Equal(409, error.Status);
        Assert.Equal("ERR_CONCURRENT_REVIEW", error.Code);
    }
}
