using AURA.Profile.Api;
using AURA.Profile.Api.Models;
using AURA.Profile.Api.Privacy;
using Npgsql;
using AURA.Common.Audit;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var postgresConnString = builder.Configuration.GetConnectionString("Postgres")
    ?? "Host=127.0.0.1;Port=5432;Database=aura_dev;Username=aura_profile_app;Password=aura_profile_pass;";

builder.Services.AddSingleton<NpgsqlDataSource>(_ => NpgsqlDataSource.Create(postgresConnString));
builder.Services.AddSingleton<IAccountAuthority, AccountAuthority>();
builder.Services.AddSingleton<IAnalysisBindingAuthority, AnalysisBindingAuthority>();
builder.Services.AddSingleton<ProfileRepository>();
builder.Services.AddSingleton<UserIdentityResolver>();

builder.Services.AddHttpClient("IdentityClient", (sp, client) =>
{
    var baseUrl = builder.Configuration["Services:Identity:BaseUrl"];
    if (string.IsNullOrWhiteSpace(baseUrl))
    {
        baseUrl = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"
            || File.Exists("/.dockerenv")
            ? "http://identity-api:8080"
            : "http://127.0.0.1:5004";
    }
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
.RedactLoggedHeaders(new[] { "Authorization", "X-User-Authorization" });

builder.Services.AddHttpClient("AnalysisClient", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Analysis:BaseUrl"] ??
        (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ? "http://analysis-api:8080" : "http://127.0.0.1:5001"));
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
.RedactLoggedHeaders(new[] { "Authorization" });

builder.Services.AddHttpClient("BillingClient", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Billing:BaseUrl"] ??
        (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ? "http://billing-api:8080" : "http://127.0.0.1:5002"));
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
.RedactLoggedHeaders(new[] { "Authorization" });

builder.Services.AddHttpClient("NotificationClient", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Notification:BaseUrl"] ??
        (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ? "http://notification-api:8080" : "http://127.0.0.1:5003"));
    client.Timeout = TimeSpan.FromSeconds(5);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
.RedactLoggedHeaders(new[] { "Authorization" });

builder.Services.AddSingleton<IPrivacyStore, PostgresPrivacyStore>();
builder.Services.AddSingleton<IPrivacyOwnerClient, HttpPrivacyOwnerClient>();
builder.Services.AddSingleton<PrivacyOrchestrator>();
builder.Services.AddHostedService<PrivacyRequestWorker>();

builder.Services.AddSingleton<ServiceTokenValidator>();

builder.Services.AddOwnerAudit(builder.Configuration, AuditSource.Profile);
var app = builder.Build();

// Validate provisioned service-auth material before health or business routes start.
_ = app.Services.GetRequiredService<ServiceTokenValidator>();

app.UseExceptionHandler(ProfileHttpErrors.Options());

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Correlation ID Middleware
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Length > 64)
    {
        correlationId = Guid.NewGuid().ToString("D");
    }
    context.Response.Headers["X-Correlation-Id"] = correlationId;
    context.Items["CorrelationId"] = correlationId;

    await next();
});

app.MapHealthChecks("/health");
app.MapAuditEndpoints();
app.MapAdminDecisionEndpoints();
app.MapPrivacyEndpoints();
app.MapCameraDelegation();
app.MapProfileCoreEndpoints();
app.MapProfilePatientEndpoints();
app.MapProfilePublicMembershipEndpoints();
app.Run();
