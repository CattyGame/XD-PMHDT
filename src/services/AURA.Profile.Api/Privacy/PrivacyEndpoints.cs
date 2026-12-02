using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AURA.Profile.Api.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AURA.Profile.Api.Privacy;

public static class PrivacyEndpoints
{
    private const int MaxBodyBytes = 4096;

    public static void MapPrivacyEndpoints(this WebApplication app)
    {
        app.MapPost("/api/v1/privacy/requests", async Task<IResult> (
            HttpRequest request,
            UserIdentityResolver identityResolver,
            IPrivacyStore store,
            CancellationToken ct) =>
        {
            request.HttpContext.Response.Headers.CacheControl = "private, no-store";
            var correlationId = GetCorrelationId(request.HttpContext);

            var identity = await identityResolver.ResolveAsync(request, ct);
            if (!identity.Succeeded)
            {
                return Error(identity.StatusCode, identity.Code, identity.Message, correlationId, identity.Retryable);
            }

            if (!request.HasJsonContentType())
            {
                return Error(400, "ERR_VALIDATION", "Yêu cầu Content-Type application/json.", correlationId);
            }

            string rawBody;
            try
            {
                rawBody = await ReadBoundedBodyAsync(request, ct);
            }
            catch (InvalidOperationException)
            {
                return Error(400, "ERR_VALIDATION", "Kích thước payload vượt quá giới hạn cho phép.", correlationId);
            }

            PrivacyRequestBody? body;
            try
            {
                body = JsonSerializer.Deserialize<PrivacyRequestBody>(rawBody, PrivacyJson.Options);
            }
            catch (JsonException)
            {
                return Error(400, "ERR_VALIDATION", "Payload privacy request không hợp lệ hoặc chứa trường không được phép.", correlationId);
            }

            if (body is null
                || (body.Kind != "ACCESS_EXPORT" && body.Kind != "ERASE")
                || string.IsNullOrWhiteSpace(body.Reason)
                || body.Reason.Trim().Length is < 1 or > 1000)
            {
                return Error(400, "ERR_VALIDATION", "Kind phải là ACCESS_EXPORT hoặc ERASE và reason phải từ 1 đến 1000 ký tự.", correlationId);
            }

            var idempotencyKey = request.Headers["Idempotency-Key"].FirstOrDefault()?.Trim();
            if (idempotencyKey is { Length: > 128 })
            {
                return Error(400, "ERR_VALIDATION", "Idempotency-Key không được vượt quá 128 ký tự.", correlationId);
            }
            if (string.IsNullOrWhiteSpace(idempotencyKey)) idempotencyKey = null;

            var normalizedReason = body.Reason.Trim();
            var payloadHash = Convert.ToHexStringLower(
                SHA256.HashData(Encoding.UTF8.GetBytes($"{body.Kind}:{normalizedReason}")));

            var outcome = await store.CreateRequestAsync(
                identity.AccountId,
                body.Kind,
                normalizedReason,
                idempotencyKey,
                payloadHash,
                ct);

            if (!outcome.Succeeded || outcome.Receipt is null)
            {
                return Error(outcome.StatusCode, outcome.ErrorCode, outcome.ErrorMessage, correlationId);
            }

            return Results.Json(outcome.Receipt, PrivacyJson.Options, statusCode: StatusCodes.Status202Accepted);
        })
        .WithName("CreateOwnPrivacyRequest")
        .WithTags("Profile");

        app.MapGet("/api/v1/privacy/requests/{requestId:guid}", async Task<IResult> (
            HttpRequest request,
            Guid requestId,
            UserIdentityResolver identityResolver,
            IPrivacyStore store,
            CancellationToken ct) =>
        {
            request.HttpContext.Response.Headers.CacheControl = "private, no-store";
            var correlationId = GetCorrelationId(request.HttpContext);

            var identity = await identityResolver.ResolveAsync(request, ct);
            if (!identity.Succeeded)
            {
                return Error(identity.StatusCode, identity.Code, identity.Message, correlationId, identity.Retryable);
            }

            var record = await store.GetRequestForOwnerAsync(identity.AccountId, requestId, ct);
            if (record is null)
            {
                return Error(404, "ERR_NOT_FOUND", "Không tìm thấy yêu cầu quyền riêng tư trong phạm vi tài khoản.", correlationId);
            }

            return Results.Json(
                new PrivacyReceipt(record.RequestId, record.Status, record.RetentionReasons, $"/api/v1/privacy/requests/{record.RequestId:D}"),
                PrivacyJson.Options,
                statusCode: StatusCodes.Status200OK);
        })
        .WithName("GetOwnPrivacyRequest")
        .WithTags("Profile");

        app.MapGet("/api/v1/privacy/requests/{requestId:guid}/export", async Task<IResult> (
            HttpRequest request,
            Guid requestId,
            UserIdentityResolver identityResolver,
            IPrivacyStore store,
            CancellationToken ct) =>
        {
            request.HttpContext.Response.Headers.CacheControl = "private, no-store";
            var correlationId = GetCorrelationId(request.HttpContext);

            var identity = await identityResolver.ResolveAsync(request, ct);
            if (!identity.Succeeded)
            {
                return Error(identity.StatusCode, identity.Code, identity.Message, correlationId, identity.Retryable);
            }

            var record = await store.GetRequestForOwnerAsync(identity.AccountId, requestId, ct);
            if (record is null || !string.Equals(record.Kind, "ACCESS_EXPORT", StringComparison.Ordinal))
            {
                return Error(404, "ERR_NOT_FOUND", "Không tìm thấy gói xuất dữ liệu quyền riêng tư.", correlationId);
            }

            if (record.Status is not ("COMPLETED" or "PARTIAL") || string.IsNullOrWhiteSpace(record.ExportBundleJson))
            {
                return Error(409, "ERR_EXPORT_NOT_READY", "Yêu cầu xuất dữ liệu chưa hoàn tất.", correlationId, retryable: true);
            }

            if (record.ExportExpiresAt is { } expiresAt && expiresAt <= DateTimeOffset.UtcNow)
            {
                return Error(404, "ERR_EXPORT_EXPIRED", "Gói xuất dữ liệu đã hết hạn lưu giữ hoặc đã bị xóa.", correlationId);
            }

            return Results.Text(record.ExportBundleJson, "application/json", Encoding.UTF8);
        })
        .WithName("DownloadOwnPrivacyExport")
        .WithTags("Profile");
    }

    private static async Task<string> ReadBoundedBodyAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentLength > MaxBodyBytes)
            throw new InvalidOperationException("Payload too large.");

        using var ms = new MemoryStream();
        var buffer = new byte[1024];
        int read;
        while ((read = await request.Body.ReadAsync(buffer, ct)) > 0)
        {
            if (ms.Length + read > MaxBodyBytes)
                throw new InvalidOperationException("Payload too large.");
            ms.Write(buffer, 0, read);
        }
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static string GetCorrelationId(HttpContext context) =>
        context.Items["CorrelationId"] as string ?? Guid.NewGuid().ToString("D");

    private static IResult Error(int statusCode, string code, string message, string correlationId, bool retryable = false) =>
        Results.Json(new ErrorEnvelope(new ErrorDetails(code, message, correlationId, retryable)), statusCode: statusCode);
}
