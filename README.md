# AURA — hệ thống nghiên cứu phân tích ảnh đáy mắt

**Tài liệu chính ngày 12/12/2026:** [báo cáo PTTK, sơ đồ, kịch bản demo và ôn tập](TAI_LIEU_CHINH.md). [Biên bản đồng bộ local](docs/development/local_github_sync_20261212.md) ghi phạm vi tài liệu và bản sửa nút Chi tiết `c6cf7e7`.

**Đối chiếu yêu cầu ngày 09/12/2026:** [62 yêu cầu và giới hạn còn mở](docs/requirements/current_status_20261209.md), [biên bản sửa backup/phân công/analytics/tài liệu](docs/development/project_readiness_fixes_20261209.md). Các dòng chưa push/chưa rollout trong hai biên bản này là snapshot ngày lập. Đến 12/12, web Docker demo tại `https://localhost:5320` đã dùng bản sửa readiness từ develop@610462a và bổ sung fix Chi tiết; bộ model giữ nguyên.

Kết quả AI thật giữ nguyên. Kết luận bệnh theo kịch bản là phần riêng, có nhãn **Kết quả giả lập** trên web/PDF, không được dùng làm bằng chứng FR-3 hoặc nhãn huấn luyện. [Cách dùng và giới hạn](docs/development/simulated_conclusions_20261209.md).

**SP26SE025 · XD-PMHDT · Jira SCRUM.** Phạm vi phần mềm môn học: FUNDUS, tài chính Sandbox/TEST và kết quả AI nghiên cứu có thể không đo được. Chưa nghiệm thu production hoặc lâm sàng.

Bản M1 Sprint 8 được đồng bộ với develop ngày **02/12/2026** trên `fix/m1-sprint8-completion`. DR hiện hành là **ResNet34 APTOS A, FOV384**; RRWNet RITE và LU-Net v2 giữ nguyên. Runtime không phục vụ mock hoặc HRF224. Xem [cấu hình AI](docs/ai/resnet34_a_only.md) và [trạng thái năm task M1](docs/development/m1_sprint8_handoff_status_20261202.md).

Nhánh `feat/m4-systemic-v1-integration` bổ sung **systemic V1** cho nhận định theo nhãn ODIR/RET-Amrita, API/web bác sĩ xác nhận hoặc chỉnh sửa từng nhãn, audit và báo cáo. CAD/tiền sử đột quỵ giữ `INSUFFICIENT_EVIDENCE`; chưa phát nguy cơ bệnh hệ thống đã được kiểm định. Xem [phạm vi và cách triển khai V1](docs/ai/systemic_v1_integration.md).

## Bộ bàn giao M1 Sprint8 — snapshot02/12, xem đối chiếu09/12 trước khi sử dụng

1. Đọc [release notes hiện hành và gate còn mở](docs/releases/m1_sprint8_research_candidate_20261202.md). Các [phép thử ngày30/11](docs/releases/m1_sprint8_research_candidate_20261130.md) thuộc candidate HRF224/45 migrations lịch sử.
2. Dùng [runbook cài TEST vào môi trường mới](docs/development/m1_sprint8_fresh_install_runbook.md), kiểm candidate/image/model/config/migration hashes và chuẩn bị secrets qua kênh private. Không có tài khoản/mật khẩu mặc định để đưa vào README.
3. Dùng [runbook release/rollback](docs/development/m1_sprint8_release_runbook.md) khi thay candidate; không xóa volumes hoặc rewrite ledger.

Sau cài có thể chạy [smoke nghiệp vụ SCRUM-428](docs/testing/m1_sprint8_smoke_runbook.md); [lượt TEST ngày30/11](docs/testing/m1_sprint8_scrum428_rehearsal_20261130.md) đã kiểm ảnh lỗi, Worker recovery, protected download và settlement/inbox. Đây là smoke trên fixture cũ, không thay nghiệm thu máy sạch.

Để trình diễn, dùng [runbook Sandbox/Chat/FCM](docs/testing/m1_sprint8_demo_runbook.md) và [trạng thái bàn giao hiện hành](docs/development/m1_sprint8_handoff_status_20261202.md). API/fixture tests, provider acceptance, device receipt và video dự phòng được ghi riêng; chưa có diễn tập thì giữ PENDING.

Lượt cài ngày 30/11 trên host có sẵn Docker/images, với volumes mới và một worker: **136,547 giây**, native sample non-mock và protected PDF. Chưa có bằng chứng máy/VM sạch, người nhận khác hoặc cold download/load. Xem [giới hạn phép thử SCRUM-427](docs/development/m1_sprint8_scrum427_rehearsal_20261130.md). Candidate vẫn `releaseReady=false`.

## Kiến trúc và công nghệ

[Tài liệu ôn vấn đáp về luồng hệ thống](docs/design/VAN_DAP_LUONG_HE_THONG_AURA.md) gồm bài trình bày hai phút, đường đi của ảnh, vai trò dịch vụ, xử lý lỗi, AI, credit, quyền bác sĩ và câu hỏi OOP thường gặp.

Bộ [Activity và Sequence hiện hành](docs/design/diagrams/README.md) gồm 36 luồng / 72 sơ đồ theo implementation ngày 06/12/2026, có HTML/SVG/PlantUML, thuyết minh và [bảng phủ FR-1–FR-39](docs/design/diagrams/COVERAGE.md). Có thể đọc [bản ghép để đưa vào báo cáo](docs/design/diagrams/AURA_ACTIVITY_SEQUENCE.md) hoặc mở [thư viện HTML](docs/design/diagrams/index.html).

[Luồng NiFi từ lúc gửi ảnh](docs/nifi/diagrams/README.md) bổ sung ba hình: đường Web/camera, các processor xử lý và nhánh Reporting receipt/retry/HOLD theo flow v2.

[SAD 4+1](docs/design/sad_v1.0.md) là mô tả hiện tại; [ADR-005 D1–D6](docs/adr/ADR-005-shared-design-decisions-d1-d6.md) là chuẩn quyết định, có nguồn gốc và bối cảnh lịch sử rõ ràng.

```mermaid
flowchart LR
    Web["React 19 / aura-web"] --> G["YARP Gateway"]
    G --> Identity["Identity API"]
    G --> Profile["Profile API"]
    G --> A["Analysis API"]
    G --> B["Billing API"]
    G --> N["Notification API"]
    A --> DB[("PostgreSQL / owned schemas")]
    A --> Q["RabbitMQ / outbox events"]
    Q --> W["Analysis Worker"]
    W --> AI["AI Core / research inference"]
    W --> DB
    A --> S["Private Blob"]
    W --> S
    A -.-> R["Redis / rebuildable cache"]
    Q --> B
    Q --> N
```

| Thành phần | Công nghệ / trách nhiệm |
|---|---|
| Web | React/ReactDOM 19.2.8 trong package manifest, TypeScript/Vite; upload/batch/review/report/inbox |
| Gateway + Identity/Profile/Analysis/Billing/Notification APIs | .NET 10; SDK pin 10.0.401; API persistence dùng Npgsql |
| Analysis Worker | .NET 8, EF Core 8/Npgsql provider, RabbitMQ.Client; claim/fencing và commit Analysis domain |
| AI Core | Python/FastAPI; Frangi morphology, RRWNet A/V + LUNetV2 OD, binary ResNet34/Grad-CAM theo artifact/profile được pin |
| PostgreSQL | 17; bootstrap local `aura_dev`; schema `identity`, `profile`, `analysis`, `billing`, `notification` |
| RabbitMQ / Redis | `4-management-alpine` / `7.4-alpine`; transport at-least-once / cache có thể dựng lại |
| Private bytes | Azure Blob adapter, local Azurite 3.33.0; originals, annotations, reports |

Candidate đã thử gồm đúng **13 service**: gateway, năm API, worker, AI Core, web và PostgreSQL/Redis/RabbitMQ/Azurite. NiFi/reporting DB và monitoring là các profile riêng, không nằm trong lượt cài 13 service này. Chi tiết ownership, ports, source và OOP ở SAD; [ERD/class/state/sequence](docs/design/scrum404_backend_oop_design.md) mô tả backend.

Base Compose dùng Rabbit management port15672, Blob10000; các API nội bộ8080, AI8000. Host ports theo profile bàn giao. Vite5173 là dev server, không phải Nginx web image. Không lấy port của profile Sprint 3 thay cho profile hiện tại.

## Luồng nghiệp vụ và giới hạn AI

- Upload kiểm resource authority, image và idempotency trước durable acceptance; journal/outbox hỗ trợ recovery. F5/progress đọc inventory server, không chỉ giữ trạng thái trong trình duyệt.
- Billing reserve rồi capture **hoặc** release theo authoritative outcome. Refund có audit riêng; không debit hai lần hoặc release chỉ vì timeout. Callback Sandbox không là bằng chứng thanh toán LIVE.
- Worker gọi **`POST /api/v1/analyze`** với service JWT. Integrated research là cấu hình trong cùng route; các route thử nghiệm riêng dưới `/api/v1/research/`.
- Result, doctor review và report snapshot giữ version binding; đọc private bytes kiểm quyền hiện hành. Admin clinic không tự có quyền bác sĩ review.
- Thiếu AVR hoặc risk giữ `null` + reason, không hiển thị `0` hoặc hiểu là nguy cơ thấp. Binary DR không là ICDR; Grad-CAM384 theo FOV pad là giải thích mô hình, không là mask tổn thương. Kết quả crop224 lịch sử giữ transform riêng. OCT chưa hỗ trợ.
- Model Kaggle mới là candidate đánh giá riêng; không tự thay weights/model hashes trong gói M1. SCRUM-373/Iowa đạt `PASS_RESEARCH_WITH_LIMITATIONS` trên35/40 theo phạm vi đã chấp nhận; vẫn `clinicalValidation=false`.

## Phát triển và kiểm thử

Mã nguồn ở `src/`, hợp đồng ở `contracts/`, migrations ở `infra/postgres/`, tooling ở `scripts/`. SDK exact ở [global.json](global.json); worker cần .NET 8 bên cạnh .NET 10. Dependencies frontend ở [package.json](src/web/aura-web/package.json); AI image dùng [Dockerfile](src/ai-core/Dockerfile) và các dependency constraints trong source.

```powershell
python scripts/validate_adr005_contracts.py
python -m unittest discover -s scripts/release -p "test_*.py"
dotnet test tests/AURA.M1.RegressionTests/AURA.M1.RegressionTests.csproj
dotnet test src/services/AURA.Billing.Api.Tests/AURA.Billing.Api.Tests.csproj
```

Hai suite .NET cần fixtures và biến môi trường như [ADR005 PostgreSQL workflow](.github/workflows/adr005-postgres.yml); thiếu DB rồi skipped không là PASS. Quy trình dựng/upgrade/test có log/TRX trong CI. [TC-W8-M1-03](docs/testing/w8_m1_architecture_acceptance.md) nối NFR-17/18/23 với tài liệu/source và phần chưa nghiệm thu.

## Lịch sử và tài liệu liên quan

Các runbook Sprint 2–3 dưới đây là tài liệu theo thời điểm; thời gian/SLA, direct-SAS, NiFi receipts hay test-account trong đó không thay acceptance của candidate hiện tại.

- [Demo Sprint 3](QUY_TRINH_DEMO_SPRINT3.md), [team handoff](docs/integration/sprint3_team_handoff.md), [camera ingestion runbook](docs/nifi/camera_ingestion_runbook_v1.2.md).
- [ADR-004 lịch sử private storage](docs/adr/ADR-004-private-storage.md); browser PHI download đã được ADR-005 D2 thay thế.
- [Kế hoạch sprint lịch sử](docs/development/KE_HOACH_CHI_TIET_SPRINT_5_6_7.md): dùng issue key thật trong Jira hiện tại thay placeholder cũ.
- [SRS v0.2](docs/requirements/srs_v0.2.md), [RTM v0.2](docs/requirements/requirements_traceability_matrix_v0.2.md), [evidence index](docs/testing/w8_m6_01_coursework_report_and_evidence_index.md). RTM v0.1 và các ZIP trước đó là lịch sử; không đổi mọi FR/NFR sang PASS.
- [Analysis OpenAPI 0.9](contracts/analysis-openapi-0.9.yaml), [AI OpenAPI 1.4](contracts/ai-openapi-1.4.yaml). AI1.3 chỉ phục vụ tương thích kết quả lịch sử.

Gate at-rest theo [sửa đổi XTS-AES 128 ngày 30/11](docs/requirements/nfr9_xts128_amendment_20261130.md), hiệu năng, security Sprint 7 và máy sạch/người nhận khác vẫn cần bằng chứng riêng. Không đổi trạng thái Jira Done hoặc coi các gate này đạt chỉ vì tài liệu/CI đã cập nhật.
