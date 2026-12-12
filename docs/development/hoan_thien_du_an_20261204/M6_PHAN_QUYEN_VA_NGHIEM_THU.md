# M6 — Hoàn thiện quyền truy cập, kiểm thử và hồ sơ nghiệm thu

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Các checkbox là công việc đề xuất, chưa phải kết quả đã thực thi.

**Ngày đối soát:** 04/12/2026, Asia/Saigon.  
**Người phụ trách:** M6 — Dung Hoang.  
**Baseline:** develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a.  
**Goal:** Các luồng mới có quyền đúng, kiểm được bằng người dùng thật và hồ sơ bàn giao phản ánh đúng phần đã chạy.  
**Architecture:** M6 review authority/contract ngay khi M2/M5 sửa, rồi điều phối E2E và cập nhật evidence/RTM sau tích hợp. Giữ ownership của từng service, không dùng SQL thủ công thay thao tác sản phẩm khi demo.  
**Tech Stack:** Identity/Profile .NET/PostgreSQL, Firebase, HTTP/SignalR, Playwright, privacy orchestration và release verifiers.  
**Spec:** [SRS](../../requirements/srs_v0.2.md), [RTM](../../requirements/requirements_traceability_matrix_v0.2.md), [ADR-005](../../adr/ADR-005-shared-design-decisions-d1-d6.md).

## 1. Thứ tự làm việc

| Đợt | M6 làm gì? |
|---|---|
| A — bắt đầu ngay cùng M2 | Chốt contract/quyền worklist/history/recovery; hỗ trợ M5 API đăng ký clinic và assignments đã có. |
| A — song song nhóm | M4 đồng bộ AI, M1 chuẩn bị TEST, M5 làm các màn không phụ thuộc API mới. |
| B — M5 nối API | Review scope/error/cancellation; chạy kiểm thử nhỏ ngay mỗi PR, không đợi cuối dự án mới test. |
| C — sau tích hợp | Chủ trì E2E bốn vai trò/hai clinic, review/report, privacy/restore và recovery. |
| D — M1 đóng gói | Kiểm manifest/evidence, chứng kiến người nhận khác cài/diễn lại và ký đúng phạm vi. |

**M6 tham gia đầu tiên về contract/quyền và gần cuối về nghiệm thu.** Không phải người tự sửa thay mọi owner; gửi defect cụ thể về M1/M2/M4/M5.

## 2. Ràng buộc không được làm sai

- Account/global role + clinic/membership + assignment + resource binding là quyền hiện hành. Header/clinic selector không tự cấp quyền.
- SYSTEM_ADMIN không wildcard PHI. Positive control chính chủ phải chạy trước negative control.
- 401/403/404/409/503 đúng canonical contract; authority outage không dùng quyền cache cũ để cho qua.
- Không đưa PHI/token/secret vào push, logs, storage trình duyệt, screenshots hoặc báo cáo public.
- Required integration bị skip không là PASS; API mock, in-process fixture, live HTTP và browser thực ghi riêng.
- Không ép RTM100% VERIFIED; giữ hiệu năng DEFERRED_BY_USER, SCRUM-373 mở và các phần ngoài scope.
- Mọi sửa lỗi dùng fix/, tính năng mới dùng feat/; không dùng codex/. Không tự sửa migration đã áp dụng.
- Không dừng runtime dùng chung, thu hồi tài khoản đang làm việc hoặc chạy erase trên dữ liệu nhóm. Dùng TEST tổng hợp và phối hợp chủ môi trường.

## 3. Việc 1 — chốt backend contract trước khi M5 nối luồng

**Files:**

- [ProfileCoreEndpoints.cs](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs)
- [ProfilePublicMembershipEndpoints.cs](../../../src/services/AURA.Profile.Api/ProfilePublicMembershipEndpoints.cs)
- [ProfileRepository.cs](../../../src/services/AURA.Profile.Api/ProfileRepository.cs)
- [ProfileRepository.Security.cs](../../../src/services/AURA.Profile.Api/ProfileRepository.Security.cs)
- [Profile contract](../../../contracts/profile-openapi.yaml)
- [Analysis contract](../../../contracts/analysis-openapi-0.9.yaml).

**Đầu vào từ M2:** contract history cá nhân và worklist có cursor, query scope, recovery transitions. **Đầu vào từ M5:** form clinic/assignment và trạng thái cần hiển thị.

- [ ] Xác nhận creator đăng ký clinic chỉ tạo đúng scope PENDING; quyền CLINIC_ADMIN không tự mở dữ liệu của clinic khác.
- [ ] Kiểm API đọc lại own PENDING có đủ cho refresh UI. Nếu chưa đủ, bổ sung endpoint/response tối thiểu với owner check và contract/test; không mở danh sách mọi clinic.
- [ ] Chốt assignment patient-level/analysis-level, doctor capability, membership và revoke. M5 dùng đúng IDs từ API, không suy actor từ input.
- [ ] Review personal history: chỉ current account/personal tenant; không chuyển clinic-history thành endpoint bỏ kiểm clinic.
- [ ] Review worklist: gom scope hợp lệ không bỏ current authority hoặc thêm positive cache stale; cursor không dùng để đổi actor/clinic.
- [ ] Bàn giao payload/status/examples có test cho M2/M5; contract thay đổi additive khi có thể.

**Đạt khi:** M5 đủ thông tin làm UI thật, backend xử lý đủ positive/negative và không cần mock để che thiếu API.

## 4. Việc 2 — kiểm hành trình mới từ đầu bằng bốn vai trò

**Thành phần:** PATIENT, DOCTOR, CLINIC_ADMIN và SYSTEM_ADMIN; hai clinic Alpha/Beta; synthetic accounts/patients/images. Clinic role không bị nhầm thành global role.

**Hành trình chuẩn:**

1. User đăng ký clinic qua web; admin phê duyệt.
2. Clinic admin mời doctor, đăng ký patient, phân công đúng scope.
3. Upload → processing → terminal outcome → Result/ảnh/report.
4. Doctor chọn clinic từ danh sách, thấy worklist, review, xem lịch sử và chat khi patient-account relationship hợp lệ.
5. Thu hồi assignment/membership/doctor capability; kiểm lần đọc/gửi/push tiếp theo và UI dọn dữ liệu.
6. Cấp lại quyền hợp lệ; lấy authority mới trước khi mở lại, không khôi phục bản nháp PHI đã bị dọn do revoke.

**Files kiểm thử:**

- [W8M603DemoHttpDbChecks.cs](../../../tests/AURA.Profile.MultiTenantChecks/W8M603DemoHttpDbChecks.cs)
- [W7M601MultiTenantAuditChecks.cs](../../../tests/AURA.Profile.MultiTenantChecks/W7M601MultiTenantAuditChecks.cs)
- [Invoke-W8M603DemoReplay.ps1](../../../scripts/dev/Invoke-W8M603DemoReplay.ps1)
- [Demo runbook](../../testing/w8_m6_03_multitenant_admin_profile_demo.md)
- [M1 local R2](../m1_sprint8_local_completion_20261204_r2.md).

- [ ] Chạy chính chủ có dữ liệu thành công trước; danh sách rỗng không tự chứng minh scope đúng.
- [ ] Cross-clinic, forged headers, expired/stale token, disabled account, suspended clinic và thiếu doctor capability đều bị xử lý đúng contract.
- [ ] Chặn SYSTEM_ADMIN đọc PHI khi không có quyền tài nguyên; vẫn cho phép chức năng quản trị hợp lệ.
- [ ] Profile/Identity outage trả lỗi rõ và không giữ quyền đọc/gửi trái phép; phân biệt transport disconnect với revoke đã xác nhận.
- [ ] Chạy target conversation ở trang2, bệnh nhân thứ201 và personal history nhiều trang sau các bản sửa.
- [ ] Hai browser submit review cùng base version: một thành công, một409; PDF/ảnh đúng result/review version.
- [ ] Test expired/revoked/cross-tenant private download bằng bytes thật trong TEST, không chỉ kiểm nút bị ẩn.
- [ ] Ghi live Firebase/Gateway/backend/browser rõ; không gọi synthetic-token/in-process tests là bốn phiên đăng nhập thật.

**Đạt khi:** một người dùng mới đi hết luồng bằng UI/API chính thức; không dùng SQL giữa demo để sửa quyền hoặc dữ liệu.

## 5. Việc 3 — privacy, retention và restore

Source và CI hiện tại đã có durable progress/lease, owner cleanup Blob/token và tombstone. Không báo lại “chưa có cleanup” từ tài liệu cũ.

**Files:**

- [PrivacyOrchestrator.cs](../../../src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs)
- [HttpPrivacyOwnerClient.cs](../../../src/services/AURA.Profile.Api/Privacy/HttpPrivacyOwnerClient.cs)
- [AnalysisPrivacyService.cs](../../../src/services/AURA.Analysis.Api/Privacy/AnalysisPrivacyService.cs)
- [NotificationPrivacyService.cs](../../../src/services/AURA.Notification.Api/NotificationPrivacyService.cs)
- [Test-PrivacyRestoreReconcile.ps1](../../../scripts/backup/Test-PrivacyRestoreReconcile.ps1).

- [ ] Self export/erase không nhận accountId tùy ý; export đúng chủ, hết hạn bị chặn.
- [ ] Worker crash/restart, owner503 và replay giữ progress/lease, không ký completed khi còn bước chưa xác minh.
- [ ] Giữ dữ liệu clinic/người khác và ledger retention theo policy; retention phải được giải thích.
- [ ] Cùng M1 bổ sung Redis thật vào restore test: snapshot cũ → tombstone → cleanup Blob/token/cache → mới mở traffic.
- [ ] Kiểm bytes/cache thật và cleanup lần hai; pending từng loại rõ ràng.
- [ ] Không gọi privacy software tests là chứng nhận HIPAA/GDPR.

## 6. Việc 4 — cập nhật báo cáo hiện hành và RTM

**Files:**

- [Evidence index](../../testing/w8_m6_01_coursework_report_and_evidence_index.md)
- [RTM v0.2](../../requirements/requirements_traceability_matrix_v0.2.md)
- [sprint7-entry-gate.json](../../../scripts/release/sprint7-entry-gate.json)
- [verify_w8_m6_01_report.py](../../../scripts/release/verify_w8_m6_01_report.py).

- [ ] Dùng key Jira thật SCRUM-431/432 cho hồ sơ tương ứng; bỏ placeholder trong phần hiện hành.
- [ ] Cập nhật trạng thái M1 đã merge và pointer tới develop hiện hành; không sửa hash receipt cũ.
- [ ] Ghi privacy cleanup đã qua CI đúng phạm vi, nhưng vẫn giữ gap Redis restore nếu chưa chạy.
- [ ] Nhận M4 registry/contract/A384 mới, sửa mô tả AI1.3/HRF224 như hiện hành; giữ kết quả lịch sử có nhãn.
- [ ] Nhận M2/M5 source/test/live receipts, cập nhật các dòng RTM còn PLANNED/PARTIAL bằng bằng chứng tương ứng, không đổi hàng loạt thành VERIFIED.
- [ ] Giữ đủ62 ID, source/contract/test/run/SHA/giới hạn; phần deferred không bị xóa để tăng tỷ lệ.
- [ ] Tách những phần của gap E2E đã kiểm (FCM click/PDF/Chat local) với phần chưa kiểm đầy đủ; không giữ ghi chú lỗi cũ như blocker mới.
- [ ] Soạn phụ lục hiện hành hoặc ghi rõ snapshot cũ. Một verifier kiểm links/keywords không đủ chứng minh nội dung khớp source.

## 7. Cách kiểm và phân loại bằng chứng

Các lệnh là kế hoạch chạy, cần fixture/config thích hợp:

~~~powershell
dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --database
python scripts/release/verify_w8_m6_01_report.py --verify
python -m unittest discover -s scripts/release -p "test_w8_m6_01_report.py"
~~~

Không thêm benchmark-w7m602: hiệu năng đang hoãn. Browser E2E dùng config hiện có và cập nhật ca mới; mock E2E và live E2E phải có receipt riêng.

**Receipt tối thiểu:** người chạy/thời gian, source SHA/tree, image/config/model/migration identity hoặc reference tới manifest, môi trường/browser/role, positive/negative actions, expected/actual, result/review/hash/correlation IDs cần thiết, outcome và phần chưa kiểm. Dùng synthetic IDs, không ghi token/PHI.

**Review focus:** cursor đổi scope; cấp quyền cho clinic PENDING; stale assignment sau revoke; restore tái xuất dữ liệu đã xóa; báo cáo dùng bằng chứng khác candidate. Các mục 3–6 phải có regression hoặc receipt chứng minh.

## 8. Phối hợp cuối với M1

- [ ] Xác nhận lỗi ảnh hưởng hành trình mới đã đóng bằng bằng chứng, không chỉ có PR merge.
- [ ] Kiểm manifest của một candidate chung và required tests không skip.
- [ ] Người nhận khác dựng/diễn lại; M6 kiểm receipt, M1 sửa gói/runbook khi thiếu.
- [ ] Slide/video của M5 khớp source/model và không lộ bí mật.
- [ ] Hiệu năng <5ms, Result<3s và soak chưa có nghiệm thu phải giữ trạng thái thực; muốn chấp nhận hạn chế cần quyết định của nhóm, không tự sửa threshold.
- [ ] Ghi SCRUM-373/clinical và phần ngoài scope độc lập với nghiệm thu phần mềm môn học.

**Hoàn thành khi:** quyền đúng trong luồng live, dữ liệu được bảo vệ qua recovery/restore, RTM và hồ sơ đúng source/bằng chứng, người nhận dùng được bộ M1 bàn giao. Không ký thay người nhận hoặc tự cập nhật Jira Done chỉ vì verifier PASS.

**Tài liệu phối hợp:** [M1](M1_HA_TANG_VA_BAN_GIAO.md), [M2](M2_BACKEND_VA_PHUC_HOI.md), [M4](M4_AI_VA_TAI_LAP.md), [M5](M5_GIAO_DIEN_VA_DEMO.md).
