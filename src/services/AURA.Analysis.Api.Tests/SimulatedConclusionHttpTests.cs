using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Http;
using AURA.Analysis.Api.Upload;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class SimulatedConclusionHttpTests
{
    private sealed class Identity(Guid actor,string role):IAnalysisUserIdentityResolver
    {
        public Task<AnalysisUserContext> ResolveAsync(HttpRequest request,CancellationToken ct)
        {
            if(request.Headers.Authorization!="Bearer fixture")throw new UploadFailure(401,"ERR_UNAUTHORIZED","Authentication required");
            return Task.FromResult(new AnalysisUserContext(actor,[role]));
        }
    }
    private sealed class Query(AnalysisDetailResponse source):IAnalysisQueryRepository
    {
        public AnalysisDetailResponse Source=source;
        public Task<AnalysisIdentity?> FindIdentityAsync(Guid id,CancellationToken ct)=>Task.FromResult<AnalysisIdentity?>(
            id==Source.AnalysisId?new(id,Source.BatchId,FakeAccess.Tenant,Source.PatientId,Source.OwnerId):null);
        public Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity id,string? correlation,CancellationToken ct)=>Task.FromResult<AnalysisDetailResponse?>(Source);
    }
    private sealed class Reviews:ISimulatedConclusionReviewRepository
    {
        public SimulatedConclusionReview? Value;public int Writes;
        public Task<SimulatedConclusionReview?> ReadAsync(Guid image,Guid result,CancellationToken ct)=>Task.FromResult(Value?.SourceResultId==result?Value:null);
        public Task<SimulatedConclusionReview> SaveAsync(Guid image,Guid doctor,SimulatedConclusionReviewRequest request,CancellationToken ct)
        {
            if(request.BaseVersion!=(Value?.Version??0))throw new UploadFailure(409,"ERR_CONCURRENT_REVIEW","Reload");
            Writes++;Value=new(Guid.NewGuid(),request.SourceResultId,request.BaseVersion+1,doctor,request.Decision,request.Conclusion,request.Recommendation,DateTimeOffset.UtcNow);
            return Task.FromResult(Value);
        }
    }

    [Theory]
    [InlineData(false,"DOCTOR",true,404)]
    [InlineData(true,"PATIENT",true,403)]
    [InlineData(true,"CLINIC_ADMIN",true,403)]
    [InlineData(true,"DOCTOR",false,403)]
    [InlineData(true,"DOCTOR",true,200)]
    public async Task Simulation_review_requires_feature_doctor_and_current_assignment(bool enabled,string role,bool allowed,int expected)
    {
        var actor=Guid.NewGuid();var source=SimulatedConclusionsTests.Source() with {OwnerId=actor};
        var query=new Query(source);var reviews=new Reviews();var access=new FakeAccess {Allowed=allowed};
        var builder=WebApplication.CreateBuilder();builder.WebHost.UseTestServer();builder.Logging.ClearProviders();
        builder.Configuration["Analysis:EnableSimulatedConclusions"]=enabled.ToString();
        builder.Services.AddSingleton<IAnalysisUserIdentityResolver>(new Identity(actor,role));
        builder.Services.AddSingleton(new SimulatedConclusionService(new(query,access),reviews));
        await using var app=builder.Build();app.MapAnalysisEndpoints();await app.StartAsync();
        using var client=app.GetTestClient();client.DefaultRequestHeaders.Authorization=new("Bearer","fixture");
        var url=$"/api/v1/analyses/{source.AnalysisId}/simulated-conclusion";
        var before=JsonSerializer.Serialize(query.Source,UploadJson.Options);
        var request=new SimulatedConclusionReviewRequest(0,source.Result!.ResultId,"AMENDED","Kết luận kịch bản đã sửa","Đối chiếu hồ sơ.");
        using var response=await client.PutAsJsonAsync(url+"/review?clinicContextId="+Guid.NewGuid(),request);
        Assert.Equal(expected,(int)response.StatusCode);
        Assert.Equal(expected==200?1:0,reviews.Writes);
        Assert.Equal(before,JsonSerializer.Serialize(query.Source,UploadJson.Options));
        if(expected!=200)return;
        Assert.Equal("DOCTOR_REVIEW",access.LastAction);
        using var read=await client.GetAsync(url);
        var view=await read.Content.ReadFromJsonAsync<SimulatedConclusionView>(UploadJson.Options);
        Assert.True(view!.IsSimulated);Assert.Equal(request.Conclusion,view.Review!.Conclusion);
        using var stale=await client.PutAsJsonAsync(url+"/review?clinicContextId="+Guid.NewGuid(),request);
        Assert.Equal(HttpStatusCode.Conflict,stale.StatusCode);
        using var badSource=await client.PutAsJsonAsync(url+"/review?clinicContextId="+Guid.NewGuid(),request with {SourceResultId=Guid.NewGuid()});
        Assert.Equal(HttpStatusCode.Conflict,badSource.StatusCode);
        client.DefaultRequestHeaders.Authorization=null;
        using var unsigned=await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized,unsigned.StatusCode);
    }

    [PostgresFact]
    public async Task PostgreSQL_review_is_versioned_persistent_and_does_not_change_AI_or_clinical_reviews()
    {
        await using var db=NpgsqlDataSource.Create(Environment.GetEnvironmentVariable("AURA_SCRUM345_TEST_CONNECTION_STRING")!);
        var image=Guid.NewGuid();var result=Guid.NewGuid();
        await DoctorReviewTests.SeedCompletedAnalysis(db,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),image,Guid.NewGuid(),result,isMock:false);
        async Task<string> Source()
        {
            await using var command=db.CreateCommand("SELECT row_to_json(r)::text FROM analysis.analysis_results r WHERE id=$1");
            command.Parameters.AddWithValue(result);return (string)(await command.ExecuteScalarAsync())!;
        }
        var before=await Source();
        var repo=new PostgresSimulatedConclusionReviewRepository(db);
        var request=new SimulatedConclusionReviewRequest(0,result,"CONFIRMED","Kết luận kịch bản","Đối chiếu");
        var review=await repo.SaveAsync(image,Guid.NewGuid(),request,default);
        Assert.Equal(1,review.Version);Assert.Equal(review,await repo.ReadAsync(image,result,default));
        await Assert.ThrowsAsync<UploadFailure>(()=>repo.SaveAsync(image,Guid.NewGuid(),request,default));
        var edited=await repo.SaveAsync(image,Guid.NewGuid(),request with {BaseVersion=1,Decision="AMENDED",Conclusion="Kịch bản đã sửa"},default);
        Assert.Equal(2,edited.Version);
        var concurrent=await Task.WhenAll(Enumerable.Range(0,8).Select(async _=>
        {
            try { await repo.SaveAsync(image,Guid.NewGuid(),request with {BaseVersion=2},default);return true; }
            catch(UploadFailure error) when(error.Code=="ERR_CONCURRENT_REVIEW"){return false;}
        }));
        Assert.Single(concurrent,success=>success);
        Assert.Equal(3,(await repo.ReadAsync(image,result,default))!.Version);
        await Assert.ThrowsAsync<UploadFailure>(()=>repo.SaveAsync(image,Guid.NewGuid(),request with {SourceResultId=Guid.NewGuid()},default));
        Assert.Equal(before,await Source());
        await using var count=db.CreateCommand("SELECT count(*) FROM analysis.doctor_reviews WHERE image_id=$1");
        count.Parameters.AddWithValue(image);Assert.Equal(0L,await count.ExecuteScalarAsync());
        await using var remove=db.CreateCommand("DELETE FROM analysis.analysis_results WHERE id=$1");
        remove.Parameters.AddWithValue(result);await remove.ExecuteNonQueryAsync();
        Assert.Null(await repo.ReadAsync(image,result,default));
    }
}
