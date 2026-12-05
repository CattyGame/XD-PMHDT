# Báo cáo Môn học & Evidence Index Thống nhất — AURA (`W8-M6-01` / `TC-W8-M6-01`)

> Cập nhật sửa toàn dự án 05–06/12: [báo cáo source, từng finding và kiểm thử](project-completion-20261205/README.md), [receipt](project-completion-20261205/verification.json), [hướng dẫn vận hành](../development/project_completion_operations_20261206.md). Đây là lớp bằng chứng bổ sung trên base `eb9a146`, không thay receipt lịch sử hoặc tự đổi các RTM/AC còn PARTIAL thành PASS. Source mới chưa có final image/candidate/nghiệm thu máy nhận sạch.

- **Học phần**: Xây dựng Phần mềm Hướng đối tượng (`XD-PMHDT` / Mã đề tài `SP26SE025`)
- **Task**: `W8-M6-01` (`TC-W8-M6-01`) — Owner: **M6 (QA & Identity/Profile Lead)** — Dự toán agent: `4h`
- **Jira**: [SCRUM-431](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-431) (`W8-M6-01`; phối hợp cùng `W8-M6-03` / [SCRUM-432](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-432))
- **Lịch cố định (UTC+7)**: Sprint 8 `2026-11-26` đến `2026-11-28` · Feature Freeze `20/11 18:00` · QA Gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn toàn dự án `< 29/11/2026`
- **Baseline & Candidate Provenance**:
  - Baseline chốt `16/11/2026`: `develop@c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 đã merge).
  - Mốc kiểm chứng lịch sử PR #132 (`W7-M6-05`): `feature/W7-M6-05-rtm-verification@e97241c3d31ef89551f24a7cffc7fec861138b34` (tree `42ce434223536daa8443dfea07163579a11c9a82`, trên nền `develop@ecb86062bbfff39009d7304a788757eb4363f3dd`) → nhánh bàn giao gốc `fix/W8-M6-01-coursework-report-evidence` (PR #133).
  - Mốc tích hợp lịch sử trên `develop`: `develop@289cd4cb1221dc08b4fb3d4f8492b0c55cb06e6b` (đã merge M1 Sprint 8 `ae2da13` / PR #135 và M4 Sprint 8 `289cd4c` / PR #140); nhánh đối soát hiện tại: `feat/w8-m6-contract-pending-clinic`.
- **Đối soát hiện hành 05/12/2026**: nhánh `fix/m2-m4-m6-completion`, nền `155e9334ce9f50ca26f44f7dd8fde28421c32117`; xem [biên bản sửa và kết quả](m2_m4_m6_completion_20261205.md) và [receipt](evidence/m2_m4_m6_20261205/verification.json). Recovery M2, verifier M4 và Redis restore M6 đã kiểm local; candidate chung Firebase/Gateway/browser, CI mới và người nhận độc lập vẫn chưa nghiệm thu. Các SHA/run ID bên dưới giữ nguyên phạm vi lịch sử.
- **Truy vết yêu cầu trọng tâm**: `NFR-17`, `NFR-18`, `NFR-23` (và đối soát đủ `62/62` ID của RTM v0.2).

---

## 1. Bất biến Phạm vi V2 & Rà soát Tính trung thực Tài liệu

Báo cáo này áp dụng nghiêm ngặt các bất biến nghiệm thu đã chốt từ `16/11/2026`:

1. **Scope V2 môn học**: **FUNDUS JPEG/PNG + AI nghiên cứu V2 (`Frangi v0.2`, `RRWNet RITE`, `ResNet34 APTOS A 384x384` + `layer4` Grad-CAM) + Doctor Review + Clinic/Campaign/Batch + Report Snapshot + Billing Sandbox (`TEST`) + Notification Inbox/FCM + Consultation Hub**.
2. **Các phần ngoài phạm vi (`DEFERRED`)**: `OCT inference` (`FR-2`, bị AI Core từ chối tường minh `HTTP 422`), `DICOM/FHIR export` (`NFR-20`), `Production Payment Gateway` (`FR-11`/`FR-28`), và `Multi-level clinical ICDR calibration` (`FR-3`). Không xóa các ID gốc khỏi SRS/RTM nhưng giữ nguyên trạng thái `DEFERRED` / `PARTIAL`.
3. **Gate Khoa học `SCRUM-373`**: Giữ **`OPEN`** (`OPEN_NOT_PASSED`, `autoCloseAllowed = false`, `clinicalValidation = false`, `icdrGradingSupported = false`). Mọi tác vụ đo kiểm phần mềm/metric (`W8-M4-02`, `W7-M6-05`, `W8-M6-01`) **không tự đóng `SCRUM-373`**.
4. **AI Runtime thực tế (không còn mock engine)**:
   - Đường chạy `AURA_AI_ENGINE=mock` và `HRF224` đã bị **gỡ bỏ hoàn toàn** từ commit `0098480` ([`docs/ai/resnet34_a_only.md`](../ai/resnet34_a_only.md)); kích hoạt `mock` hoặc `hrf` trả `HTTP 503 SERVICE_NOT_READY`.
   - Mọi báo cáo lịch sử Sprint 1–2 (`docs/api/ai_service_contract.md`, `docs/ai/ai_review_and_risk_plan.md`) đã được gắn chú thích lịch sử; `docs/data_cards/dataset_card.md` và `docs/testing/w7_m6_04_verification_report.md` đã được đối soát để không còn mô tả runtime AI luôn mock.
   - `unavailable = null + reason`, không đổi `null` thành `0`/`LOW`; `binaryDR != ICDR`; không tạo nhãn duyệt bác sĩ (`expert_confirmed`) giả.
5. **OpenAPI & Test ID kế hoạch**: `TC-W8-M6-01` và các `TC-FR-*`/`TC-NFR-*` là thiết kế kiểm thử, chỉ tính đã thực thi khi có bằng chứng chạy thực tế gắn SHA/cấu hình. Endpoint mới dự thảo trong bộ `AURA_SPRINT6_READY_2026-11-16.zip` giữ `PLANNED` cho tới khi owner implement, version canonical contract và có test chứng minh. Required integration test bị `SKIP` **không** được tính `PASS`.
6. **Không rò rỉ dữ liệu nhạy cảm / dataset hạn chế**: Evidence Index chỉ trỏ tới đường dẫn Git, commit SHA, GitHub Actions run ID và JSON kiểm định không chứa secret, Firebase key, connection string thật hay dataset ngoài (`Iowa40`).

---

## 2. Đối soát Phụ thuộc Tiên quyết (`W8-M6-01` Dependencies)

| Mã Task | Jira | Nội dung phụ thuộc | Trạng thái trên Candidate Hiện hành | Bằng chứng & Vị trí Truy cập Được | Khoảng trống / Ghi chú Trung thực |
|---|---|---|---|---|---|
| **W7-M6-05** | [SCRUM-415](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415) | SRS v0.2, RTM v0.2 (62 ID), kiểm định Release Gate | **VERIFIED IN SCOPE (`e97241c`)** | [`srs_v0.2.md`](../requirements/srs_v0.2.md), [`requirements_traceability_matrix_v0.2.md`](../requirements/requirements_traceability_matrix_v0.2.md), [`w7_m6_05_rtm_verification_report.md`](w7_m6_05_rtm_verification_report.md) | `62/62` ID map đủ (`53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED`); release candidate 9-image cuối vẫn còn `S7-CLUSTER-E2E-GAP` |
| **W8-M1-03** | [SCRUM-417](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-417) | SAD v1.0 (4+1 View Model), ADR-005 D1–D6, Release Notes | **MERGED (`develop@ae2da13`, PR #135)** | [`sad_v1.0.md`](../design/sad_v1.0.md), [`ADR-005-shared-design-decisions-d1-d6.md`](../adr/ADR-005-shared-design-decisions-d1-d6.md), [`w8_m1_architecture_acceptance.md`](w8_m1_architecture_acceptance.md), [`m1_sprint8_research_candidate_20261202.md`](../releases/m1_sprint8_research_candidate_20261202.md) | Đã hợp nhất vào `develop`; gate `releaseReady=false`, máy sạch/người nhận khác và XTS-AES/hiệu năng vẫn giữ trạng thái thực theo SAD/release notes. |
| **W8-M2-02** | [SCRUM-419](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-419) | Thuyết minh Analysis, RabbitMQ Worker & Báo cáo Y khoa | **MERGED (`develop@c50988b`)** | [`analysis_worker_report_architecture.md`](../design/analysis_worker_report_architecture.md), [`scrum419_analysis_worker_report_guide.md`](../development/scrum419_analysis_worker_report_guide.md), [`scrum404_backend_oop_design.md`](../design/scrum404_backend_oop_design.md) | Đủ Class/State/Sequence UML và quy tắc `LOW_QUALITY` / `is_mock` rejection / Outbox / Snapshot Digest |
| **W8-M2-04** | [SCRUM-421](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-421) | Chương Báo cáo Tài chính (Billing), Thông báo Thời gian thực & Consultation Chat | **ADDED** — [`w8_m2_04_billing_fcm_consultation.md`](w8_m2_04_billing_fcm_consultation.md) | M1 Billing/catalog evidence, M6 cross-service chat/FCM/revoke evidence, Sprint 6 repair report, canonical contracts and source paths are reconciled in the M2 chapter; test runs retain their original candidate/boundary and are not represented as one current run. |
| **W8-M4-02** | [SCRUM-424](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-424) | Nghiệm thu Phần mềm AI V2 & Báo cáo Khoa học Trung thực | **MERGED & VERIFIED (`develop`)** | [`w8_m4_v2_software_and_scientific_acceptance.md`](../ai/w8_m4_v2_software_and_scientific_acceptance.md), [`w8_v2_acceptance_summary.json`](../benchmarks/w8_v2_acceptance_summary.json), [`w8_m4_rtm_and_acceptance_verification.md`](w8_m4_rtm_and_acceptance_verification.md), [`model_card_v1.3.md`](../data_cards/model_card_v1.3.md), `python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify` | `SCRUM-373` giữ `OPEN_NOT_PASSED`; `Iowa40` giữ `NOT_TESTED_MISSING_EXTERNAL_DATASET`; không sinh `expert_confirmed` giả |

---

## 3. Tổng hợp Báo cáo theo Rubric Môn học Xây dựng Phần mềm Hướng đối tượng

### 3.1. Phân tích Yêu cầu & Truy vết (`SRS v0.2` & `RTM v0.2`)

- **SRS v0.2** ([`docs/requirements/srs_v0.2.md`](../requirements/srs_v0.2.md)): Quản lý đầy đủ **62 yêu cầu gốc** (`FR-1..FR-39`, `NFR-1..NFR-23`) theo đúng Scope V2 môn học và bản sửa đổi mã hóa [`nfr9_xts128_amendment_20261130.md`](../requirements/nfr9_xts128_amendment_20261130.md) (`XTS-AES 128` tối thiểu, chấp nhận `XTS-AES 256`, Protection On, TLS 1.2+).
- **RTM v0.2** ([`docs/requirements/requirements_traceability_matrix_v0.2.md`](../requirements/requirements_traceability_matrix_v0.2.md)): Ánh xạ 1-1 đủ **62 / 62 ID** (`0` trùng lặp, `0` bỏ sót) qua 9 cột: *Requirement -> Scope V2 -> Trạng thái -> Owner -> Task/Jira -> Source/Contract -> Test -> Run/Evidence -> Giới hạn*.
  - Phân bố trung thực hiện tại: **`53 PARTIAL`** | **`8 PLANNED`** (`FR-5`, `FR-19`, `FR-21`, `FR-25`, `FR-29`, `FR-35`, `FR-36`, `FR-39`) | **`1 NOT_TESTED`** (`NFR-4` soak 24h) | **`0 VERIFIED` tự phong**.
  - Các thành phần ngoài scope (`OCT`, `DICOM/FHIR`, `Production Billing`, `ICDR clinical calibration`) được tách rõ trong các mục `PARTIAL` tương ứng.
- **Đặc tả Use Case & Từ điển dữ liệu**:
  - [`admin_configuration_use_cases_v0.1.md`](../requirements/admin_configuration_use_cases_v0.1.md)
  - [`clinic_campaign_use_cases_v0.1.md`](../requirements/clinic_campaign_use_cases_v0.1.md)
  - [`profile_billing_notification_design_v0.1.md`](../requirements/profile_billing_notification_design_v0.1.md)
  - [`notification_chat_business_design_v0.1.md`](../requirements/notification_chat_business_design_v0.1.md)

### 3.2. Quyết định Kiến trúc (`ADR`)

| Tài liệu / Quyết định | Phạm vi & Nội dung chính | Vị trí & Trạng thái hiện tại |
|---|---|---|
| **ADR-004** | Lưu trữ riêng tư Azure Blob/Azurite (`aura-originals`, `aura-annotations`, `aura-reports`), tách schema `identity`/`profile`/`analysis`/`billing`/`notification`, DB roles runtime tối thiểu (`aura_<service>_app`), không FK xuyên schema, service JWT RS256 fail-closed | **Merged trên `develop`**: [`docs/adr/ADR-004-private-storage.md`](../adr/ADR-004-private-storage.md) |
| **ADR-005 (D1–D6)** | D1: Single-SHA manifest; D2: Authoritative Context Resolution (cấm tin header `X-Clinic-Context-Id`/URL SAS cho PHI, revoke tức thì kể cả socket mở); D3: PostgreSQL là nguồn sự thật, Redis rebuildable, outbox/inbox idempotent; D4: Đổi status phải qua contract; D5: `unavailable = null + reason`, `binaryDR != ICDR`; D6: Role chuẩn & audit non-PHI | **Merged trên `develop` (`ae2da13`, PR #135)**: [`ADR-005`](../adr/ADR-005-shared-design-decisions-d1-d6.md), [`sad_v1.0.md`](../design/sad_v1.0.md) |
| **NFR-9 Amendment (30/11/2026)** | Xác nhận `XTS-AES 128` tối thiểu (`method 6`), 100%, Protection On, TLS 1.2+ | **Merged trên `develop`**: [`docs/requirements/nfr9_xts128_amendment_20261130.md`](../requirements/nfr9_xts128_amendment_20261130.md) |

### 3.3. Thiết kế Hướng đối tượng & Biểu đồ UML (`docs/design/` & `docs/api/`)

1. **Tách biệt Domain & ranh giới Microservices (`NFR-17`)**:
   - **API Gateway** (`src/gateway/AURA.ApiGateway`): YARP reverse proxy, Firebase bearer authentication, strip/reject forged internal headers, correlation ID & rate limiting (không sở hữu business DB).
   - **Identity API** (`src/services/AURA.Identity.Api`): `identity.*` schema, ánh xạ `firebase_uid -> account_id`, global roles (`PATIENT`, `DOCTOR`, `SYSTEM_ADMIN`), cấp RS256 service JWT (`ServiceTokenIssuer`).
   - **Profile API** (`src/services/AURA.Profile.Api`): `profile.*` schema, multi-tenant clinics (`CLINIC_ADMIN`, `DOCTOR`, `STAFF`), patient registry, doctor assignments, camera grants, authoritative resolver (`/internal/v1/profile/clinic-access/resolve`), privacy export/erase & tombstones (`024`/`025`).
   - **Analysis API & Worker** (`src/services/AURA.Analysis.Api`, `src/services/Aura.Worker.Analysis`): `analysis.*` schema, durable upload planning + recovery journal, transactional outbox (`OutboxPublisher`), fenced job leases (`JobRepository`, `LeaseHeartbeat`), AI contract validator (`AiResultValidator`), append-only doctor review (`BaseVersion` optimistic locking), immutable report snapshots (`ReportSnapshotDigest`) & PDF/CSV renderer (`MedicalReportPdfRenderer`, `ExportService`).
   - **Billing API** (`src/services/AURA.Billing.Api`): `billing.*` schema, Sandbox wallets/packages, reservation hold (`RESERVED -> CAPTURED | RELEASED`), idempotent settlement inbox (`AnalysisSettlementWorker`), reconciliation đối với `UNKNOWN`.
   - **Notification API** (`src/services/AURA.Notification.Api`): `notification.*` schema, AES-GCM encrypted FCM device tokens, generic non-PHI inbox & push dispatcher, `ADMIN_DECISION` pull collector (`profile:notify`), Consultation SignalR hub (`IConsultationDeliveryAuthorizer` kiểm quyền hiện hành & revoke socket).
   - **AI Core** (`src/ai-core`): Python 3.12 FastAPI REST nội bộ (`contracts/ai-openapi-1.4.yaml`; `ai-openapi-1.3.yaml` giữ cho tương thích kết quả lịch sử), RS256 service JWT auth, `Frangi v0.2` + `RRWNet RITE` + `LU-Net v2` + `ResNet34 APTOS A` (`FUNDUS_FOV_PAD_384_V1`, `384x384`, Grad-CAM `384x384`; HRF224/mock đã gỡ bỏ), bounded concurrency (`CNN_SLOT`), từ chối `OCT` (`422`) và cấu hình `mock`/`hrf` cũ (`503`).
   - **Web SPA** (`src/web/aura-web`): React 19 + TypeScript + Vite SPA, tách biệt API clients, auth/route guards cho 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`), hiển thị V2 disclaimers & `unavailable = null + reason`.

2. **Các Mẫu Thiết kế Hướng đối tượng (OOP Design Patterns) được chứng minh trong mã nguồn**:
   - **Ports & Adapters / Repository Pattern**: `IUploadRepository`, `IUploadRecoveryJournal`, `IJobRepository`, `IAnalysisRepository`, `IDoctorReviewRepository`, `ICreditReservations` với Postgres adapters (`PostgresUploadRepository`, `JobRepository`, `AnalysisRepository`, `PostgresDoctorReviewRepository`, `CreditReservationRepository`).
   - **Strategy Pattern (DI Storage Selection)**: `IPrivateFileStorage` chuyển đổi giữa `AzureBlobPrivateFileStorage` và `LocalPrivateFileStorage` không sửa callers.
   - **Application Orchestration & Single Responsibility**: `DurableUploadService`, `UploadPlanningService`, `JobProcessor`, `DoctorReviewService`, `AnalysisReportService`, `NotificationPrivacyService`, `CreditSettlementService`.
   - **Optimistic Concurrency & Fencing**: `DOCTOR_REVIEW (baseVersion -> row_version + 1)` trả `409 Conflict` khi stale; `ANALYSIS_JOB.fencing_token` chặn worker quá hạn lease ghi đè kết quả.
   - **Transactional Outbox & Idempotent Inbox**: `OutboxPublisher` (analysis) + `BILLING_SETTLEMENT_INBOX` (billing) + `(account_id, event_id)` dedup (notification) bảo đảm at-least-once an toàn khi replay.

3. **Chỉ mục Biểu đồ UML thật trong Repository**:

| Loại UML | Phạm vi mô tả | File & Dòng trong Git |
|---|---|---|
| **Component / Deployment Flowchart** | Kiến trúc 5 tầng Web, NiFi, YARP Gateway, 6 .NET services + AI Core, PostgreSQL/RabbitMQ/Redis/Azurite, Monitoring | [`README.md#L25-L88`](../../README.md#L25-L88) |
| **ERD + Data Dictionary** | Multi-tenant schema `identity`, `profile`, `analysis`, `billing` & logic cross-service | [`scrum404_backend_oop_design.md#L32-L168`](../design/scrum404_backend_oop_design.md#L32-L168), [`identity_profile_clinic_erd_and_data_dictionary.md#L27-L420`](../design/identity_profile_clinic_erd_and_data_dictionary.md#L27-L420), [`campaign_management_sequence.md#L17-L66`](../design/campaign_management_sequence.md#L17-L66) |
| **Class Diagram (OOP Interfaces & Adapters)** | Analysis Upload/Worker/Report/Settlement classes & DIP ports; Worker Job/Outbox/Report classes | [`scrum404_backend_oop_design.md#L175-L245`](../design/scrum404_backend_oop_design.md#L175-L245), [`analysis_worker_report_architecture.md#L16-L59`](../design/analysis_worker_report_architecture.md#L16-L59) |
| **State Machine Diagram** | Vòng đời `AnalysisProcessing`, `AnalysisJob` (fenced lease / retry), `DoctorReview`, `BillingReservation` (`RESERVED`/`CAPTURED`/`RELEASED`) | [`scrum404_backend_oop_design.md#L261-L282`](../design/scrum404_backend_oop_design.md#L261-L282), [`analysis_worker_report_architecture.md#L68-L101`](../design/analysis_worker_report_architecture.md#L68-L101) |
| **Sequence Diagram** | Upload -> Reserve -> Outbox -> Worker -> AI -> Settlement; Doctor Review 409 & Report Download; Screening Campaign Access; Identity/Profile Auth & Revocation | [`scrum404_backend_oop_design.md#L289-L359`](../design/scrum404_backend_oop_design.md#L289-L359), [`analysis_worker_report_architecture.md#L127-L214`](../design/analysis_worker_report_architecture.md#L127-L214), [`campaign_management_sequence.md#L140-L315`](../design/campaign_management_sequence.md#L140-L315), [`identity_profile_sequences_sprint3.md#L16-L190`](../api/identity_profile_sequences_sprint3.md#L16-L190) |

---

## 4. Evidence Index Thống nhất (Contracts, Migrations, Config, Models, Verification Runs)

### 4.1. Contracts, Migrations & Model Configuration Manifests (`NFR-23`)

| Nhóm Manifest | Chi tiết & Phiên bản hiện hành | Vị trí Nguồn |
|---|---|---|
| **OpenAPI & Event Contracts** | `identity-openapi.yaml`, `profile-openapi.yaml` (gồm `GET /api/v1/clinics?includePending=true` và privacy export/erase), `analysis-openapi-0.9.yaml`, `billing-openapi.yaml`, `notification-openapi.yaml`, `campaign-openapi.yaml`, `doctor-review-openapi.yaml`, `admin-decisions-openapi.yaml`, `audit-openapi.yaml`, `ai-openapi-1.4.yaml` + `ai-request/response-1.4.schema.json` (`1.3` giữ tương thích lịch sử), `consultation-hub-v1.schema.json`, `payment-success-1.0.schema.json` | [`contracts/`](../../contracts/), [`scripts/validate_openapi.py`](../../scripts/validate_openapi.py), [`scripts/validate_adr005_contracts.py`](../../scripts/validate_adr005_contracts.py) |
| **PostgreSQL Migration Plan** | **52 bước có thứ tự tường minh** trong `Initialize-AuraDevDatabase.ps1` (gồm `024_privacy_requests_and_tombstones.sql`, `025_privacy_durable_lease_and_progress.sql`, `analysis/015_analysis_privacy_hardening.sql`, `026_privacy_restore_cleanup.sql`, `analysis/016_analysis_privacy_restore_cleanup.sql`, re-apply `015_runtime_boundary_hardening.sql` & `022_release_runtime_audit_hardening.sql` cuối cùng) | [`infra/postgres/migrations/`](../../infra/postgres/migrations/), [`scripts/dev/Initialize-AuraDevDatabase.ps1`](../../scripts/dev/Initialize-AuraDevDatabase.ps1) |
| **AI Model & Artifact Manifests** | `ResNet34 APTOS A` (`FUNDUS_FOV_PAD_384_V1`, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`), `RRWNet RITE AVR`, `LU-Net v2 ONNX`, `Frangi v0.2` (`ai-frangi.yaml`), 4 cohort phân tách (`CHASE_DB1`, `HRF45`, `AVRDB100`, `Iowa40=NOT_TESTED`); **không đóng gói `Iowa40` hay credential** | [`src/ai-core/config/artifact-manifests.json`](../../src/ai-core/config/artifact-manifests.json), [`docs/benchmarks/w8_current_serving_registry_v1.1.json`](../benchmarks/w8_current_serving_registry_v1.1.json), [`docs/benchmarks/w8_artifact_registry_v1.0.json`](../benchmarks/w8_artifact_registry_v1.0.json) *(snapshot lịch sử)*, [`docs/benchmarks/w8_v2_acceptance_summary.json`](../benchmarks/w8_v2_acceptance_summary.json), [`docs/data_cards/w8_artifact_reproducibility_guide.md`](../data_cards/w8_artifact_reproducibility_guide.md) |
| **Dependency Locks & Runtime Images** | `.NET` `global.json`, Python `src/ai-core/requirements.lock` + `.python-version` (`3.12`), Frontend `src/web/aura-web/package-lock.json` + `.nvmrc`, `compose.yaml` (9 app services + `postgres:17`, `rabbitmq:4`, `redis:7.4`, `azurite:3.33.0`) | [`compose.yaml`](../../compose.yaml), [`src/ai-core/requirements.lock`](../../src/ai-core/requirements.lock), [`src/web/aura-web/package-lock.json`](../../src/web/aura-web/package-lock.json) |
| **Non-PHI Audit & Privacy** (`NFR-18`) | `AuditEventDto` SHA-256 `resourceIdHash`, `AURA.Common.Audit`, unlink FK `analysis.audit_events` khi erase, tombstone anti-resurrection trước `ProvisionProfileAsync` & `RestoreFromIdentityAsync`, `PrivacyDbChecks` | [`src/common/AURA.Common.Audit/`](../../src/common/AURA.Common.Audit/), [`src/services/AURA.Profile.Api/ProfileRepository.Security.cs`](../../src/services/AURA.Profile.Api/ProfileRepository.Security.cs), [`src/services/AURA.Notification.Api/NotificationPrivacyService.cs`](../../src/services/AURA.Notification.Api/NotificationPrivacyService.cs) |

### 4.2. Bằng chứng Thực thi Trực tiếp trên GitHub Actions & Cục bộ (Candidate `e97241c` — PR #132)

> **Minh bạch nguồn bằng chứng**: Các kết quả dưới đây phân tách rõ giữa (A) GitHub Actions CI chạy trực tiếp trên PR #132 (`e97241c3d31ef89551f24a7cffc7fec861138b34` trên nền `develop@ecb8606`), (B) kiểm tra cục bộ trên nhánh hiện hành, và (C) failure kế thừa từ `develop` / phần chưa đóng.

| Workflow / Suite | Run ID / Lệnh | Kết quả Thực tế | Phạm vi & Ghi chú Bất biến |
|---|---|---|---|
| **Repository checks** | GH Actions [`46832319209`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319209) (job `143292193642`) | **PASS (`8s`)** | `git diff --check` và zero conflict markers trên `ecb8606..e97241c` |
| **Sprint 3 handoff contracts** | GH Actions [`46832319106`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319106) (job `143292193318`) | **PASS (`15s`)** | `validate_handoff.py` & `validate_adr005_contracts.py` PASS |
| **ADR005 PostgreSQL acceptance** | GH Actions [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013) (job `143292193505`) | **PASS (Steps 1..26 & 49..53)** | Chạy `postgres:17`, RabbitMQ 4, Azurite, Redis cô lập: fresh & upgrade migrations, Backup/Recovery, `Analysis.Api.Tests`, `Billing.Api.Tests` (`BillingPrivacyPostgresTests`), `Worker.Analysis.Tests`, `M1.RegressionTests`, `ConsultationChecks --require-postgres`, `Profile.MultiTenantChecks --database` (`W7M603PrivacyDbChecks`), `Notification.InboxChecks`, và `ConsultationChecks --database` (`PrivacyDbChecks`). **Đóng `S7-PRIVACY-DB-RETEST`.** |
| **AURA CI (5/5 Jobs)** | GH Actions [`46832319173`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319173) | **PASS (5/5 jobs)** | `.NET build` (`1m 37s`), `Python tests` (`1m 13s`), `M5 protected UI contract journeys` (`1m 57s`, gồm `m5-mock` + `TC-W7-M6-04`), `React lint test and build` (`42s`), `Docker and Gateway checks` (`3m 51s`, `Test-AuraRealAiSmoke.ps1` chạy `frangi` thật không mock + failure/recovery `502 -> Healthy`) |
| **M1 Sprint 7 security** | GH Actions [`46832319131`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319131) | **FAIL (Pre-existing `develop@ecb8606`)** | Thất bại ở 3 job (`research-image-security`, `web-image-security`, `source-security`) — **khớp 100% với `develop@ecb8606`** (Run [`46791842306`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46791842306)), không phải lỗi do thay đổi M6 |
| **Local `.NET` & DevEnv (`HEAD`)** | `MultiTenantChecks --benchmark-w7m602`; `DevEnvironment.Checks/Run-Checks.ps1`; *(kế thừa build/non-DB từ `e97241c`: `dotnet build`, `ConsultationChecks`)* | **PASS (non-DB; `W7-M6-02` live SLO `DEFERRED_REMEASUREMENT`)** | `MultiTenantChecks`: `38/38` model + `W7-M6-01`/`03` HTTP PASS; `W7M602ResolverBenchmark` HTTP (`0.0346ms`/`0.0371ms`) chỉ là microbenchmark `FastIdentityHandler` trong process (số live M1 dưới tải đo `6.5139ms` / `5.8304ms > 5ms` tại [`m1_sprint7_acceptance_20261202.md`](m1_sprint7_acceptance_20261202.md), hoãn đo lại); `DevEnv`: `68/68` PASS |
| **Local Python & Frontend (`HEAD`)** | `verify_w8_m6_01_report.py --verify`; `test_w8_m6_01_report.py`; `test_sprint7_entry_gate.py`; `verify_w8_v2_acceptance.py --verify`; `validate_openapi.py`; `oxlint` + `vitest run --maxWorkers=2` | **PASS (5 skipped Vitest)** | `W8-M6-01` verifier **PASS** + `4/4` OK; `test_sprint7_entry_gate.py` `14/14` OK; `W8-M4-02` acceptance **PASS** (`SCRUM-373=OPEN_NOT_PASSED`); OpenAPI 0.9 **PASS**; `oxlint` `0 errors (14 warnings)`; `Vitest` **`58/59` files (`567/572` passed, `5` skipped tại `aptosIntegration.test.ts`)** |
| **Release Gate Verifier** | `python scripts/release/verify_sprint7_entry_gate.py` | **FAIL (Fail-closed đúng thiết kế)** | `openBlockers: []`, `openP0P1Defects: [S7-CLUSTER-E2E-GAP]` (`1` P1 mở, `S7-PRIVACY-DB-RETEST` đã `CLOSED`, `S7-PRIVACY-RESTORE-CLEANUP` P2), `migrationCount: 52`, từ chối ký PASS khi chưa có `--candidate-manifest` đủ 9+1 image digests |

### 4.3. Kiểm thử Thiết kế `TC-W8-M6-01` (Positive trước Negative, không bỏ qua Gate)

- **`TC-W8-M6-01` Verification Script**: [`scripts/release/verify_w8_m6_01_report.py`](../../scripts/release/verify_w8_m6_01_report.py) & Unit Tests [`scripts/release/test_w8_m6_01_report.py`](../../scripts/release/test_w8_m6_01_report.py):
  - **Positive checks (chạy trước)**:
    1. Kiểm tra toàn bộ đường dẫn tài liệu, contract, migration, test và script được liệt kê trong Evidence Index của báo cáo `W8-M6-01` đều tồn tại thật trong workspace.
    2. Xác minh `docs/requirements/requirements_traceability_matrix_v0.2.md` đủ đúng `62` yêu cầu (`FR-1..FR-39`, `NFR-1..NFR-23`, không trùng, không thiếu), và không có yêu cầu nào giả mạo `OCT`/`DICOM/FHIR`/`Production Billing` thành hoàn thành.
    3. Xác minh `SCRUM-373` giữ `OPEN`/`OPEN_NOT_PASSED` (`autoCloseAllowed=false`) trên cả `sprint7-entry-gate.json`, `w8_v2_acceptance_summary.json` và báo cáo `W8-M6-01`.
    4. Xác minh trạng thái mock đã gỡ bỏ hoàn toàn khỏi mô tả runtime hiện hành (không còn khẳng định "runtime hiện dùng Mock" ngoài ngữ cảnh lịch sử đã gắn nhãn).
    5. Xác minh không có private keys, password thật, token thật, hoặc đường dẫn dataset hạn chế `Iowa40` nội bộ bị đưa vào báo cáo.
  - **Negative controls (chạy sau positive)**:
    1. Chèn link file không tồn tại vào báo cáo -> fail-closed.
    2. Giả lập chuyển `SCRUM-373` sang `CLOSED` hoặc tự ghi `100% VERIFIED` -> fail-closed.
    3. Chèn mô tả runtime AI luôn mock chưa gắn nhãn lịch sử hoặc mẫu chuỗi secret (`BEGIN PRIVATE KEY`) -> fail-closed.

---

## 5. Danh mục Phần Còn Mở trước Bàn giao Sản phẩm Cuối

1. **Candidate Manifest 9+1 images & Live Full-Cluster (`S7-CLUSTER-E2E-GAP` — M1/M2/M5/M6)**: Cần build & inspect đủ 9 application images + `postgres` trên cùng một candidate SHA bằng `create_candidate_manifest.py --mode TEST --require-release` kèm bằng chứng full-cluster live (PDF live, worklist, Result p95 < 3s, FCM device click, NFR-4 24h soak) rồi chạy `verify_sprint7_entry_gate.py --strict`.
2. **Phối hợp M6–M2–M5 & Privacy Restore (`S7-PRIVACY-RESTORE-CLEANUP`)**: Kế hoạch phối hợp chi tiết được chốt tại [`m6_m2_coordination_and_acceptance_plan.md`](../development/m6_m2_coordination_and_acceptance_plan.md). Phần cleanup DB/Blob/token (`026`, `analysis/016`, `Test-PrivacyRestoreReconcile.ps1`) đã có trên `develop`, nhưng restore có **Redis thật**, hai lượt owner drain và hồi quy M2 (worklist có patient 201, history, recovery) đã PASS local theo biên bản 05/12. CI mới và browser/live chung candidate vẫn OPEN; không gộp TestServer vào nghiệm thu Firebase.
3. **Bàn giao chương M2 Billing/Notification/Chat (`W8-M2-04` / `SCRUM-421`)**: Chương M2 đã được bổ sung tại [`w8_m2_04_billing_fcm_consultation.md`](w8_m2_04_billing_fcm_consultation.md). Evidence ở các báo cáo nguồn thuộc các ngày/candidate khác nhau; cần common candidate manifest nếu dùng làm release acceptance.
4. **Scientific Gate `SCRUM-373` (Ngoài scope phần mềm V2)**: Giữ nguyên **`OPEN_NOT_PASSED`** cho tới khi có tập `Iowa40` chuẩn ngoài và đạt `|bias| <= 0.02`.

---

## 6. Markdown Sẵn Sàng Dán Lên Jira Comment & GitHub Pull Request

### 6.1. Jira Comment (`W8-M6-01`)

```markdown
*W8-M6-01 (TC-W8-M6-01) — Báo cáo Môn học & Evidence Index Thống nhất (M6)*

* *Jira*: SCRUM-431 (đồng bộ cùng W8-M6-03 / SCRUM-432)
* *Baseline & Candidate Provenance*:
  * Baseline `16/11`: `develop@c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101).
  * Receipt lịch sử PR #132 (`W7-M6-05`): `feature/W7-M6-05-rtm-verification@e97241c3d31ef89551f24a7cffc7fec861138b34` trên nền `develop@ecb86062bbfff39009d7304a788757eb4363f3dd`.
  * Baseline `develop` hiện hành: `develop@289cd4cb1221dc08b4fb3d4f8492b0c55cb06e6b` (đã hợp nhất `W8-M1-03` PR #135 & `W8-M4` PR #140).
  * Mốc kế hoạch (UTC+7): Feature Freeze `20/11 18:00` · QA Gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn `< 29/11`.
* *Bất biến bắt buộc*: Scope V2 (`FUNDUS` + Sandbox `TEST` + `unavailable = null + reason`); `OCT` (`FR-2`), `DICOM/FHIR` (`NFR-20`), Production Billing (`FR-11`/`FR-28`) giữ `DEFERRED`; `SCRUM-373` giữ `OPEN` (`autoCloseAllowed=false`); `binaryDR != ICDR`; không tự đóng Jira khoa học; `AURA_AI_ENGINE=mock` đã gỡ (`503 SERVICE_NOT_READY`).

*Đầu ra & Rà soát Tài liệu*:
* Tạo mới `docs/testing/w8_m6_01_coursework_report_and_evidence_index.md` tổng hợp đủ SRS 0.2, RTM v0.2 (62 ID), ADR (`ADR-004` + trạng thái `ADR-005`), OOP Architecture & UML inventory (`erDiagram`, `classDiagram`, `stateDiagram-v2`, `sequenceDiagram`), Source/Contracts/50 Migrations/Model Manifests, GitHub Actions + Local Evidence Index, và `TC-W8-M6-01`.
* Tạo mới kiểm định tự động positive/negative `scripts/release/verify_w8_m6_01_report.py` & `scripts/release/test_w8_m6_01_report.py`.
* Đính chính mô tả AI mock lịch sử tại `docs/api/ai_service_contract.md`, `docs/ai/ai_review_and_risk_plan.md`, `docs/data_cards/dataset_card.md`, `docs/testing/w7_m6_04_verification_report.md`; chỉnh liên kết ZIP ngoài Git tại `docs/requirements/srs_v0.2.md`; thêm bảng quy đổi placeholder Jira tại `docs/development/KE_HOACH_CHI_TIET_SPRINT_5_6_7.md`.
* Cập nhật đóng `S7-PRIVACY-DB-RETEST` (P1) sau khi `ADR005 PostgreSQL acceptance` Run `46832319013` (`e97241c`) PASS toàn bộ 4 suite Postgres privacy (`sprint7-entry-gate.json`, `w7_m6_04_defect_log.md`, `w7_m6_05_rtm_verification_report.md`, `requirements_traceability_matrix_v0.2.md`); giữ `S7-CLUSTER-E2E-GAP` ở `OPEN`.

*Đối soát Phụ thuộc Tiên quyết*:
* `W7-M6-05` (`SCRUM-415`): Có & đã kiểm định (`62/62` IDs: `53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED`).
* `W8-M1-03` (`SCRUM-417`): Đã hợp nhất vào `develop` (`ae2da13`, PR #135: `sad_v1.0.md`, `ADR-005-shared-design-decisions-d1-d6.md`, `w8_m1_architecture_acceptance.md`).
* `W8-M2-02` (`SCRUM-419`): Đã có trên `develop` (`docs/design/analysis_worker_report_architecture.md`, `docs/development/scrum419_analysis_worker_report_guide.md`).
* `W8-M2-04` (`SCRUM-421`): Chương tài liệu W8 của M2 có tại [`w8_m2_04_billing_fcm_consultation.md`](w8_m2_04_billing_fcm_consultation.md); không thay thế bằng chứng release gate cần một candidate chung.
* `W8-M4-02` (`SCRUM-424`): Đã có trên `develop` (`PR #140` đồng bộ serving A384 & `ai-openapi-1.4`) & `verify_w8_v2_acceptance.py --verify` *PASS*.

*Kết quả Kiểm tra Thực tế*:
* GH Actions PR #132 (`e97241c` — trước commit doc W8-M6-01): `Repository checks` (`46832319209`), `Sprint 3 handoff contracts` (`46832319106`), `ADR005 PostgreSQL acceptance` (`46832319013`), `AURA CI` (`46832319173`, 5/5 jobs) đều *PASS*; `M1 Sprint 7 security` (`46832319131`) *FAIL* ở 3 job khớp hệt `develop@ecb8606` (`46791842306`).
* Cục bộ trên nhánh `fix/W8-M6-01-coursework-report-evidence`: `verify_w8_m6_01_report.py --verify` (*PASS*), `test_w8_m6_01_report.py` (*4/4 OK*), `test_sprint7_entry_gate.py` (*14/14 OK*), `verify_w8_v2_acceptance.py --verify` (*PASS*), `validate_openapi.py` (*PASS*), `DevEnvironment.Checks` (*68/68 PASS*), `MultiTenantChecks --benchmark-w7m602` (*38/38 model + HTTP PASS, warm p95 0.0346ms/0.0371ms < 5ms*), `oxlint` (*0 errors, 14 warnings*), `Vitest` (*58/59 files, 567/572 passed, 5 skipped tại `aptosIntegration.test.ts`*), `verify_sprint7_entry_gate.py` (*FAIL fail-closed do thiếu `--candidate-manifest`, 1 P1 mở `S7-CLUSTER-E2E-GAP`*).
```

### 6.2. GitHub Pull Request (theo `.github/pull_request_template.md`)

```markdown
## Task Jira
- Ma task: W8-M6-01 (SCRUM-431)
- Link Jira: https://nguyentruonghau2202.atlassian.net/browse/SCRUM-431

## Muc dich
Tong hop SRS 0.2, RTM v0.2 (62 ID), ADR, UML, source, contracts, migrations, model manifests va bang chung kiem thu thanh Bao cao Mon hoc & Evidence Index thong nhat (`W8-M6-01` / `TC-W8-M6-01`), dong thoi loai bo mo ta runtime AI luon mock va doi soat trung thuc trang thai cac task phu thuoc chua merge / chua co trong Git.

## Thay doi
- Tao `docs/testing/w8_m6_01_coursework_report_and_evidence_index.md` trinh bay day du theo rubric hoc phan Xay dung Phan mem Huong doi tuong (`NFR-17`, `NFR-18`, `NFR-23`), gan baseline/candidate SHA, bất biến V2 (`FUNDUS + Sandbox + explicit unavailable`, `OCT`/`DICOM-FHIR`/`Prod Billing` = `DEFERRED`, `SCRUM-373` = `OPEN`), va mau comment Jira/PR.
- Tao `scripts/release/verify_w8_m6_01_report.py` va `scripts/release/test_w8_m6_01_report.py` kiem dinh tu dong positive/negative cho `TC-W8-M6-01` (ton tai file thật, du 62 ID RTM, giu `SCRUM-373` OPEN, khong mo ta mock runtime hien hanh, khong ro ri credential/Iowa40).
- Chinh sua cac mo ta mock/link lich su de khong hieu nham runtime hien tai van mock hay task chua tao da ton tai: `docs/requirements/srs_v0.2.md`, `docs/development/KE_HOACH_CHI_TIET_SPRINT_5_6_7.md`, `docs/api/ai_service_contract.md`, `docs/ai/ai_review_and_risk_plan.md`, `docs/data_cards/dataset_card.md`, `docs/testing/w7_m6_04_verification_report.md`.
- Dong nhat trang thai `S7-PRIVACY-DB-RETEST` (`CLOSED` nho GH Actions `ADR005` Run `46832319013` tren `e97241c`) va giu nguyen `S7-CLUSTER-E2E-GAP` (`OPEN`) tai `scripts/release/sprint7-entry-gate.json`, `docs/testing/w7_m6_04_defect_log.md`, `docs/testing/w7_m6_05_rtm_verification_report.md`, `docs/requirements/requirements_traceability_matrix_v0.2.md`.

## Kiem tra
- Lenh hoac cac buoc da chay:
  - `python scripts/release/verify_w8_m6_01_report.py --verify`
  - `python scripts/release/test_w8_m6_01_report.py -v`
  - `python scripts/release/test_sprint7_entry_gate.py -v`
  - `python scripts/release/verify_sprint7_entry_gate.py`
  - `python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify`
  - `python scripts/validate_openapi.py`
  - `powershell -ExecutionPolicy Bypass -File tests/AURA.DevEnvironment.Checks/Run-Checks.ps1`
  - `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release --no-build -- --benchmark-w7m602`
  - `cd src/web/aura-web && npm run lint && npx vitest run --maxWorkers=2`
  - `git diff --check develop`
- Ket qua thuc te:
  - `verify_w8_m6_01_report.py --verify`: PASS (toan bo link hop le, 62/62 ID RTM, SCRUM-373 OPEN, khong ro ri credential/Iowa40).
  - `test_w8_m6_01_report.py`: 4/4 OK (positive + negative controls).
  - `test_sprint7_entry_gate.py`: 14/14 OK; `verify_sprint7_entry_gate.py`: FAIL dung co che fail-closed do thieu `--candidate-manifest` (`openBlockers: []`, `openP0P1Defects: [S7-CLUSTER-E2E-GAP]`, `migrationCount: 50`).
  - `verify_w8_v2_acceptance.py --verify`: PASS (`SCRUM-373=OPEN_NOT_PASSED`); `validate_openapi.py`: PASS.
  - `DevEnvironment.Checks/Run-Checks.ps1`: PASS (68 checks).
  - `AURA.Profile.MultiTenantChecks -- --benchmark-w7m602`: 38/38 model + HTTP checks PASS; warm p95 `0.0346ms` (`1200`) / `0.0371ms` (`2000`) `< 5ms` (`--database` skipped cuc bo, da PASS tai GH Actions ADR005 Run `46832319013`).
  - Frontend: `oxlint` 0 errors (14 warnings); Vitest `58/59` files (`567/572` passed, 5 skipped tai `src/api/aptosIntegration.test.ts`).
  - `git diff --check develop`: exited 0.
- Phan chua kiem tra:
  - `AURA.Profile.MultiTenantChecks -- --database` va cac suite Docker/PostgreSQL chua chay lai truc tiep tren may Windows cuc bo do Docker daemon tat; bo DB privacy & integration da PASS tren GH Actions PR #132 (`e97241c`: `ADR005` Run `46832319013`, `AURA CI` Run `46832319173`) va se chay lai tren CI cho PR nay.
  - Full 9-image candidate manifest (`S7-CLUSTER-E2E-GAP`) va `M1 Sprint 7 security` (loi pre-existing tren `develop@ecb8606`) van con mo.

## Anh huong
- Khong thay doi runtime API, database schema hay bien moi truong; chi bo sung bao cao kiem dinh, chi muc bang chung va script/test kiem tra tinh toan ven tai lieu.

## Checklist
- [x] Da tu kiem tra thay doi
- [x] Khong chua mat khau, token hoac du lieu benh nhan
- [x] Da ghi ket qua kiem tra thuc te
- [ ] Da lien ket tai lieu Confluence neu co
```
