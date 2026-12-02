# Analysis, Worker and Report Architecture

**SCRUM:** [SCRUM-419](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-419)<br>
**Candidate documented:** `develop` at `c50988b1795310c1d00aedb01155fc199b53bc15`<br>
**Purpose:** Explain the implemented Analysis → Worker → Report behavior. This is a software architecture description, not clinical validation or a release certification.

## Scope and boundaries

The Analysis API accepts analysis work, persists PostgreSQL state and outbox rows, and serves authorized status/report endpoints. `Aura.Worker.Analysis` consumes job messages, obtains a fenced job lease, checks current Profile authority, calls the AI service, validates the response, and commits the terminal result with its event. RabbitMQ transports work/events; PostgreSQL is the durable source of truth; Redis batch progress is a rebuildable cache. Report PDFs/CSVs/ZIPs are stored in private Blob storage and referenced by PostgreSQL report snapshots.

The worker request in this candidate is `FUNDUS` / `retina_vessels`. Planned OpenAPI entries, fixtures, or research artifacts do not make an endpoint or model capability implemented. Binary DR probability is research output and is not an ICDR grade or a clinician decision.

## Main classes and ports

```mermaid
classDiagram
    class JobRunConsumer
    class JobProcessor
    class IJobRepository
    class JobRepository
    class IAnalysisRepository
    class AnalysisRepository
    class IAiHttpClient
    class IProfileResolveClient
    class IBlobStorageService
    class BlobStorageService
    class LeaseHeartbeat
    class OutboxPublisher
    class IOutboxStore
    class NpgsqlOutboxStore
    class IBrokerPublisher
    class RabbitMqBrokerPublisher
    class AnalysisEndpoints
    class AnalysisReportService
    class AnalysisQueryService
    class ReportSnapshotDigest
    class IPrivateFileStorage
    class MedicalReportPdfRenderer

    JobRunConsumer --> JobProcessor : invokes
    JobProcessor --> IJobRepository : claim/renew/fence
    JobProcessor --> IAnalysisRepository : read and commit
    JobProcessor --> IAiHttpClient : analyze
    JobProcessor --> IProfileResolveClient : current authority
    JobProcessor --> IBlobStorageService : store annotations
    BlobStorageService ..|> IBlobStorageService
    JobProcessor --> LeaseHeartbeat : renew while working
    JobRepository ..|> IJobRepository
    AnalysisRepository ..|> IAnalysisRepository
    OutboxPublisher --> IOutboxStore : claim/lease/state
    OutboxPublisher --> IBrokerPublisher : publish/confirm
    NpgsqlOutboxStore ..|> IOutboxStore
    RabbitMqBrokerPublisher ..|> IBrokerPublisher
    AnalysisEndpoints --> AnalysisReportService : create/read report
    AnalysisReportService --> AnalysisQueryService : authorize and read source
    AnalysisReportService --> ReportSnapshotDigest : pin snapshot
    AnalysisReportService --> IPrivateFileStorage : store/read private object
    AnalysisReportService --> MedicalReportPdfRenderer : render PDF
```

The interfaces are ports around database, broker, AI, Profile, and private storage operations. Their adapters own infrastructure details; `JobProcessor` and `AnalysisReportService` coordinate application behavior.

## State machines

Job processing and doctor review are separate dimensions. The job describes execution attempts; the image describes analysis processing; review describes a later human workflow.

```mermaid
stateDiagram-v2
    state "Job status" as Job {
      [*] --> QUEUED
      QUEUED --> RUNNING: lease acquired
      RUNNING --> SUCCEEDED: result committed
      RUNNING --> FAILED: terminal error / LOW_QUALITY / rejected
      RUNNING --> RETRY_READY: transient error and attempts remain
      RETRY_READY --> [*]: current attempt ends; a separate job row is QUEUED
      RUNNING --> DEAD_LETTER: operational/manual terminal handling
    }
```

`DEAD_LETTER` is a defined job status and broker dead-lettering is a separate transport concern; do not assume every job automatically transitions there. In the worker implementation, a low-quality image becomes analysis `LOW_QUALITY` while the job is fenced to terminal `FAILED`.

```mermaid
stateDiagram-v2
    state "Analysis processing" as Processing {
      [*] --> PENDING
      PENDING --> QUEUED
      QUEUED --> PROCESSING
      PROCESSING --> COMPLETED: validated result and annotations committed
      PROCESSING --> LOW_QUALITY: AI returns terminal low-quality outcome
      PROCESSING --> RETRY_READY: retry is durably scheduled
      RETRY_READY --> QUEUED: due retry attempt
      PROCESSING --> FAILED: terminal processing or invalid output
      PROCESSING --> REJECTED: authority denied/revoked
    }
    state "Doctor review" as Review {
      [*] --> PENDING
      PENDING --> IN_REVIEW
      IN_REVIEW --> REVIEWED
      IN_REVIEW --> CORRECTION_REQUIRED
    }
```

The state diagrams summarize statuses used by the worker and API. Exact allowed transitions are enforced by repository SQL, lease fencing, and endpoint rules rather than by these diagrams alone. A completed analysis can still have review status `PENDING`; later review does not overwrite the stored AI result.

## Null, quality, research and mock rules

- A low-quality response is terminal `LOW_QUALITY`; it is not retried as a transient service failure and does not count as a successful completed result.
- If `risk_available` is false, the risk assessment must be null and the response must carry `RISK_UNAVAILABLE`. Missing risk is not a zero score or a `LOW` category.
- The validator rejects vessel-density values below `0` or above `1`; this range check is not evidence of clinical validity. Research fields remain nullable when not measurable.
- When AVR research says `measurement_available=false`, AVR/CRAE/CRVE remain null and an `unavailable_reason` is required. The validator checks research provenance, hashes, model version, geometry, and the AVR relation when a measurement is available.
- A real worker rejects `is_mock=true` by returning `HOLD_INVESTIGATE`; it does not persist a mock as a real result.
- Processing outcome and review outcome must not be merged. Reports pin the selected result and the review that belongs to that result/version; binary DR probability is not an ICDR category.

See [AiResultValidator](../../src/services/Aura.Worker.Analysis/Processing/AiResultValidator.cs), [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs), [AnalysisQueryService](../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs), and [MedicalReportPdfRenderer](../../src/services/AURA.Analysis.Api/Upload/MedicalReportPdfRenderer.cs).

## Lease, fencing, retry and outbox

`JobProcessor` verifies message/database identity before work, acquires a lease, and starts a heartbeat. The repository associates the lease with owner and fencing token; terminal updates require that token and an unexpired lease. A stale worker therefore cannot commit after another owner takes over. Profile authority is checked before reading the original image and again before committing a result. Transient authority failures requeue; a definite denial commits a rejected outcome.

For a transient AI/service failure with retries remaining, the current job is fenced to `RETRY_READY`, the next job is inserted as `QUEUED`, and its command outbox row is inserted in the same PostgreSQL transaction. When attempts are exhausted, the worker commits terminal failure. Low quality, invalid output, mock output, and ordinary non-transient errors do not follow this transient retry path.

On success, result metadata, annotations, image processing status, batch completion bookkeeping, and the event outbox row commit in one PostgreSQL transaction. Redis is updated only after durable completion; a Redis cache failure is logged and does not cause the AI job to run again.

The outbox publisher claims rows with `FOR UPDATE SKIP LOCKED`, a lease, and a claim generation. It renews ownership before publishing, and marks a row published only after broker confirmation without a return. Nack, return, timeout, or unavailable broker causes bounded retry/backoff; exhausted/invalid rows move to `NEEDS_ATTENTION`. A crash after broker confirm but before the database update can publish the same stable event ID again after lease expiry. Delivery is **at-least-once**, not exactly-once; consumers must deduplicate/idempotently apply it.

```mermaid
sequenceDiagram
    participant Q as RabbitMQ
    participant C as JobRunConsumer
    participant P as JobProcessor
    participant PR as Profile authority
    participant AI as AI service
    participant Blob as Private Blob storage
    participant DB as PostgreSQL
    participant R as Redis progress
    participant OP as OutboxPublisher
    participant B as Broker

    Q->>C: job message (jobId, tenantId, analysisId, attempt)
    C->>P: ProcessAsync(message)
    P->>DB: Read job + analysis; verify binding
    P->>DB: Acquire fenced lease
    P->>PR: Recheck ANALYSIS_READ
    alt access denied
      P->>DB: Commit REJECTED + event outbox under lease
      P-->>C: AckFailure
    else authority allowed
      P->>DB: Record durable call intent (when enabled)
      P->>AI: Analyze FUNDUS image
      alt transient error and attempts remain
        P->>DB: Atomic RETRY_READY + next QUEUED job + command outbox
        P-->>C: AckSuccess for current delivery
      else terminal low quality or invalid/terminal error
        P->>DB: Atomic terminal status + event outbox
        P-->>C: AckFailure
      else validated success
        P->>PR: Recheck ANALYSIS_READ before commit
        P->>Blob: Store private mask/overlay and optional research annotations
        P->>DB: Atomic result + annotation refs + COMPLETED + event outbox
        P->>R: Best-effort batch progress update
        P-->>C: AckSuccess
      end
    end
    OP->>DB: Claim row under lease/generation
    OP->>B: Publish stable message/event ID
    B-->>OP: Confirm and no return
    OP->>DB: Mark published under same generation
```

Relevant code: [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs), [JobRepository](../../src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs), [AnalysisRepository](../../src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs), [LeaseHeartbeat](../../src/services/Aura.Worker.Analysis/Processing/LeaseHeartbeat.cs), [OutboxPublisher](../../src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs), and [OutboxSql](../../src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs).

## Report snapshots and download authorization

An individual PDF can be created only for a completed analysis with a result and required source assets. The service reads original and overlay bytes, checks their saved SHA-256 values, selects the review belonging to the result and review-version boundary, and builds a snapshot containing analysis/result/review data plus source image hashes. `ReportSnapshotDigest` canonicalizes object-key ordering and hashes the serialized snapshot. The PDF includes the result/model/config/threshold and review provenance represented by that snapshot. Each report uses its persisted source snapshot; later result/review changes do not silently regenerate that stored report.

Batch export requires a finished batch. It retains each accepted item, including failed/non-completed items in the manifest/summary; completed cases are pinned to their result/review identities. ZIP generation verifies that each generated case report still corresponds to the expected result/review before including it. A race that changes the sources returns a conflict so a new snapshot can be created.

`StoreAndSignAsync` stores report bytes in the private report container and inserts the snapshot metadata, digest, requester, clinic, and expiry in PostgreSQL. The returned `DownloadUrl` is an AURA API route, not a direct Blob URL. On download the API checks report ownership/requester, clinic context and expiry, then re-runs analysis or batch authorization before opening private storage. The endpoint audits report download. The 15-minute link lifetime does not replace the current authorization check; authorization revocation or expiry blocks a later read.

```mermaid
sequenceDiagram
    actor U as User
    participant API as AnalysisEndpoints
    participant S as AnalysisReportService
    participant Q as AnalysisQueryService / Profile
    participant DB as PostgreSQL
    participant Blob as Private Blob storage

    U->>API: POST analysis or batch report (authenticated)
    API->>S: CreateAnalysisPdfAsync / CreateBatchReportAsync
    S->>Q: Read source with current authorization
    Q->>DB: Resolve identity and source
    Q->>Q: Check current tenant/resource authority
    S->>Blob: Read source image/overlay privately
    S->>S: Verify source hashes; pin result/review versions
    S->>S: Render PDF/CSV/ZIP and compute snapshot digest
    S->>Blob: Store report privately
    S->>DB: Insert report snapshot + digest + requester/clinic + expiry
    API-->>U: reportId + protected API DownloadUrl + expiresAt
    U->>API: GET /api/v1/reports/{reportId}/content
    API->>S: ReadDownloadContentAsync
    S->>DB: Check requester, clinic and expiry
    S->>Q: Reauthorize analysis or batch now
    S->>Blob: Read private report object
    API-->>U: Stream content and audit the download
```

Relevant code: [AnalysisEndpoints](../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs), [AnalysisReportService](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs), [AnalysisQueryService](../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs), [ReportSnapshotDigest](../../src/services/AURA.Analysis.Api/Upload/ReportSnapshotDigest.cs), and [MedicalReportPdfRenderer](../../src/services/AURA.Analysis.Api/Upload/MedicalReportPdfRenderer.cs).

## Patterns and regression-test references

| Pattern/invariant | Implementation reference | Relevant test source (reference only) |
|---|---|---|
| Transactional outbox; stable IDs; at-least-once publish | [OutboxPublisher](../../src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs), [AnalysisRepository](../../src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs) | [OutboxPublisherTests](../../src/services/AURA.Analysis.Api.Tests/Outbox/OutboxPublisherTests.cs), [CanonicalOutboxTests](../../tests/Aura.Worker.Analysis.Tests/CanonicalOutboxTests.cs) |
| Lease heartbeat and fencing | [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs), [JobRepository](../../src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs) | [PostgresWorkerTests](../../tests/Aura.Worker.Analysis.Tests/PostgresWorkerTests.cs) |
| Low quality, result validation and mock hold | [AiResultValidator](../../src/services/Aura.Worker.Analysis/Processing/AiResultValidator.cs) | [JobProcessorTests](../../tests/Aura.Worker.Analysis.Tests/Processing/JobProcessorTests.cs), [PostgresWorkerTests](../../tests/Aura.Worker.Analysis.Tests/PostgresWorkerTests.cs) |
| Result/review/source version snapshot and authorization/expiry | [AnalysisReportService](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs) | [ReportSnapshotPostgresTests](../../src/services/AURA.Analysis.Api.Tests/ReportSnapshotPostgresTests.cs) |

The table identifies existing test source that documents intended regression coverage. It does not assert those tests were executed for this documentation change.
