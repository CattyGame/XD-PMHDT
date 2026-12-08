using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class EncounterReviewTests
{
    [Fact]
    public async Task Saved_group_cannot_be_read_after_access_to_a_secondary_image_is_revoked()
    {
        var anchor=Guid.NewGuid();var other=Guid.NewGuid();var tenant=Guid.NewGuid();var patient=Guid.NewGuid();var owner=Guid.NewGuid();
        var source=EncounterReview.Create([View("a.jpg") with {AnalysisId=anchor},View("b.jpg") with {AnalysisId=other}],true);
        var row=new AnalysisDetailResponse(anchor,Guid.NewGuid(),patient,"COMPLETED","REVIEWED",DateTime.UtcNow,DateTime.UtcNow,
            owner,owner,new(Guid.NewGuid()),null,null,null)
            {LatestReview=new(Guid.NewGuid(),anchor,1,true,null,null,owner,DateTimeOffset.UtcNow,null,1)
                {ClinicalReview=new("DR","Synthetic finding","Synthetic follow-up",1,ClinicalDecisionSupport.Version)
                    {EncounterReview=new(source.SnapshotDigest,source)}}};
        var repository=new ScopedRepository(row,other,tenant,patient,owner);
        var resolver=new ScopedAccess(other,tenant,owner);
        var queries=new AnalysisQueryService(repository,resolver);
        Assert.Equal(403,(await Assert.ThrowsAsync<UploadFailure>(()=>queries.GetAsync(owner,tenant,anchor,default,action:"DOCTOR_REVIEW"))).Status);
        resolver.AllowSecondary=true;
        Assert.Equal(row,await queries.GetAsync(owner,tenant,anchor,default,action:"DOCTOR_REVIEW"));
        var options=new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
            {DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull};
        var serialized=System.Text.Json.JsonSerializer.Serialize(row.LatestReview.ClinicalReview.EncounterReview,options);
        var roundtrip=System.Text.Json.JsonSerializer.Deserialize<EncounterReviewData>(serialized,options)!;
        EncounterReview.Validate(roundtrip);
        Assert.True(EncounterReview.Matches(source,roundtrip.Source));
        using var snapshot=System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(new{review=row.LatestReview},options));
        Assert.Equal(2,EncounterReview.SnapshotSourceIds(snapshot.RootElement).Count());
    }

    [Fact]
    public void Malformed_source_entries_are_validation_errors()
    {
        var source=EncounterReview.Create([View("a.jpg")],true);
        Assert.Throws<UploadFailure>(()=>EncounterReview.Validate(new(source.SnapshotDigest,source with {Views=[null!]})));
        Assert.Throws<UploadFailure>(()=>EncounterReview.Validate(new(source.SnapshotDigest,source with {
            Views=[source.Views[0] with {Result=source.Views[0].Result! with {Metrics=null!}}]})));
    }

    private sealed class ScopedRepository(AnalysisDetailResponse row,Guid other,Guid tenant,Guid patient,Guid owner):IAnalysisQueryRepository
    {
        public Task<AnalysisIdentity?> FindIdentityAsync(Guid id,CancellationToken ct)=>Task.FromResult<AnalysisIdentity?>(
            id==row.AnalysisId || id==other?new(id,row.BatchId,tenant,patient,owner):null);
        public Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity identity,string? correlation,CancellationToken ct)=>Task.FromResult<AnalysisDetailResponse?>(row);
    }
    private sealed class ScopedAccess(Guid other,Guid tenant,Guid owner):IPatientAccessResolver
    {
        public bool AllowSecondary;
        public Task<AccessDecision> ResolveAsync(PatientAccessRequest request,CancellationToken ct)=>
            Task.FromResult(new AccessDecision(request.AnalysisId!=other || AllowSecondary,tenant,"CLINIC",owner,owner.ToString(),1));
    }

    private static EncounterView View(string name, string state = "COMPLETED") => new(
        Guid.NewGuid(), name, "left", Guid.NewGuid(), Guid.NewGuid().ToString("N").PadRight(64,'a'), state,
        state == "COMPLETED" ? AnalysisResultMapper.Map(1,"null","{\"vesselDensity\":0.03,\"tortuosityIndex\":null}","[]",false,
            "frangi-v0.2","s45-frangi-1.3.0-integrated-research-aptos-a-v1","threshold",10,"research",[]) : null);

    [Fact]
    public void Preserves_each_eye_and_missing_evidence_without_averaging()
    {
        var first=View("a.jpg"); var failed=View("b.jpg","FAILED") with { EyeSide="right" };
        var result=EncounterReview.Create([failed,first],true);
        Assert.Equal("PARTIAL",result.Status);
        Assert.Equal(first,result.Views[0]);
        Assert.Null(result.Views[1].Result);
        Assert.Null(result.Views[0].Result!.Metrics.TortuosityIndex);
        Assert.False(result.Views[0].Result!.RiskAvailable);
    }

    [Fact]
    public void Invalid_groups_fail_closed_and_source_changes_invalidate_snapshot()
    {
        var view=View("a.jpg");
        Assert.Equal("UNAVAILABLE",EncounterReview.Create([view,view],true).Status);
        Assert.Equal("UNAVAILABLE",EncounterReview.Create([view,View("b.jpg")],false).Status);
        Assert.Equal("UNAVAILABLE",EncounterReview.Create([],true).Status);
        var source=EncounterReview.Create([view],true);
        var changed=EncounterReview.Create([view with {Result=view.Result! with {Version=2}}],true);
        Assert.NotEqual(source.SnapshotDigest,changed.SnapshotDigest);
        Assert.False(EncounterReview.Matches(source,source with {Views=[view with {EyeSide="right"}]}));
        Assert.True(EncounterReview.Matches(source,source));
        EncounterReview.Validate(new(source.SnapshotDigest,source));
    }

    [Fact]
    public void Physician_context_is_optional_bounded_and_keeps_its_own_source()
    {
        Assert.Null(EncounterReview.NormalizeContext(new(" ",null,null)));
        Assert.Equal("Known history",EncounterReview.NormalizeContext(new(" Known history ",null,null))!.History);
        Assert.Throws<UploadFailure>(()=>EncounterReview.NormalizeContext(new(new string('a',2001),null,null)));
        Assert.Throws<UploadFailure>(()=>EncounterReview.NormalizeContext(new(null,"bad\0text",null)));
    }
}
