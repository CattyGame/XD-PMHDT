namespace AURA.Analysis.Api.Upload;

/// <summary>
/// Aged upload attempts never become accepted in the background: acceptance requires the original
/// caller's current authority and request bytes. Reconciliation instead fences and cleans the exact
/// unaccepted attempt, or persists HOLD when Billing/Storage cannot prove the outcome.
/// </summary>
public sealed class UploadRecoveryReconciler(IUploadRecoveryJournal journal, ICreditReservations credits,
    IPrivateFileStorage storage, ILogger<UploadRecoveryReconciler> logger)
{
    public async Task<int> ReconcilePendingAsync(CancellationToken ct)
    {
        var candidates=await journal.FindDueAsync(25,ct);var completed=0;
        foreach(var candidate in candidates)
        {
            ct.ThrowIfCancellationRequested();
            await using var lease=await journal.TryAcquireOperationLeaseAsync(candidate.Scope,ct);
            if(lease is null)continue;
            var record=await journal.ReadAsync(candidate.Scope,ct);
            if(record is null||record.AttemptId!=candidate.AttemptId
                ||record.Phase is not (UploadRecoveryPhase.Pending or UploadRecoveryPhase.Aborting))continue;
            try
            {
                await ReconcileOneAsync(candidate.Scope,record,ct);completed++;
            }
            catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
            catch(Exception ex)
            {
                var reason=ex is UploadFailure failure&&failure.Status==409?"FENCED_RECONCILIATION":"DEPENDENCY_OUTCOME_UNKNOWN";
                try
                {
                    // Earlier checkpoints may have committed even when their acknowledgement was lost.
                    var current=await journal.ReadAsync(candidate.Scope,ct);
                    if(current is null||current.AttemptId!=record.AttemptId
                        ||current.Phase is not (UploadRecoveryPhase.Pending or UploadRecoveryPhase.Aborting))continue;
                    var held=await journal.HoldAsync(candidate.Scope,current.AttemptId,current.Revision,reason,ct);
                    logger.LogError("Upload recovery entered HOLD. AttemptId={AttemptId} Reason={Reason} Revision={Revision}",held.AttemptId,reason,held.Revision);
                }
                catch(Exception fenceError)
                {
                    logger.LogWarning(fenceError,"Upload recovery remains pending because reconciliation could not acquire its fence. AttemptId={AttemptId}",record.AttemptId);
                }
            }
        }
        return completed;
    }

    private async Task ReconcileOneAsync(IdempotencyScope scope,UploadRecoveryRecord record,CancellationToken ct)
    {
        var current=record;
        // Replay the exact deterministic reserve key to learn a lost reserve acknowledgement.
        // An unknown response is held; no reservation is inferred from a timeout.
        foreach(var effect in current.Effects)
        {
            if(!effect.ReserveStarted||effect.ReservationId is not null||effect.CreditDenied)continue;
            var outcome=await credits.ReserveAsync(new(current.Plan.TenantId,current.BillingOwner,effect.AnalysisId,effect.ReserveKey)
            {ActorAccountId=current.Plan.RequesterId,PatientId=current.Plan.PatientId,Generation=effect.Generation,CorrelationId=current.Plan.CorrelationId},ct);
            if(outcome.Status==ReservationStatus.InsufficientCredit)
                throw UploadFailure.Dependency("Billing outcome reconciliation");
            current=outcome.ReservationId is { } id&&id!=Guid.Empty
                    ?await journal.RecordAsync(scope,current.AttemptId,current.Revision,UploadRecoveryEvent.Reserved,effect.AnalysisId,id,ct:ct)
                    :throw UploadFailure.Dependency("Billing recovery");
        }
        if(current.Phase==UploadRecoveryPhase.Pending)
            current=await journal.RecordAsync(scope,current.AttemptId,current.Revision,UploadRecoveryEvent.BeginAbort,
                reason:"STORAGE_ABORT",ct:ct);
        foreach(var effect in current.Effects)
        {
            if(effect.ReservationId is { } reservation&&!effect.ReleaseConfirmed)
            {
                await credits.ReleaseAsync(new(current.Plan.TenantId,reservation,effect.ReleaseKey)
                    {Reason=current.AbortReason!,CorrelationId=current.Plan.CorrelationId},ct);
                current=await journal.RecordAsync(scope,current.AttemptId,current.Revision,UploadRecoveryEvent.Released,effect.AnalysisId,ct:ct);
            }
            if(effect.BlobStarted&&!effect.DeleteConfirmed)
            {
                var image=current.Plan.Images.Single(x=>x.AnalysisId==effect.AnalysisId);
                await storage.DeleteAsync(current.Container,image.ObjectKey,ct);
                current=await journal.RecordAsync(scope,current.AttemptId,current.Revision,UploadRecoveryEvent.BlobDeleted,effect.AnalysisId,ct:ct);
            }
        }
        if(current.Phase==UploadRecoveryPhase.Aborting)
        {
            current=await journal.RecordAsync(scope,current.AttemptId,current.Revision,UploadRecoveryEvent.FinishAbort,ct:ct);
            logger.LogInformation("Upload recovery safely aborted an unaccepted attempt. AttemptId={AttemptId} AttemptNo={AttemptNo}",current.AttemptId,current.AttemptNo);
        }
    }
}

public sealed class UploadRecoveryWorker(IServiceScopeFactory scopes,ILogger<UploadRecoveryWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope=scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<UploadRecoveryReconciler>().ReconcilePendingAsync(stoppingToken);
            }
            catch(OperationCanceledException)when(stoppingToken.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogError(ex,"Upload recovery reconciliation failed; unresolved attempts are not reported accepted.");}
        }while(await timer.WaitForNextTickAsync(stoppingToken));
    }
}
