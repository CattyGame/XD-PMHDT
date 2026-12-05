using AURA.Analysis.Api.Upload;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class PersonalAnalysisHistoryServiceTests
{
    [Fact]
    public async Task Personal_history_uses_actor_bound_cursor_and_keeps_pages_stable()
    {
        var actor=Guid.NewGuid();var tenant=Guid.NewGuid();
        var rows=Enumerable.Range(0,3).Select(index=>new PersonalHistoryRow(tenant,
            new(Guid.NewGuid(),Guid.NewGuid(),"COMPLETED","PENDING",DateTime.UnixEpoch.AddMinutes(index)))).ToArray();
        var repository=new HistoryRepository(actor,rows);var service=new PersonalAnalysisHistoryService(repository);
        var first=await service.GetAsync(actor,2,null,default);
        Assert.Equal(2,first.Items.Count);Assert.NotNull(first.NextCursor);
        var second=await service.GetAsync(actor,2,first.NextCursor,default);
        Assert.Single(second.Items);Assert.Null(second.NextCursor);
        Assert.Equal(tenant,repository.LastTenant);
        await Assert.ThrowsAsync<UploadFailure>(()=>service.GetAsync(Guid.NewGuid(),2,first.NextCursor,default));
    }

    private sealed class HistoryRepository(Guid expectedActor,PersonalHistoryRow[] rows):IPersonalAnalysisHistoryRepository
    {
        public Guid? LastTenant { get; private set; }
        public Task<IReadOnlyList<PersonalHistoryRow>> ListAsync(Guid actorId,Guid? tenantId,DateTime? afterCreatedAt,
            Guid? afterAnalysisId,int limit,CancellationToken ct)
        {
            if(actorId!=expectedActor)throw new InvalidOperationException("Unexpected actor scope.");
            LastTenant=tenantId;
            var result=rows.Where(x=>tenantId is null||x.TenantId==tenantId)
                .Where(x=>afterCreatedAt is null||x.Item.CreatedAt<afterCreatedAt.Value
                    ||x.Item.CreatedAt==afterCreatedAt.Value&&x.Item.AnalysisId.CompareTo(afterAnalysisId!.Value)<0)
                .OrderByDescending(x=>x.Item.CreatedAt).ThenByDescending(x=>x.Item.AnalysisId).Take(limit).ToArray();
            return Task.FromResult<IReadOnlyList<PersonalHistoryRow>>(result);
        }
    }
}
