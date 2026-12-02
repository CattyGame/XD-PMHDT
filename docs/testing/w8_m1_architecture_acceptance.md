# TC-W8-M1-03 — đối chiếu kiến trúc, ADR và release notes

**SCRUM-417 · M1 · cập nhật 02/12/2026 · source review, không là phê duyệt release.** Bản tích hợp dựa trên develop5ce676a; model A384/AI1.4, privacy hardening và50 migrations. Các links rehearsal29–30/11 bên dưới là lịch sử, không là phép đo candidate mới.

## Checklist D1–D6

| Quyết định | Tài liệu và source được đối chiếu | Bằng chứng / giới hạn |
|---|---|---|
| D1 baseline | [SAD](../design/sad_v1.0.md), [release tooling](../../scripts/release/release_candidate.py), [installer](../../scripts/release/install_candidate.py) | Pin app SHA/tree, manifests và tooling SHA riêng; [416](../development/m1_sprint8_scrum416_rollback_20261129.md)/[427](../development/m1_sprint8_scrum427_rehearsal_20261130.md). `releaseReady=false` |
| D2 authority | [Profile API](../../src/services/AURA.Profile.Api/Program.cs), [file endpoints](../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs), [ADR](../adr/ADR-005-shared-design-decisions-d1-d6.md) | Browser tải bytes có auth; legacy direct SAS được đánh dấu superseded. Không suy ra mọi role/revoke path đã được chạy ở task tài liệu |
| D3 persistence | [JobProcessor](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs), [M2 design](../design/scrum404_backend_oop_design.md), [outbox tests](../../src/services/AURA.Analysis.Api.Tests/Outbox/OutboxPublisherTests.cs) | Analysis owns Worker DB; fencing/inbox/outbox, Redis rebuildable; event0.8 canonical,0.7 historical |
| D4 finance | [wallet/ledger migration](../../infra/postgres/migrations/004_billing_business_schema.sql), [refund migration](../../infra/postgres/migrations/013_billing_refunds.sql), [settlement service](../../src/services/AURA.Billing.Api/Services/CreditSettlementService.cs), [consumer](../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs) | Wallet owner+environment; reserve debits available, capture delta0; release/refund tách biệt; không query cross-schema thay resolver |
| D5 admission/resume | [DurableUploadService](../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs), [endpoints](../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs), [Analysis OpenAPI](../../contracts/analysis-openapi-0.9.yaml) | Server inventory/finalize, journal cho unknown outcome; sơ đồ sequence là happy path, không bỏ qua compensation/reconciliation |
| D6 snapshots/AI | [AnalysisReportService](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs), [integrated inference](../../src/ai-core/app/services/integrated_inference.py), [release model hashes](../releases/m1_sprint8_research_candidate_20261130.md) | Bind result/review/config version; null+reason; model Kaggle mới không được promote; SCRUM-373 vẫn mở |

## Truy vết NFR và điều kiện chốt

| Yêu cầu | Đầu ra của SCRUM-417 | Chưa được task này xác nhận |
|---|---|---|
| NFR-17 modularity | SAD đủ logical/process/development/physical/+1; owners/schema/framework thực; OOP map có source và tests | Full product dependency/boundary acceptance, review nhóm và prerequisite SCRUM-416 |
| NFR-18 logging/audit | Shared audit transport/persistence và correlation trong Gateway có source; monitoring là overlay tùy chọn | Centralized log deployment, redaction/retention/access trên môi trường nhận chưa được chạy lại |
| NFR-23 provenance | App vs tooling identity, model/config hashes, immutable report snapshot và RTM M4 được liên kết | Toàn bộ FR/NFR, v0.2 external RTM và acceptance liên module |

[SRS v0.2](../requirements/srs_v0.2.md), [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md) và [evidence index](w8_m6_01_coursework_report_and_evidence_index.md) hiện có trong repo; RTM v0.1 là lịch sử. [M4 inventory](../ai/w7_m4_v2_evaluation_inventory.md) giữ giới hạn khoa học. Không đổi các dòng PARTIAL/PLANNED/NOT_TESTED thành PASS chỉ từ task tài liệu.

## Thực thi kiểm chứng

Đối chiếu static: local Markdown targets, file/source/framework references, inventory13services, Mermaid syntax và contract versions; kiểm `git diff --check`, không thay bytes trong `src`, `infra`, `contracts`. Kết quả chạy và SHA thực tế phải lưu trong evidence bàn giao/PR; đoạn này là quy trình, không tự tạo kết quả PASS.

```powershell
python scripts/validate_adr005_contracts.py
python -m unittest discover -s scripts/release -p "test_*.py"
dotnet test tests/AURA.M1.RegressionTests/AURA.M1.RegressionTests.csproj
dotnet test src/services/AURA.Billing.Api.Tests/AURA.Billing.Api.Tests.csproj
```

Hai lệnh .NET phải có fixtures/env từ [ADR005 PostgreSQL workflow](../../.github/workflows/adr005-postgres.yml); chạy thiếu DB rồi có skipped tests **không đạt**. Workflow chạy fresh/upgrade migrations, regression và upload TRX/log/candidate inventory. Link CI phải trỏ đúng commit tài liệu đã đẩy; kết quả cũ của SCRUM-427 chỉ chứng minh commit cũ.

Tác giả tự review theo yêu cầu, không dùng subagent; chưa có review độc lập của nhóm. SCRUM-417 giữ chờ review/prerequisite, không tự chuyển Jira Done hoặc merge `develop`.
