using System.Text.Json;
using Npgsql;

namespace AURA.Analysis.Api.Upload;

public sealed class PostgresAnalysisQueryRepository(NpgsqlDataSource dataSource) : IAnalysisQueryRepository, IDoctorWorklistRepository, IPatientHistoryRepository, IAnalysisBulkQueryRepository, IPersonalAnalysisHistoryRepository
{
    private const string LatestReviewSql = """
        SELECT jsonb_build_object('reviewId',d.id,'analysisId',d.image_id,'version',d.version,
          'isApproved',d.is_approved,'correctedRiskLevel',d.corrected_risk_level,'doctorNotes',d.doctor_notes,
          'doctorId',d.doctor_id,'createdAt',d.created_at,'reason',d.reason,'aiResultVersion',ar.version,
          'icdrLevel',d.icdr_level,'clinicalReview',d.clinical_review)
        FROM analysis.doctor_reviews d
        WHERE d.tenant_id=i.tenant_id AND d.image_id=i.id AND d.analysis_result_id=ar.id AND d.version<=i.row_version
        ORDER BY d.version DESC LIMIT 1
        """;
    public async Task<IReadOnlyList<PersonalHistoryRow>> ListAsync(Guid actorId, Guid? tenantId, DateTime? afterCreatedAt,
        Guid? afterAnalysisId, int limit, CancellationToken ct)
    {
        if (actorId == Guid.Empty) return Array.Empty<PersonalHistoryRow>();
        await using var command = dataSource.CreateCommand("""
            SELECT i.tenant_id,i.id,COALESCE(i.batch_id,i.analysis_request_id),i.processing_status,i.review_status,i.created_at
            FROM analysis.images i JOIN analysis.analysis_requests r ON r.tenant_id=i.tenant_id AND r.id=i.analysis_request_id
            WHERE r.owner_id=$1 AND r.clinic_context_id IS NULL
              AND ($2::uuid IS NULL OR i.tenant_id=$2)
              AND ($3::timestamptz IS NULL OR (i.created_at,i.id)<($3,$4))
              AND NOT EXISTS(SELECT 1 FROM analysis.privacy_tombstones t WHERE t.account_id=$1)
            ORDER BY i.created_at DESC,i.id DESC LIMIT $5;
            """);
        command.Parameters.AddWithValue(actorId);
        command.Parameters.AddWithValue((object?)tenantId ?? DBNull.Value);
        command.Parameters.AddWithValue((object?)afterCreatedAt ?? DBNull.Value);
        command.Parameters.AddWithValue((object?)afterAnalysisId ?? DBNull.Value);
        command.Parameters.AddWithValue(limit);
        var rows=new List<PersonalHistoryRow>();
        await using var reader=await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)) rows.Add(new(reader.GetGuid(0),new(reader.GetGuid(1),reader.GetGuid(2),reader.GetString(3),reader.GetString(4),reader.GetDateTime(5))));
        return rows;
    }

    public async Task<IReadOnlyList<AnalysisDetailResponse>> ReadManyAsync(IReadOnlyList<AnalysisIdentity> identities,
        string? correlationId, CancellationToken ct)
    {
        if (identities.Count == 0) return Array.Empty<AnalysisDetailResponse>();
        if (identities.Count > 101 || identities.Select(x => x.AnalysisId).Distinct().Count() != identities.Count)
            throw UploadFailure.Dependency("Analysis worklist projection");
        await using var command = dataSource.CreateCommand("""
            WITH scope AS (
              SELECT * FROM unnest($1::uuid[], $2::uuid[], $3::uuid[], $4::uuid[]) AS s(analysis_id,tenant_id,patient_id,owner_id)
            )
            SELECT i.id, COALESCE(i.batch_id,i.analysis_request_id), r.patient_id, i.processing_status, i.review_status,
                   i.created_at, i.updated_at, r.owner_id, r.requester_id, i.file_id, i.existing_analysis_id,
                   j.id,j.status,j.attempt_no,j.retryable,j.error_code,
                   ar.id,ar.version,ar.risk_assessment::text,ar.metrics::text,ar.warnings::text,
                   ar.is_mock,ar.model_version,ar.config_version,ar.threshold_version,ar.processing_time_ms,ar.limitations,
                   i.row_version,
                   COALESCE((SELECT jsonb_agg(jsonb_build_object('fileId',n.file_id,'type',n.type))
                     FROM analysis.annotation_refs n WHERE n.tenant_id=i.tenant_id AND n.image_id=i.id
                       AND n.analysis_result_id=ar.id),'[]'::jsonb)::text,
                   (LATEST_REVIEW_SQL)::text
            FROM scope s
            JOIN analysis.images i ON i.id=s.analysis_id AND i.tenant_id=s.tenant_id
            JOIN analysis.analysis_requests r ON r.tenant_id=i.tenant_id AND r.id=i.analysis_request_id
              AND r.patient_id=s.patient_id AND r.owner_id=s.owner_id
            LEFT JOIN LATERAL (SELECT x.id,x.status,x.attempt_no,x.retryable,x.error_code FROM analysis.jobs x
              WHERE x.tenant_id=i.tenant_id AND x.image_id=i.id ORDER BY x.attempt_no DESC LIMIT 1) j ON true
            LEFT JOIN LATERAL (SELECT x.id,x.version,x.risk_assessment,x.metrics,x.warnings,x.is_mock,x.model_version,
              x.config_version,x.threshold_version,x.processing_time_ms,x.limitations FROM analysis.analysis_results x
              WHERE x.tenant_id=i.tenant_id AND x.image_id=i.id ORDER BY x.version DESC LIMIT 1) ar ON true
            ORDER BY i.created_at,i.id;
            """.Replace("LATEST_REVIEW_SQL", LatestReviewSql, StringComparison.Ordinal));
        command.Parameters.AddWithValue(identities.Select(x => x.AnalysisId).ToArray());
        command.Parameters.AddWithValue(identities.Select(x => x.TenantId).ToArray());
        command.Parameters.AddWithValue(identities.Select(x => x.PatientId).ToArray());
        command.Parameters.AddWithValue(identities.Select(x => x.OwnerId).ToArray());
        var rows = new List<AnalysisDetailResponse>(identities.Count);
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var analysisId=reader.GetGuid(0);var batchId=reader.GetGuid(1);var patientId=reader.GetGuid(2);
            var processing=reader.GetString(3);var review=reader.GetString(4);var created=reader.GetDateTime(5);var updated=reader.GetDateTime(6);
            var owner=reader.GetGuid(7);var requester=reader.GetGuid(8);var fileId=reader.GetGuid(9);
            var existing=reader.IsDBNull(10)?(Guid?)null:reader.GetGuid(10);var rowVersion=reader.GetInt32(27);
            AnalysisJobDetail? job=null;var retryable=false;string? errorCode=null;
            if(!reader.IsDBNull(11)){var attempt=reader.GetInt32(13);retryable=!reader.IsDBNull(14)&&reader.GetBoolean(14);errorCode=reader.IsDBNull(15)?null:reader.GetString(15);job=new(reader.GetGuid(11),reader.GetString(12),attempt-1,attempt);}
            AnalysisResultDetail? result=null;
            if(processing=="COMPLETED"&&!reader.IsDBNull(16))
            {
                var resultId=reader.GetGuid(16);var annotations=JsonSerializer.Deserialize<List<AnalysisResultMapper.AnnotationRow>>(reader.GetString(28),UploadJson.Options)??[];
                result=AnalysisResultMapper.Map(reader.GetInt32(17),reader.GetString(18),reader.GetString(19),reader.GetString(20),reader.GetBoolean(21),
                    reader.GetString(22),reader.GetString(23),reader.GetString(24),reader.GetDouble(25),reader.GetString(26),annotations) with {ResultId=resultId};
            }
            AnalysisErrorDetail? error=null;
            if(processing is "FAILED" or "LOW_QUALITY" or "REJECTED" or "DUPLICATE")
            {
                var code=processing switch{"DUPLICATE"=>"ERR_DUPLICATE_REQUEST","LOW_QUALITY"=>"ERR_IMAGE_LOW_QUALITY","REJECTED"=>"ERR_VALIDATION",_=>errorCode??"ERR_AI_FAILED"};
                var message=code switch{"ERR_DUPLICATE_REQUEST"=>"Ảnh trùng đã được bỏ qua.","ERR_IMAGE_LOW_QUALITY"=>"Chất lượng ảnh chưa đạt yêu cầu.","ERR_TIMEOUT"=>"Quá thời gian xử lý.","ERR_NETWORK"=>"Dịch vụ xử lý tạm thời không khả dụng.",_=>"Không thể hoàn tất phân tích ảnh."};
                error=new(code,message,correlationId,retryable);
            }
            rows.Add(new(analysisId,batchId,patientId,processing,review,created,updated,owner,requester,new(fileId,"original"),job,result,error,existing,rowVersion)
            { LatestReview = reader.IsDBNull(29) ? null : JsonSerializer.Deserialize<DoctorReviewDto>(reader.GetString(29), UploadJson.Options) });
        }
        if(rows.Count!=identities.Count) throw UploadFailure.Dependency("Analysis worklist projection");
        return rows;
    }

    public async Task<IReadOnlyList<PatientHistoryItem>> ListAsync(Guid tenantId, Guid clinicId, Guid patientId,
        int limit, Guid? beforeId, CancellationToken ct)
    {
        await using var command = dataSource.CreateCommand("""
            SELECT i.id,COALESCE(i.batch_id,i.analysis_request_id),i.processing_status,i.review_status,i.created_at
            FROM analysis.images i JOIN analysis.analysis_requests r
              ON r.id=i.analysis_request_id AND r.tenant_id=i.tenant_id
            WHERE i.tenant_id=$1 AND r.owner_id=$2 AND r.patient_id=$3
              AND ($4::uuid IS NULL OR (i.created_at,i.id) < (
                SELECT ci.created_at,ci.id FROM analysis.images ci
                JOIN analysis.analysis_requests cr ON cr.id=ci.analysis_request_id AND cr.tenant_id=ci.tenant_id
                WHERE ci.id=$4 AND ci.tenant_id=$1 AND cr.owner_id=$2 AND cr.patient_id=$3))
            ORDER BY i.created_at DESC,i.id DESC LIMIT $5;
            """);
        command.Parameters.AddWithValue(tenantId);
        command.Parameters.AddWithValue(clinicId);
        command.Parameters.AddWithValue(patientId);
        command.Parameters.AddWithValue((object?)beforeId ?? DBNull.Value);
        command.Parameters.AddWithValue(limit);
        var rows = new List<PatientHistoryItem>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            rows.Add(new(reader.GetGuid(0),reader.GetGuid(1),reader.GetString(2),reader.GetString(3),reader.GetDateTime(4)));
        return rows;
    }

    public async Task<IReadOnlyList<DoctorWorklistCandidate>> ListDoctorWorklistAsync(Guid clinicId, IReadOnlyCollection<Guid> patientIds,
        DateTime? afterCreatedAt, Guid? afterAnalysisId, int limit, CancellationToken ct)
    {
        if (clinicId == Guid.Empty || patientIds.Count == 0) return Array.Empty<DoctorWorklistCandidate>();
        await using var command = dataSource.CreateCommand("""
            SELECT i.id, COALESCE(i.batch_id,i.analysis_request_id), i.tenant_id, r.patient_id, r.owner_id, i.created_at
            FROM analysis.images i
            JOIN analysis.analysis_requests r ON r.tenant_id = i.tenant_id AND r.id = i.analysis_request_id
            WHERE r.owner_id = $1 AND r.clinic_context_id = $1 AND r.patient_id = ANY($2)
              AND i.processing_status = 'COMPLETED' AND i.review_status = 'PENDING'
              AND ($3::timestamptz IS NULL OR (i.created_at,i.id) > ($3,$4))
            ORDER BY i.created_at,i.id
            LIMIT $5;
            """);
        command.Parameters.AddWithValue(clinicId);
        command.Parameters.AddWithValue(patientIds.ToArray());
        command.Parameters.AddWithValue((object?)afterCreatedAt ?? DBNull.Value);
        command.Parameters.AddWithValue((object?)afterAnalysisId ?? DBNull.Value);
        command.Parameters.AddWithValue(limit);
        var identities = new List<DoctorWorklistCandidate>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            identities.Add(new(new(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetGuid(3), reader.GetGuid(4)), reader.GetDateTime(5)));
        return identities;
    }

    public async Task<AnalysisIdentity?> FindIdentityAsync(Guid analysisId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (analysisId == Guid.Empty) return null;

        await using var command = dataSource.CreateCommand("""
            SELECT i.id, COALESCE(i.batch_id,i.analysis_request_id), i.tenant_id, r.patient_id, r.owner_id
            FROM analysis.images i
            JOIN analysis.analysis_requests r ON r.tenant_id = i.tenant_id AND r.id = i.analysis_request_id
            WHERE i.id = $1;
            """);
        command.Parameters.AddWithValue(analysisId);

        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2), reader.GetGuid(3), reader.GetGuid(4))
            : null;
    }

    public async Task<AnalysisDetailResponse?> ReadAsync(AnalysisIdentity identity, string? correlationId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (identity.AnalysisId == Guid.Empty) return null;

        await using var command = dataSource.CreateCommand("""
            SELECT i.id, COALESCE(i.batch_id,i.analysis_request_id), r.patient_id, i.processing_status, i.review_status,
                   i.created_at, i.updated_at, r.owner_id, r.requester_id, i.file_id,
                   i.existing_analysis_id,
                   j.id AS job_id, j.status AS job_status, j.attempt_no, j.retryable, j.error_code,
                   ar.id AS result_id, ar.version, ar.risk_assessment::text, ar.metrics::text, ar.warnings::text,
                   ar.is_mock, ar.model_version, ar.config_version, ar.threshold_version,
                   ar.processing_time_ms, ar.limitations, i.row_version,
                   (LATEST_REVIEW_SQL)::text
            FROM analysis.images i
            JOIN analysis.analysis_requests r ON r.tenant_id = i.tenant_id AND r.id = i.analysis_request_id
            LEFT JOIN LATERAL (
                SELECT x.id, x.status, x.attempt_no, x.retryable, x.error_code
                FROM analysis.jobs x
                WHERE x.tenant_id = i.tenant_id AND x.image_id = i.id
                ORDER BY x.attempt_no DESC LIMIT 1
            ) j ON true
            LEFT JOIN LATERAL (
                SELECT x.id, x.version, x.risk_assessment, x.metrics, x.warnings, x.is_mock,
                       x.model_version, x.config_version, x.threshold_version,
                       x.processing_time_ms, x.limitations
                FROM analysis.analysis_results x
                WHERE x.tenant_id = i.tenant_id AND x.image_id = i.id
                ORDER BY x.version DESC LIMIT 1
            ) ar ON true
            WHERE i.id = $1 AND i.tenant_id = $2;
            """.Replace("LATEST_REVIEW_SQL", LatestReviewSql, StringComparison.Ordinal));
        command.Parameters.AddWithValue(identity.AnalysisId);
        command.Parameters.AddWithValue(identity.TenantId);

        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;

        var analysisId = reader.GetGuid(0);
        var batchId = reader.GetGuid(1);
        var patientId = reader.GetGuid(2);
        var processingStatus = reader.GetString(3);
        var reviewStatus = reader.GetString(4);
        var createdAt = reader.GetDateTime(5);
        var updatedAt = reader.GetDateTime(6);
        var ownerId = reader.GetGuid(7);
        var requesterId = reader.GetGuid(8);
        var fileId = reader.GetGuid(9);
        var existingAnalysisId = reader.IsDBNull(10) ? (Guid?)null : reader.GetGuid(10);
        var reviewVersion = reader.GetInt32(27);
        var latestReview = reader.IsDBNull(28) ? null : JsonSerializer.Deserialize<DoctorReviewDto>(reader.GetString(28), UploadJson.Options);

        AnalysisJobDetail? job = null;
        bool jobRetryable = false;
        string? jobErrorCode = null;

        if (!reader.IsDBNull(11))
        {
            var jobId = reader.GetGuid(11);
            var status = reader.GetString(12);
            var attempt = reader.GetInt32(13);
            jobRetryable = !reader.IsDBNull(14) && reader.GetBoolean(14);
            jobErrorCode = reader.IsDBNull(15) ? null : reader.GetString(15);
            job = new AnalysisJobDetail(jobId, status, attempt - 1, attempt);
        }

        // Đọc xong dòng chính rồi mới truy vấn annotation (reader hiện tại phải đóng trước).
        Guid? resultId = reader.IsDBNull(16) ? null : reader.GetGuid(16);
        AnalysisResultDetail? result = null;
        if (processingStatus == "COMPLETED" && resultId is not null)
        {
            var version = reader.GetInt32(17);
            var risk = reader.GetString(18);
            var metrics = reader.GetString(19);
            var warnings = reader.GetString(20);
            var isMock = reader.GetBoolean(21);
            var modelVersion = reader.GetString(22);
            var configVersion = reader.GetString(23);
            var thresholdVersion = reader.GetString(24);
            var processingMs = reader.GetDouble(25);
            var limitations = reader.GetString(26);
            await reader.CloseAsync();

            var rows = new List<AnalysisResultMapper.AnnotationRow>();
            await using var ann = dataSource.CreateCommand("""
                SELECT file_id, type FROM analysis.annotation_refs
                WHERE tenant_id = $1 AND image_id = $2 AND analysis_result_id = $3;
                """);
            ann.Parameters.AddWithValue(identity.TenantId);
            ann.Parameters.AddWithValue(identity.AnalysisId);
            ann.Parameters.AddWithValue(resultId.Value);
            await using var ar = await ann.ExecuteReaderAsync(ct);
            while (await ar.ReadAsync(ct)) rows.Add(new(ar.GetGuid(0), ar.GetString(1)));

            result = AnalysisResultMapper.Map(version, risk, metrics, warnings, isMock, modelVersion,
                configVersion, thresholdVersion, processingMs, limitations, rows) with {ResultId=resultId.Value};
        }

        AnalysisErrorDetail? error = null;
        if (processingStatus is "FAILED" or "LOW_QUALITY" or "REJECTED" or "DUPLICATE")
        {
            var code = processingStatus switch
            {
                "DUPLICATE" => "ERR_DUPLICATE_REQUEST",
                "LOW_QUALITY" => "ERR_IMAGE_LOW_QUALITY",
                "REJECTED" => "ERR_VALIDATION",
                _ => jobErrorCode ?? "ERR_AI_FAILED"
            };
            var message = code switch
            {
                "ERR_DUPLICATE_REQUEST" => "Ảnh trùng đã được bỏ qua.",
                "ERR_IMAGE_LOW_QUALITY" => "Chất lượng ảnh chưa đạt yêu cầu.",
                "ERR_TIMEOUT" => "Quá thời gian xử lý.",
                "ERR_NETWORK" => "Dịch vụ xử lý tạm thời không khả dụng.",
                _ => "Không thể hoàn tất phân tích ảnh."
            };
            error = new AnalysisErrorDetail(code, message, correlationId, jobRetryable);
        }

        return new AnalysisDetailResponse(
            analysisId, batchId, patientId, processingStatus, reviewStatus,
            createdAt, updatedAt, ownerId, requesterId,
            new AnalysisImageRef(fileId, "original"),
            job, result, error, existingAnalysisId, reviewVersion) { LatestReview = latestReview };
    }
}
