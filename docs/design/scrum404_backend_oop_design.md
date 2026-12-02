# SCRUM-404 — Backend defects and OOP design from current source

**Reviewed source snapshot:** `develop` at `dcfe5667ec3de3591b8f989b804b1a8897109981`, tree `e3eb8430ea0eaba425a776ad21d7ec123c8dc788` (2026-12-02; before this documentation update).
**Jira:** [SCRUM-404](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-404), W7-M2-03.
**Scope:** NFR-17 modularity and NFR-21 REST service boundaries; current backend implementation only.

## Sprint 8 documentation correction (30/11/2026)

The original review and Jira states below remain historical. SCRUM-417 corrects the financial ERD against `004_billing_business_schema.sql`: wallet identity is `(owner_type, owner_id, environment)`; ledger delta is `amount`. CAPTURE has zero spendable delta because RESERVE already debited it. This documentation correction adds no database migration or new M2 acceptance. See the current [SAD 4+1](sad_v1.0.md) and [M1 acceptance checklist](../testing/w8_m1_architecture_acceptance.md).

**Current M2 status:** Jira SCRUM-402, SCRUM-403, and SCRUM-404 are all `In Review`. The latest M2 retest boundaries and outstanding evidence are tracked in [`docs/testing/M2_SPRINT7_QA_HANDOFF_2026-12-02.md`](../testing/M2_SPRINT7_QA_HANDOFF_2026-12-02.md).

## Finding and disposition

This is a source-based design and defect inventory, not a release or clinical acceptance. The current `scripts/release/sprint7-entry-gate.json` has defect records; it is incorrect to describe the array as empty. Its M2-owned `S6-WORKLIST-404` P2 is `CLOSED`; the separate M1-owned `S6-REDIS-PROGRESS-WARNING` P2 remains `OPEN` with the DB-authoritative fallback documented. No source change is made here to reopen either item.

The M2 audit dated 2026-12-02 reports the earlier privacy SQL/DTO mismatch as fixed and CI-verified (`S7-PRIVACY-DB-RETEST`, run [46832319013](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013), candidate `e97241c`). Do not relabel that historical defect OPEN from an old diff. The worklist/PDF 503 reports from 2026-11-25 are also historical: the later 2026-11-29 integrated TEST report records doctor worklist access and PDF create/download, but does not replace the remaining version-bound review/report and privacy-restore checks for the final candidate.

The current source now contains the M6 privacy hardening added after the earlier local snapshot: `analysis.erase_personal_account_data` commits the tombstone, metadata purge, and `analysis.privacy_blob_deletions` plan together; `AnalysisPrivacyService` then deletes pending bytes and records success/error for retry. `AnalysisPrivacyPostgresTests` covers app-role execution and recovery after a blob-delete failure. `scripts/backup/Reconcile-PrivacyTombstones.ps1` is present for exporting/reapplying tombstones after backup restore. This closes the earlier source-level gap; it does not by itself prove the post-snapshot journal was independently preserved and replayed in a live restore. The 2026-12-02 M1 report keeps that operational privacy/revocation check open. Do not broaden runtime DELETE privileges or claim restore privacy acceptance from the source implementation alone.

No new M2 P0/P1 defect has been reproduced in the supplied audit. Absence of a newly reproduced defect is not proof that every live path is defect-free. Do not make a source or migration change solely to make the OOP diagram appear more complete.

## Service and data ownership

| Boundary | Owns | Evidence in current source |
|---|---|---|
| API Gateway | Public routing and Firebase bearer-token validation; no business database | `src/gateway/AURA.ApiGateway/Program.cs`, `GatewayFirebaseAuthMiddleware.cs` |
| Identity API | Firebase UID to internal account mapping, global account roles and service-client identity (`identity.*`) | `src/services/AURA.Identity.Api/Program.cs`, `IdentityRepository.cs`; `infra/postgres/migrations/002_identity_and_profile.sql` |
| Profile API | Profiles, tenants, clinics, patients, memberships, doctor assignments and current access decisions (`profile.*`) | `src/services/AURA.Profile.Api/Program.cs`, `ProfileRepository.cs`, `ProfileRepository.Security.cs`; `infra/postgres/migrations/002_identity_and_profile.sql`, `003_doctor_assignments.sql` |
| Analysis API + Analysis Worker | Accepted requests, images, jobs, immutable result versions, doctor reviews, report snapshots, recovery journal, event outbox, privacy tombstones and durable blob-deletion outbox (`analysis.*`) | `src/services/AURA.Analysis.Api/Upload`, `src/services/AURA.Analysis.Api/Privacy`, `src/services/Aura.Worker.Analysis`; `infra/postgres/migrations/analysis/015_analysis_privacy_hardening.sql` |
| Billing API | Wallets, reservations, ledger, settlement inbox and reconciliation (`billing.*`) | `src/services/AURA.Billing.Api`; `infra/postgres/migrations/004_billing_business_schema.sql`, `006_billing_settlement_inbox.sql` |
| AI Core | Versioned inference request/response over HTTP; no identity, profile, billing or PostgreSQL ownership | `src/ai-core/app`; current schemas `contracts/ai-request-1.4.schema.json` and `contracts/ai-response-1.4.schema.json`; 1.3 schemas retained for compatibility/history |
| Private object storage | Original and derived bytes. Analysis persists object keys, ownership metadata, dimensions and hashes; reads re-check current authority | `src/services/AURA.Analysis.Api/Upload/IPrivateFileStorage.cs`, `AzureBlobPrivateFileStorage.cs`, `LocalPrivateFileStorage.cs` |

Identity/profile/billing IDs carried by Analysis are logical references across service boundaries, not cross-schema foreign keys. Analysis Worker is an Analysis-domain writer; it does not own a separate copy of Analysis data. Report snapshot rows are immutable after insert; source result/review versions and checksums are serialized in the snapshot.

## ERD (logical cross-service view)

The solid relationships below are Analysis-schema foreign keys or same-schema relations. Profile and Billing links are logical IDs resolved through their owning APIs.

```mermaid
erDiagram
    IDENTITY_ACCOUNT ||--o{ IDENTITY_ACCOUNT_ROLE : has
    PROFILE_TENANT ||--o{ PROFILE_CLINIC : contains
    PROFILE_TENANT ||--o{ PROFILE_PATIENT : scopes
    PROFILE_CLINIC ||--o{ PROFILE_MEMBERSHIP : grants
    PROFILE_CLINIC ||--o{ PROFILE_DOCTOR_ASSIGNMENT : assigns
    PROFILE_PATIENT ||--o{ PROFILE_DOCTOR_ASSIGNMENT : assigned

    ANALYSIS_BATCH ||--o{ ANALYSIS_IMAGE : groups
    ANALYSIS_BATCH ||--o{ REPORT_SNAPSHOT : exports
    ANALYSIS_REQUEST ||--|{ ANALYSIS_IMAGE : accepts
    ANALYSIS_IMAGE ||--o{ ANALYSIS_JOB : attempts
    ANALYSIS_IMAGE ||--o{ ANALYSIS_RESULT : versions
    ANALYSIS_RESULT ||--o{ DOCTOR_REVIEW : reviewed_as
    ANALYSIS_REQUEST ||--o{ ANALYSIS_OUTBOX_EVENT : emits

    BILLING_WALLET ||--o{ BILLING_RESERVATION : reserves
    BILLING_RESERVATION ||--o{ BILLING_LEDGER_ENTRY : records

    IDENTITY_ACCOUNT {
        uuid account_id PK
        string firebase_uid UK
        string account_status
    }
    PROFILE_TENANT {
        uuid tenant_id PK
        string tenant_kind
        uuid owner_principal_id
    }
    PROFILE_CLINIC {
        uuid clinic_id PK
        uuid tenant_id FK
        string status
    }
    PROFILE_PATIENT {
        uuid patient_id PK
        uuid tenant_id FK
        uuid linked_account_id "logical identity reference"
    }
    PROFILE_MEMBERSHIP {
        uuid membership_id PK
        uuid clinic_id FK
        uuid account_id "logical identity reference"
        string role
        string status
    }
    PROFILE_DOCTOR_ASSIGNMENT {
        uuid assignment_id PK
        uuid clinic_id FK
        uuid patient_id FK
        uuid doctor_account_id "logical identity reference"
        string status
    }
    ANALYSIS_REQUEST {
        uuid id PK
        uuid tenant_id
        uuid requester_id
        uuid patient_id
        uuid idempotency_key
        string request_fingerprint
    }
    ANALYSIS_BATCH {
        uuid id PK
        uuid tenant_id
        uuid patient_id
        string status
    }
    ANALYSIS_IMAGE {
        uuid id PK
        uuid tenant_id
        uuid analysis_request_id FK
        string processing_status
        int row_version
        string sha256
    }
    ANALYSIS_JOB {
        uuid id PK
        uuid image_id FK
        int attempt_no
        string status
        int fencing_token
    }
    ANALYSIS_RESULT {
        uuid id PK
        uuid image_id FK
        uuid job_id FK
        int version
        string model_version
        string config_version
    }
    DOCTOR_REVIEW {
        uuid id PK
        uuid analysis_result_id FK
        uuid doctor_id
        int version
        int base_version
    }
    REPORT_SNAPSHOT {
        uuid id PK
        uuid batch_id FK
        uuid analysis_id
        json snapshot
        string snapshot_sha256
        datetime expires_at
    }
    ANALYSIS_OUTBOX_EVENT {
        uuid id PK
        uuid analysis_request_id FK
        uuid image_id FK
        string event_type
        string schema_version
    }
    BILLING_WALLET {
        uuid id PK
        string owner_type
        uuid owner_id
        string environment
        int balance
    }
    BILLING_RESERVATION {
        uuid id PK
        uuid analysis_id
        uuid tenant_id
        int generation
        string state
    }
    BILLING_LEDGER_ENTRY {
        uuid id PK
        uuid reservation_id FK
        string entry_type
        int amount
    }
    BILLING_SETTLEMENT_INBOX {
        uuid event_id PK
        string payload_sha256
        string status
        uuid resolved_reservation_id
    }
```

The Profile role/assignment and Billing reservation references do not imply cross-service foreign keys. Analysis owns its `tenant_id`, `patient_id`, `requester_id`, and source-version references after authoritative Profile resolution. Billing owns the authoritative credit state and ledger.

## Class and pattern map

```mermaid
classDiagram
    class AnalysisEndpoints
    class IAnalysisUploadHandler {
        <<interface>>
        +CreateAsync(command)
    }
    class DurableUploadService {
        +CreateAsync(command)
    }
    class UploadPlanningService {
        +PrepareAsync(command)
    }
    class IUploadRepository {
        <<port>>
    }
    class IUploadRecoveryJournal {
        <<port>>
    }
    class ICreditReservations {
        <<port>>
    }
    class IPrivateFileStorage {
        <<port>>
    }
    class PostgresUploadRepository
    class PostgresUploadRecoveryRepository
    class BillingReservationsClient
    class AzureBlobPrivateFileStorage
    class LocalPrivateFileStorage
    class JobProcessor
    class IJobRepository {
        <<port>>
    }
    class IAnalysisRepository {
        <<port>>
    }
    class AiHttpClient
    class AnalysisRepository
    class JobRepository
    class DoctorReviewService
    class IDoctorReviewRepository {
        <<port>>
    }
    class PostgresDoctorReviewRepository
    class AnalysisReportService
    class CreditSettlementService
    class AnalysisSettlementWorker
    class CreditReservationRepository

    AnalysisEndpoints --> IAnalysisUploadHandler
    IAnalysisUploadHandler <|.. DurableUploadService
    DurableUploadService --> UploadPlanningService
    DurableUploadService --> IUploadRecoveryJournal
    DurableUploadService --> ICreditReservations
    DurableUploadService --> IPrivateFileStorage
    UploadPlanningService --> IUploadRepository
    IUploadRepository <|.. PostgresUploadRepository
    IUploadRecoveryJournal <|.. PostgresUploadRecoveryRepository
    ICreditReservations <|.. BillingReservationsClient
    IPrivateFileStorage <|.. AzureBlobPrivateFileStorage
    IPrivateFileStorage <|.. LocalPrivateFileStorage
    JobProcessor --> IJobRepository
    JobProcessor --> IAnalysisRepository
    JobProcessor --> AiHttpClient
    IJobRepository <|.. JobRepository
    IAnalysisRepository <|.. AnalysisRepository
    DoctorReviewService --> IDoctorReviewRepository
    IDoctorReviewRepository <|.. PostgresDoctorReviewRepository
    AnalysisSettlementWorker --> CreditSettlementService
    AnalysisSettlementWorker --> CreditReservationRepository
```

| OOP concept | Concrete use in source | Test/evidence location |
|---|---|---|
| Repository / ports-and-adapters | `IUploadRepository`, `IUploadRecoveryJournal`, `IJobRepository`, `IAnalysisRepository`, `IDoctorReviewRepository`; Postgres adapters persist domain state | `src/services/AURA.Analysis.Api.Tests`, `tests/Aura.Worker.Analysis.Tests`, `src/services/AURA.Billing.Api.Tests` |
| Application service / orchestration | `DurableUploadService`, `JobProcessor`, `DoctorReviewService`, `AnalysisReportService` coordinate validation, authority, persistence and external ports | `DurableUploadTests.cs`, `JobProcessorTests.cs`, `DoctorReviewTests.cs`, `DoctorReviewServiceTests.cs`, `ReportSnapshotPostgresTests.cs` |
| Strategy via interface | `IPrivateFileStorage` selects Azure Blob or local private storage through DI without changing upload/report callers | `Storage*Tests.cs`, Analysis API tests |
| Transactional outbox / idempotent inbox | Analysis commits job/result and outbox state in PostgreSQL; Billing records settlement events, hashes, status and leases before applying idempotent ledger actions | `Outbox*Tests.cs`, `PostgresBillingInvariantsTests.cs`, `Settlement*Tests.cs` |
| Optimistic concurrency | Review command carries `BaseVersion`; append-only review versions and image `row_version` serialize concurrent writes, stale writes return conflict | `DoctorReviewTests.cs`, `DoctorReviewServiceTests.cs`, `ReportSnapshotPostgresTests.cs` |
| SRP and DIP | Planning, durable side-effects, worker orchestration, repositories, access clients and storage adapters are separate collaborators injected through constructors | Concrete constructor/interface references above |

These are patterns visible in the implementation, not a claim that every class perfectly satisfies every SOLID rule. `UploadPlanningService` and `AnalysisReportService` still contain substantial coordination/query logic; future refactors require behavior-preserving regressions first.

## State diagrams

```mermaid
stateDiagram-v2
    [*] --> PENDING: accepted
    PENDING --> QUEUED: durable job + outbox
    QUEUED --> PROCESSING: worker lease
    PROCESSING --> COMPLETED: result commit
    PROCESSING --> RETRY_READY: retryable failure
    RETRY_READY --> QUEUED: next job attempt
    PROCESSING --> FAILED: terminal error
    PROCESSING --> LOW_QUALITY: quality rejected
    PROCESSING --> REJECTED: policy/input rejected
    [*] --> DUPLICATE: checksum dedupe
```

```mermaid
stateDiagram-v2
    [*] --> RESERVED: credit hold
    RESERVED --> CAPTURED: authoritative valid completed result
    RESERVED --> RELEASED: authoritative terminal abort/failure
    RESERVED --> RESERVED: retryable / UNKNOWN / unavailable authority
    CAPTURED --> CAPTURED: exact replay (idempotent)
    RELEASED --> RELEASED: exact replay (idempotent)
```

Doctor review is append-only and versioned: `(baseVersion=n, row_version=n)` creates version `n+1`; a concurrent or stale `baseVersion` gets conflict and does not replace the prior review. A report snapshot binds the selected analysis-result ID/version, model/config/threshold versions, latest eligible review ID/version, source hashes and snapshot digest. Download resolves current Profile authority and checks expiry before returning protected bytes.

## Sequences

```mermaid
sequenceDiagram
    actor Client
    participant GW as API Gateway
    participant API as Analysis API
    participant Profile as Profile API
    participant Billing as Billing API
    participant ADB as PostgreSQL analysis schema
    participant Outbox as Outbox publisher
    participant MQ as RabbitMQ
    participant Worker as Analysis Worker
    participant Storage as Private storage
    participant AI as AI Core REST
    participant Resolver as Analysis internal resolver

    Client->>GW: POST analysis with Firebase token + idempotency key
    GW->>API: authenticated request
    API->>Profile: resolve current patient/create authority
    Profile-->>API: tenant and owner decision
    API->>API: validate modality/image and fingerprint request
    API->>Billing: reserve credits (idempotent key)
    Billing-->>API: reservation ID/state
    API->>Storage: store private original
    API->>ADB: transaction: request + image + job + outbox
    ADB-->>API: commit
    API-->>Client: 202 accepted
    Outbox->>ADB: claim unpublished event
    Outbox->>MQ: publish analysis job/event
    MQ->>Worker: delivery
    Worker->>ADB: verify job identity + acquire fenced lease
    Worker->>Profile: re-check current access
    Worker->>Storage: read original
    Worker->>AI: POST versioned inference contract
    AI-->>Worker: result + model/config versions
    Worker->>ADB: fenced transaction: result + status + outbox
    Worker-->>MQ: ACK after durable outcome
    Outbox->>MQ: publish completion/failure event
    MQ->>Billing: settlement event
    Billing->>Resolver: resolve authoritative analysis result/status
    Resolver->>ADB: read analysis state and bound result
    Resolver-->>Billing: settlement evidence
    Billing->>Billing: idempotent capture/release or keep RESERVED
```

```mermaid
sequenceDiagram
    actor Doctor
    participant API as Analysis API
    participant Profile as Profile API
    participant ADB as PostgreSQL analysis schema
    participant Report as Report service
    participant Storage as Private storage

    Doctor->>API: POST review with baseVersion
    API->>ADB: resolve analysis identity
    API->>Profile: check current doctor assignment
    Profile-->>API: allowed/denied
    API->>ADB: compare version and append review
    alt stale or simultaneous baseVersion
        ADB-->>API: conflict (409), keep existing review
    else current baseVersion
        ADB-->>API: new immutable review version
    end
    Doctor->>API: POST report export
    API->>ADB: read exact result version + eligible review
    API->>Storage: render/store report snapshot
    API-->>Doctor: report ID + expiry
    Doctor->>API: GET protected report content
    API->>Profile: re-check current authorization
    API->>ADB: verify snapshot expiry and metadata
    API->>Storage: return bytes only when allowed and unexpired
```

## Schema, regression, and remaining gates

- No migration is introduced by SCRUM-404. Existing analysis, profile, identity and billing schemas remain service-owned; report snapshots keep immutable JSON plus SHA-256 and are not update/delete mutable by the runtime role.
- Historical evidence: on 2026-11-24, that initializer version applied 42 migration steps to a fresh, disposable PostgreSQL 17 database. The current `scripts/dev/Initialize-AuraDevDatabase.ps1` lists **50 ordered application entries across 49 distinct SQL files**; `002_service_database_roles.sql` is deliberately repeated. The 2026-11-29 candidate report recorded a 45-step migration run before the later privacy and publisher-role migrations were merged. The current 50-step plan was not freshly applied or upgrade-tested by this documentation update.
- On 2026-11-24, the current `develop` worktree passed the Analysis API suite (481/481), Billing API suite (31/31), and Analysis Worker suite (37/37), with zero failures and zero skips. The PostgreSQL-backed suites used the disposable test database. These results verify the current source state; they do not prove every release or clinical gate.
- Relevant regressions include Analysis review/report snapshot tests, Worker lease/fencing tests, Billing replay/settlement/reconciliation tests, and the SCRUM-403 report-version/replay regressions.
- The current gate manifest and later release evidence supersede the older pending-verification table. Relevant current defect records are:

| Jira / manifest item | Owner | Status | Scope boundary / mitigation |
|---|---|---|---|
| S6-WORKLIST-404 | M2 | CLOSED | Historical M2 worklist mapping defect; shared client status handling and regression/live cross-clinic check recorded in `scripts/release/sprint7-entry-gate.json`. |
| S6-REDIS-PROGRESS-WARNING | M1 | OPEN (P2) | Best-effort Redis warning; DB remains authoritative and terminal batch status is recorded. Keep the documented fallback; no M2 ownership. |
| S7-PRIVACY-DB-RETEST | M6, M2 support | CI VERIFIED (historical candidate) | SQL/DTO mismatch retest is reported fixed on `e97241c`; current source has a durable deletion outbox and restore helper, while post-snapshot journal replay remains an operational evidence item. |

- The Jira task’s acceptance does not let this artifact claim SCRUM-397’s integration gate or SCRUM-373’s scientific gate as passed. The current manifest itself says SCRUM-373 is OPEN and auto-close is not allowed.
- Candidate source SHA reviewed: `dcfe5667ec3de3591b8f989b804b1a8897109981` (`develop`, matching `origin/develop` before this documentation update). A later commit containing this document will have a different SHA; deployment/image evidence must be regenerated for the actual submission candidate.
