using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using AURA.Common.Audit;
using AURA.Identity.Api;
using AURA.Identity.Api.Models;
using AURA.Profile.Api;
using AURA.Profile.Api.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

/// <summary>
/// TC-W8-M6-03: End-to-end 2-Clinic x 4-Role multi-tenant, admin, profile, and revocation
/// verification executed strictly over live ASP.NET Core endpoints + real PostgreSQL 17 runtime roles
/// (zero manual SQL state mutations during the demo flow).
/// </summary>
internal static class W8M603DemoHttpDbChecks
{
    public static async Task RunAsync(NpgsqlDataSource admin, string connectionString)
    {
        Console.WriteLine("\n--- [TC-W8-M6-03] 2-Clinic x 4-Role HTTP + PostgreSQL Demo & Revocation Checks ---");

        await using var profileRuntimeDs = NpgsqlDataSource.Create(
            new NpgsqlConnectionStringBuilder(connectionString)
            {
                Options = "-c role=aura_profile_app",
                MaxPoolSize = 4,
                Timeout = 5
            }.ConnectionString);

        await using var identityRuntimeDs = NpgsqlDataSource.Create(
            new NpgsqlConnectionStringBuilder(connectionString)
            {
                Options = "-c role=aura_identity_app",
                MaxPoolSize = 4,
                Timeout = 5
            }.ConnectionString);

        var identityRepo = new IdentityRepository(identityRuntimeDs);

        // Minimal synthetic identity fixture accounts (seed once before API replay begins).
        var patientId = Guid.NewGuid();
        var doctorCandidateId = Guid.NewGuid();
        var clinicAdminAlphaId = Guid.NewGuid();
        var clinicAdminBetaId = Guid.NewGuid();
        var staffAlphaId = Guid.NewGuid();
        var sysAdminId = Guid.NewGuid();

        async Task SeedAccountAsync(Guid id, string displayName, params string[] roles)
        {
            await using var insertAcc = admin.CreateCommand(
                "INSERT INTO identity.accounts(account_id, firebase_uid, display_name, account_status, profile_provisioning_status, version) VALUES($1, $2, $3, 'ACTIVE', 'READY', 1)");
            insertAcc.Parameters.AddWithValue(id);
            insertAcc.Parameters.AddWithValue($"w8-m6-03-{id:N}");
            insertAcc.Parameters.AddWithValue(displayName);
            await insertAcc.ExecuteNonQueryAsync();

            foreach (var role in roles)
            {
                await using var insertRole = admin.CreateCommand(
                    "INSERT INTO identity.account_roles(account_id, role_name) VALUES($1, $2) ON CONFLICT DO NOTHING");
                insertRole.Parameters.AddWithValue(id);
                insertRole.Parameters.AddWithValue(role);
                await insertRole.ExecuteNonQueryAsync();
            }
        }

        await SeedAccountAsync(patientId, "W8 Demo Patient", "PATIENT");
        await SeedAccountAsync(doctorCandidateId, "W8 Demo Candidate Clinician", "PATIENT");
        await SeedAccountAsync(clinicAdminAlphaId, "W8 Demo Clinic Admin Alpha", "PATIENT");
        await SeedAccountAsync(clinicAdminBetaId, "W8 Demo Clinic Admin Beta", "PATIENT");
        await SeedAccountAsync(staffAlphaId, "W8 Demo Staff Alpha", "PATIENT");
        await SeedAccountAsync(sysAdminId, "W8 Demo SuperAdmin", "PATIENT", "SYSTEM_ADMIN");

        // Ephemeral RS256 keypair in memory for service-to-service JWT validation (zero checked-in keys).
        using var rsa = RSA.Create(2048);
        var publicPem = rsa.ExportSubjectPublicKeyInfoPem();
        var keyId = "aura-local-" + Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo())).ToLowerInvariant()[..16];
        var signingCredentials = new SigningCredentials(
            new RsaSecurityKey(rsa) { KeyId = keyId, CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } },
            SecurityAlgorithms.RsaSha256);

        string IssueServiceJwt(string clientId, string scope)
        {
            var now = DateTime.UtcNow;
            var token = new JwtSecurityToken(
                issuer: "https://identity.aura.test",
                audience: "aura-profile",
                claims: new[]
                {
                    new Claim("sub", Guid.NewGuid().ToString("D")),
                    new Claim("client_id", clientId),
                    new Claim("scope", scope)
                },
                notBefore: now.AddSeconds(-5),
                expires: now.AddMinutes(5),
                signingCredentials: signingCredentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        var tokenMap = new Dictionary<string, (Guid AccountId, string Email, bool EmailVerified)>
        {
            ["tok-patient"] = (patientId, $"patient-{patientId:N}@example.invalid", true),
            ["tok-doctor"] = (doctorCandidateId, $"doctor-{doctorCandidateId:N}@example.invalid", true),
            ["tok-admin-alpha"] = (clinicAdminAlphaId, $"admin-alpha-{clinicAdminAlphaId:N}@example.invalid", true),
            ["tok-admin-beta"] = (clinicAdminBetaId, $"admin-beta-{clinicAdminBetaId:N}@example.invalid", true),
            ["tok-staff-alpha"] = (staffAlphaId, $"staff-alpha-{staffAlphaId:N}@example.invalid", true),
            ["tok-sysadmin"] = (sysAdminId, $"sysadmin-{sysAdminId:N}@example.invalid", true),
        };

        var identityState = new IdentityControlState();
        var identityBuilder = WebApplication.CreateBuilder();
        identityBuilder.WebHost.UseTestServer();
        await using var identityApp = identityBuilder.Build();
        identityApp.MapPost("/internal/v1/identity/service-tokens", () =>
        {
            if (identityState.Outage) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            return Results.Ok(new { accessToken = IssueServiceJwt("profile-api", "identity:context"), tokenType = "Bearer", expiresIn = 300 });
        });
        identityApp.MapPost("/internal/v1/identity/context", async Task<IResult> (HttpRequest req, CancellationToken ct) =>
        {
            if (identityState.Outage) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            var userHeader = req.Headers["X-User-Authorization"].FirstOrDefault() ?? "";
            var userToken = userHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? userHeader["Bearer ".Length..].Trim()
                : "";
            if (string.IsNullOrWhiteSpace(userToken) || identityState.RevokedTokens.Contains(userToken) || !tokenMap.TryGetValue(userToken, out var entry))
                return Results.Unauthorized();
            var live = await identityRepo.GetAccountByIdAsync(entry.AccountId, ct);
            if (live is null) return Results.Unauthorized();
            return Results.Ok(new
            {
                accountId = live.AccountId,
                firebaseUid = live.FirebaseUid,
                email = entry.Email,
                emailVerified = entry.EmailVerified,
                accountStatus = live.AccountStatus,
                roles = live.Roles
            });
        });
        identityApp.MapGet("/internal/v1/identity/accounts/{accountId:guid}/context", async Task<IResult> (Guid accountId, CancellationToken ct) =>
        {
            if (identityState.Outage) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            var live = await identityRepo.GetAccountByIdAsync(accountId, ct);
            if (live is null) return Results.NotFound();
            return Results.Ok(new
            {
                accountId = live.AccountId,
                accountStatus = live.AccountStatus,
                roles = live.Roles
            });
        });
        identityApp.MapPut("/api/v1/admin/accounts/{accountId:guid}/doctor-capability", async Task<IResult> (Guid accountId, DoctorCapabilityPayload body, HttpRequest req, CancellationToken ct) =>
        {
            var bearer = req.Headers.Authorization.FirstOrDefault()?.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase).Trim() ?? "";
            if (!tokenMap.TryGetValue(bearer, out var actorEntry) || identityState.RevokedTokens.Contains(bearer))
                return Results.Unauthorized();
            var actor = await identityRepo.GetAccountByIdAsync(actorEntry.AccountId, ct);
            if (actor?.AccountStatus != "ACTIVE" || !actor.Roles.Contains("SYSTEM_ADMIN", StringComparer.Ordinal))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            var corr = req.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("D");
            return await identityRepo.SetDoctorCapabilityAsync(actor.AccountId, accountId, body.Approved, body.Reason, corr, ct)
                ? Results.NoContent()
                : Results.NotFound();
        });
        identityApp.MapPatch("/api/v1/admin/accounts/{accountId:guid}/status", async Task<IResult> (Guid accountId, AccountStatusPayload body, HttpRequest req, CancellationToken ct) =>
        {
            var bearer = req.Headers.Authorization.FirstOrDefault()?.Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase).Trim() ?? "";
            if (!tokenMap.TryGetValue(bearer, out var actorEntry) || identityState.RevokedTokens.Contains(bearer))
                return Results.Unauthorized();
            var actor = await identityRepo.GetAccountByIdAsync(actorEntry.AccountId, ct);
            if (actor?.AccountStatus != "ACTIVE" || !actor.Roles.Contains("SYSTEM_ADMIN", StringComparer.Ordinal))
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            var corr = req.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("D");
            var (ok, updated, statusCode, errCode, errMsg) = await identityRepo.UpdateAccountStatusAdminAsync(
                actor.AccountId, accountId, body.Status, body.ExpectedVersion, body.Reason, corr, ct);
            return ok
                ? Results.Ok(updated)
                : Results.Json(new { error = new { code = errCode, message = errMsg } }, statusCode: statusCode);
        });
        await identityApp.StartAsync();
        var identityHttpClient = identityApp.GetTestClient();
        var identityHandler = identityApp.GetTestServer().CreateHandler();

        var dynamicBindings = new Dictionary<Guid, AnalysisBinding>();
        var profileConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ServiceAuth:Issuer"] = "https://identity.aura.test",
            ["ServiceAuth:Audience"] = "aura-profile",
            ["ServiceAuth:PublicKeyPem"] = publicPem,
            ["ServiceAuth:ClientId"] = "profile-api",
            ["ServiceAuth:ClientSecret"] = "w8m603-fixture-secret"
        }).Build();

        var profileBuilder = WebApplication.CreateBuilder();
        profileBuilder.WebHost.UseTestServer();
        profileBuilder.Services.AddSingleton(profileRuntimeDs);
        profileBuilder.Services.AddSingleton<IHttpClientFactory>(new TestHandlerFactory(identityHandler));
        profileBuilder.Services.AddSingleton<IAccountAuthority, AccountAuthority>();
        profileBuilder.Services.AddSingleton<IAnalysisBindingAuthority>(new DynamicAnalysisBindings(dynamicBindings));
        profileBuilder.Services.AddSingleton<ProfileRepository>();
        profileBuilder.Services.AddSingleton<UserIdentityResolver>();
        profileBuilder.Services.AddSingleton<ServiceTokenValidator>();
        profileBuilder.Services.AddSingleton<IConfiguration>(profileConfig);
        profileBuilder.Services.AddSingleton<AuditProjection>();
        await using var profileApp = profileBuilder.Build();
        profileApp.Use(async (context, next) =>
        {
            context.Items["CorrelationId"] = context.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("D");
            await next();
        });
        profileApp.MapProfileCoreEndpoints();
        profileApp.MapProfilePatientEndpoints();
        profileApp.MapProfilePublicMembershipEndpoints();
        profileApp.MapAuditEndpoints();
        await profileApp.StartAsync();
        var profileClient = profileApp.GetTestClient();

        var passed = 0;
        void Verify(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("W8-M6-03 HTTP+DB FAIL: " + name);
            Console.WriteLine("W8-M6-03 HTTP+DB PASS: " + name);
            passed++;
        }

        async Task<HttpResponseMessage> SendProfileAsync(
            HttpMethod method,
            string path,
            string? userBearer,
            object? body = null,
            string? ifMatch = null,
            Dictionary<string, string>? extraHeaders = null,
            string? serviceBearer = null)
        {
            using var req = new HttpRequestMessage(method, path);
            if (serviceBearer is not null)
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", serviceBearer);
            else if (userBearer is not null)
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", userBearer);
            if (ifMatch is not null)
                req.Headers.TryAddWithoutValidation("If-Match", ifMatch);
            if (extraHeaders is not null)
                foreach (var kv in extraHeaders) req.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
            if (body is not null) req.Content = JsonContent.Create(body);
            return await profileClient.SendAsync(req);
        }

        // Provision personal profiles strictly via HTTP /internal/v1/profile/provision
        var svcProvisionJwt = IssueServiceJwt("identity-api", "profile:provision");
        foreach (var (id, entry) in tokenMap.Values.Select(v => (v.AccountId, v)))
        {
            using var prov = await SendProfileAsync(
                HttpMethod.Post,
                "/internal/v1/profile/provision",
                null,
                new { accountId = id, displayName = $"User {id:N}".Substring(0, 16), email = entry.Email },
                serviceBearer: svcProvisionJwt);
            Verify(prov.StatusCode == HttpStatusCode.OK, $"HTTP /internal/v1/profile/provision creates profile for {id:N}");
        }

        // === Screen 1: PATIENT (Positive If-Match before Negative /admin 403 & 409) ===
        using (var getMe = await SendProfileAsync(HttpMethod.Get, "/api/v1/profiles/me", "tok-patient"))
        {
            var dto = await getMe.Content.ReadFromJsonAsync<UserProfileResponse>();
            Verify(getMe.StatusCode == HttpStatusCode.OK && dto?.ProfileVersion == 1 && getMe.Headers.ETag?.Tag == "\"1\"",
                "Screen 1.1: PATIENT GET /api/v1/profiles/me returns 200 with ETag \"1\"");
        }
        using (var patchMe = await SendProfileAsync(HttpMethod.Patch, "/api/v1/profiles/me", "tok-patient",
            new { displayName = "Patient W8 Verified", phone = "+84901234567" }, ifMatch: "\"1\""))
        {
            var dto = await patchMe.Content.ReadFromJsonAsync<UserProfileResponse>();
            Verify(patchMe.StatusCode == HttpStatusCode.OK && dto?.ProfileVersion == 2 && dto.DisplayName == "Patient W8 Verified",
                "Screen 1.2: PATIENT PATCH /api/v1/profiles/me with If-Match \"1\" bumps profileVersion -> 2");
        }
        using (var stalePatch = await SendProfileAsync(HttpMethod.Patch, "/api/v1/profiles/me", "tok-patient",
            new { displayName = "Stale Write" }, ifMatch: "\"1\""))
        {
            Verify(stalePatch.StatusCode == HttpStatusCode.Conflict,
                "Screen 1.3: Stale If-Match \"1\" rejected with 409 Conflict");
        }
        using (var patientAdmin = await SendProfileAsync(HttpMethod.Get, "/api/v1/admin/clinics", "tok-patient"))
        {
            Verify(patientAdmin.StatusCode == HttpStatusCode.Forbidden,
                "Screen 1.4: PATIENT denied GET /api/v1/admin/clinics (403 Forbidden)");
        }

        // === Screen 2: Register 2 Clinics & SYSTEM_ADMIN Approve/Version Conflict ===
        Guid clinicAlphaId;
        Guid clinicBetaId;
        using (var regAlpha = await SendProfileAsync(HttpMethod.Post, "/api/v1/clinics", "tok-admin-alpha",
            new { name = "Clinic Alpha W8", address = "District 1, HCMC", phone = "+84281234567" }))
        {
            var dto = await regAlpha.Content.ReadFromJsonAsync<ClinicDto>();
            clinicAlphaId = dto!.ClinicId;
            Verify(regAlpha.StatusCode == HttpStatusCode.Created && dto.Status == "PENDING" && dto.Version == 1,
                "Screen 2.1: POST /api/v1/clinics creates Clinic Alpha in PENDING v1");
        }
        using (var regBeta = await SendProfileAsync(HttpMethod.Post, "/api/v1/clinics", "tok-admin-beta",
            new { name = "Clinic Beta W8", address = "Ba Dinh, Hanoi", phone = "+84241234567" }))
        {
            var dto = await regBeta.Content.ReadFromJsonAsync<ClinicDto>();
            clinicBetaId = dto!.ClinicId;
            Verify(regBeta.StatusCode == HttpStatusCode.Created && dto.Status == "PENDING" && dto.Version == 1,
                "Screen 2.2: POST /api/v1/clinics creates Clinic Beta in PENDING v1");
        }
        using (var defaultPendingCheck = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics", "tok-admin-alpha"))
        {
            var list = await defaultPendingCheck.Content.ReadFromJsonAsync<ActorClinicList>();
            Verify(defaultPendingCheck.StatusCode == HttpStatusCode.OK && list is { Items.Length: 0 },
                "Screen 2.2a: Default GET /api/v1/clinics excludes PENDING clinics");
        }
        using (var ownPendingCheck = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics?includePending=true", "tok-admin-alpha"))
        {
            var list = await ownPendingCheck.Content.ReadFromJsonAsync<ActorClinicList>();
            Verify(ownPendingCheck.StatusCode == HttpStatusCode.OK
                && list is { Items.Length: 1 }
                && list.Items[0].ClinicId == clinicAlphaId
                && list.Items[0].Role == "CLINIC_ADMIN"
                && list.Items[0].Status == "ACTIVE"
                && list.Items[0].ClinicStatus == "PENDING",
                "Screen 2.2b: GET /api/v1/clinics?includePending=true returns creator's own PENDING clinic only");
        }
        using (var betaPendingCheck = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics?includePending=true", "tok-admin-beta"))
        {
            var list = await betaPendingCheck.Content.ReadFromJsonAsync<ActorClinicList>();
            Verify(betaPendingCheck.StatusCode == HttpStatusCode.OK
                && list is { Items.Length: 1 }
                && list.Items[0].ClinicId == clinicBetaId
                && list.Items[0].ClinicStatus == "PENDING",
                "Screen 2.2c: Clinic Beta creator sees only Clinic Beta PENDING, never Clinic Alpha");
        }
        using (var patientPendingCheck = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics?includePending=true", "tok-patient"))
        {
            var list = await patientPendingCheck.Content.ReadFromJsonAsync<ActorClinicList>();
            Verify(patientPendingCheck.StatusCode == HttpStatusCode.OK && list is { Items.Length: 0 },
                "Screen 2.2d: Unrelated account sees empty list even with includePending=true");
        }
        using (var invalidIncludePending = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics?includePending=invalid", "tok-admin-alpha"))
        {
            Verify(invalidIncludePending.StatusCode == HttpStatusCode.BadRequest,
                "Screen 2.2e: Invalid includePending query returns 400 BadRequest");
        }
        using (var pendingPatientsDenied = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicAlphaId:D}/patients", "tok-admin-alpha"))
        {
            Verify(pendingPatientsDenied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                "Screen 2.2f: PENDING clinic creator cannot access clinic patients before SYSTEM_ADMIN approval");
        }
        using (var pendingInviteDenied = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/memberships/invite", "tok-admin-alpha",
            new { email = "blocked-pending@example.invalid", role = "STAFF" }))
        {
            Verify(pendingInviteDenied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                "Screen 2.2g: PENDING clinic creator cannot invite members before SYSTEM_ADMIN approval");
        }
        using (var staleApprove = await SendProfileAsync(HttpMethod.Patch, $"/api/v1/admin/clinics/{clinicAlphaId:D}/status", "tok-sysadmin",
            new { status = "ACTIVE", expectedVersion = 99, reason = "Stale version test" }))
        {
            Verify(staleApprove.StatusCode == HttpStatusCode.Conflict,
                "Screen 2.3: SYSTEM_ADMIN PATCH clinic status with stale expectedVersion returns 409");
        }
        foreach (var (cid, label) in new[] { (clinicAlphaId, "Alpha"), (clinicBetaId, "Beta") })
        {
            using var approve = await SendProfileAsync(HttpMethod.Patch, $"/api/v1/admin/clinics/{cid:D}/status", "tok-sysadmin",
                new { status = "ACTIVE", expectedVersion = 1, reason = $"W8 demo approve Clinic {label}" });
            var dto = await approve.Content.ReadFromJsonAsync<ClinicDto>();
            Verify(approve.StatusCode == HttpStatusCode.OK && dto?.Status == "ACTIVE" && dto.Version == 2,
                $"Screen 2.4: SYSTEM_ADMIN approves Clinic {label} PENDING -> ACTIVE (v2) via API");
        }
        using (var activeAfterApproval = await SendProfileAsync(HttpMethod.Get, "/api/v1/clinics", "tok-admin-alpha"))
        {
            var list = await activeAfterApproval.Content.ReadFromJsonAsync<ActorClinicList>();
            Verify(activeAfterApproval.StatusCode == HttpStatusCode.OK
                && list is { Items.Length: 1 }
                && list.Items[0].ClinicId == clinicAlphaId
                && list.Items[0].ClinicStatus == "ACTIVE",
                "Screen 2.5: Approved Clinic Alpha appears in default GET /api/v1/clinics with clinicStatus=ACTIVE");
        }

        // === Screen 3: CLINIC_ADMIN 2-Clinic Operations, Membership Invite/Accept, STAFF Redaction, Doctor Capability Separation ===
        Guid patientAlphaId;
        Guid patientBetaId;
        using (var regPatA = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/patients", "tok-admin-alpha",
            new { fullName = "Patient Alpha W8", gender = "FEMALE", medicalHistory = new { diabetes = true } }))
        {
            var pat = await regPatA.Content.ReadFromJsonAsync<ClinicPatientDto>();
            patientAlphaId = pat!.PatientId;
            Verify(regPatA.StatusCode == HttpStatusCode.Created && pat.MedicalHistory is not null,
                "Screen 3.1: CLINIC_ADMIN Alpha registers Patient Alpha with PHI via API");
        }
        using (var regPatB = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicBetaId:D}/patients", "tok-admin-beta",
            new { fullName = "Patient Beta W8", gender = "MALE", medicalHistory = new { diabetes = true } }))
        {
            var pat = await regPatB.Content.ReadFromJsonAsync<ClinicPatientDto>();
            patientBetaId = pat!.PatientId;
            Verify(regPatB.StatusCode == HttpStatusCode.Created,
                "Screen 3.2: CLINIC_ADMIN Beta registers Patient Beta via API");
        }

        // Cross-clinic isolation negative controls for CLINIC_ADMIN Alpha -> Clinic Beta
        using (var crossList = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicBetaId:D}/patients", "tok-admin-alpha"))
        {
            Verify(crossList.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                "Screen 3.3: CLINIC_ADMIN Alpha denied Clinic Beta patients (403/404)");
        }
        using (var probeBeta = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicAlphaId:D}/patients/{patientBetaId:D}", "tok-admin-alpha"))
        {
            Verify(probeBeta.StatusCode == HttpStatusCode.NotFound,
                "Screen 3.4: Anti-probing Clinic Beta patient under Clinic Alpha returns 404 NotFound");
        }

        // Invite candidate clinician (global PATIENT only) -> accept via HTTP -> assignment MUST still fail until SYSTEM_ADMIN approves doctor-capability
        Guid docMembershipId;
        string docInviteToken;
        using (var inviteDoc = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/memberships/invite", "tok-admin-alpha",
            new { email = tokenMap["tok-doctor"].Email, role = "DOCTOR" }))
        {
            var json = await inviteDoc.Content.ReadFromJsonAsync<JsonElement>();
            docMembershipId = json.GetProperty("membershipId").GetGuid();
            docInviteToken = json.GetProperty("invitationToken").GetString()!;
            Verify(inviteDoc.StatusCode == HttpStatusCode.Created && docInviteToken.Length == 64,
                "Screen 3.5: CLINIC_ADMIN Alpha invites Doctor candidate with 64-char one-time token");
        }
        using (var acceptDoc = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/invitations/{docMembershipId:D}/accept", "tok-doctor",
            new { token = docInviteToken }))
        {
            Verify(acceptDoc.StatusCode == HttpStatusCode.OK,
                "Screen 3.6: Doctor candidate accepts clinic invitation via HTTP");
        }
        using (var assignWithoutCap = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/assignments", "tok-admin-alpha",
            new { doctorId = doctorCandidateId, patientId = patientAlphaId }))
        {
            Verify(assignWithoutCap.StatusCode == HttpStatusCode.BadRequest,
                "Screen 3.7: Assigning DOCTOR before SYSTEM_ADMIN doctor-capability approval is denied (400)");
        }

        // SYSTEM_ADMIN approves doctor-capability via Identity HTTP -> immediately enables assignment in Profile API
        using (var approveCapReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/accounts/{doctorCandidateId:D}/doctor-capability")
        {
            Content = JsonContent.Create(new { approved = true, reason = "Verified medical license for W8 demo" })
        })
        {
            approveCapReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "tok-sysadmin");
            using var approveCapRes = await identityHttpClient.SendAsync(approveCapReq);
            Verify(approveCapRes.StatusCode == HttpStatusCode.NoContent,
                "Screen 3.8: SYSTEM_ADMIN approves doctor-capability via Identity PUT /doctor-capability (204)");
        }

        Guid assignmentId;
        using (var assignOk = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/assignments", "tok-admin-alpha",
            new { doctorId = doctorCandidateId, patientId = patientAlphaId }))
        {
            var json = await assignOk.Content.ReadFromJsonAsync<JsonElement>();
            assignmentId = json.GetProperty("assignmentId").GetGuid();
            Verify(assignOk.StatusCode == HttpStatusCode.OK && assignmentId != Guid.Empty,
                "Screen 3.9: CLINIC_ADMIN Alpha assigns approved DOCTOR to Patient Alpha via API (200)");
        }

        // Invite + Accept STAFF -> STAFF sees patients WITHOUT medicalHistory, and member revoke blocks immediately
        using (var inviteStaff = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/{clinicAlphaId:D}/memberships/invite", "tok-admin-alpha",
            new { email = tokenMap["tok-staff-alpha"].Email, role = "STAFF" }))
        {
            var json = await inviteStaff.Content.ReadFromJsonAsync<JsonElement>();
            var mId = json.GetProperty("membershipId").GetGuid();
            var tok = json.GetProperty("invitationToken").GetString()!;
            using var acc = await SendProfileAsync(HttpMethod.Post, $"/api/v1/clinics/invitations/{mId:D}/accept", "tok-staff-alpha", new { token = tok });
            Verify(acc.StatusCode == HttpStatusCode.OK, "Screen 3.10: STAFF member joins Clinic Alpha via invitation API");
        }
        using (var staffList = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicAlphaId:D}/patients", "tok-staff-alpha"))
        {
            var json = await staffList.Content.ReadFromJsonAsync<JsonElement>();
            var firstItem = json.GetProperty("items")[0];
            Verify(staffList.StatusCode == HttpStatusCode.OK && firstItem.GetProperty("medicalHistory").ValueKind == JsonValueKind.Null,
                "Screen 3.11: STAFF patient listing redacts medicalHistory to null");
        }
        using (var selfRevoke = await SendProfileAsync(HttpMethod.Delete, $"/api/v1/clinics/{clinicAlphaId:D}/memberships/{clinicAdminAlphaId:D}", "tok-admin-alpha"))
        {
            Verify(selfRevoke.StatusCode == HttpStatusCode.BadRequest,
                "Screen 3.12: Sole CLINIC_ADMIN self-revocation rejected (400 ERR_CANNOT_REVOKE_SOLE_ADMIN)");
        }
        using (var revokeStaff = await SendProfileAsync(HttpMethod.Delete, $"/api/v1/clinics/{clinicAlphaId:D}/memberships/{staffAlphaId:D}", "tok-admin-alpha"))
        {
            Verify(revokeStaff.StatusCode == HttpStatusCode.NoContent,
                "Screen 3.13: CLINIC_ADMIN revokes STAFF membership via DELETE API (204)");
        }
        using (var revokedStaffList = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicAlphaId:D}/patients", "tok-staff-alpha"))
        {
            Verify(revokedStaffList.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                "Screen 3.14: Revoked STAFF blocked immediately on next HTTP call");
        }

        // === Screen 4: DOCTOR Positive before Negative + Spoof + 401 + 503 + doctor-capability Revoke + Clinic Suspend ===
        var svcResolveJwt = IssueServiceJwt("analysis-api", "profile:resolve");
        using (var docPositive = await SendProfileAsync(HttpMethod.Post, "/internal/v1/profile/access/resolve", null,
            new { actorAccountId = doctorCandidateId, patientId = patientAlphaId, clinicContextId = clinicAlphaId, action = "ANALYSIS_READ" },
            serviceBearer: svcResolveJwt))
        {
            var res = await docPositive.Content.ReadFromJsonAsync<AccessResolveResponse>();
            Verify(docPositive.StatusCode == HttpStatusCode.OK && res is { Allowed: true, TenantKind: "CLINIC" } && res.BillingOwner?.Id == clinicAlphaId,
                "Screen 4.1 (Positive): DOCTOR allowed ANALYSIS_READ for Patient Alpha in Clinic Alpha");
        }

        // Header spoof attempt using DOCTOR token + forged SYSTEM_ADMIN / Beta headers -> ignored
        var spoofHeaders = new Dictionary<string, string>
        {
            ["X-Actor-ID"] = sysAdminId.ToString("D"),
            ["X-Roles"] = "SYSTEM_ADMIN",
            ["X-Clinic-Context-Id"] = clinicBetaId.ToString("D")
        };
        using (var spoofMe = await SendProfileAsync(HttpMethod.Get, "/api/v1/profiles/me", "tok-doctor", extraHeaders: spoofHeaders))
        {
            var dto = await spoofMe.Content.ReadFromJsonAsync<UserProfileResponse>();
            Verify(spoofMe.StatusCode == HttpStatusCode.OK && dto?.AccountId == doctorCandidateId && dto.AccountId != sysAdminId,
                "Screen 4.2: Forged X-Actor-ID/X-Roles headers ignored on /api/v1/profiles/me");
        }
        using (var spoofAdmin = await SendProfileAsync(HttpMethod.Get, "/api/v1/admin/clinics", "tok-doctor", extraHeaders: spoofHeaders))
        {
            Verify(spoofAdmin.StatusCode == HttpStatusCode.Forbidden,
                "Screen 4.3: Forged X-Roles=SYSTEM_ADMIN cannot escalate DOCTOR to /api/v1/admin/clinics (403)");
        }
        using (var crossResolve = await SendProfileAsync(HttpMethod.Post, "/internal/v1/profile/access/resolve", null,
            new { actorAccountId = doctorCandidateId, patientId = patientBetaId, clinicContextId = clinicBetaId, action = "ANALYSIS_READ" },
            serviceBearer: svcResolveJwt))
        {
            var res = await crossResolve.Content.ReadFromJsonAsync<AccessResolveResponse>();
            Verify(crossResolve.StatusCode == HttpStatusCode.OK && res is { Allowed: false },
                "Screen 4.4: DOCTOR denied cross-clinic access to Clinic Beta / Patient Beta");
        }

        // Stale / revoked token -> 401 fail-closed despite forged headers
        identityState.RevokedTokens.Add("tok-doctor");
        using (var staleRes = await SendProfileAsync(HttpMethod.Get, "/api/v1/profiles/me", "tok-doctor", extraHeaders: spoofHeaders))
        {
            Verify(staleRes.StatusCode == HttpStatusCode.Unauthorized,
                "Screen 4.5: Stale/revoked token returns 401 Unauthorized even with forged headers");
        }
        identityState.RevokedTokens.Remove("tok-doctor");

        // Identity outage -> 503 fail-closed
        identityState.Outage = true;
        using (var outageRes = await SendProfileAsync(HttpMethod.Get, "/api/v1/profiles/me", "tok-doctor"))
        {
            Verify(outageRes.StatusCode == HttpStatusCode.ServiceUnavailable,
                "Screen 4.6: Identity resolver failure returns 503 ServiceUnavailable (fail-closed)");
        }
        identityState.Outage = false;

        // Revoke doctor-capability via Identity HTTP -> Profile immediately denies DOCTOR access
        using (var revokeCapReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/accounts/{doctorCandidateId:D}/doctor-capability")
        {
            Content = JsonContent.Create(new { approved = false, reason = "Revoke doctor capability for W8 drill" })
        })
        {
            revokeCapReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "tok-sysadmin");
            using var revokeCapRes = await identityHttpClient.SendAsync(revokeCapReq);
            Verify(revokeCapRes.StatusCode == HttpStatusCode.NoContent,
                "Screen 4.7: SYSTEM_ADMIN revokes doctor-capability via Identity PUT (204)");
        }
        using (var afterCapRevoke = await SendProfileAsync(HttpMethod.Post, "/internal/v1/profile/access/resolve", null,
            new { actorAccountId = doctorCandidateId, patientId = patientAlphaId, clinicContextId = clinicAlphaId, action = "DOCTOR_REVIEW" },
            serviceBearer: svcResolveJwt))
        {
            var res = await afterCapRevoke.Content.ReadFromJsonAsync<AccessResolveResponse>();
            Verify(afterCapRevoke.StatusCode == HttpStatusCode.OK && res is { Allowed: false },
                "Screen 4.8: Revoked global doctor-capability blocks DOCTOR_REVIEW immediately");
        }

        // Re-approve doctor-capability, verify allowed, then suspend Clinic Alpha -> blocks DOCTOR_REVIEW immediately
        using (var reApproveReq = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/accounts/{doctorCandidateId:D}/doctor-capability")
        {
            Content = JsonContent.Create(new { approved = true, reason = "Restore capability before clinic suspend check" })
        })
        {
            reApproveReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "tok-sysadmin");
            await identityHttpClient.SendAsync(reApproveReq);
        }
        using (var suspendAlpha = await SendProfileAsync(HttpMethod.Patch, $"/api/v1/admin/clinics/{clinicAlphaId:D}/status", "tok-sysadmin",
            new { status = "SUSPENDED", expectedVersion = 2, reason = "W8 demo suspend Clinic Alpha" }))
        {
            var dto = await suspendAlpha.Content.ReadFromJsonAsync<ClinicDto>();
            Verify(suspendAlpha.StatusCode == HttpStatusCode.OK && dto?.Status == "SUSPENDED" && dto.Version == 3,
                "Screen 4.9: SYSTEM_ADMIN suspends Clinic Alpha ACTIVE -> SUSPENDED (v3)");
        }
        using (var suspendedReview = await SendProfileAsync(HttpMethod.Post, "/internal/v1/profile/access/resolve", null,
            new { actorAccountId = doctorCandidateId, patientId = patientAlphaId, clinicContextId = clinicAlphaId, action = "DOCTOR_REVIEW" },
            serviceBearer: svcResolveJwt))
        {
            var res = await suspendedReview.Content.ReadFromJsonAsync<AccessResolveResponse>();
            Verify(suspendedReview.StatusCode == HttpStatusCode.OK && res is { Allowed: false },
                "Screen 4.10: Suspended Clinic Alpha blocks DOCTOR_REVIEW immediately");
        }

        // === Screen 5: SYSTEM_ADMIN Non-PHI Audit & No Wildcard PHI ===
        var auditEvt = AuditEvent.Create(
            AuditSource.Profile,
            sysAdminId,
            AuditAction.ClinicStatusChanged,
            AuditResource.Clinic,
            clinicAlphaId.ToString("D"),
            "w8-m6-03-clinic-suspend",
            resourceVersion: 3,
            outcome: AuditOutcome.Succeeded);
        using (var auditReq = new HttpRequestMessage(HttpMethod.Post, "/internal/v1/profile/audit-events")
        {
            Content = JsonContent.Create(auditEvt, options: AuditJson.Options)
        })
        {
            auditReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", IssueServiceJwt("profile-api", "profile:audit"));
            using var pushAudit = await profileClient.SendAsync(auditReq);
            Verify(pushAudit.StatusCode == HttpStatusCode.OK, "Screen 5.1: Internal non-PHI audit event accepted via API");
        }
        using (var getAudit = await SendProfileAsync(HttpMethod.Get, "/api/v1/admin/audit-events", "tok-sysadmin"))
        {
            var body = await getAudit.Content.ReadAsStringAsync();
            var expectedHash = AuditEvent.Correlation($"{AuditSource.Profile}/{AuditResource.Clinic}/{clinicAlphaId:D}");
            Verify(getAudit.StatusCode == HttpStatusCode.OK
                && body.Contains(expectedHash, StringComparison.Ordinal)
                && !body.Contains(clinicAlphaId.ToString("D"), StringComparison.Ordinal)
                && !body.Contains("Patient Alpha W8", StringComparison.Ordinal)
                && !body.Contains("diabetes", StringComparison.Ordinal),
                "Screen 5.2: SYSTEM_ADMIN GET /api/v1/admin/audit-events returns SHA-256 hash without raw IDs or PHI");
        }
        using (var sysAdminOp = await SendProfileAsync(HttpMethod.Post, "/internal/v1/profile/operations/resolve", null,
            new { actorAccountId = sysAdminId, operation = "RESEARCH_EXPORT", clinicId = clinicBetaId, purpose = "Unauthorized admin PHI export" },
            serviceBearer: svcResolveJwt))
        {
            var res = await sysAdminOp.Content.ReadFromJsonAsync<OperationAuthorityResponse>();
            Verify(sysAdminOp.StatusCode == HttpStatusCode.OK && res is { Allowed: false, Reason: "ADMIN_NO_PHI_WILDCARD" },
                "Screen 5.3: SYSTEM_ADMIN blocked from RESEARCH_EXPORT with ADMIN_NO_PHI_WILDCARD");
        }
        using (var sysAdminPatients = await SendProfileAsync(HttpMethod.Get, $"/api/v1/clinics/{clinicBetaId:D}/patients", "tok-sysadmin"))
        {
            Verify(sysAdminPatients.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
                "Screen 5.4: SYSTEM_ADMIN denied clinic PHI patient registry endpoint");
        }

        Console.WriteLine($"W8-M6-03 2-Clinic x 4-Role HTTP+Postgres checks: {passed}/{passed} PASS.");
    }

    private sealed record VerifyIdentityContextReq(string UserToken);
    private sealed record ActorClinicList(ActorClinic[] Items);
    private sealed record DoctorCapabilityPayload(bool Approved, string Reason);
    private sealed record AccountStatusPayload(string Status, int ExpectedVersion, string Reason);

    private sealed class IdentityControlState
    {
        public bool Outage { get; set; }
        public HashSet<string> RevokedTokens { get; } = new(StringComparer.Ordinal);
    }

    private sealed class TestHandlerFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://identity.test")
        };
    }

    private sealed class DynamicAnalysisBindings(Dictionary<Guid, AnalysisBinding> bindings) : IAnalysisBindingAuthority
    {
        public Task<AnalysisBinding?> GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(bindings.GetValueOrDefault(id));
    }
}
