# SAD v1.0 — kiến trúc AURA theo mã nguồn và candidate TEST

**SCRUM-417 · M1 · cập nhật ngày 04/12/2026.** Phạm vi môn học: FUNDUS, thanh toán Sandbox/credit TEST, AI nghiên cứu và trạng thái không đo được tường minh. Đây là mô tả implementation, không phải biên bản nghiệm thu production hoặc lâm sàng.

## Baseline và quyết định

- Baseline tích hợp: `origin/develop@c7af78bc9e36d3abe1b061360ae9f7f54d66e680`; runtime đã thử `7ba86b1e30e2cb9aec69f5b5f7ff546ace72f3a0`, tree `c9e0ee87374340554cb6ad4ebc9f02e54e63db83`, bàn giao qua draft `fix/m1-sprint8-completion`. Initializer có **52 migration entries** theo đúng thứ tự, gồm các lần reapply roles; không lấy danh sách45/50 của candidate lịch sử. Xem [trạng thái 04/12](../development/m1_sprint8_local_completion_20261204_r2.md).
- Source ứng dụng đã thử ngày30/11: `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`, là **bằng chứng lịch sử HRF224/45 migrations**, không phải phép đo cho bản tích hợp mới.
- Công cụ cài TEST tại `32c33e636ad64aa00bf2596bdcec509f7bc15729`; xem [diễn tập cài](../development/m1_sprint8_scrum427_rehearsal_20261130.md) và [rollback](../development/m1_sprint8_scrum416_rollback_20261129.md).
- [ADR-005 D1–D6](../adr/ADR-005-shared-design-decisions-d1-d6.md) là chuẩn quyết định. [ADR-004](../adr/ADR-004-private-storage.md) giữ lịch sử storage/roles; đường browser tải PHI bằng SAS trực tiếp đã được D2 thay thế.
- Manifest do [release_candidate.py](../../scripts/release/release_candidate.py) đóng gói source/tree, contracts, migrations theo thứ tự/hash, images và model/config; kiểm đúng bytes, không dùng tag mutable hoặc tên ZIP làm định danh. `releaseReady=false` vẫn áp dụng cho gói đã thử.

## 1. Logical view — ranh giới và sở hữu dữ liệu

**Bổ sung ngày 06/12/2026:** [Bộ Activity/Sequence](diagrams/README.md) đối chiếu source `3a0e195`, gồm luồng tổng thể và từng chức năng, có source references và nhánh lỗi. [Bảng phủ chức năng](diagrams/COVERAGE.md) giữ nguyên trạng thái SRS lịch sử, không tự nâng gate nghiệm thu.

```mermaid
flowchart LR
    Web["aura-web / React 19"] --> Gateway["api-gateway / YARP"]
    Gateway --> Identity["identity-api"]
    Gateway --> Profile["profile-api"]
    Gateway --> Analysis["analysis-api"]
    Gateway --> Billing["billing-api"]
    Gateway --> Notification["notification-api"]
    Analysis --> Profile
    Analysis --> Billing
    Analysis --> Blob["azurite / private blobs"]
    Analysis --> PG[("postgres / owned schemas")]
    Analysis --> Rabbit["rabbitmq / versioned events"]
    Rabbit --> Worker["analysis-worker"]
    Worker --> AI["ai-core / FastAPI"]
    Worker --> Blob
    Worker --> PG
    Worker --> Rabbit
    Rabbit --> Billing
    Rabbit --> Notification
    Identity --> PG
    Profile --> PG
    Billing --> PG
    Notification --> PG
    Analysis -.-> Redis["redis / rebuildable progress"]
    Worker -.-> Redis
```

Mũi tên là phụ thuộc giao tiếp, không cấp quyền ghi xuyên schema. Đường Rabbit của Analysis/Worker đi qua outbox publisher; không phải ghi DB và publish broker trong cùng distributed transaction.

| Thành phần | Sở hữu / giới hạn | Source |
|---|---|---|
| Gateway | Định tuyến, bearer validation, correlation/rate limit; không sở hữu business DB | [Program.cs](../../src/gateway/AURA.ApiGateway/Program.cs) |
| Identity | Account/global roles, service identity; không dùng Firebase UID thay patient ID | [Identity API](../../src/services/AURA.Identity.Api/Program.cs), [ServiceTokenIssuer](../../src/services/AURA.Identity.Api/ServiceTokenIssuer.cs) |
| Profile | Tenant/clinic/patient/membership/assignment và quyết định resource access hiện hành | [Profile API](../../src/services/AURA.Profile.Api/Program.cs) |
| Analysis + Worker | Requests/images/jobs, result versions, reviews, snapshots, recovery journal, outbox trong `analysis` | [Upload](../../src/services/AURA.Analysis.Api/Upload), [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs) |
| Billing | Wallet/reservation/ledger, settlement inbox; quyết định capture/release | [CreditSettlementService](../../src/services/AURA.Billing.Api/Services/CreditSettlementService.cs), [AnalysisSettlementWorker](../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs) |
| Notification | Inbox/delivery/device registrations trong `notification`; Firebase FCM là dịch vụ ngoài | [Notification API](../../src/services/AURA.Notification.Api/Program.cs) |
| AI Core | HTTP inference; không sở hữu wallet, review bác sĩ hoặc business PostgreSQL | [main.py](../../src/ai-core/app/main.py) |
| Blob / Redis / Rabbit | Bytes private / cache có thể dựng lại / transport at-least-once; không thay DB nghiệp vụ | [Compose](../../compose.yaml), [ADR D3](../adr/ADR-005-shared-design-decisions-d1-d6.md#d3--persistence-trạng-thái-lease-và-sự-kiện-canonical) |

Schema riêng `identity`, `profile`, `analysis`, `billing`, `notification`. Worker là writer thuộc Analysis, không phải service tạo bộ bảng legacy riêng. Liên kết ID xuyên domain là logical references qua API; không mặc định query/FK xuyên schema. Xem [ERD và pattern map chi tiết](scrum404_backend_oop_design.md).

## 2. Process view — admission, processing và settlement

```mermaid
sequenceDiagram
    participant U as Browser
    participant A as Analysis API
    participant P as Profile API
    participant B as Billing API
    participant S as Private Blob
    participant D as Analysis PostgreSQL
    participant Q as RabbitMQ
    participant W as Worker
    participant I as AI Core
    U->>A: Upload qua Gateway + bearer + idempotency key
    A->>P: Resolve current resource authority
    A->>B: Reserve credit theo operation identity
    A->>S: Store original bytes
    A->>D: Commit accepted image/job + journal/outbox
    A-->>U: Durable acceptance / progress identity
    D-->>Q: Outbox publisher retries
    Q->>W: Job delivery
    W->>D: Atomic claim + generation/lease
    W->>S: Read original
    W->>I: POST /api/v1/analyze + service JWT
    I-->>W: Versioned result / explicit unavailable
    W->>D: Fenced commit result + terminal effects + outbox
    W-->>Q: ACK after durable commit
    D-->>Q: Terminal event via outbox
    Q->>B: Durable inbox then resolve authoritative outcome
    B->>A: Internal settlement resolver
    B->>B: Atomic capture OR release, idempotent ledger
```

DB transactions, credit HTTP calls và Blob writes là các boundary khác nhau. [DurableUploadService](../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs) lưu intent/receipt qua [recovery journal](../../src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs); kết quả commit không rõ phải đối soát, không tự release vì client rời trang. Redis chỉ cập nhật sau durable acceptance; cache failure không biến kết quả thành mất dữ liệu.

Mỗi reservation đi `RESERVED → CAPTURED` **hoặc** `RESERVED → RELEASED`. Reserve đã giảm spendable balance; ledger CAPTURE có `amount=0`, không trừ lần hai. Refund là ADJUSTMENT có authority/audit/unique operation riêng, không sửa lịch sử ledger. Đối chiếu [migration wallet/ledger](../../infra/postgres/migrations/004_billing_business_schema.sql) và [refund](../../infra/postgres/migrations/013_billing_refunds.sql). Worker không giữ vai trò quyết toán Billing.

Processing status và review status độc lập. Replay/lease takeover phải kiểm generation/fencing trước terminal write; broker at-least-once đòi hỏi durable idempotency, không phải network exactly-once. Report đóng băng result/review version; đọc bytes vẫn kiểm quyền hiện hành, không lấy “AI mới nhất” ghép với “review mới nhất”.

## 3. Development view — source, contracts và OOP

| Module | Công nghệ thực tế | Boundary/version cần giữ |
|---|---|---|
| `src/gateway`, năm API trong `src/services` | .NET 10; Identity/Profile/Analysis/Billing/Notification dùng Npgsql | [global.json](../../global.json) pin SDK 10.0.401; không mô tả các API là EF Core |
| `src/services/Aura.Worker.Analysis` | .NET 8, EF Core 8/Npgsql provider, RabbitMQ.Client | [csproj](../../src/services/Aura.Worker.Analysis/Aura.Worker.Analysis.csproj); build cần SDK/runtime phù hợp |
| `src/web/aura-web` | React/ReactDOM 19.2.8 theo package manifest, TypeScript/Vite | [package.json](../../src/web/aura-web/package.json); frontend không chứa server secrets |
| `src/ai-core` | Python/FastAPI; Frangi và pipeline neural nghiên cứu opt-in | [integrated_inference.py](../../src/ai-core/app/services/integrated_inference.py); không có endpoint `/v1/analyze/integrated` |
| `contracts` | Analysis OpenAPI 0.9; AI 1.4 hiện hành/1.3 lịch sử; event canonical 0.8 | [contract validator](../../scripts/validate_adr005_contracts.py); event 0.7/Sprint3 là compatibility lịch sử |

AI dùng **`POST /api/v1/analyze`**, bật pipeline integrated bằng `AURA_INTEGRATED_RESEARCH_ENABLED=true`, `AURA_INTEGRATED_DR_MODEL=aptos_a`; các route research riêng nằm dưới `/api/v1/research/`. DR hiện hành dùng **ResNet34 APTOS A/FUNDUS_FOV_PAD_384_V1**, cùng RITE RRWNet + LU-Net v2 OD. Hash/model scope ở [release notes hiện hành](../releases/m1_sprint8_research_candidate_20261202.md). RRWNet V4/SSL vẫn là nghiên cứu riêng, chưa promote. Frangi/skeleton morphology không phải CNN; Grad-CAM384 là giải thích gradient, không phải mask tổn thương. Chỉ kết quả HRF224 lịch sử được đọc với crop transform riêng; không có fallback suy luận HRF/mock.

| Pattern / nguyên lý có trong source | Mapping thực | Kiểm tra liên quan (không đồng nghĩa đã nghiệm thu mọi nhánh) |
|---|---|---|
| Ports/adapters, constructor injection (DIP) | `IPrivateFileStorage` → AzureBlob/Local; `IUploadRepository`, `IJobRepository`, `IAnalysisRepository` | [storage tests](../../src/services/AURA.Analysis.Api.Tests/AzureBlobPrivateFileStorageTests.cs), [DurableUploadTests](../../src/services/AURA.Analysis.Api.Tests/DurableUploadTests.cs) |
| Application orchestration / SRP | `DurableUploadService`, `JobProcessor`, `AnalysisReportService` phối hợp ports; HTTP endpoints không chứa toàn bộ nghiệp vụ | [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs), [report service](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs) |
| Transactional outbox/inbox | Analysis outbox; Billing settlement inbox + consumer; replay dùng durable operation identity | [Outbox tests](../../src/services/AURA.Analysis.Api.Tests/Outbox/OutboxPublisherTests.cs), [Billing invariants](../../src/services/AURA.Billing.Api.Tests/PostgresBillingInvariantsTests.cs) |
| Optimistic concurrency và immutable snapshot | Doctor review base version; report snapshot bind exact versions | [DoctorReviewServiceTests](../../src/services/AURA.Analysis.Api.Tests/DoctorReviewServiceTests.cs), [ReportSnapshotPostgresTests](../../src/services/AURA.Analysis.Api.Tests/ReportSnapshotPostgresTests.cs) |
| Financial state transition | Billing domain resolve capture/release, DB transaction/uniqueness | [BillingTests](../../tests/AURA.M1.RegressionTests/BillingTests.cs), [stale reconciliation tests](../../src/services/AURA.Billing.Api.Tests/Auth/StaleReconciliationSafetyTests.cs) |
| Audit transport/projection boundary | Shared audit contract/transport và persisted audit read | [AuditHttpTransport](../../src/common/AURA.Common.Audit/AuditHttpTransport.cs), [AuditPersistenceTests](../../tests/AURA.M1.RegressionTests/AuditPersistenceTests.cs) |

Không gán tên GoF Factory/Observer, DDD aggregate hoặc “tuân thủ toàn bộ SOLID” khi chưa có bằng chứng cụ thể. Các pattern trên mô tả cơ chế đang dùng, không chứng minh mọi dependency hoặc lỗi nghiệp vụ đã được audit độc lập.

## 4. Physical view — profile đã thử và extension tùy chọn

```mermaid
flowchart TB
    Browser["Browser / Firebase login"] --> Edge["Loopback published ports / selected TEST profile"]
    subgraph Host["Docker Linux amd64 / containerd image store"]
        Edge --> Apps["aura-web + gateway + 5 APIs + worker + ai-core"]
        Apps --> PG["postgres:17-alpine"]
        Apps --> MQ["rabbitmq:4-management-alpine"]
        Apps --> R["redis:7.4-alpine"]
        Apps --> S["azurite:3.33.0"]
        PG --> V["Owned named volumes"]
        MQ --> V
        R --> V
        S --> V
        Binds["Model/config/key binds read-only, outside Git"] --> Apps
    end
    Apps --> Firebase["External Firebase Auth / FCM"]
```

**Đúng 13 service trong candidate:** `api-gateway`, `identity-api`, `profile-api`, `analysis-api`, `analysis-worker`, `billing-api`, `notification-api`, `ai-core`, `aura-web`, `postgres`, `redis`, `rabbitmq`, `azurite`. Thử cài dùng **một worker**; không suy ra bốn worker đạt latency/RAM SRS.

[compose.yaml](../../compose.yaml) định nghĩa base; [compose.workers.yaml](../../compose.workers.yaml) là overlay worker. Notification dev override có trong [compose.dev.yaml](../../compose.dev.yaml); web image có [Dockerfile riêng](../../src/web/aura-web/Dockerfile). Gói đã thử dùng profile đóng băng của bộ cài, không suy ra chỉ chạy base Compose là có đủ13service. API nội bộ dùng 8080, AI 8000, PostgreSQL 5432, Redis 6379, Rabbit 5672/management 15672, Blob 10000. Host ports/profile do manifest bàn giao xác định; không hard-code port của một fixture cho mọi máy. Azurite public URL Development phải đúng loopback `http://127.0.0.1:10000/devstoreaccount1` theo guard backend.

NiFi/camera và reporting DB ở [infra/sprint3](../../infra/sprint3) là profile lịch sử/tùy chọn, **không nằm trong 13 service đã cài thử**. Observability overlay [compose.monitoring.yaml](../../compose.monitoring.yaml) cũng không được bật trong lượt đo đó. Không gọi DB reporting của demo cũ là business source of truth hoặc khẳng định toàn bộ monitoring đã được thử trong RC.

Private Blob chứa originals/annotations/reports; DB chỉ metadata/hash/version. Runtime DB roles không là owner/migrator; secrets/tokens/service account không đóng gói công khai. Theo [sửa đổi 30/11](../requirements/nfr9_xts128_amendment_20261130.md), volume XTS-AES 128/256 được chấp nhận khi hoàn tất 100% và Protection On; vẫn cần evidence quản trị và mapping storage. Sơ đồ private storage không là chứng nhận mã hóa at rest.

## +1. Scenario view — hành vi người dùng và failure/recovery

| Scenario | Đường thực thi / expected boundary | Bằng chứng hoặc phần còn mở |
|---|---|---|
| Một ảnh FUNDUS hợp lệ | Firebase → Gateway → Profile authority → reserve → Analysis journal/outbox → Worker/AI → result → protected PDF | [SCRUM-427 rehearsal](../development/m1_sprint8_scrum427_rehearsal_20261130.md): actual non-mock sample, cached host; chưa máy sạch/người nhận khác |
| Không đủ điều kiện AVR/risk | UI/PDF giữ `null` + reason; processing completed không có nghĩa nguy cơ thấp hoặc bác sĩ đã duyệt | [M4 RTM](../testing/w8_m4_rtm_and_acceptance_verification.md); [rollback](../development/m1_sprint8_scrum416_rollback_20261129.md) đọc lại cả ca có và thiếu AVR |
| Duplicate/replay/crash | Fingerprint idempotency, journal/outbox/inbox, fencing, durable settlement; không debit hai lần | Source/test map ở development view; không thay bằng kết luận universal zero-data-loss |
| Revoke/khác tenant/assignment | Request mới kiểm authority hiện hành, fail-closed; download bytes có auth | [ADR D2](../adr/ADR-005-shared-design-decisions-d1-d6.md#d2--identity-clinic-context-role-và-resource-authorization), [resource contract](../../contracts/profile-openapi.yaml); không thu hồi bytes đã tải |
| Xem/review/export | Review version bind result; report snapshot bất biến; AI và kết luận bác sĩ tách riêng | [AnalysisReportService](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs), snapshot PostgreSQL tests |
| Rollback/cài lại | Pin source/images/models/config/migrations; preserve protected rows/volumes; fail closed nếu sai hash/profile | [release runbook](../development/m1_sprint8_release_runbook.md), [fresh install](../development/m1_sprint8_fresh_install_runbook.md) |

## Truy vết và nghiệm thu

[TC-W8-M1-03 và checklist D1–D6](../testing/w8_m1_architecture_acceptance.md) ghi phạm vi kiểm được và các bằng chứng liên quan. [SRS v0.2](../requirements/srs_v0.2.md), [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md) và [evidence index](../testing/w8_m6_01_coursework_report_and_evidence_index.md) hiện đã có trong repo. Giữ PARTIAL/PLANNED/NOT_TESTED và scientific gate mở; các tài liệu v0.1 là lịch sử.

**SCRUM-417 chưa tự Done:** phụ thuộc SCRUM-416 và review của nhóm vẫn còn; SCRUM-427 cần máy sạch/người nhận khác, các gate evidence at-rest XTS-AES 128/256, hiệu năng, security và SCRUM-373 độc lập vẫn mở. Các số đo cài/rollback chỉ đúng candidate và fixture đã nêu; không gia hạn hay che việc lịch bàn giao Jira ban đầu đã qua.
