using System.Security.Cryptography;
using System.Text.Json;
using Npgsql;

namespace AURA.Analysis.Api.Upload;

public sealed record CadV2Request(bool SameEncounter = false);
public sealed record CadV2View(Guid AnalysisId, string FileName, Guid FileId, int ResultVersion, string Sha256, double Score);
public sealed record CadV2Support(string Version, string Status, bool SameEncounter,
    IReadOnlyList<CadV2View> Views, Guid? TriggerAnalysisId, string Summary, string SnapshotDigest)
{
    public string GuidanceVersion => ClinicalDecisionSupport.GuidanceVersion;
    public IReadOnlyList<ClinicalSupportMessage> Warnings => ClinicalDecisionSupport.CadWarnings(Status);
    public IReadOnlyList<ClinicalSupportMessage> Recommendations => ClinicalDecisionSupport.CadRecommendations(Status);
}
public sealed record CadV2ReviewData(bool SameEncounter, string SnapshotDigest, string Decision, string? Conclusion = null)
{
    public CadV2Support? Source { get; init; }
}

public static class CadV2Review
{
    public const string ModelSha256 = "e7939b279403461200d456e36c97fdc2dea8ff464edf40e661c7dbe1797654f5";
    public const string Version = "ret-cad-v2-band003-v1";
    public const double Threshold = 0.4040531516075134;
    public const double Band = .03;
    public static bool Enabled => Environment.GetEnvironmentVariable("AURA_CAD_V2_ENABLED") == "true";

    public static CadV2Support Evaluate(IReadOnlyList<CadV2View> input, bool sameEncounter)
    {
        var views = input.OrderBy(x => x.FileName, StringComparer.Ordinal).ToArray();
        if (views.Length is < 1 or > 10 || (!sameEncounter && views.Length != 1)
            || views.Select(x => x.AnalysisId).Distinct().Count() != views.Length
            || views.Select(x => x.FileName).Distinct(StringComparer.Ordinal).Count() != views.Length
            || views.Select(x => x.Sha256).Distinct().Count() != views.Length
            || views.Any(x => !double.IsFinite(x.Score) || x.Score is < 0 or > 1))
            return Unavailable(sameEncounter);
        var first = views[0];
        var trigger = first.Score >= Threshold ? first : first.Score >= Threshold - Band
            ? views.Skip(1).FirstOrDefault(x => x.Score >= Threshold) : null;
        var summary = trigger is null
            ? "Chưa kích hoạt gợi ý CAD V2. Bác sĩ vẫn cần đánh giá lâm sàng; kết quả này không loại trừ bệnh."
            : "Có tín hiệu nghiên cứu CAD V2 cần bác sĩ xem lại ảnh, tiền sử và thông tin khám trước khi nhận định.";
        var result = new CadV2Support(Version, trigger is null ? "NO_REVIEW_SIGNAL" : "REVIEW_SUGGESTED",
            sameEncounter, views, trigger?.AnalysisId, summary, "");
        var digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            // Guidance is versioned separately; immutable model/view evidence keeps its existing digest.
            new { ModelSha256, Threshold, Band, result = new { result.Version, result.Status, result.SameEncounter,
                result.Views, result.TriggerAnalysisId, result.Summary, result.SnapshotDigest } }, UploadJson.Options))).ToLowerInvariant();
        return result with { SnapshotDigest = digest };
    }

    private static CadV2Support Unavailable(bool sameEncounter) => new(Version, "UNAVAILABLE", sameEncounter,
        [], null, "Chưa đủ dữ liệu CAD V2 hợp lệ trong cùng lượt khám. Bác sĩ đánh giá riêng.", "");

    // Re-read immutable AI versions inside the physician review transaction; never accept client scores.
    public static async Task<CadV2Support> ReadAsync(NpgsqlConnection connection, NpgsqlTransaction? transaction,
        Guid analysisId, Guid tenantId, Guid patientId, bool sameEncounter, CancellationToken ct)
    {
        if (!Enabled) return Unavailable(sameEncounter) with { Status = "DISABLED" };
        var sources = new List<(Guid Id, string Name)>();
        if (sameEncounter)
        {
            await using var batch = new NpgsqlCommand("""
                SELECT state::text FROM analysis.upload_batches
                WHERE tenant_id=$1 AND state->'items' @> $2::jsonb LIMIT 2
                """, connection, transaction);
            batch.Parameters.AddWithValue(tenantId);
            batch.Parameters.AddWithValue(JsonSerializer.Serialize(new[] { new { analysisId } }, UploadJson.Options));
            await using var reader = await batch.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return Unavailable(true);
            var state = JsonSerializer.Deserialize<UploadInventory>(reader.GetString(0), UploadJson.Options);
            if (await reader.ReadAsync(ct) || state is null || state.Status != "FINALIZED"
                || state.Items.Count is < 1 or > 10 || state.Items.Any(i => i.PatientId != patientId
                    || i.UploadStatus != "ACCEPTED" || i.AnalysisId is null)) return Unavailable(true);
            sources.AddRange(state.Items.Select(x => (x.AnalysisId!.Value, x.FileName)));
        }
        else sources.Add((analysisId, ""));
        var rows = new List<CadV2View>();
        foreach (var source in sources.OrderBy(x => x.Id))
        {
            await using var command = new NpgsqlCommand("""
                SELECT i.file_id,i.sha256,i.processing_status,r.accepted_response::text,
                  ar.version,ar.is_mock,ar.metrics->'research'->'cad_v2'
                FROM analysis.images i
                JOIN analysis.analysis_requests r ON r.tenant_id=i.tenant_id AND r.id=i.analysis_request_id
                JOIN analysis.images target ON target.id=$4 AND target.tenant_id=i.tenant_id
                JOIN analysis.analysis_requests tr ON tr.id=target.analysis_request_id AND tr.tenant_id=i.tenant_id
                LEFT JOIN LATERAL (SELECT version,is_mock,metrics FROM analysis.analysis_results
                  WHERE image_id=i.id AND tenant_id=i.tenant_id ORDER BY version DESC LIMIT 1) ar ON true
                WHERE i.id=$1 AND i.tenant_id=$2 AND r.patient_id=$3 AND r.patient_id=tr.patient_id
                  AND r.owner_id=tr.owner_id AND r.clinic_context_id IS NOT DISTINCT FROM tr.clinic_context_id
                FOR SHARE OF i
                """, connection, transaction);
            command.Parameters.AddWithValue(source.Id); command.Parameters.AddWithValue(tenantId);
            command.Parameters.AddWithValue(patientId); command.Parameters.AddWithValue(analysisId);
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct) || reader.GetString(2) != "COMPLETED" || reader.IsDBNull(4)
                || reader.GetBoolean(5) || reader.IsDBNull(6)) return Unavailable(sameEncounter);
            var value = JsonSerializer.Deserialize<JsonElement>(reader.GetString(6));
            if (!value.TryGetProperty("status", out var status) || status.GetString() != "AVAILABLE"
                || !value.TryGetProperty("model_sha256", out var hash) || hash.GetString() != ModelSha256
                || !value.TryGetProperty("geometry", out var geometry) || geometry.GetString() != "RET_FULL_FRAME_PAD384_V2"
                || !value.TryGetProperty("score", out var score) || !score.TryGetDouble(out var number)) return Unavailable(sameEncounter);
            var accepted = JsonSerializer.Deserialize<AcceptedResponse>(reader.GetString(3), UploadJson.Options);
            var name = accepted?.Items.SingleOrDefault(x => x.AnalysisId == source.Id)?.FileName;
            if (string.IsNullOrWhiteSpace(name) || name.Any(char.IsControl)
                || sameEncounter && name != source.Name) return Unavailable(sameEncounter);
            rows.Add(new(source.Id, name, reader.GetGuid(0), reader.GetInt32(4), reader.GetString(1), number));
        }
        return Evaluate(rows, sameEncounter);
    }

    public static void Validate(CadV2ReviewData review)
    {
        var unavailable=review.Source is {Status:"UNAVAILABLE" or "DISABLED",Views.Count:0,SnapshotDigest:""}
            && review.Decision=="NOT_ASSESSED" && review.SnapshotDigest=="";
        if(unavailable && review.Source!.Version==Version && review.Source.SameEncounter==review.SameEncounter
            && review.Conclusion is null)return;
        if (review.Source?.Version!=Version || review.Source.SameEncounter!=review.SameEncounter
            || review.Source?.Views is null || review.Source.Views.Count is < 1 or > 10
            || review.Source.SnapshotDigest != review.SnapshotDigest
            || review.SnapshotDigest is not { Length: 64 } || review.SnapshotDigest.Any(c => !char.IsAsciiHexDigit(c))
            || review.Decision is not ("ACKNOWLEDGED" or "EDITED" or "NOT_ASSESSED")
            || review.Conclusion?.Length > 2000 || review.Decision == "EDITED" && string.IsNullOrWhiteSpace(review.Conclusion))
            throw UploadFailure.Validation(new ErrorDetail("clinicalReview.cadV2Review", "invalid_review"));
    }
}
