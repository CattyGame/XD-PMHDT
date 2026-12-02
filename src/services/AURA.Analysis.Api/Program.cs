using AURA.Analysis.Api;
using AURA.Analysis.Api.Http;
using AURA.Analysis.Api.Analytics;
using AURA.Analysis.Api.Feedback;
using AURA.Analysis.Api.Alerts;
using AURA.Analysis.Api.Exports;
using AURA.Analysis.Api.Outbox.Adapters;
using AURA.Analysis.Api.Privacy;
using AURA.Analysis.Api.Upload;
using Npgsql;
using QuestPDF.Infrastructure;
using StackExchange.Redis;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

if (args.Contains("--privacy-reconcile", StringComparer.Ordinal))
{
    return await RunPrivacyReconcileAsync(builder.Configuration, builder.Environment, args);
}

QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var analysisHttpEnabled = builder.Configuration.GetValue<bool>("Analysis:EnableHttpEndpoints");
if (analysisHttpEnabled) builder.Services.AddAnalysisRuntime(builder.Configuration, builder.Environment);

builder.Services.AddOutboxPublisher(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuraPrometheusMetrics();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks("/health");
app.MapAuraMetrics();
app.MapAnalysisReadiness(analysisHttpEnabled);

app.MapGet("/api/v1/platform/ping", () =>
    Results.Ok(new PlatformPingResponse(
        "AURA.Analysis.Api",
        "Template API is running",
        DateTimeOffset.UtcNow)))
    .WithName("PlatformPing")
    .WithTags("Platform")
    .Produces<PlatformPingResponse>(StatusCodes.Status200OK);

if (analysisHttpEnabled)
{
    app.MapAnalysisEndpoints();
    app.MapCampaignEndpoints();
    app.MapAnalyticsEndpoints();
    app.MapFeedbackEndpoints();
    app.MapAlertEndpoints();
    app.MapExportEndpoints();
}
app.Run();
return 0;

static async Task<int> RunPrivacyReconcileAsync(
    IConfiguration configuration,
    IHostEnvironment environment,
    string[] args)
{
    var raw = configuration.GetConnectionString("Postgres");
    if (string.IsNullOrWhiteSpace(raw))
        throw new InvalidOperationException("Analysis PostgreSQL configuration is required.");
    var db = new NpgsqlConnectionStringBuilder(raw);
    if (db.Username != "aura_analysis_app")
        throw new InvalidOperationException("Analysis privacy reconcile must connect as aura_analysis_app.");

    var storageOptions = configuration.GetSection(StorageOptions.SectionName).Get<StorageOptions>() ?? new StorageOptions();
    IPrivateFileStorage storage;
    if (string.Equals(configuration["Storage:Provider"], "Local", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(configuration["Storage:LocalRoot"]))
    {
        storage = new LocalPrivateFileStorage(configuration["Storage:LocalRoot"]!);
    }
    else
    {
        var blobOptions = configuration.GetSection(StorageOptions.SectionName).Get<BlobStorageOptions>()
            ?? throw new InvalidOperationException("Private Blob storage configuration is required.");
        storage = new AzureBlobPrivateFileStorage(blobOptions, environment.IsDevelopment());
    }

    IConnectionMultiplexer? redis = null;
    var redisConn = configuration.GetConnectionString("Redis");
    if (!string.IsNullOrWhiteSpace(redisConn))
    {
        var redisOptions = ConfigurationOptions.Parse(redisConn);
        redisOptions.Password = configuration["Redis:Password"] ?? redisOptions.Password;
        redis = await ConnectionMultiplexer.ConnectAsync(redisOptions);
    }

    try
    {
        await using var dataSource = NpgsqlDataSource.Create(db.ConnectionString);
        var service = new AnalysisPrivacyService(dataSource, storage, storageOptions, redis);
        var result = await service.ReconcilePendingAsync(CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));

        var requireZero = args.Contains("--require-zero-pending", StringComparer.Ordinal);
        if (requireZero && (result.PendingBlobs > 0 || (redis is not null && result.PendingCaches > 0)))
        {
            return 2;
        }
        return 0;
    }
    finally
    {
        if (redis is not null)
            await redis.DisposeAsync();
    }
}

public sealed record PlatformPingResponse(
    string Service,
    string Message,
    DateTimeOffset Timestamp);
