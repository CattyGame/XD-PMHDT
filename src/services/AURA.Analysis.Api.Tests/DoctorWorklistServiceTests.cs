using AURA.Analysis.Api.Upload;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class DoctorWorklistServiceTests
{
    [Fact]
    public async Task Worklist_pages_all_assigned_cases_including_patient_201_and_binds_cursor_to_doctor_and_clinic()
    {
        var doctor=Guid.NewGuid();var clinic=Guid.NewGuid();var tenant=Guid.NewGuid();
        var patients=Enumerable.Range(0,201).Select(_=>Guid.NewGuid()).ToArray();
        var candidates=patients.Select((patient,index)=>
        {
            var id=Guid.NewGuid();var created=DateTime.UnixEpoch.AddSeconds(index);
            return new DoctorWorklistCandidate(new(id,id,tenant,patient,clinic),created);
        }).ToArray();
        var assignments=new Assignments(patients);var repository=new WorklistRepository(candidates);
        var access=new WorklistAccess(doctor,clinic,tenant);var queryRepository=new AnalysisRepository();
        var query=new AnalysisQueryService(queryRepository,access);
        var service=new DoctorWorklistService(assignments,repository,access,query);
        var request=new DefaultHttpContext().Request;

        var all=new List<AnalysisDetailResponse>();string? cursor=null;string? firstCursor=null;
        for(var page=0;page<4;page++)
        {
            var response=await service.GetAsync(request,doctor,clinic,100,cursor,default,"worklist-test");
            all.AddRange(response.Items);cursor=response.NextCursor;firstCursor??=cursor;
            if(cursor is null)break;
        }
        Assert.Equal(201,all.Count);
        Assert.Equal(201,all.Select(x=>x.AnalysisId).Distinct().Count());
        Assert.Equal(candidates[200].Identity.AnalysisId,all[^1].AnalysisId);

        await Assert.ThrowsAsync<UploadFailure>(()=>service.GetAsync(request,Guid.NewGuid(),clinic,100,firstCursor,default,"worklist-test"));
        await Assert.ThrowsAsync<UploadFailure>(()=>service.GetAsync(request,doctor,clinic,100,firstCursor,default,"worklist-test","Hoa"));
        var longName=new string('ắ',200);
        var named=await service.GetAsync(request,doctor,clinic,100,null,default,"worklist-test",longName);
        Assert.NotNull(named.NextCursor);Assert.True(named.NextCursor!.Length<=512);
        var namedNext=await service.GetAsync(request,doctor,clinic,100,named.NextCursor,default,"worklist-test",longName);
        Assert.NotEmpty(namedNext.Items);
    }

    private sealed class Assignments(Guid[] patients):IDoctorAssignmentClient
    {
        public Task<IReadOnlyList<Guid>> GetActivePatientIdsAsync(HttpRequest request,Guid clinicId,Guid doctorId,string? correlationId,CancellationToken ct,string? search=null)
            =>Task.FromResult<IReadOnlyList<Guid>>(patients);
    }
    private sealed class WorklistRepository(DoctorWorklistCandidate[] rows):IDoctorWorklistRepository
    {
        public Task<IReadOnlyList<DoctorWorklistCandidate>> ListDoctorWorklistAsync(Guid clinicId,IReadOnlyCollection<Guid> patientIds,
            DateTime? afterCreatedAt,Guid? afterAnalysisId,int limit,CancellationToken ct)
        {
            var matched=rows.Where(x=>patientIds.Contains(x.Identity.PatientId)&&x.Identity.OwnerId==clinicId)
                .Where(x=>afterCreatedAt is null||x.CreatedAt>afterCreatedAt.Value
                    ||x.CreatedAt==afterCreatedAt.Value&&x.Identity.AnalysisId.CompareTo(afterAnalysisId!.Value)>0)
                .OrderBy(x=>x.CreatedAt).ThenBy(x=>x.Identity.AnalysisId).Take(limit).ToArray();
            return Task.FromResult<IReadOnlyList<DoctorWorklistCandidate>>(matched);
        }
    }
    private sealed class WorklistAccess(Guid doctor,Guid clinic,Guid tenant):IPatientAccessResolver
    {
        public Task<AccessDecision> ResolveAsync(PatientAccessRequest request,CancellationToken ct)
            =>Task.FromResult(new AccessDecision(request.RequesterId==doctor&&request.ClinicId==clinic&&request.AnalysisId is not null,
                tenant,"CLINIC",clinic,$"CLINIC:{clinic:D}",1));
    }
    private sealed class AnalysisRepository: IAnalysisQueryRepository,IAnalysisBulkQueryRepository
    {
        public Task<AnalysisIdentity?> FindIdentityAsync(Guid analysisId,CancellationToken ct)=>Task.FromResult<AnalysisIdentity?>(null);
        public Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity identity,string? correlationId,CancellationToken ct)
            =>Task.FromResult<AnalysisDetailResponse?>(ToDetail(identity));
        public Task<IReadOnlyList<AnalysisDetailResponse>> ReadManyAsync(IReadOnlyList<AnalysisIdentity> identities,string? correlationId,CancellationToken ct)
            =>Task.FromResult<IReadOnlyList<AnalysisDetailResponse>>(identities.Select(ToDetail).ToArray());
        private static AnalysisDetailResponse ToDetail(AnalysisIdentity x)=>new(x.AnalysisId,x.BatchId,x.PatientId,"COMPLETED","PENDING",
            DateTime.UnixEpoch,DateTime.UnixEpoch,x.OwnerId,Guid.NewGuid(),new(x.AnalysisId),null,null,null,null,0);
    }
}
