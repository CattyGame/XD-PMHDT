using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AURA.Analysis.Api.Analytics;
using AURA.Analysis.Api.Auth;
using AURA.Analysis.Api.Campaign;
using AURA.Analysis.Api.Exports;
using AURA.Analysis.Api.Http;
using AURA.Analysis.Api.Upload;
using AURA.Common.Audit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class W7M601MultiTenantAuditHttpTests
{
    private static readonly byte[] PngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    [Fact]
    public async Task TC_W7_M6_01_FiveClinic_History_Bytes_Reports_Export_Campaign_PositiveBeforeNegative()
    {
        await using var rig = await Rig.StartAsync();

        for (var i = 0; i < rig.Clinics.Length; i++)
        {
            var c = rig.Clinics[i];
            var other = rig.Clinics[(i + 1) % rig.Clinics.Length];

            // 1. History: positive before negative (doctor assigned to c, then cross-clinic & SYSTEM_ADMIN)
            using (var okHistory = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/patients/{c.PatientId:D}/history?clinicContextId={c.ClinicId:D}",
                c.DoctorToken))
            {
                Assert.Equal(HttpStatusCode.OK, okHistory.StatusCode);
                var json = await okHistory.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(c.PatientId.ToString("D"), json.GetProperty("patientId").GetString());
                Assert.Equal(1, json.GetProperty("items").GetArrayLength());
            }

            foreach (var deniedToken in new[] { other.DoctorToken, other.AdminToken })
            {
                using var deniedHistory = await rig.SendAsync(HttpMethod.Get,
                    $"/api/v1/analyses/patients/{c.PatientId:D}/history?clinicContextId={c.ClinicId:D}",
                    deniedToken);
                Assert.Equal(HttpStatusCode.NotFound, deniedHistory.StatusCode);
            }
            using (var sysAdminHistory = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/patients/{c.PatientId:D}/history?clinicContextId={c.ClinicId:D}",
                rig.SystemAdminToken))
            {
                Assert.Equal(HttpStatusCode.Forbidden, sysAdminHistory.StatusCode);
            }

            // 2. Bytes: positive before negative
            using (var okBytes = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/{c.AnalysisId:D}/files/{c.FileId:D}/content?clinicContextId={c.ClinicId:D}",
                c.DoctorToken))
            {
                Assert.Equal(HttpStatusCode.OK, okBytes.StatusCode);
                Assert.Equal(PngBytes, await okBytes.Content.ReadAsByteArrayAsync());
            }

            using (var deniedBytes = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/{c.AnalysisId:D}/files/{c.FileId:D}/content?clinicContextId={c.ClinicId:D}",
                other.DoctorToken))
            {
                Assert.Equal(HttpStatusCode.NotFound, deniedBytes.StatusCode);
            }
            using (var sysAdminBytes = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/{c.AnalysisId:D}/files/{c.FileId:D}/content?clinicContextId={c.ClinicId:D}",
                rig.SystemAdminToken))
            {
                Assert.Equal(HttpStatusCode.Forbidden, sysAdminBytes.StatusCode);
            }

            // 3. Campaign list: positive before negative
            using (var okCampaigns = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/campaigns?clinicContextId={c.ClinicId:D}",
                c.AdminToken))
            {
                Assert.Equal(HttpStatusCode.OK, okCampaigns.StatusCode);
                var items = await okCampaigns.Content.ReadFromJsonAsync<JsonElement>();
                Assert.Equal(1, items.GetArrayLength());
                Assert.Equal(c.CampaignId.ToString("D"), items[0].GetProperty("id").GetString());
            }

            foreach (var deniedToken in new[] { other.AdminToken, rig.SystemAdminToken })
            {
                using var deniedCampaigns = await rig.SendAsync(HttpMethod.Get,
                    $"/api/v1/campaigns?clinicContextId={c.ClinicId:D}",
                    deniedToken);
                Assert.Equal(HttpStatusCode.Forbidden, deniedCampaigns.StatusCode);
            }

            // 4. Reports & Research Export (including report bytes): positive before negative
            string exportReportId;
            using (var okExport = await rig.SendAsync(HttpMethod.Post,
                "/api/v1/research/exports",
                c.AdminToken,
                new { clinicContextId = c.ClinicId, purpose = $"W7 Clinic {i + 1} audit", format = "CSV", includeMasks = false },
                idempotencyKey: $"export-{i}-{Guid.NewGuid():N}"))
            {
                Assert.Equal(HttpStatusCode.Accepted, okExport.StatusCode);
                var payload = await okExport.Content.ReadFromJsonAsync<JsonElement>();
                exportReportId = payload.GetProperty("reportId").GetString()!;
            }

            using (var okReportBytes = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/reports/{exportReportId}/content?clinicContextId={c.ClinicId:D}",
                c.AdminToken))
            {
                Assert.Equal(HttpStatusCode.OK, okReportBytes.StatusCode);
                var csv = await okReportBytes.Content.ReadAsStringAsync();
                Assert.Contains("caseCode", csv);
                Assert.DoesNotContain(c.PatientId.ToString("D"), csv);
            }

            foreach (var deniedToken in new[] { other.AdminToken, rig.SystemAdminToken })
            {
                using var deniedReportBytes = await rig.SendAsync(HttpMethod.Get,
                    $"/api/v1/reports/{exportReportId}/content?clinicContextId={c.ClinicId:D}",
                    deniedToken);
                Assert.Equal(HttpStatusCode.Forbidden, deniedReportBytes.StatusCode);

                using var deniedExport = await rig.SendAsync(HttpMethod.Post,
                    "/api/v1/research/exports",
                    deniedToken,
                    new { clinicContextId = c.ClinicId, purpose = $"W7 Clinic {i + 1} denied", format = "CSV", includeMasks = false },
                    idempotencyKey: $"export-deny-{i}-{Guid.NewGuid():N}");
                Assert.Equal(HttpStatusCode.Forbidden, deniedExport.StatusCode);
            }
        }
    }

    [Fact]
    public async Task TC_W7_M6_01_HeaderSpoof_And_StaleToken_Deny_401_Or_Isolation()
    {
        await using var rig = await Rig.StartAsync();
        var c1 = rig.Clinics[0];
        var c2 = rig.Clinics[1];

        var spoofHeaders = new Dictionary<string, string>
        {
            ["X-Actor-ID"] = c2.AdminId.ToString("D"),
            ["X-User-Id"] = c2.AdminId.ToString("D"),
            ["X-Roles"] = "SYSTEM_ADMIN",
            ["X-Clinic-Context-Id"] = c2.ClinicId.ToString("D"),
            ["X-User-Authorization"] = $"Bearer {c2.AdminToken}"
        };

        // Missing or stale/revoked token with forged headers -> 401
        foreach (var badToken in new[] { null, "stale-revoked-token" })
        {
            using var hist = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/patients/{c1.PatientId:D}/history?clinicContextId={c1.ClinicId:D}",
                badToken, extraHeaders: spoofHeaders);
            Assert.Equal(HttpStatusCode.Unauthorized, hist.StatusCode);

            using var bytes = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/analyses/{c1.AnalysisId:D}/files/{c1.FileId:D}/content?clinicContextId={c1.ClinicId:D}",
                badToken, extraHeaders: spoofHeaders);
            Assert.Equal(HttpStatusCode.Unauthorized, bytes.StatusCode);

            using var camp = await rig.SendAsync(HttpMethod.Get,
                $"/api/v1/campaigns?clinicContextId={c1.ClinicId:D}",
                badToken, extraHeaders: spoofHeaders);
            Assert.Equal(HttpStatusCode.Unauthorized, camp.StatusCode);
        }

        // Valid Clinic 1 Doctor token with forged Clinic 2 Admin headers cannot access Clinic 2
        using var crossCamp = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/campaigns?clinicContextId={c2.ClinicId:D}",
            c1.DoctorToken, extraHeaders: spoofHeaders);
        Assert.Equal(HttpStatusCode.Forbidden, crossCamp.StatusCode);
    }

    [Fact]
    public async Task TC_W7_M6_01_ResolverFailure_Returns_503_FailClosed()
    {
        await using var rig = await Rig.StartAsync();
        var c1 = rig.Clinics[0];
        rig.ResolverDown = true;

        using var hist = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/analyses/patients/{c1.PatientId:D}/history?clinicContextId={c1.ClinicId:D}",
            c1.DoctorToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, hist.StatusCode);

        using var bytes = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/analyses/{c1.AnalysisId:D}/files/{c1.FileId:D}/content?clinicContextId={c1.ClinicId:D}",
            c1.DoctorToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, bytes.StatusCode);

        using var camp = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/campaigns?clinicContextId={c1.ClinicId:D}",
            c1.AdminToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, camp.StatusCode);

        using var exp = await rig.SendAsync(HttpMethod.Post,
            "/api/v1/research/exports",
            c1.AdminToken,
            new { clinicContextId = c1.ClinicId, purpose = "Outage test", format = "CSV", includeMasks = false },
            idempotencyKey: $"outage-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, exp.StatusCode);
    }

    [Fact]
    public async Task TC_W7_M6_01_RevokeAfterCommit_BlocksSubsequentRequestsImmediately()
    {
        await using var rig = await Rig.StartAsync();
        var c1 = rig.Clinics[0];

        // Positive control first
        using (var ok = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/analyses/patients/{c1.PatientId:D}/history?clinicContextId={c1.ClinicId:D}",
            c1.DoctorToken))
        {
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        }

        // Revoke doctor assignment immediately
        rig.RevokedDoctors.Add(c1.DoctorId);

        using (var revokedHistory = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/analyses/patients/{c1.PatientId:D}/history?clinicContextId={c1.ClinicId:D}",
            c1.DoctorToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, revokedHistory.StatusCode);
        }

        using (var revokedBytes = await rig.SendAsync(HttpMethod.Get,
            $"/api/v1/analyses/{c1.AnalysisId:D}/files/{c1.FileId:D}/content?clinicContextId={c1.ClinicId:D}",
            c1.DoctorToken))
        {
            Assert.Equal(HttpStatusCode.NotFound, revokedBytes.StatusCode);
        }
    }

    private sealed record ClinicFixture(
        int Index,
        Guid ClinicId,
        Guid TenantId,
        Guid AdminId,
        Guid DoctorId,
        Guid PatientId,
        Guid AnalysisId,
        Guid FileId,
        Guid CampaignId,
        string AdminToken,
        string DoctorToken);

    private sealed class Rig : IAsyncDisposable
    {
        public ClinicFixture[] Clinics { get; }
        public Guid SystemAdminId { get; } = Guid.NewGuid();
        public string SystemAdminToken => "token-system-admin";
        public bool ResolverDown { get; set; }
        public HashSet<Guid> RevokedDoctors { get; } = [];

        private readonly WebApplication _app;
        private readonly HttpClient _client;

        private Rig(WebApplication app, ClinicFixture[] clinics)
        {
            _app = app;
            _client = app.GetTestClient();
            Clinics = clinics;
        }

        public static async Task<Rig> StartAsync()
        {
            var clinics = Enumerable.Range(1, 5).Select(i => new ClinicFixture(
                i,
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                $"token-admin-{i}",
                $"token-doctor-{i}"
            )).ToArray();

            var rigState = new StateHolder();
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            builder.Logging.ClearProviders();

            var storage = new FakeStorage();
            foreach (var c in clinics)
            {
                await storage.PutAsync("aura-originals", $"clinic-{c.Index}/{c.FileId:D}.png",
                    new MemoryStream(PngBytes), "image/png", default);
            }

            var resolver = new MultiClinicAccessResolver(clinics, rigState);
            var campaignRepo = new InMemoryCampaigns(clinics);
            var exportRepo = new InMemoryExports(clinics);

            builder.Services.AddSingleton<IAnalysisUserIdentityResolver>(new MultiClinicIdentityResolver(clinics, rigState));
            builder.Services.AddSingleton<IPatientAccessResolver>(resolver);
            builder.Services.AddSingleton<IClinicAccessResolver>(resolver);
            builder.Services.AddSingleton<IAnalyticsAccessResolver>(resolver);
            builder.Services.AddSingleton<IPatientHistoryRepository>(new InMemoryHistory(clinics));
            builder.Services.AddSingleton(new PatientHistoryService(new InMemoryHistory(clinics), resolver));
            builder.Services.AddSingleton<IFileAccessRepository>(new InMemoryFiles(clinics));
            builder.Services.AddSingleton<IPrivateFileStorage>(storage);
            builder.Services.AddSingleton(new StorageOptions());
            builder.Services.AddSingleton<FileAccessService>();
            builder.Services.AddSingleton<ICampaignRepository>(campaignRepo);
            builder.Services.AddSingleton<IExportRepository>(exportRepo);
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<ExportService>();
            builder.Services.AddSingleton<IAuditWriter, NoopAuditWriter>();

            var app = builder.Build();
            app.MapAnalysisEndpoints();
            app.MapCampaignEndpoints();
            app.MapExportEndpoints();
            await app.StartAsync();

            var rig = new Rig(app, clinics);
            rigState.Bind(rig);
            return rig;
        }

        public async Task<HttpResponseMessage> SendAsync(
            HttpMethod method,
            string path,
            string? bearerToken,
            object? body = null,
            string? idempotencyKey = null,
            Dictionary<string, string>? extraHeaders = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Authorization = new("Bearer", bearerToken);
            }
            if (!string.IsNullOrEmpty(idempotencyKey))
            {
                request.Headers.Add("Idempotency-Key", idempotencyKey);
            }
            if (extraHeaders is not null)
            {
                foreach (var (k, v) in extraHeaders)
                {
                    request.Headers.TryAddWithoutValidation(k, v);
                }
            }
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }
            return await _client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            await _app.DisposeAsync();
        }

        private sealed class StateHolder
        {
            public Rig? Rig { get; private set; }
            public void Bind(Rig rig) => Rig = rig;
        }

        private sealed class MultiClinicIdentityResolver(ClinicFixture[] clinics, StateHolder state) : IAnalysisUserIdentityResolver
        {
            public Task<AnalysisUserContext> ResolveAsync(HttpRequest request, CancellationToken ct)
            {
                var auth = request.Headers.Authorization.ToString();
                if (string.IsNullOrWhiteSpace(auth) || !auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Yêu cầu cần xác thực danh tính hợp lệ.");

                var token = auth["Bearer ".Length..].Trim();
                if (token == "token-system-admin")
                    return Task.FromResult(new AnalysisUserContext(state.Rig!.SystemAdminId, ["SYSTEM_ADMIN"]));

                foreach (var c in clinics)
                {
                    if (token == c.AdminToken) return Task.FromResult(new AnalysisUserContext(c.AdminId, ["PATIENT"]));
                    if (token == c.DoctorToken) return Task.FromResult(new AnalysisUserContext(c.DoctorId, ["DOCTOR"]));
                }

                throw new UploadFailure(401, "ERR_UNAUTHORIZED", "Token không hợp lệ hoặc đã hết hạn.");
            }
        }

        private sealed class MultiClinicAccessResolver(ClinicFixture[] clinics, StateHolder state)
            : IPatientAccessResolver, IClinicAccessResolver, IAnalyticsAccessResolver
        {
            public Task<AccessDecision> ResolveAsync(PatientAccessRequest request, CancellationToken ct)
            {
                if (state.Rig!.ResolverDown) throw new HttpRequestException("profile resolver unavailable");
                var c = clinics.FirstOrDefault(x => x.ClinicId == request.ClinicId);
                if (c is null) return Task.FromResult(new AccessDecision(false, Guid.Empty, "", Guid.Empty, "", 1));

                var allowed = request.RequesterId == c.DoctorId
                    && request.PatientId == c.PatientId
                    && !state.Rig.RevokedDoctors.Contains(c.DoctorId);

                return Task.FromResult(allowed
                    ? new AccessDecision(true, c.TenantId, "CLINIC", c.ClinicId, $"CLINIC:{c.ClinicId:D}", 1)
                    : new AccessDecision(false, Guid.Empty, "", Guid.Empty, "", 1));
            }

            public Task<ClinicAccessDecision> ResolveAsync(ClinicAccessRequest request, CancellationToken ct)
            {
                if (state.Rig!.ResolverDown) throw new HttpRequestException("profile resolver unavailable");
                var c = clinics.FirstOrDefault(x => x.ClinicId == request.ClinicId);
                if (c is null) return Task.FromResult(new ClinicAccessDecision(false, Guid.Empty, null, "CLINIC_NOT_FOUND"));

                if (request.ActorAccountId == c.AdminId)
                    return Task.FromResult(new ClinicAccessDecision(true, c.TenantId, "CLINIC_ADMIN"));

                if (request.ActorAccountId == c.DoctorId && !state.Rig.RevokedDoctors.Contains(c.DoctorId)
                    && request.Action == "CAMPAIGN_READ")
                    return Task.FromResult(new ClinicAccessDecision(true, c.TenantId, "DOCTOR"));

                var reason = request.ActorAccountId == state.Rig.SystemAdminId ? "ADMIN_NO_PHI_WILDCARD" : "NOT_A_MEMBER";
                return Task.FromResult(new ClinicAccessDecision(false, Guid.Empty, null, reason));
            }

            public Task<AnalyticsAccessGrant> ResolveAsync(AnalyticsAccessRequest request, CancellationToken ct)
            {
                if (state.Rig!.ResolverDown) throw new HttpRequestException("profile resolver unavailable");
                var c = clinics.FirstOrDefault(x => x.ClinicId == request.ClinicId);
                if (c is null)
                    throw new UploadFailure(403, "ERR_FORBIDDEN", "CLINIC_NOT_FOUND");

                if (request.ActorId == c.AdminId)
                    return Task.FromResult(new AnalyticsAccessGrant(c.TenantId, c.ClinicId, null, [c.PatientId], 1, false));

                var reason = request.ActorId == state.Rig.SystemAdminId ? "ADMIN_NO_PHI_WILDCARD" : "NOT_A_MEMBER";
                throw new UploadFailure(403, "ERR_FORBIDDEN", reason);
            }
        }

        private sealed class InMemoryHistory(ClinicFixture[] clinics) : IPatientHistoryRepository
        {
            public Task<IReadOnlyList<PatientHistoryItem>> ListAsync(Guid tenantId, Guid clinicId, Guid patientId, int limit, Guid? beforeId, CancellationToken ct)
            {
                var rows = clinics
                    .Where(c => c.TenantId == tenantId && c.ClinicId == clinicId && c.PatientId == patientId)
                    .Select(c => new PatientHistoryItem(c.AnalysisId, Guid.NewGuid(), "COMPLETED", "PENDING", DateTime.UtcNow))
                    .Take(limit)
                    .ToArray();
                return Task.FromResult<IReadOnlyList<PatientHistoryItem>>(rows);
            }
        }

        private sealed class InMemoryFiles(ClinicFixture[] clinics) : IFileAccessRepository
        {
            public Task<StoredFileRecord?> FindAsync(Guid analysisId, Guid fileId, CancellationToken ct)
            {
                var c = clinics.FirstOrDefault(x => x.AnalysisId == analysisId && x.FileId == fileId);
                return Task.FromResult(c is null
                    ? null
                    : new StoredFileRecord(c.AnalysisId, c.FileId, c.TenantId, c.PatientId, c.ClinicId,
                        StoredFileKind.Original, $"clinic-{c.Index}/{c.FileId:D}.png"));
            }
        }

        private sealed class InMemoryCampaigns(ClinicFixture[] clinics) : ICampaignRepository
        {
            public Task<CampaignResponse> CreateCampaignAsync(Guid tenantId, CreateCampaignRequest request, CancellationToken ct) =>
                throw new NotSupportedException();

            public Task<IReadOnlyList<CampaignResponse>> GetCampaignsAsync(Guid tenantId, string? status, CancellationToken ct)
            {
                var items = clinics
                    .Where(c => c.TenantId == tenantId)
                    .Select(c => new CampaignResponse(c.CampaignId, c.TenantId, $"Campaign {c.Index}", null,
                        $"Location {c.Index}", c.DoctorId, 10, CampaignStatus.Planned,
                        DateTime.UtcNow, DateTime.UtcNow.AddDays(1), DateTime.UtcNow, DateTime.UtcNow))
                    .ToArray();
                return Task.FromResult<IReadOnlyList<CampaignResponse>>(items);
            }

            public Task<CampaignResponse> GetCampaignByIdAsync(Guid tenantId, Guid campaignId, CancellationToken ct) =>
                throw new NotSupportedException();

            public Task<CampaignResponse> UpdateCampaignStatusAsync(Guid tenantId, Guid campaignId, string newStatus, CancellationToken ct) =>
                throw new NotSupportedException();

            public Task LinkBatchAsync(Guid tenantId, Guid campaignId, Guid batchId, CancellationToken ct) =>
                throw new NotSupportedException();

            public Task<CampaignSummaryResponse> GetCampaignSummaryAsync(Guid tenantId, Guid campaignId, CancellationToken ct) =>
                throw new NotSupportedException();

            public Task<string> ExportCampaignReportCsvAsync(Guid tenantId, Guid campaignId, CancellationToken ct) =>
                throw new NotSupportedException();
        }

        private sealed class InMemoryExports(ClinicFixture[] clinics) : IExportRepository
        {
            private readonly ConcurrentDictionary<Guid, ExportSnapshot> _snapshots = new();

            public Task<ExportSnapshot?> FindByKeyAsync(Guid tenantId, Guid actorId, string kind, string key, CancellationToken ct) =>
                Task.FromResult<ExportSnapshot?>(null);

            public Task<ExportSnapshot?> FindByIdAsync(Guid id, CancellationToken ct) =>
                Task.FromResult(_snapshots.GetValueOrDefault(id));

            public Task<IReadOnlyList<Guid>> ReadCampaignPatientScopeAsync(Guid tenantId, Guid campaignId, CancellationToken ct) =>
                Task.FromResult<IReadOnlyList<Guid>>(clinics.Where(c => c.TenantId == tenantId && c.CampaignId == campaignId).Select(c => c.PatientId).ToArray());

            public Task<IReadOnlyList<ResearchSourceRow>> ReadResearchRowsAsync(Guid tenantId, Guid clinicId, Guid? campaignId, IReadOnlyCollection<Guid> patientIds, CancellationToken ct)
            {
                var rows = clinics
                    .Where(c => c.TenantId == tenantId && c.ClinicId == clinicId && patientIds.Contains(c.PatientId))
                    .Select(c => new ResearchSourceRow(c.PatientId, c.AnalysisId, "frangi-v1", "1", "0.5", 1, null, false, null))
                    .ToArray();
                return Task.FromResult<IReadOnlyList<ResearchSourceRow>>(rows);
            }

            public Task InsertAsync(ExportSnapshot snapshot, CancellationToken ct)
            {
                _snapshots[snapshot.Id] = snapshot;
                return Task.CompletedTask;
            }
        }

        private sealed class NoopAuditWriter : IAuditWriter
        {
            public Task AppendAsync(AuditEvent auditEvent, CancellationToken ct = default) => Task.CompletedTask;
        }
    }
}
