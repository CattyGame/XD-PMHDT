using Npgsql;

namespace AURA.Analysis.Api.Upload;

public sealed class PostgresSimulatedConclusionReviewRepository(NpgsqlDataSource db) : ISimulatedConclusionReviewRepository
{
    private const string Columns="review_id,source_result_id,version,doctor_id,decision,conclusion,recommendation,created_at";
    private static SimulatedConclusionReview Read(NpgsqlDataReader row) => new(row.GetGuid(0),row.GetGuid(1),
        row.GetInt32(2),row.GetGuid(3),row.GetString(4),row.GetString(5),row.GetString(6),row.GetFieldValue<DateTimeOffset>(7));

    public async Task<SimulatedConclusionReview?> ReadAsync(Guid analysisId,Guid resultId,CancellationToken ct)
    {
        await using var command=db.CreateCommand($"SELECT {Columns} FROM analysis.simulated_conclusion_reviews WHERE image_id=$1 AND source_result_id=$2");
        command.Parameters.AddWithValue(analysisId);command.Parameters.AddWithValue(resultId);
        await using var row=await command.ExecuteReaderAsync(ct);
        return await row.ReadAsync(ct)?Read(row):null;
    }

    public async Task<SimulatedConclusionReview> SaveAsync(Guid analysisId,Guid doctorId,SimulatedConclusionReviewRequest request,CancellationToken ct)
    {
        await using var connection=await db.OpenConnectionAsync(ct);
        await using var transaction=await connection.BeginTransactionAsync(ct);
        await using(var check=new NpgsqlCommand("""
            SELECT (SELECT id FROM analysis.analysis_results r WHERE r.image_id=i.id ORDER BY version DESC LIMIT 1)
            FROM analysis.images i WHERE id=$1 AND processing_status='COMPLETED' FOR UPDATE
            """,connection,transaction))
        {
            check.Parameters.AddWithValue(analysisId);
            if(await check.ExecuteScalarAsync(ct) is not Guid current || current!=request.SourceResultId)
                throw new UploadFailure(409,"ERR_STALE_SIMULATED_CONCLUSION","Nguồn AI đã thay đổi; hãy tải lại.");
        }
        await using var command=new NpgsqlCommand($"""
            INSERT INTO analysis.simulated_conclusion_reviews
                (image_id,source_result_id,review_id,version,doctor_id,decision,conclusion,recommendation,created_at)
            SELECT $1,$2,$3,1,$4,$5,$6,$7,now() WHERE $8=0 OR EXISTS (SELECT 1 FROM analysis.simulated_conclusion_reviews WHERE source_result_id=$2)
            ON CONFLICT (source_result_id) DO UPDATE SET
                review_id=$3,version=simulated_conclusion_reviews.version+1,doctor_id=$4,
                decision=$5,conclusion=$6,recommendation=$7,created_at=now()
            WHERE simulated_conclusion_reviews.version=$8
            RETURNING {Columns}
            """,connection,transaction);
        command.Parameters.AddWithValue(analysisId);command.Parameters.AddWithValue(request.SourceResultId);
        command.Parameters.AddWithValue(Guid.NewGuid());command.Parameters.AddWithValue(doctorId);
        command.Parameters.AddWithValue(request.Decision);command.Parameters.AddWithValue(request.Conclusion.Trim());
        command.Parameters.AddWithValue(request.Recommendation.Trim());command.Parameters.AddWithValue(request.BaseVersion);
        SimulatedConclusionReview result;
        await using(var row=await command.ExecuteReaderAsync(ct))
        {
            if(!await row.ReadAsync(ct))
                throw new UploadFailure(409,"ERR_CONCURRENT_REVIEW","Kết luận giả lập đã được cập nhật; hãy tải lại.");
            result=Read(row);
        }
        await transaction.CommitAsync(ct);
        return result;
    }
}
