# Profile resolver benchmark (SCRUM-400)

This is the existing live SlaBench moved into version control. It uses the production `AddAnalysisServiceClients` registration, including redirect rejection and dependency timeouts, to call `ProfileAccessClient` and `ServiceTokenProvider`, real Profile/Identity authority and PostgreSQL. It does not cache permission decisions. Run only inside an explicitly owned disposable Docker network.

The private input JSON contains `ServiceAuth.ClientId` (`analysis-api`), `ServiceAuth.ClientSecret`, `actor` and `patient`. Keep it outside Git and release attachments. The fixture must have a real positive authorization before measurement; a denial or dependency error aborts the run.

```powershell
dotnet publish tools/AURA.M1.ResolverBench/AURA.M1.ResolverBench.csproj -c Release -o <private-output>/bench
```

Mount the published directory at `/bench`, the input at `/run/input.json`, and the trusted public CA bundle at `/run/ca-bundle.pem`, all read-only. Set `SSL_CERT_FILE=/run/ca-bundle.pem`. Invoke `dotnet /bench/AURA.M1.ResolverBench.dll /run/input.json` in a pinned ASP.NET 10 runtime image attached to the owned network; the service names are `profile-api:8080` and `identity-api:8080`, both HTTPS. Never disable certificate checks.

Each invocation records one cold client call, excludes 500 warm-up calls, then records all 3,000 measured durations and p50/p95/p99/max. The five-minute deadline fails the run rather than dropping slow/error samples. The target is warm p95 strictly below 5 ms.

The historical Sprint 7 workload protocol first warms the server for at least 60 seconds using these same live-authority calls, then performs three predeclared invocations during the active AI batch. Save every invocation, aggregate all 9,000 samples, record cold separately, and retain failed/diagnostic attempts. Do not select the fastest run. Do not build, scan, restore data, change CPU placement or replace the AI process during the observation window. Pin source, images, model hashes, thread counts, pool sizes, memory limits and input bytes with the report. An idle resolver measurement is not an in-flight pipeline result.
