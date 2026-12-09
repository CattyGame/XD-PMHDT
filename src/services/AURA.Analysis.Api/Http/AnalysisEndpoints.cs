using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Exports;
using AURA.Analysis.Api.Upload;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using System.Text;
using AURA.Common.Audit;

namespace AURA.Analysis.Api.Http;

public interface IAnalysisUploadHandler
{ Task<UploadResult> CreateAsync(UploadCommand command,CancellationToken ct); }

public sealed class AnalysisUploadGate(int capacity) : IDisposable
{
    internal readonly SemaphoreSlim Slots=new(capacity,capacity);
    public void Dispose()=>Slots.Dispose();
}

public static partial class AnalysisEndpoints
{
    public static void MapAnalysisEndpoints(this WebApplication app)
    {
        MapSimulatedConclusions(app);
        app.MapPost("/api/v1/analyses/camera", (Func<HttpContext, Task<IResult>>)(c => Handle(c, () => Upload(c, camera: true))));
        app.MapGet("/api/v1/analyses/patients/{patientId}/history", (HttpContext c, string patientId, int? limit, Guid? beforeId) => Handle(c, async () =>
        {
            var user = await User(c);
            var clinic = Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId", "required"));
            return Results.Json(await c.RequestServices.GetRequiredService<PatientHistoryService>().GetAsync(
                user.AccountId, clinic, ResourceId(patientId), limit ?? 20, beforeId, Correlation(c), c.RequestAborted), UploadJson.Options);
        }));
        app.MapGet("/internal/v1/analysis/bindings/{analysisId}",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            ServiceAuthValidator.RequireServiceScope(c.Request,"analysis:binding");
            var identity=await c.RequestServices.GetRequiredService<IAnalysisQueryRepository>().FindIdentityAsync(ResourceId(analysisId),c.RequestAborted)
                ??throw new UploadFailure(404,"ERR_NOT_FOUND","Không tìm thấy tài nguyên.");
            return Results.Json(new{identity.AnalysisId,identity.TenantId,identity.PatientId},UploadJson.Options);
        }));
        app.MapGet("/api/v1/reports/{reportId}/content",(HttpContext c,string reportId)=>Handle(c,async()=>
        {
            var user=await User(c);var id=ResourceId(reportId);var clinic=Clinic(c);
            var content=await ReadAudited(c,user.AccountId,AuditAction.ReportDownload,AuditResource.Report,id,async () =>
            {
                var exports=c.RequestServices.GetService<ExportService>();
                if(exports is not null && await exports.HasSnapshotAsync(id,c.RequestAborted))
                    return await exports.OpenContentAsync(user.AccountId,clinic??throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required")),id,Correlation(c),c.RequestAborted);
                return await c.RequestServices.GetRequiredService<AnalysisReportService>().ReadDownloadContentAsync(user.AccountId,clinic,id,Correlation(c),c.RequestAborted);
            });
            c.Response.Headers["X-Content-Type-Options"]="nosniff";return Results.Stream(content.Stream,content.ContentType);
        }));
        app.MapGet("/api/v1/analyses/{analysisId}/files/{fileId}/content",(HttpContext c,string analysisId,string fileId)=>Handle(c,async()=>
        {
            var user=await User(c);
            var content=await ReadAudited(c,user.AccountId,AuditAction.ImageRead,AuditResource.Image,ResourceId(fileId),
                ()=>c.RequestServices.GetRequiredService<FileAccessService>().ReadContentAsync(user.AccountId,Clinic(c),ResourceId(analysisId),ResourceId(fileId),c.RequestAborted));
            c.Response.Headers["X-Content-Type-Options"]="nosniff";return Results.Stream(content.Stream,content.ContentType);
        }));
        app.MapPost("/api/v1/analysis-upload-batches",(Func<HttpContext,Task<IResult>>)((HttpContext c)=>Handle(c,async()=>
        {
            var user=await User(c);Limit(c,262144);
            var manifest=await c.Request.ReadFromJsonAsync<UploadManifest>(c.RequestAborted)
                ??throw UploadFailure.Validation(new ErrorDetail("body","required"));
            var result=await c.RequestServices.GetRequiredService<ItemUploadService>().CreateAsync(user.AccountId,Clinic(c),Key(c),manifest,c.RequestAborted);
            return Results.Json(result,UploadJson.Options,statusCode:201);
        })));
        app.MapGet("/api/v1/analysis-upload-batches/{batchId}",(HttpContext c,string batchId)=>Handle(c,async()=>
        {
            var user=await User(c);var result=await c.RequestServices.GetRequiredService<ItemUploadService>().GetAsync(user.AccountId,Clinic(c),ResourceId(batchId),c.RequestAborted);
            return Results.Json(result,UploadJson.Options);
        }));
        app.MapPut("/api/v1/analysis-upload-batches/{batchId}/items/{itemId}",(HttpContext c,string batchId,string itemId)=>Handle(c,async()=>
        {
            var user=await User(c);var item=ResourceId(itemId);if(Key(c)!=item)throw UploadFailure.Validation(new ErrorDetail("Idempotency-Key","item_key_required"));
            Limit(c,12*1024*1024);
            if(!c.Request.HasFormContentType)throw new UploadFailure(415,"ERR_UNSUPPORTED_MEDIA_TYPE","Cần multipart/form-data.");
            var gate=c.RequestServices.GetRequiredService<AnalysisUploadGate>();
            if(!await gate.Slots.WaitAsync(0,c.RequestAborted))throw UploadRecovery.InProgress();
            try
            {
                // ASP.NET counts file sections toward ValueCountLimit as well as form fields.
                var form=await c.Request.ReadFormAsync(new FormOptions{MultipartBodyLengthLimit=12*1024*1024,ValueCountLimit=1,MultipartHeadersCountLimit=16,MultipartHeadersLengthLimit=8192},c.RequestAborted);
                if(form.Files.Count!=1 || form.Files[0].Name!="image")throw UploadFailure.Validation(new ErrorDetail("image","one_image_required"));
                var result=await c.RequestServices.GetRequiredService<ItemUploadService>().PutAsync(user.AccountId,Clinic(c),ResourceId(batchId),item,new BufferedImage(form.Files[0]),c.RequestAborted);
                return Results.Json(result,UploadJson.Options);
            }
            finally{gate.Slots.Release();}
        }));
        app.MapPost("/api/v1/analysis-upload-batches/{batchId}/finalize",(HttpContext c,string batchId)=>Handle(c,async()=>
        {
            var user=await User(c);Key(c);Limit(c,4096);
            var result=await c.RequestServices.GetRequiredService<ItemUploadService>().FinalizeAsync(user.AccountId,Clinic(c),ResourceId(batchId),Correlation(c),c.RequestAborted);
            return Results.Json(result,UploadJson.Options,statusCode:202);
        }));
        app.MapPost("/api/v1/analyses",(Func<HttpContext,Task<IResult>>)(c=>Handle(c,()=>Upload(c))));
        app.MapPost("/api/v1/analyses/batches",(Func<HttpContext,Task<IResult>>)(c=>Handle(c,()=>Upload(c))));
        app.MapPost("/api/v1/batches",(Func<HttpContext,Task<IResult>>)(c=>Handle(c,()=>Upload(c))));
        app.MapGet("/api/v1/analyses/batches/{batchId}",(HttpContext c,string batchId)=>Handle(c,async()=>
        {
            var user=await User(c);var clinic=Clinic(c);
            return Results.Json(await c.RequestServices.GetRequiredService<BatchStatusService>().GetAsync(user.AccountId,clinic,
                ResourceId(batchId),c.RequestAborted,Correlation(c)),UploadJson.Options);
        }));
        app.MapGet("/api/v1/batches/{batchId}",(HttpContext c,string batchId)=>Handle(c,async()=>
        {
            var user=await User(c);var clinic=Clinic(c);
            return Results.Json(await c.RequestServices.GetRequiredService<BatchStatusService>().GetAsync(user.AccountId,clinic,
                ResourceId(batchId),c.RequestAborted,Correlation(c)),UploadJson.Options);
        }));
        app.MapPost("/api/v1/analyses/{analysisId}/reports",(HttpContext c,string analysisId,MedicalReportExportRequest request)=>Handle(c,async()=>
        {
            var user=await User(c);var clinic=Clinic(c);
            if (!string.Equals(request.Format,"pdf",StringComparison.OrdinalIgnoreCase))
                throw UploadFailure.Validation(new ErrorDetail("format","must_be_pdf"));
            var report=await c.RequestServices.GetRequiredService<AnalysisReportService>().CreateAnalysisPdfAsync(
                user.AccountId,clinic,ResourceId(analysisId),Correlation(c),c.RequestAborted);
            return Results.Json(report,UploadJson.Options,statusCode:StatusCodes.Status201Created);
        }));
        app.MapPost("/api/v1/batches/{batchId}/reports",(HttpContext c,string batchId,MedicalReportExportRequest request)=>Handle(c,async()=>
        {
            var user=await User(c);var clinic=Clinic(c);
            var report=await c.RequestServices.GetRequiredService<AnalysisReportService>().CreateBatchReportAsync(
                user.AccountId,clinic,ResourceId(batchId),request.Format,Correlation(c),c.RequestAborted);
            return Results.Json(report,UploadJson.Options,statusCode:StatusCodes.Status201Created);
        }));
        app.MapGet("/api/v1/analyses/{analysisId}",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            var user=await User(c);var clinic=Clinic(c);
            return Results.Json(await c.RequestServices.GetRequiredService<AnalysisQueryService>().GetAsync(user.AccountId,clinic,
                ResourceId(analysisId),c.RequestAborted,Correlation(c)),UploadJson.Options);
        }));
        app.MapGet("/api/v1/analyses/me/history",(Func<HttpContext,Task<IResult>>)((HttpContext c)=>Handle(c,async()=>
        {
            var user=await User(c);AnalysisUserPolicy.RequireClinicalRole(user);
            if(c.Request.Query.ContainsKey("clinicContextId"))
                throw UploadFailure.Validation(new ErrorDetail("clinicContextId","not_allowed_for_personal_history"));
            var limit=QueryLimit(c,20,100);
            var cursor=QueryValue(c,"cursor");
            var response=await c.RequestServices.GetRequiredService<PersonalAnalysisHistoryService>()
                .GetAsync(user.AccountId,limit,cursor,c.RequestAborted);
            return Results.Json(response,UploadJson.Options);
        })));
        app.MapGet("/api/v1/doctor/worklist",(Func<HttpContext,Task<IResult>>)((HttpContext c)=>Handle(c,async()=>
        {
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            if(user.Roles.Contains("SYSTEM_ADMIN",StringComparer.Ordinal))
                throw new UploadFailure(403,"ADMIN_NO_PHI_WILDCARD","SYSTEM_ADMIN không được dùng worklist để đọc PHI.");
            var clinic=Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            var limit=QueryLimit(c,20,100);var cursor=QueryValue(c,"cursor");
            var response=await c.RequestServices.GetRequiredService<DoctorWorklistService>().GetAsync(
                c.Request,user.AccountId,clinic,limit,cursor,c.RequestAborted,Correlation(c),QueryValue(c,"search"));
            return Results.Json(response,UploadJson.Options);
        })));
        app.MapGet("/api/v1/doctor/analyses/{analysisId}",(HttpContext c,string analysisId)=>Handle(c,async()=>
        {
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            var clinic=Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            var response=await c.RequestServices.GetRequiredService<AnalysisQueryService>().GetAsync(
                user.AccountId,clinic,ResourceId(analysisId),c.RequestAborted,Correlation(c),"DOCTOR_REVIEW");
            return Results.Json(response,UploadJson.Options);
        }));
        app.MapPost("/api/v1/doctor/analyses/{analysisId}/encounter-summary",(HttpContext c,string analysisId,CadV2Request request)=>Handle(c,async()=>
        {
            c.Response.Headers.CacheControl="no-store";
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            var clinic=Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            var id=ResourceId(analysisId);var queries=c.RequestServices.GetRequiredService<AnalysisQueryService>();
            var detail=await queries.GetAsync(user.AccountId,clinic,id,c.RequestAborted,Correlation(c),"DOCTOR_REVIEW");
            var identity=await c.RequestServices.GetRequiredService<IAnalysisQueryRepository>().FindIdentityAsync(id,c.RequestAborted)
                ?? throw new UploadFailure(404,"ERR_NOT_FOUND","Không tìm thấy ca.");
            await using var connection=await c.RequestServices.GetRequiredService<Npgsql.NpgsqlDataSource>().OpenConnectionAsync(c.RequestAborted);
            var response=await EncounterReview.ReadAsync(connection,null,id,identity.TenantId,detail.PatientId,request.SameEncounter,c.RequestAborted);
            foreach(var view in response.Views)
                await queries.GetAsync(user.AccountId,clinic,view.AnalysisId,c.RequestAborted,Correlation(c),"DOCTOR_REVIEW");
            return Results.Json(response,UploadJson.Options);
        }));
        app.MapPost("/api/v1/doctor/analyses/{analysisId}/cad-v2",(HttpContext c,string analysisId,CadV2Request request)=>Handle(c,async()=>
        {
            c.Response.Headers.CacheControl="no-store";
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            var clinic=Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            var id=ResourceId(analysisId);
            var detail=await c.RequestServices.GetRequiredService<AnalysisQueryService>().GetAsync(
                user.AccountId,clinic,id,c.RequestAborted,Correlation(c),"DOCTOR_REVIEW");
            var db=c.RequestServices.GetRequiredService<Npgsql.NpgsqlDataSource>();
            var identity=await c.RequestServices.GetRequiredService<IAnalysisQueryRepository>().FindIdentityAsync(id,c.RequestAborted)
                ?? throw new UploadFailure(404,"ERR_NOT_FOUND","Không tìm thấy ca.");
            await using var connection=await db.OpenConnectionAsync(c.RequestAborted);
            var response=await CadV2Review.ReadAsync(connection,null,id,identity.TenantId,detail.PatientId,request.SameEncounter,c.RequestAborted);
            foreach (var view in response.Views)
                await c.RequestServices.GetRequiredService<AnalysisQueryService>().GetAsync(
                    user.AccountId,clinic,view.AnalysisId,c.RequestAborted,Correlation(c),"DOCTOR_REVIEW");
            return Results.Json(response,UploadJson.Options);
        }));
        app.MapPost("/api/v1/doctor/analyses/{analysisId}/reviews",(HttpContext c,string analysisId,DoctorReviewRequest request)=>Handle(c,async()=>
        {
            var user=await User(c);AnalysisUserPolicy.RequireDoctor(user);
            var clinic=Clinic(c) ?? throw UploadFailure.Validation(new ErrorDetail("clinicContextId","required"));
            var review=await c.RequestServices.GetRequiredService<DoctorReviewService>().SubmitAsync(
                user.AccountId,clinic,ResourceId(analysisId),request,Correlation(c),c.RequestAborted);
            return Results.Json(review,UploadJson.Options,statusCode:StatusCodes.Status201Created);
        }));
        app.MapGet("/api/v1/analyses/{analysisId}/files/{fileId}/access",(HttpContext c,string analysisId,string fileId)=>Handle(c,async()=>
        {
            c.Response.Headers.CacheControl="no-store";
            var user=await User(c);var clinic=Clinic(c);
            return Results.Json(await c.RequestServices.GetRequiredService<FileAccessService>().GetAsync(user.AccountId,clinic,
                ResourceId(analysisId),ResourceId(fileId),c.RequestAborted),UploadJson.Options);
        }));
        app.MapPost("/internal/v1/analysis/settlements/resolve",(HttpContext c,InternalResolveRequest request)=>Handle(c,async()=>
        {
            ServiceAuthValidator.RequireServiceScope(c.Request,"analysis:reconcile");
            return Results.Json(await c.RequestServices.GetRequiredService<InternalResolversService>().ResolveSettlementAsync(
                request,c.RequestAborted),UploadJson.Options);
        }));
        app.MapPost("/internal/v1/analysis/notification-context/resolve",(HttpContext c,InternalResolveRequest request)=>Handle(c,async()=>
        {
            ServiceAuthValidator.RequireServiceScope(c.Request,"analysis:notify");
            return Results.Json(await c.RequestServices.GetRequiredService<InternalResolversService>().ResolveNotificationContextAsync(
                request,c.RequestAborted),UploadJson.Options);
        }));
        app.MapPost("/internal/v1/analysis/privacy/export",(HttpContext c,AURA.Analysis.Api.Privacy.AnalysisPrivacyCommandRequest request)=>Handle(c,async()=>
        {
            ServiceAuthValidator.RequireServiceScope(c.Request,"analysis:privacy");
            return Results.Json(await c.RequestServices.GetRequiredService<AURA.Analysis.Api.Privacy.IAnalysisPrivacyService>().ExportAsync(
                request.AccountId,request.RequestId,c.RequestAborted),UploadJson.Options);
        }));
        app.MapPost("/internal/v1/analysis/privacy/erase",(HttpContext c,AURA.Analysis.Api.Privacy.AnalysisPrivacyCommandRequest request)=>Handle(c,async()=>
        {
            ServiceAuthValidator.RequireServiceScope(c.Request,"analysis:privacy");
            return Results.Json(await c.RequestServices.GetRequiredService<AURA.Analysis.Api.Privacy.IAnalysisPrivacyService>().EraseAsync(
                request.AccountId,request.RequestId,c.RequestAborted),UploadJson.Options);
        }));
        app.MapGet("/api/v1/admin/ai/config",(Func<HttpContext,Task<IResult>>)((HttpContext c)=>Handle(c,async()=>
        {
            await AdminUser(c);
            return Results.Json(await c.RequestServices.GetRequiredService<AiConfigService>().GetActiveAsync(Correlation(c),c.RequestAborted),UploadJson.Options);
        })));
        app.MapPut("/api/v1/admin/ai/config",(Func<HttpContext,Task<IResult>>)((HttpContext c)=>Handle(c,async()=>
        {
            var admin=await AdminUser(c);
            Limit(c,16384);
            using var body=await System.Text.Json.JsonDocument.ParseAsync(c.Request.Body,cancellationToken:c.RequestAborted);
            var change=AiConfigService.ParseStrictChange(body.RootElement);
            var idempotencyKey=c.Request.Headers["Idempotency-Key"].Count==1?c.Request.Headers["Idempotency-Key"][0]:null;
            var view=await c.RequestServices.GetRequiredService<AiConfigService>().ActivateAsync(admin.AccountId,change,idempotencyKey,Correlation(c),c.RequestAborted);
            return Results.Json(view,UploadJson.Options);
        })));
    }

    private static async Task<IResult> Handle(HttpContext c,Func<Task<IResult>> action)
    {
        var header=c.Request.Headers["X-Correlation-Id"];
        var candidate=header.Count==1?header[0]:null;
        var id=candidate is {Length:>0 and <=64} && candidate.All(x=>char.IsAsciiLetterOrDigit(x)||x is '.' or '_' or '-')
            ?candidate:Guid.NewGuid().ToString("D");
        c.Items["CorrelationId"]=id;c.Response.Headers["X-Correlation-Id"]=id;
        c.Response.Headers.CacheControl="no-store";
        try{return await action();}
        catch(UploadFailure e){return Error(c,e);}
        catch(OperationCanceledException) when(c.RequestAborted.IsCancellationRequested){throw;}
        catch(BadHttpRequestException e) when(e.StatusCode==413){return Error(c,TooLarge());}
        catch(BadHttpRequestException){return Error(c,UploadFailure.Validation(new ErrorDetail("body","invalid_request")));}
        catch(InvalidDataException){return Error(c,UploadFailure.Validation(new ErrorDetail("body","invalid_multipart")));}
        catch(System.Text.Json.JsonException){return Error(c,UploadFailure.Validation(new ErrorDetail("body","invalid_json")));}
        catch(Exception error)
        {
            c.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("AnalysisEndpoints")
                .LogError("Analysis dependency failure: {ExceptionType}; stack: {StackTrace}", error.GetType().Name, error.StackTrace);
            return Error(c,UploadFailure.Dependency("Analysis dependencies"));
        }
    }
    private static async Task<PrivateContent> ReadAudited(HttpContext c, Guid actor, AuditAction action,
        AuditResource resource, Guid id, Func<Task<PrivateContent>> read)
    {
        var writer=c.RequestServices.GetRequiredService<IAuditWriter>();
        var audit=AuditEvent.Create(AuditSource.Analysis,actor,action,resource,id.ToString("D"),Correlation(c),outcome:AuditOutcome.Authorized);
        PrivateContent content;
        try { content=await read(); }
        catch(OperationCanceledException) when(c.RequestAborted.IsCancellationRequested) { throw; }
        catch(UploadFailure failure)
        {
            await writer.AppendAsync(audit with { Outcome=failure.Status is 403 or 404 ? AuditOutcome.Denied : AuditOutcome.Failed },c.RequestAborted);
            throw;
        }
        catch
        {
            await writer.AppendAsync(audit with { Outcome=AuditOutcome.Failed },c.RequestAborted);
            throw;
        }
        await AuditRead.RequireAsync(writer,audit with {TenantId=content.TenantId,ResourceVersion=content.ResourceVersion},content.Stream,c.RequestAborted);
        return content;
    }
    private static IResult Error(HttpContext c,UploadFailure e)=>Results.Json(new{error=new{
        code=e.Code,message=e.Message,correlationId=Correlation(c),retryable=e.Retryable,details=e.Details
    }},UploadJson.Options,statusCode:e.Status);
    private static string Correlation(HttpContext c)=>(string)c.Items["CorrelationId"]!;
    private static async Task<AnalysisUserContext> User(HttpContext c)
    {
        var user=await c.RequestServices.GetRequiredService<IAnalysisUserIdentityResolver>().ResolveAsync(c.Request,c.RequestAborted);
        AnalysisUserPolicy.RequireClinicalRole(user);return user;
    }
    private static async Task<AnalysisUserContext> AdminUser(HttpContext c)
    {
        var user=await c.RequestServices.GetRequiredService<IAnalysisUserIdentityResolver>().ResolveAsync(c.Request,c.RequestAborted);
        AnalysisUserPolicy.RequireSystemAdmin(user);return user;
    }
    private static Guid ResourceId(string value)=>Guid.TryParse(value,out var id)&&id!=Guid.Empty?id
        :throw new UploadFailure(404,"ERR_NOT_FOUND","Không tìm thấy tài nguyên.");
    private static Guid? Clinic(HttpContext c)
    {
        if(!c.Request.Query.TryGetValue("clinicContextId",out var values))return null;
        if(values.Count!=1||!Guid.TryParse(values[0],out var id)||id==Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("clinicContextId","invalid_uuid"));
        return id; // Untrusted selector only; Profile must authorize the resource/tenant.
    }
    private static int QueryLimit(HttpContext c,int defaultValue,int maximum)
    {
        if(!c.Request.Query.TryGetValue("limit",out var values))return defaultValue;
        if(values.Count!=1||!int.TryParse(values[0],System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out var limit)
            ||limit is <1||limit>maximum)throw UploadFailure.Validation(new ErrorDetail("limit",$"must_be_between_1_and_{maximum}"));
        return limit;
    }
    private static string? QueryValue(HttpContext c,string name)
    {
        if(!c.Request.Query.TryGetValue(name,out var values))return null;
        if(values.Count!=1||string.IsNullOrWhiteSpace(values[0])||values[0]!.Length>512)
            throw UploadFailure.Validation(new ErrorDetail(name,"invalid_value"));
        return values[0];
    }
    private static UploadFailure TooLarge()=>new(413,"ERR_PAYLOAD_TOO_LARGE","Request vượt giới hạn kích thước.");
    private static Guid Key(HttpContext c)
    {
        var keys=c.Request.Headers["Idempotency-Key"];
        return keys.Count==1 && Guid.TryParse(keys[0],out var id) && id!=Guid.Empty?id:throw UploadFailure.Validation(new ErrorDetail("Idempotency-Key","invalid_uuid"));
    }
    private static void Limit(HttpContext c,long bytes)
    {
        if(c.Request.ContentLength>bytes)throw TooLarge();
        var feature=c.Features.Get<IHttpMaxRequestBodySizeFeature>();if(feature is {IsReadOnly:false})feature.MaxRequestBodySize=bytes;
        c.Request.Body=new LimitedReadStream(c.Request.Body,bytes);
    }

    private static async Task<IResult> Upload(HttpContext c, bool camera = false)
    {
        var user = camera ? null : await User(c);
        var clinic = Clinic(c);
        string CameraHeader(string name, int max)
        {
            var value = c.Request.Headers[name];
            if (value.Count != 1 || value[0] is not { Length: > 0 } text || text.Length > max)
                throw UploadFailure.Validation(new ErrorDetail(name, "invalid_header"));
            return text;
        }
        System.Net.Http.Headers.AuthenticationHeaderValue? cameraBearer = null;
        Guid tenant = default;
        string? device = null, checksum = null;
        if (camera)
        {
            var auth = c.Request.Headers.Authorization;
            if (auth.Count != 1 || !System.Net.Http.Headers.AuthenticationHeaderValue.TryParse(auth[0], out cameraBearer)
                || !string.Equals(cameraBearer.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
                || cameraBearer.Parameter is not { Length: > 0 and <= 16384 })
                throw new UploadFailure(401, "ERR_UNAUTHORIZED", "A camera service token is required.");
            if (!Guid.TryParse(CameraHeader("X-Tenant-Id", 36), out tenant) || tenant == Guid.Empty)
                throw UploadFailure.Validation(new ErrorDetail("X-Tenant-Id", "invalid_uuid"));
            device = CameraHeader("X-Device-Id", 128);
            checksum = CameraHeader("X-Camera-SHA256", 64);
            if (!device.All(x => char.IsAsciiLetterOrDigit(x) || x is '.' or '_' or ':' or '-')
                || checksum.Length != 64 || !checksum.All(char.IsAsciiHexDigitLower)
                || CameraHeader("X-Camera-Version", 1) != "1")
                throw UploadFailure.Validation(new ErrorDetail("camera", "invalid_camera_metadata"));
        }
        var keys=c.Request.Headers["Idempotency-Key"];
        if(keys.Count!=1||!Guid.TryParse(keys[0],out var key)||key==Guid.Empty)
            throw UploadFailure.Validation(new ErrorDetail("Idempotency-Key","invalid_uuid"));
        var options=c.RequestServices.GetRequiredService<UploadOptions>();
        var requestLimit=Math.Min(options.MaxRequestBytes,12*1024*1024);
        if(c.Request.ContentLength>requestLimit)throw TooLarge();
        if(!MediaTypeHeaderValue.TryParse(c.Request.ContentType,out var media)||!media.MediaType.Equals("multipart/form-data",StringComparison.OrdinalIgnoreCase))
            throw new UploadFailure(415,"ERR_UNSUPPORTED_MEDIA_TYPE","Cần multipart/form-data.");
        var boundary=HeaderUtilities.RemoveQuotes(media.Boundary).Value;
        if(string.IsNullOrEmpty(boundary)||boundary.Length>128)throw UploadFailure.Validation(new ErrorDetail("body","invalid_boundary"));
        var gate=c.RequestServices.GetRequiredService<AnalysisUploadGate>();
        if(!await gate.Slots.WaitAsync(0,c.RequestAborted))throw UploadRecovery.InProgress();
        var buffers=new List<FileBufferingReadStream>();
        try
        {
            var limit=c.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if(limit is {IsReadOnly:false})limit.MaxRequestBodySize=requestLimit;
            var reader=new MultipartReader(boundary,new LimitedReadStream(c.Request.Body,requestLimit))
                {HeadersCountLimit=16,HeadersLengthLimit=8192};
            var fields=new Dictionary<string,string>(StringComparer.Ordinal);
            var files=new List<IUploadedFile>();
            async Task<MultipartSection?> Next()
            {
                try{return await reader.ReadNextSectionAsync(c.RequestAborted);}
                catch(IOException){throw UploadFailure.Validation(new ErrorDetail("body","invalid_multipart"));}
            }
            while(await Next() is { } section)
            {
                if(!ContentDispositionHeaderValue.TryParse(section.ContentDisposition,out var disposition)||!disposition.DispositionType.Equals("form-data",StringComparison.OrdinalIgnoreCase))
                    throw UploadFailure.Validation(new ErrorDetail("body","invalid_disposition"));
                var name=HeaderUtilities.RemoveQuotes(disposition.Name).Value??"";
                if(disposition.FileName.HasValue||disposition.FileNameStar.HasValue)
                {
                    if(name!="images"||files.Count>=Math.Min(1,options.MaxImagesPerRequest))throw UploadFailure.Validation(new ErrorDetail("images","use_item_upload_protocol"));
                    var buffer=new FileBufferingReadStream(new LimitedReadStream(section.Body,options.MaxImageBytes),65536,null,Path.GetTempPath());
                    buffers.Add(buffer);
                    await buffer.CopyToAsync(Stream.Null,c.RequestAborted);buffer.Position=0;
                    var filename=HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue?disposition.FileNameStar:disposition.FileName).Value??"image";
                    var form=new FormFile(buffer,0,buffer.Length,name,filename){Headers=new HeaderDictionary(),ContentType=section.ContentType??"application/octet-stream"};
                    files.Add(new BufferedImage(form));
                }
                else
                {
                    if(name is not ("patientId" or "modality" or "eyeSide")||fields.ContainsKey(name))throw UploadFailure.Validation(new ErrorDetail(name,"unknown_or_repeated_field"));
                    using var value=new MemoryStream();
                    await new LimitedReadStream(section.Body,256).CopyToAsync(value,c.RequestAborted);
                    try{fields.Add(name,new UTF8Encoding(false,true).GetString(value.ToArray()));}
                    catch(DecoderFallbackException){throw UploadFailure.Validation(new ErrorDetail(name,"invalid_encoding"));}
                }
            }
            fields.TryGetValue("patientId",out var patient);fields.TryGetValue("modality",out var modality);fields.TryGetValue("eyeSide",out var eye);
            CameraUploadBinding? binding = null;
            var actor = user?.AccountId ?? Guid.Empty;
            if (camera)
            {
                if (!Guid.TryParse(patient, out var patientId) || patientId == Guid.Empty || files.Count != 1)
                    throw UploadFailure.Validation(new ErrorDetail("camera", "patient_and_single_image_required"));
                var grant = await c.RequestServices.GetRequiredService<ICameraDelegation>()
                    .ResolveAsync(cameraBearer!, patientId, tenant, clinic, device!, c.RequestAborted);
                actor = grant.ActorAccountId!.Value;
                binding = new(grant.GrantId!.Value, tenant, device!, checksum!);
            }
            var result=await c.RequestServices.GetRequiredService<IAnalysisUploadHandler>().CreateAsync(
                new(actor,clinic,key,camera ? key.ToString("D") : Correlation(c),patient,modality,eye,files) { Camera = binding },c.RequestAborted);
            if (camera)
            {
                var item = result.Response.Items.Single();
                return Results.Json(new {requestId = key, deviceId = device, imageSha256 = checksum,
                    version = 1, result.Response.BatchId, imageCount = 1, sourceAcceptedAt = result.Response.CreatedAt,
                    correlationId = key.ToString("D"), item.AnalysisId, item.ProcessingStatus}, UploadJson.Options, statusCode: 202);
            }
            var response=result.Response;
            if(c.Request.Path.StartsWithSegments("/api/v1/analyses/batches"))
                response=response with { StatusUrl=$"/api/v1/analyses/batches/{response.BatchId:D}" };
            c.Response.Headers["Location"]=response.StatusUrl;
            if(result.Replayed)c.Response.Headers["Idempotent-Replayed"]="true";
            return Results.Json(response,UploadJson.Options,statusCode:202);
        }
        finally
        {
            try{foreach(var buffer in buffers)await buffer.DisposeAsync();}
            finally{gate.Slots.Release();}
        }
    }
    private sealed class BufferedImage(IFormFile file):IUploadedFile
    {public string FileName=>file.FileName;public string? ContentType=>file.ContentType;public long Length=>file.Length;public Stream OpenReadStream()=>file.OpenReadStream();}
    private sealed class LimitedReadStream(Stream inner,long maximum):Stream
    {
        private long _read;
        private int Count(int n){_read=checked(_read+n);if(_read>maximum)throw TooLarge();return n;}
        public override int Read(byte[] b,int o,int n)
        {try{return Count(inner.Read(b,o,n));}catch(IOException){throw UploadFailure.Validation(new ErrorDetail("body","invalid_multipart"));}}
        public override async ValueTask<int> ReadAsync(Memory<byte> b,CancellationToken ct=default)
        {try{return Count(await inner.ReadAsync(b,ct));}catch(IOException){throw UploadFailure.Validation(new ErrorDetail("body","invalid_multipart"));}}
        public override Task<int> ReadAsync(byte[] b,int o,int n,CancellationToken ct)=>ReadAsync(b.AsMemory(o,n),ct).AsTask();
        public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
        public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush()=>throw new NotSupportedException();public override long Seek(long o,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long value)=>throw new NotSupportedException();public override void Write(byte[] b,int o,int n)=>throw new NotSupportedException();
    }
}
