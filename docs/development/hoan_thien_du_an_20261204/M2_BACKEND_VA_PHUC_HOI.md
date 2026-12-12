# M2 — Hoàn thiện backend, lịch sử và phục hồi upload

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Các checkbox là công việc đề xuất, chưa phải kết quả đã thực thi.

**Ngày đối soát:** 04/12/2026, Asia/Saigon.  
**Người phụ trách:** M2 — Võ Hữu Duy.  
**Baseline:** develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a.  
**Goal:** Backend không bỏ sót ca hợp lệ, cho bệnh nhân tìm lại kết quả cá nhân và xử lý recovery có đường kết thúc kiểm chứng được.  
**Architecture:** Sửa trong Analysis service/repository/journal hiện có; giữ service ownership, transaction, current authorization, outbox/inbox và idempotency. Không tạo thêm tầng kiến trúc chỉ để sửa lỗi.  
**Tech Stack:** .NET/Npgsql/PostgreSQL, Worker, Billing service clients, Redis/private storage.  
**Spec:** [SRS](../../requirements/srs_v0.2.md), [Analysis contract](../../../contracts/analysis-openapi-0.9.yaml), [ADR-005](../../adr/ADR-005-shared-design-decisions-d1-d6.md).

## 1. M2 làm trước những ai?

**M2 bắt đầu ngay cùng M6.** Ưu tiên chốt contract history/worklist sớm để M5 nối giao diện. M5 vẫn làm đăng ký clinic/phân công bằng API có sẵn trong lúc chờ.

| Đợt | Thứ tự |
|---|---|
| A | M2 sửa worklist, bổ sung personal history, xử lý recovery; M6 review quyền/contract. |
| Song song A | M4 đồng bộ AI; M1 chuẩn bị TEST; M5 làm UI dựa trên API hiện có. |
| B | M5 tích hợp API M2; M2 sửa lỗi phát hiện qua luồng thực. |
| C | M6 kiểm E2E; M2 chịu trách nhiệm defect backend/replay/report. |
| D | M1 khóa gói cuối cùng M6; M2 bàn giao migration/contract/receipts. |

Không bắt M5 chờ mọi việc backend mới được bắt đầu. Bàn giao từng phần đã kiểm và ghi rõ phần chưa sẵn sàng.

## 2. Ràng buộc chung

- Không tự đổi owner/tenant, bỏ authority recheck hoặc thêm positive cache có thể stale.
- Giữ null + reason, AI result bất biến, doctor review tách riêng, private download kiểm quyền hiện hành.
- UNKNOWN không là FAILED; timeout không đủ để release/refund.
- Không sửa migration đã áp dụng; chỉ thêm migration khi schema/index mới thực sự cần.
- New feature dùng feat/, bugfix dùng fix/; không dùng codex/. Chưa tạo nhánh hoặc sửa source trong lượt lập tài liệu này.
- Benchmark đã DEFERRED_BY_USER; kiểm số query và tính đúng vẫn được làm, không suy thành p95 đã đạt.
- Phạm vi là FUNDUS/Sandbox/phần mềm nghiên cứu; không tự đóng SCRUM-373.

## 3. Việc 1 — worklist không bỏ sót ca và có phân trang

**Nguồn lỗi:** [DoctorReviewService.cs](../../../src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs), class DoctorWorklistService, hiện cắt patientIds.Take(200) trước khi tìm ca.

**Tái hiện đã xác minh:** 201 bệnh nhân được phân công; 200 người đầu không có ca chờ, người thứ 201 có một ca; response items rỗng. Response hiện không có continuation. Với 200 ca còn có truy vấn/authority/detail lặp từng item.

**Files phải xem cùng nhau:**

- [DoctorReviewService.cs](../../../src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs)
- [PostgresAnalysisQueryRepository.cs](../../../src/services/AURA.Analysis.Api/Upload/PostgresAnalysisQueryRepository.cs)
- [AnalysisQueryService.cs](../../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs)
- [AnalysisEndpoints.cs](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs)
- [Analysis contract](../../../contracts/analysis-openapi-0.9.yaml)
- [DoctorReviewServiceTests.cs](../../../src/services/AURA.Analysis.Api.Tests/DoctorReviewServiceTests.cs)
- Caller M5: [doctorReview.ts](../../../src/web/aura-web/src/api/doctorReview.ts).

**Interface chốt cho M5:** giữ endpoint worklist và items hiện có; bổ sung limit mặc định 20, tối đa 100 và cursor; response bổ sung nextCursor nullable. Đây là thay đổi đề xuất, chưa tồn tại ở baseline. M2/M6 phải cập nhật canonical contract trước khi M5 sử dụng; không duy trì hai tên cursor khác nhau.

- [ ] Viết regression thất bại cho bệnh nhân thứ 201 trước khi sửa.
- [ ] Bỏ việc cắt danh sách bệnh nhân trước query; áp giới hạn lên tập ca đã được scope hợp lệ.
- [ ] Dùng thứ tự ổn định created_at + analysis_id; cursor phải ràng buộc actor/clinic/filter hoặc được kiểm lại trong cùng scope.
- [ ] Gom projection cần cho danh sách ở repository; không gọi detail toàn bộ từng ca nếu không cần.
- [ ] Cùng M6 kiểm cách gom authority. Không tối ưu bằng bỏ kiểm quyền hoặc tin tập ID từ client.
- [ ] Cập nhật contract và bàn giao ví dụ trang đầu/trang tiếp/403/503 cho M5.

**Test đạt:** ca thứ 201 xuất hiện; không mất/trùng khi timestamp bằng nhau; cross-clinic/cursor không hợp lệ bị chặn; revoke không giữ quyền cũ; số query không tăng tuyến tính theo từng ca ở phần đã gom. Query count không được gọi là benchmark latency.

## 4. Việc 2 — lịch sử phân tích cá nhân

**Khoảng trống:** [BatchProgressPage.tsx](../../../src/web/aura-web/src/pages/BatchProgressPage.tsx) chỉ nhập Batch UUID; [PatientHistoryService.cs](../../../src/services/AURA.Analysis.Api/Upload/PatientHistoryService.cs) và route history hiện yêu cầu clinic. Bệnh nhân cá nhân không có danh sách để tìm lại các lần phân tích cũ.

**Đề xuất contract mới để M2/M6 chốt trước M5:**

~~~text
GET /api/v1/analyses/me/history?limit=20&cursor=...
200 { items: [{ analysisId, batchId, processingStatus, reviewStatus, createdAt }], nextCursor: string|null }
~~~

Endpoint này là kế hoạch bổ sung, chưa được coi là đã triển khai. Giữ response nhỏ; không đưa ảnh, diagnosis hoặc download token vào list.

**Files dự kiến:**

- Sửa AnalysisEndpoints.cs, PostgresAnalysisQueryRepository.cs và contract Analysis.
- Tạo PersonalAnalysisHistoryService.cs trong thư mục Upload nếu service hiện có không diễn đạt đúng personal scope.
- Tạo PersonalAnalysisHistoryTests.cs và PersonalAnalysisHistoryPostgresTests.cs tại Analysis.Api.Tests.
- M5 sở hữu API client/page/navigation; M2 không sửa UI đồng thời với M5.

- [ ] Query theo account hiện tại + personal tenant/ownership có authority; không nhận accountId tùy ý để đổi chủ thể.
- [ ] Không nới route history clinic thành personal bằng cách bỏ điều kiện clinic.
- [ ] Giữ trang 1..100; cursor ổn định created_at + analysis_id; bảo vệ scope ở mọi trang.
- [ ] Giữ COMPLETED với AVR unavailable và LOW_QUALITY/FAILED thành các trạng thái riêng.
- [ ] Test chính chủ, người khác, clinic context giả, token cũ, trang rỗng, nhiều trang cùng timestamp.
- [ ] Bàn giao contract và dữ liệu TEST cho M5; M6 review chống lọt dữ liệu.

**Đạt khi:** người dùng quay lại không cần nhớ UUID vẫn tìm được ca cá nhân được phép; mỗi Result/PDF tiếp tục đi qua endpoint bảo vệ hiện có.

## 5. Việc 3 — recovery upload có kết quả cuối hoặc disposition rõ

**Files:**

- [DurableUploadService.cs](../../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs)
- [UploadRecovery.cs](../../../src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs)
- [PostgresUploadRecoveryRepository.cs](../../../src/services/AURA.Analysis.Api/Upload/PostgresUploadRecoveryRepository.cs)
- [ItemUploadService.cs](../../../src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs)
- [AnalysisRuntime.cs](../../../src/services/AURA.Analysis.Api/Http/AnalysisRuntime.cs)
- [DurableUploadTests.cs](../../../src/services/AURA.Analysis.Api.Tests/DurableUploadTests.cs).

**Hai tình huống cần giải quyết:**

1. Reserve/Blob đã có hiệu ứng nhưng client biến mất trước acceptance; journal có FindDueAsync, chưa có production consumer cho journal legacy.
2. A mất ACK sau put Blob, B trở thành canonical cùng ảnh; A retry có plan DUPLICATE khác frozen plan QUEUED nên HOLD. Grouped cleanup có worker nhưng retry cùng điều kiện vẫn không giải quyết sự khác nhau đó.

- [ ] Viết test kết thúc, không chỉ assert rằng chưa release. Giữ test hiện có bảo vệ UNKNOWN.
- [ ] Tận dụng journal/fencing hiện có, claim bounded và chống hai reconciler xử lý cùng attempt.
- [ ] Phân biệt accepted commit/lost ACK, known abort và UNKNOWN bằng chứng từ đúng service owner.
- [ ] Chỉ hoàn tất acceptance khi frozen plan, Blob bytes, permission và reservation binding còn hợp lệ.
- [ ] Chỉ abort/release khi có quyết định authoritative được fence; image row chưa thấy hoặc timeout không tự là bằng chứng abort.
- [ ] Nếu không đủ byte để tiếp tục, đi qua đường hủy có kiểm chứng; không tạo ảnh/kết quả giả.
- [ ] UNKNOWN chưa phân giải phải có trạng thái/alert vận hành và thao tác đối soát có audit; không tự retry vô hạn rồi báo thành công.
- [ ] Cùng M1 kiểm ledger trước-sau, exact reservation/generation, replay và crash ngay sau từng hiệu ứng.
- [ ] Kiểm cả route legacy/camera còn được đăng ký và grouped upload mới; không sửa một đường rồi bỏ đường kia.

**Đạt khi:** known cases hội tụ ACCEPTED hoặc ABORTED đúng một lần; pending thật được nhận diện rõ; không double charge/refund, xóa nhầm canonical Blob hoặc mất accepted job.

## 6. Việc 4 — đối soát review/report và demo 100 ảnh

Report version binding và download authorization đã có source/test; PDF lỗi lịch sử không được gọi là lỗi hiện tại nếu không tái hiện.

- [ ] Cùng M5/M6 kiểm hai clinician cùng base version: một thắng, một 409; AI result gốc không đổi.
- [ ] Đối chiếu result/review IDs, versions, PDF/ảnh hashes và expired/revoked/cross-tenant deny trong cùng receipt.
- [ ] Nếu hỗ trợ tái xử lý cùng analysis sang AI version mới, thêm regression stale review không gắn nhầm AIv2. Chưa xác lập caller tái xử lý hợp lệ thì ghi invariant cần làm rõ, không báo lỗi live đã chứng minh.
- [ ] Nối [demo runbook 100 ảnh](../../testing/SCRUM-420-demo-runbook.md) với inventory/evidence M1 thực tế; giữ mẫu số và categories runtime.
- [ ] Manifest PREPARED_NOT_EXECUTED không được đổi observedOutcome từ nhãn dataset; chỉ điền từ receipt chạy thật.
- [ ] Tái dùng evidence tương đương trước khi chạy lại; chỉ chạy phần thiếu/đã thay đổi.

## 7. Kiểm tra và bàn giao

Ví dụ chạy tập regression hiện có sau khi đã dựng fixture:

~~~powershell
dotnet test src/services/AURA.Analysis.Api.Tests/AURA.Analysis.Api.Tests.csproj --configuration Release --filter "FullyQualifiedName~DoctorReviewServiceTests|FullyQualifiedName~DurableUploadTests|FullyQualifiedName~PatientHistory"
~~~

Đây là lệnh dự kiến, không chứng nhận đã chạy. Test personal-history mới cần bổ sung vào filter/CI. PostgreSQL fixtures theo [ADR005 workflow](../../../.github/workflows/adr005-postgres.yml); thiếu DB không là PASS.

**Review focus:** ca ngoài trang đầu; cursor chéo quyền; lost ACK; dedupe đổi khi recovery; review/PDF khác result version. Mỗi điểm có test ở mục tương ứng.

**Bàn giao cho M5/M6/M1:**

- [ ] Contract mới và ví dụ payload/status/cursor.
- [ ] Source + tests + migration mới nếu cần, tên nhánh/PR/SHA.
- [ ] Regression đã chạy, không skip required integration.
- [ ] Receipt recovery/ledger và danh sách phần chưa kiểm; không kèm secret/PHI.

**Hoàn thành khi:** M5 dùng được API qua web, M6 xác nhận quyền/recovery/version, M1 đưa được đúng phần đã kiểm vào candidate.

**Tài liệu phối hợp:** [M1](M1_HA_TANG_VA_BAN_GIAO.md), [M4](M4_AI_VA_TAI_LAP.md), [M5](M5_GIAO_DIEN_VA_DEMO.md), [M6](M6_PHAN_QUYEN_VA_NGHIEM_THU.md).
