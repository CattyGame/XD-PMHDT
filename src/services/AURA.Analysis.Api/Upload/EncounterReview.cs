using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Npgsql;

namespace AURA.Analysis.Api.Upload;

public sealed record ClinicalContextData(string? History = null, string? ExamFindings = null, string? AdditionalInformation = null);
public sealed record EncounterView(Guid AnalysisId, string FileName, string EyeSide, Guid FileId,
    string Sha256, string ProcessingStatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] AnalysisResultDetail? Result);
public sealed record EncounterSupport(string Version, bool SameEncounter, string Status,
    IReadOnlyList<EncounterView> Views, string SnapshotDigest);
public sealed record EncounterReviewData(string SnapshotDigest, EncounterSupport Source);

public static class EncounterReview
{
    public const string Version = "aura-encounter-sources-v1";
    public static EncounterSupport Create(IReadOnlyList<EncounterView> input, bool sameEncounter)
    {
        if(input is null || input.Any(x=>x is null || x.Result is { } r &&
            (r.Metrics is null || r.ConfigVersion is null || r.ModelVersion is null || r.ThresholdVersion is null
                || r.Warnings is null || r.Warnings.Any(w=>w is null) || r.Annotations is null || r.Disclaimer is null || r.Version<1)))
            return new(Version,sameEncounter,"UNAVAILABLE",[],"");
        if (input.Count is < 1 or > 10 || !sameEncounter && input.Count != 1
            || input.Select(x=>x.AnalysisId).Distinct().Count()!=input.Count
            || input.Select(x=>x.FileName).Distinct(StringComparer.Ordinal).Count()!=input.Count
            || input.Select(x=>x.Sha256).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=input.Count
            || input.Any(x=>x.AnalysisId==Guid.Empty || x.FileId==Guid.Empty || string.IsNullOrWhiteSpace(x.FileName)
                || x.FileName.Any(char.IsControl) || x.EyeSide is not ("left" or "right" or "unknown")
                || x.Sha256 is not {Length:64} || x.Sha256.Any(c=>!char.IsAsciiHexDigit(c)) || x.Result?.IsMock==true))
            return new(Version,sameEncounter,"UNAVAILABLE",[],"");
        var views=input.OrderBy(x=>x.FileName,StringComparer.Ordinal).ToArray();
        var source=new EncounterSupport(Version,sameEncounter,
            views.All(x=>x.ProcessingStatus=="COMPLETED" && x.Result is not null)?"READY":"PARTIAL",views,"");
        return source with {SnapshotDigest=EvidenceDigest(source)};
    }

    private static string EvidenceDigest(EncounterSupport source)
    {
        var value=JsonSerializer.SerializeToNode(source,UploadJson.Options)!;
        foreach(var view in value["views"]!.AsArray())
            if(view?["result"]?["decisionSupport"] is JsonObject support)
            {
                // Explanations are derived metadata; preserve the existing model/view evidence digest.
                support.Remove("clinicalRiskStatus"); support.Remove("clinicalRiskReasons");
            }
        return ReportSnapshotDigest.Compute(value.ToJsonString(UploadJson.Options));
    }

    public static IEnumerable<Guid> SourceIds(ClinicalReviewData? review)=>
        (review?.EncounterReview?.Source?.Views?.Select(v=>v.AnalysisId) ?? [])
        .Concat(review?.CadV2Review?.Source?.Views?.Select(v=>v.AnalysisId) ?? []).Distinct();

    public static IReadOnlySet<Guid> SnapshotSourceIds(JsonElement snapshot)
    {
        var ids=new HashSet<Guid>();
        void Visit(JsonElement value)
        {
            if(value.ValueKind==JsonValueKind.Array){foreach(var item in value.EnumerateArray())Visit(item);}
            else if(value.ValueKind==JsonValueKind.Object)
                foreach(var property in value.EnumerateObject())
                {
                    if(property.Name=="analysisId" && property.Value.ValueKind!=JsonValueKind.Null)
                    {
                        if(property.Value.ValueKind!=JsonValueKind.String || !Guid.TryParse(property.Value.GetString(),out var id) || id==Guid.Empty)
                            throw UploadFailure.Dependency("Report snapshot source identity");
                        ids.Add(id);
                    }
                    Visit(property.Value);
                }
        }
        Visit(snapshot);return ids;
    }

    public static bool Matches(EncounterSupport current, EncounterSupport submitted) =>
        current.Status!="UNAVAILABLE" && current.SnapshotDigest==submitted.SnapshotDigest
        && EvidenceDigest(current)==EvidenceDigest(submitted);

    public static void Validate(EncounterReviewData review)
    {
        if (review.Source is null || review.Source.Version!=Version || !review.Source.SameEncounter
            || review.Source.Views is null || review.Source.Views.Count is <1 or >10
            || review.Source.Status is not ("READY" or "PARTIAL")
            || review.SnapshotDigest is not {Length:64} || review.SnapshotDigest.Any(c=>!char.IsAsciiHexDigit(c))
            || review.SnapshotDigest!=review.Source.SnapshotDigest
            || !Matches(Create(review.Source.Views,true),review.Source))
            throw UploadFailure.Validation(new ErrorDetail("clinicalReview.encounterReview","invalid_source_snapshot"));
    }

    public static ClinicalContextData? NormalizeContext(ClinicalContextData? value)
    {
        if(value is null)return null;
        var fields=new[]{value.History,value.ExamFindings,value.AdditionalInformation};
        if(fields.Any(x=>x?.Length>2000 || x?.Any(c=>char.IsControl(c) && c is not ('\r' or '\n' or '\t'))==true))
            throw UploadFailure.Validation(new ErrorDetail("clinicalReview.clinicalContext","max_length_2000_no_control_characters"));
        string? Clean(string? text)=>string.IsNullOrWhiteSpace(text)?null:text.Trim();
        var cleaned=new ClinicalContextData(Clean(value.History),Clean(value.ExamFindings),Clean(value.AdditionalInformation));
        return cleaned.History is null && cleaned.ExamFindings is null && cleaned.AdditionalInformation is null?null:cleaned;
    }

    public static async Task<EncounterSupport> ReadAsync(NpgsqlConnection connection,NpgsqlTransaction? transaction,
        Guid analysisId,Guid tenantId,Guid patientId,bool sameEncounter,CancellationToken ct)
    {
        var unavailable=new EncounterSupport(Version,sameEncounter,"UNAVAILABLE",[],"");
        var sources=new List<(Guid Id,string? Name,string? Eye,string? Sha)>();
        if(sameEncounter)
        {
            await using var command=new NpgsqlCommand("""
                SELECT state::text FROM analysis.upload_batches
                WHERE tenant_id=$1 AND state->'items' @> $2::jsonb LIMIT 2
                """,connection,transaction);
            command.Parameters.AddWithValue(tenantId);
            command.Parameters.AddWithValue(JsonSerializer.Serialize(new[]{new{analysisId}},UploadJson.Options));
            await using var reader=await command.ExecuteReaderAsync(ct);
            if(!await reader.ReadAsync(ct))return unavailable;
            var state=JsonSerializer.Deserialize<UploadInventory>(reader.GetString(0),UploadJson.Options);
            if(await reader.ReadAsync(ct) || state is null || state.Status!="FINALIZED"
                || state.Items.Count is <1 or >10 || state.Items.Any(x=>x.PatientId!=patientId
                    || x.UploadStatus!="ACCEPTED" || x.AnalysisId is null))return unavailable;
            sources.AddRange(state.Items.Select(x=>(x.AnalysisId!.Value,(string?)x.FileName,(string?)x.EyeSide,(string?)x.Sha256)));
        }
        else sources.Add((analysisId,null,null,null));
        if(transaction is not null)
        {
            await using var locks=new NpgsqlCommand("SELECT id FROM analysis.images WHERE tenant_id=$1 AND id=ANY($2) ORDER BY id FOR UPDATE",connection,transaction);
            locks.Parameters.AddWithValue(tenantId);locks.Parameters.AddWithValue(sources.Select(x=>x.Id).Distinct().ToArray());
            var locked=0;await using var reader=await locks.ExecuteReaderAsync(ct);
            while(await reader.ReadAsync(ct))locked++;
            if(locked!=sources.Count)return unavailable;
        }
        var rows=new List<EncounterView>();
        // Lock source images in a stable order before the anchor review lock, preventing crossed-group deadlocks.
        foreach(var source in sources.OrderBy(x=>x.Id))
        {
            await using var command=new NpgsqlCommand("""
                SELECT i.file_id,i.sha256,i.processing_status,i.eye_side,r.accepted_response::text,
                    ar.version,ar.risk_assessment::text,ar.metrics::text,ar.warnings::text,
                    ar.is_mock,ar.model_version,ar.config_version,ar.threshold_version,
                    ar.processing_time_ms,ar.limitations,ar.id
                FROM analysis.images i
                JOIN analysis.analysis_requests r ON r.id=i.analysis_request_id AND r.tenant_id=i.tenant_id
                JOIN analysis.images target ON target.id=$4 AND target.tenant_id=i.tenant_id
                JOIN analysis.analysis_requests tr ON tr.id=target.analysis_request_id AND tr.tenant_id=i.tenant_id
                LEFT JOIN LATERAL (SELECT * FROM analysis.analysis_results
                    WHERE image_id=i.id AND tenant_id=i.tenant_id ORDER BY version DESC LIMIT 1) ar ON true
                WHERE i.id=$1 AND i.tenant_id=$2 AND r.patient_id=$3 AND r.patient_id=tr.patient_id
                    AND r.owner_id=tr.owner_id AND r.clinic_context_id IS NOT DISTINCT FROM tr.clinic_context_id
                FOR UPDATE OF i
                """,connection,transaction);
            command.Parameters.AddWithValue(source.Id);command.Parameters.AddWithValue(tenantId);
            command.Parameters.AddWithValue(patientId);command.Parameters.AddWithValue(analysisId);
            await using var reader=await command.ExecuteReaderAsync(ct);
            if(!await reader.ReadAsync(ct))return unavailable;
            var receipt=JsonSerializer.Deserialize<AcceptedResponse>(reader.GetString(4),UploadJson.Options);
            var name=receipt?.Items.SingleOrDefault(x=>x.AnalysisId==source.Id)?.FileName;
            var eye=reader.GetString(3);var sha=reader.GetString(1);var status=reader.GetString(2);
            if(string.IsNullOrWhiteSpace(name) || source.Name is not null && (source.Name!=name || source.Eye!=eye
                || !string.Equals(source.Sha,sha,StringComparison.OrdinalIgnoreCase)))return unavailable;
            AnalysisResultDetail? result=null;
            if(status=="COMPLETED" && !reader.IsDBNull(5))
                result=AnalysisResultMapper.Map(reader.GetInt32(5),reader.IsDBNull(6)?"null":reader.GetString(6),
                    reader.GetString(7),reader.GetString(8),reader.GetBoolean(9),reader.GetString(10),reader.GetString(11),
                    reader.GetString(12),reader.GetDouble(13),reader.GetString(14),[]) with {ResultId=reader.GetGuid(15)};
            rows.Add(new(source.Id,name,eye,reader.GetGuid(0),sha,status,result));
        }
        return Create(rows,sameEncounter);
    }
}
