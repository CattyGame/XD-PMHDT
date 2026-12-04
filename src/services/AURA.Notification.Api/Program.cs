using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AURA.Notification.Api;
using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Npgsql;
using AURA.Common.Audit;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

if (args.Contains("--privacy-reconcile", StringComparer.Ordinal))
{
    return await RunNotificationPrivacyReconcileAsync(builder.Configuration, args);
}

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var projectId = RequiredConfiguration("Firebase:ProjectId");

var databaseSettings = NotificationDatabaseConfiguration.Build(builder.Configuration);

builder.Services.AddSingleton<FirebaseApp>(_ =>
{
    var existing = FirebaseApp.GetInstance("aura-notification");
    if (existing != null) return existing;

    var credentialsPath = builder.Configuration["Firebase:CredentialsPath"]
        ?? Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");

    GoogleCredential credential;
    if (!string.IsNullOrEmpty(credentialsPath) && File.Exists(credentialsPath))
    {
        credential = GoogleCredential.FromFile(credentialsPath);
    }
    else
    {
        try
        {
            credential = GoogleCredential.GetApplicationDefault();
        }
        catch
        {
            if(!builder.Environment.IsDevelopment() || Environment.GetEnvironmentVariable("AURA_ALLOW_MOCK_NOTIFICATION")!="true")throw;
            credential = GoogleCredential.FromAccessToken("mock-test-token");
        }
    }

    return FirebaseApp.Create(new AppOptions
    {
        ProjectId = projectId,
        Credential = credential
    }, "aura-notification");
});

builder.Services.AddSingleton<FirebaseAuth>(services =>
    FirebaseAuth.GetAuth(services.GetRequiredService<FirebaseApp>()));

builder.Services.AddSingleton<NpgsqlDataSource>(_ =>
    NpgsqlDataSource.Create(databaseSettings.ConnectionString));

builder.Services.AddSingleton<TokenCipher>();
builder.Services.AddSingleton<DeviceRegistrationRepository>();
builder.Services.AddSingleton<NotificationInboxRepository>();
builder.Services.AddSingleton<ConsultationRepository>();
builder.Services.AddSingleton<ConsultationOutboxRepository>();
builder.Services.AddSingleton<NotificationDeliveryJobRepository>();
builder.Services.AddSingleton<PushTemplates>();
builder.Services.AddHttpClient("IdentityAuthority", client=>{client.BaseAddress=new Uri(RequiredConfiguration("Services:Identity:BaseUrl"));client.Timeout=TimeSpan.FromSeconds(5);})
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RedactLoggedHeaders(["Authorization"]);
builder.Services.AddHttpClient("AnalysisAuthority", client=>{client.BaseAddress=new Uri(RequiredConfiguration("Services:Analysis:BaseUrl"));client.Timeout=TimeSpan.FromSeconds(5);})
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RedactLoggedHeaders(["Authorization"]);
builder.Services.AddHttpClient("BillingAuthority", client=>{client.BaseAddress=new Uri(RequiredConfiguration("Services:Billing:BaseUrl"));client.Timeout=TimeSpan.FromSeconds(5);})
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RedactLoggedHeaders(["Authorization"]);
builder.Services.AddHttpClient("ProfileAuthority", client=>{client.BaseAddress=new Uri(RequiredConfiguration("Services:Profile:BaseUrl"));client.Timeout=TimeSpan.FromSeconds(5);})
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RedactLoggedHeaders(["Authorization"]);
builder.Services.AddSingleton<NotificationAuthorityClient>();
builder.Services.AddSingleton<ConsultationAuthorityClient>();
builder.Services.AddSingleton<ConsultationService>();
builder.Services.AddSingleton<IConsultationDeliveryAuthorizer,ConsultationDeliveryAuthorizer>();
builder.Services.AddSingleton<ConsultationConnectionRegistry>();
builder.Services.AddSingleton<IConsultationRealtimePublisher, ConsultationRealtimePublisher>();
builder.Services.AddHostedService<ConsultationConnectionMonitor>();
builder.Services.AddSignalR().AddStackExchangeRedis(RequiredConfiguration("ConnectionStrings:Redis"), options =>
{
    options.Configuration.ChannelPrefix = RedisChannel.Literal("aura-notification-consultations");
});
builder.Services.AddSingleton<INotificationContextResolver,NotificationContextResolver>();
builder.Services.AddSingleton<IAccountResolver, AccountResolver>();
builder.Services.AddSingleton<NotificationServiceTokenValidator>();
builder.Services.AddSingleton<INotificationPrivacyService, NotificationPrivacyService>();
builder.Services.AddSingleton<IFcmClient, FirebaseAdminFcmClient>();
builder.Services.AddSingleton<ConsultationPushDispatcher>();
builder.Services.Configure<RabbitMqConsumerOptions>(builder.Configuration.GetSection(RabbitMqConsumerOptions.SectionName));
builder.Services.AddHostedService<NotificationEventConsumer>();
builder.Services.AddHostedService<NotificationDeliveryWorker>();
builder.Services.AddHostedService<ConsultationNotificationOutboxWorker>();
builder.Services.AddHostedService<AdminDecisionNotificationWorker>();
builder.Services.AddHostedService<NotificationPrivacyDrainWorker>();
builder.Services.AddNotificationTestPush();

builder.Services.AddOwnerAudit(builder.Configuration, AuditSource.Notification);
var app = builder.Build();

// Authenticate WebSocket query tokens before dispatching the SignalR endpoint.
app.UseWebSockets();
app.UseExceptionHandler();

_ = app.Services.GetRequiredService<FirebaseAuth>();
_ = app.Services.GetRequiredService<TokenCipher>();

app.Use(async (context, next) =>
{
    var isConsultationHub = context.Request.Path.StartsWithSegments("/hubs/consultations");
    var isProtectedPath = context.Request.Path.StartsWithSegments("/api/v1/notifications")
        || context.Request.Path.StartsWithSegments("/api/v1/consultations")
        || isConsultationHub;
    if (!isProtectedPath)
    {
        await next(context);
        return;
    }

    context.Response.Headers["Cache-Control"] = "no-store";

    var authorization = context.Request.Headers.Authorization.ToString();
    if (isConsultationHub)
    {
        var tokenQuery = ConsultationTokenQuery.ExtractAndRedact(context.Request);
        if (tokenQuery.Present)
        {
            if (!tokenQuery.Valid || !ConsultationTokenQuery.IsQueryTokenTransport(context.Request))
            {
                await ApiError(context, 401, "ERR_UNAUTHORIZED", "Thông tin xác thực không hợp lệ.", false).ExecuteAsync(context);
                return;
            }
            if (string.IsNullOrWhiteSpace(authorization))
            {
                authorization = "Bearer " + tokenQuery.Token;
                context.Request.Headers.Authorization = authorization;
            }
        }
    }

    if (!authorization.StartsWith(
        "Bearer ",
        StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers["WWW-Authenticate"] = "Bearer";

        await ApiError(
            context,
            401,
            "ERR_UNAUTHORIZED",
            "Cần đăng nhập để sử dụng thông báo.",
            false).ExecuteAsync(context);

        return;
    }

    var idToken = authorization["Bearer ".Length..].Trim();

    if (string.IsNullOrWhiteSpace(idToken) || idToken.Length > 16384)
    {
        await ApiError(
            context,
            401,
            "ERR_UNAUTHORIZED",
            "Thông tin xác thực không hợp lệ.",
            false).ExecuteAsync(context);

        return;
    }

    FirebaseToken verifiedToken;

    try
    {
        var auth = context.RequestServices
            .GetRequiredService<FirebaseAuth>();

        verifiedToken = await auth.VerifyIdTokenAsync(
            idToken,
            true,
            context.RequestAborted);
    }
    catch (FirebaseAuthException exception)
    {
        var code = exception.AuthErrorCode.ToString();

        var invalidCredential = code is
            "InvalidIdToken" or
            "ExpiredIdToken" or
            "RevokedIdToken" or
            "UserDisabled" or
            "UserNotFound" or
            "InvalidArgument";

        await ApiError(
            context,
            invalidCredential ? 401 : 503,
            invalidCredential
                ? "ERR_UNAUTHORIZED"
                : "ERR_AUTH_UNAVAILABLE",
            invalidCredential
                ? "Phiên đăng nhập không hợp lệ. Hãy đăng nhập lại."
                : "Dịch vụ xác thực tạm thời không khả dụng.",
            !invalidCredential).ExecuteAsync(context);

        return;
    }
    catch (ArgumentException)
    {
        await ApiError(
            context,
            401,
            "ERR_UNAUTHORIZED",
            "Thông tin xác thực không hợp lệ.",
            false).ExecuteAsync(context);

        return;
    }
    catch (OperationCanceledException)
        when (context.RequestAborted.IsCancellationRequested)
    {
        return;
    }
    catch
    {
        await ApiError(
            context,
            503,
            "ERR_AUTH_UNAVAILABLE",
            "Dịch vụ xác thực tạm thời không khả dụng.",
            true).ExecuteAsync(context);

        return;
    }

    context.User = new ClaimsPrincipal(
        new ClaimsIdentity(
            new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    verifiedToken.Uid),
                new Claim("firebase_uid", verifiedToken.Uid),
                new Claim("firebase_token_exp", verifiedToken.ExpirationTimeSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture))
            },
            "Firebase"));

    try
    {
        await next(context);
    }
    catch(OperationCanceledException) when(context.RequestAborted.IsCancellationRequested)
    {
        return;
    }
    catch(Exception ex) when(ex is HttpRequestException or TimeoutException or OperationCanceledException)
    {
        if(context.Response.HasStarted)throw;
        await ApiError(context,503,"ERR_AUTHORITY_UNAVAILABLE",
            "Dịch vụ xác minh tài khoản tạm thời không khả dụng.",true).ExecuteAsync(context);
    }
});

app.MapHealthChecks("/health");
app.MapPushTemplates();

app.MapGet("/health/ready", async Task<IResult> (
    DeviceRegistrationRepository repository,
    HttpContext context) =>
{
    try
    {
        var ready = await repository.CanConnectAsync(
            context.RequestAborted);

        return ready
            ? Results.Ok(new { ready = true })
            : Results.StatusCode(503);
    }
    catch (NpgsqlException)
    {
        return Results.StatusCode(503);
    }
    catch (TimeoutException)
    {
        return Results.StatusCode(503);
    }
});

app.MapGet("/api/v1/notifications/me", (HttpContext context) =>
    Results.Ok(new
    {
        authenticated = true,
        uid = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
    }));

app.MapPost(
    "/api/v1/notifications/devices",
    async Task<IResult> (
        DeviceRegistrationRequest request,
        DeviceRegistrationRepository repository,
        NotificationInboxRepository inboxRepository,
        IAccountResolver accountResolver,
        HttpContext context) =>
    {
        if (
            request.DeviceId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.Token) ||
            Encoding.UTF8.GetByteCount(request.Token) > 4096 ||
            request.Token.Any(char.IsWhiteSpace))
        {
            return ApiError(
                context,
                400,
                "ERR_VALIDATION",
                "DeviceId hoặc FCM token không hợp lệ.",
                false);
        }

        var uid = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(uid))
        {
            return ApiError(
                context,
                401,
                "ERR_UNAUTHORIZED",
                "Cần đăng nhập.",
                false);
        }

        try
        {
            var accountId = await accountResolver.ResolveAccountIdAsync(uid, context.RequestAborted);
            if (accountId is null || accountId == Guid.Empty)
            {
                return ApiError(
                    context,
                    403,
                    "ERR_ACCOUNT_DISABLED",
                    "Tài khoản không hoạt động hoặc chưa khởi tạo.",
                    false);
            }

            if (await inboxRepository.IsTombstonedAsync(accountId.Value, context.RequestAborted))
            {
                return ApiError(
                    context,
                    403,
                    "ERR_ACCOUNT_ERASED",
                    "Tài khoản đã bị xóa dữ liệu quyền riêng tư.",
                    false);
            }

            var outcome = await repository.RegisterAsync(
                projectId,
                uid,
                request.DeviceId,
                request.Token,
                context.RequestAborted);

            if (outcome == RegistrationOutcome.Conflict)
            {
                return ApiError(
                    context,
                    409,
                    "ERR_DEVICE_CONFLICT",
                    "Không thể đăng ký thiết bị với thông tin hiện tại.",
                    false);
            }

            return Results.Ok(new
            {
                registered = true,
                deviceId = request.DeviceId
            });
        }
        catch (NpgsqlException)
        {
            return ApiError(
                context,
                503,
                "ERR_STORAGE_UNAVAILABLE",
                "Chưa lưu được đăng ký thiết bị. Hãy thử lại.",
                true);
        }
        catch (TimeoutException)
        {
            return ApiError(
                context,
                503,
                "ERR_STORAGE_UNAVAILABLE",
                "Chưa xác nhận đăng ký thiết bị. Hãy thử lại.",
                true);
        }
    });

app.MapDelete(
    "/api/v1/notifications/devices/{deviceId:guid}",
    async Task<IResult> (
        Guid deviceId,
        DeviceRegistrationRepository repository,
        HttpContext context) =>
    {
        if (deviceId == Guid.Empty)
        {
            return ApiError(
                context,
                400,
                "ERR_VALIDATION",
                "DeviceId không hợp lệ.",
                false);
        }

        var uid = context.User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(uid))
        {
            return ApiError(
                context,
                401,
                "ERR_UNAUTHORIZED",
                "Cần đăng nhập.",
                false);
        }

        try
        {
            await repository.DeleteAsync(
                projectId,
                uid,
                deviceId,
                context.RequestAborted);

            // Không tiết lộ thiết bị tồn tại hay thuộc người khác.
            return Results.NoContent();
        }
        catch (NpgsqlException)
        {
            return ApiError(
                context,
                503,
                "ERR_STORAGE_UNAVAILABLE",
                "Chưa hủy được đăng ký thiết bị. Hãy thử lại.",
                true);
        }
        catch (TimeoutException)
        {
            return ApiError(
                context,
                503,
                "ERR_STORAGE_UNAVAILABLE",
                "Chưa xác nhận hủy đăng ký thiết bị. Hãy thử lại.",
                true);
        }
    });

app.MapGet(
    "/api/v1/notifications/inbox",
    async Task<IResult> (
        int? limit,
        string? cursor,
        bool? unreadOnly,
        NotificationInboxRepository repository,
        IAccountResolver accountResolver,
        HttpContext context) =>
    {
        var uid = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(uid))
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Cần đăng nhập để sử dụng thông báo.", false);
        }

        var accountId = await accountResolver.ResolveAccountIdAsync(uid, context.RequestAborted);
        if (accountId is null || accountId == Guid.Empty)
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Không thể xác định tài khoản người dùng.", false);
        }

        try
        {
            var response = await repository.GetInboxAsync(
                accountId.Value,
                limit ?? 20,
                cursor,
                unreadOnly ?? false,
                context.RequestAborted);

            await context.RequestServices.GetRequiredService<IAuditWriter>().AppendAsync(AuditEvent.Create(
                AuditSource.Notification, accountId.Value, AuditAction.NotificationRead, AuditResource.Account,
                accountId.Value.ToString("D"), context.Items["CorrelationId"] as string,
                outcome: AuditOutcome.Authorized), context.RequestAborted);
            return Results.Ok(response);
        }
        catch (NpgsqlException)
        {
            return ApiError(context, 503, "ERR_STORAGE_UNAVAILABLE", "Dịch vụ thông báo tạm thời không khả dụng.", true);
        }
    });

app.MapGet(
    "/api/v1/notifications/inbox/unread-count",
    async Task<IResult> (
        NotificationInboxRepository repository,
        IAccountResolver accountResolver,
        HttpContext context) =>
    {
        var uid = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(uid))
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Cần đăng nhập để sử dụng thông báo.", false);
        }

        var accountId = await accountResolver.ResolveAccountIdAsync(uid, context.RequestAborted);
        if (accountId is null || accountId == Guid.Empty)
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Không thể xác định tài khoản người dùng.", false);
        }

        try
        {
            var count = await repository.GetUnreadCountAsync(accountId.Value, context.RequestAborted);
            return Results.Ok(new UnreadCountResponse(count));
        }
        catch (NpgsqlException)
        {
            return ApiError(context, 503, "ERR_STORAGE_UNAVAILABLE", "Dịch vụ thông báo tạm thời không khả dụng.", true);
        }
    });

app.MapPost(
    "/api/v1/notifications/inbox/{notificationId:guid}/read",
    async Task<IResult> (
        Guid notificationId,
        NotificationInboxRepository repository,
        IAccountResolver accountResolver,
        HttpContext context) =>
    {
        if (notificationId == Guid.Empty)
        {
            return ApiError(context, 400, "ERR_VALIDATION", "NotificationId không hợp lệ.", false);
        }

        var uid = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(uid))
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Cần đăng nhập để sử dụng thông báo.", false);
        }

        var accountId = await accountResolver.ResolveAccountIdAsync(uid, context.RequestAborted);
        if (accountId is null || accountId == Guid.Empty)
        {
            return ApiError(context, 401, "ERR_UNAUTHORIZED", "Không thể xác định tài khoản người dùng.", false);
        }

        try
        {
            var outcome = await repository.MarkAsReadAsync(notificationId, accountId.Value, context.RequestAborted);
            if (outcome == MarkReadOutcome.NotFound || outcome == MarkReadOutcome.Forbidden)
            {
                return ApiError(context, 404, "ERR_NOT_FOUND", "Không tìm thấy thông báo.", false);
            }

            return Results.NoContent();
        }
        catch (NpgsqlException)
        {
            return ApiError(context, 503, "ERR_STORAGE_UNAVAILABLE", "Dịch vụ thông báo tạm thời không khả dụng.", true);
        }
    });

app.UseRateLimiter();
app.MapNotificationTestPush();
app.MapConsultationEndpoints();
app.MapHub<ConsultationHub>("/hubs/consultations");

app.MapPost("/internal/v1/notification/privacy/export", async Task<IResult> (
    NotificationPrivacyCommandRequest request, HttpContext context,
    NotificationServiceTokenValidator tokens, INotificationPrivacyService privacyService, CancellationToken ct) =>
{
    var auth = await tokens.ValidateAsync(context.Request, "notification:privacy", "profile-api", ct);
    if (!auth.Succeeded) return ApiError(context, auth.StatusCode, auth.Code, auth.Message, auth.StatusCode == 503);
    if (request.AccountId == Guid.Empty || request.RequestId == Guid.Empty)
        return ApiError(context, 400, "ERR_VALIDATION", "Valid accountId and requestId are required.", false);
    return Results.Ok(await privacyService.ExportAsync(request.AccountId, request.RequestId, ct));
});

app.MapPost("/internal/v1/notification/privacy/erase", async Task<IResult> (
    NotificationPrivacyCommandRequest request, HttpContext context,
    NotificationServiceTokenValidator tokens, INotificationPrivacyService privacyService, CancellationToken ct) =>
{
    var auth = await tokens.ValidateAsync(context.Request, "notification:privacy", "profile-api", ct);
    if (!auth.Succeeded) return ApiError(context, auth.StatusCode, auth.Code, auth.Message, auth.StatusCode == 503);
    if (request.AccountId == Guid.Empty || request.RequestId == Guid.Empty)
        return ApiError(context, 400, "ERR_VALIDATION", "Valid accountId and requestId are required.", false);
    return Results.Ok(await privacyService.EraseAsync(request.AccountId, request.RequestId, ct));
});

app.Run();
return 0;

static async Task<int> RunNotificationPrivacyReconcileAsync(IConfiguration configuration, string[] args)
{
    var db = NotificationDatabaseConfiguration.Build(configuration);
    if (db.Username != "aura_notification_app")
        throw new InvalidOperationException("Notification privacy reconcile must connect as aura_notification_app.");

    var identityBaseUrl = configuration["Services:Identity:BaseUrl"];
    if (!Uri.TryCreate(identityBaseUrl, UriKind.Absolute, out var identityUri))
        throw new InvalidOperationException("Missing required configuration: Services:Identity:BaseUrl");

    var services = new ServiceCollection();
    services.AddSingleton<IConfiguration>(configuration);
    services.AddHttpClient("IdentityAuthority", client =>
    {
        client.BaseAddress = identityUri;
        client.Timeout = TimeSpan.FromSeconds(5);
    }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
    services.AddSingleton<NotificationAuthorityClient>();
    services.AddSingleton<IAccountResolver, AccountResolver>();

    await using var provider = services.BuildServiceProvider();
    await using var dataSource = NpgsqlDataSource.Create(db.ConnectionString);
    var resolver = provider.GetRequiredService<IAccountResolver>();
    var privacyService = new NotificationPrivacyService(dataSource, resolver);

    var result = await privacyService.ReconcilePendingTokenDeletionsAsync(CancellationToken.None);
    Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));

    var requireZero = args.Contains("--require-zero-pending", StringComparer.Ordinal);
    return requireZero && result.PendingAccounts > 0 ? 2 : 0;
}

string RequiredConfiguration(string name)
{
    var value = builder.Configuration[name];

    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException(
            $"Missing configuration: {name}");
    }

    return value;
}

static IResult ApiError(
    HttpContext context,
    int status,
    string code,
    string message,
    bool retryable)
{
    return Results.Json(new
    {
        error = new
        {
            code,
            message,
            correlationId = context.TraceIdentifier,
            retryable
        }
    }, statusCode: status);
}

public sealed record DeviceRegistrationRequest(
    Guid DeviceId,
    string? Token);
