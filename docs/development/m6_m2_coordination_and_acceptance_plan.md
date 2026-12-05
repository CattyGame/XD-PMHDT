# M6 — Kế hoạch hoàn thiện quyền truy cập, phối hợp M2/M5 và hồ sơ nghiệm thu

- **Ngày đối soát:** 05/12/2026 (`Asia/Saigon`)
- **Người phụ trách:** M6 — Dung Hoang
- **Baseline:** `develop@289cd4cb1221dc08b4fb3d4f8492b0c55cb06e6b` (kế thừa `ae2da13`, PR #135 & PR #140)
- **Spec tham chiếu:** [SRS v0.2](../requirements/srs_v0.2.md), [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md), [ADR-005 D1–D6](../adr/ADR-005-shared-design-decisions-d1-d6.md), [SAD v1.0](../design/sad_v1.0.md).

---

## 1. Thứ tự làm việc & Ma trận phối hợp M2–M6

M2 phụ trách backend xử lý phân tích (`AURA.Analysis.Api` / `Aura.Worker.Analysis`); M6 phụ trách quyền truy cập (`AURA.Identity.Api` / `AURA.Profile.Api`), chốt contract phân quyền đầu vào và kiểm thử nghiệm thu.

| Đợt | M6 làm gì? | Phối hợp nhóm |
|---|---|---|
| **A — bắt đầu ngay cùng M2** | Chốt contract/quyền worklist, personal history, recovery và own-PENDING clinic; hỗ trợ M5 API đăng ký clinic và assignments đã có. | M4 đồng bộ AI; M1 chuẩn bị TEST; M5 làm các màn không phụ thuộc API mới. |
| **B — M5 nối API** | Review scope/error/cancellation; chạy kiểm thử nhỏ ngay mỗi PR, không đợi cuối dự án mới test. | M2 hoàn thiện Analysis APIs theo contract đã chốt. |
| **C — sau tích hợp** | Chủ trì E2E bốn vai trò / hai clinic, review/report, privacy/restore và recovery. | Gửi defect cụ thể về M1/M2/M4/M5 nếu phát hiện sai lệch. |
| **D — M1 đóng gói** | Kiểm manifest/evidence, chứng kiến người nhận khác cài/diễn lại và ký đúng phạm vi. | Không ký thay người nhận hoặc tự cập nhật Jira Done chỉ vì verifier PASS. |

### Ma trận 5 phần việc phối hợp M2 ↔ M6

| Phần việc | M2 thực hiện (sau khi M6 chốt contract) | M6 thực hiện (chốt trước & kiểm nghiệm sau) |
|---|---|---|
| **1. Worklist bác sĩ** | Sửa lỗi bỏ sót sau 200 bệnh nhân (`DoctorWorklistService` đang `Take(200)`), thêm phân trang cursor ổn định và giảm truy vấn lặp N+1. | Xác nhận chỉ lấy ca thuộc phân công hiện hành (`ACTIVE` + `DOCTOR` capability + `ACTIVE` clinic); kiểm thu hồi quyền tức thì, cross-clinic và cursor không đổi được scope. |
| **2. Lịch sử cá nhân** | Bổ sung API danh sách phân tích của tài khoản đang đăng nhập (`PERSONAL` tenant, `clinic_context_id IS NULL`). | Kiểm đúng chủ sở hữu (`accountId` từ Identity context), không đọc được dữ liệu người khác hoặc dùng `clinicContextId` để đổi phạm vi. |
| **3. Phục hồi upload** | Hoàn thiện journal/reconciler (`UploadRecovery` / `ReconcilePendingAsync`), xử lý mất ACK, crash và trạng thái `HOLD`. | Kiểm các tình huống quyền thay đổi/revoke/tombstone giữa chừng, replay idempotent và dữ liệu không lẫn giữa người dùng. M1 cùng M2 đối soát credit/ledger. |
| **4. Liên kết clinic–patient–analysis** | Bảo đảm upload, worklist và report dùng đúng liên kết tài nguyên (`tenant_id`, `owner_id`, `patient_id`, `analysis_id`). | Chốt quy tắc membership, doctor capability, own-`PENDING` clinic readback và phân công patient/analysis để M5 nối UI. |
| **5. Review và báo cáo** | Giữ đúng `resultId/resultVersion`, `reviewId/reviewVersion`, xử lý `409 Conflict`, tạo PDF/CSV/ZIP đúng snapshot. | Kiểm hai bác sĩ thao tác đồng thời (`201` + `409`), hết hạn/thu hồi quyền và tải bytes chéo clinic. |

### Quy trình phối hợp 5 bước

1. **M2 gửi thiết kế API cho M6**: endpoint, request/response, phân trang cursor và mã lỗi. *(Ưu tiên trước mắt: **worklist** và **lịch sử cá nhân** vì M5 đang cần hai API này; recovery upload triển khai song song với M1.)*
2. **M6 chốt quyền và tình huống kiểm thử**: ai được gọi, dữ liệu nào được trả, khi revoke hoặc dịch vụ quyền (`Profile`/`Identity`) lỗi thì xử lý fail-closed (`503`) thế nào.
3. **Hai người làm song song**: M2 sửa Analysis/backend; M6 sửa phần Identity/Profile (đã chốt own-`PENDING` clinic readback) và chuẩn bị test.
4. **Bàn giao sớm cho M5**: contract ổn định (`contracts/profile-openapi.yaml`, `contracts/analysis-openapi-0.9.yaml`), ví dụ payload và dữ liệu TEST để nối giao diện.
5. **M6 kiểm lại qua luồng tích hợp**: gửi defect backend cho M2 xử lý rồi mới nghiệm thu.

---

## 2. Ràng buộc không được làm sai

- Account/global role + clinic/membership + assignment + resource binding là quyền hiện hành. Header/clinic selector không tự cấp quyền.
- `SYSTEM_ADMIN` không wildcard PHI. Positive control chính chủ phải chạy trước negative control.
- `401`/`403`/`404`/`409`/`503` đúng canonical contract; authority outage không dùng quyền cache cũ để cho qua.
- Không đưa PHI/token/secret vào push, logs, storage trình duyệt, screenshots hoặc báo cáo public.
- Required integration bị skip không là `PASS`; API mock, in-process fixture, live HTTP và browser thực ghi riêng.
- Không ép RTM 100% `VERIFIED`; giữ hiệu năng `DEFERRED_BY_USER`, `SCRUM-373` mở (`OPEN`) và các phần ngoài scope (`OCT`, `DICOM/FHIR`, `Production Billing`).
- Mọi sửa lỗi dùng `fix/`, tính năng mới dùng `feat/`; không dùng `codex/`. Không tự sửa migration đã áp dụng.
- Không dừng runtime dùng chung, thu hồi tài khoản đang làm việc hoặc chạy erase trên dữ liệu nhóm. Dùng TEST tổng hợp và phối hợp chủ môi trường.

---

## 3. Việc 1 — Chốt backend contract trước khi M2/M5 nối luồng

### 3.1. Phần M6 chốt và triển khai trên `Profile` (`AURA.Profile.Api`)

1. **Đăng ký clinic & đọc lại own `PENDING` clinic (Phương án A — Additive trên `GET /api/v1/clinics`)**:
   - `POST /api/v1/clinics` chỉ tạo `tenant_kind = 'CLINIC'`, `owner_principal_id = creatorAccountId`, `clinic.status = 'PENDING'`, và membership `CLINIC_ADMIN` `ACTIVE`.
   - `GET /api/v1/clinics` (mặc định `includePending=false`): giữ nguyên hành vi chỉ trả các clinic `ACTIVE` của actor (tương thích ngược với toàn bộ UI và test hiện có).
   - `GET /api/v1/clinics?includePending=true`: trả thêm các clinic `PENDING` thỏa đồng thời `m.account_id = actor`, `m.status = 'ACTIVE'`, `m.role = 'CLINIC_ADMIN'`, `t.tenant_kind = 'CLINIC'`, `t.owner_principal_id = actor`, và actor không bị tombstone trong `profile.privacy_tombstones`.
   - Response item bổ sung additive field `clinicStatus` (`"ACTIVE"` hoặc `"PENDING"`), giữ `status` là membership status (`"ACTIVE"`). Tham số `includePending` sai định dạng trả `400 ERR_VALIDATION`.
   - **Bất biến chặn leo quyền**: Khi `clinicStatus == "PENDING"`, mọi endpoint quản lý thành viên (`/memberships`, `/memberships/invite`), bệnh nhân (`/patients`), phân công (`/assignments`), hoặc `/internal/v1/profile/*/resolve` đều tiếp tục từ chối (`404`/`403`/`allowed=false`). `CLINIC_ADMIN` của clinic Alpha không mở được dữ liệu clinic Beta.
   - Contract cập nhật tại [profile-openapi.yaml](../../contracts/profile-openapi.yaml) và kiểm thử tại [PendingClinicDiscoveryChecks.cs](../../tests/AURA.Profile.MultiTenantChecks/PendingClinicDiscoveryChecks.cs) & [W8M603DemoHttpDbChecks.cs](../../tests/AURA.Profile.MultiTenantChecks/W8M603DemoHttpDbChecks.cs).

2. **Assignment, Doctor Capability, Membership & Revoke**:
   - Patient-level (`analysisId = null`) mở lịch sử dọc bệnh nhân (`GET /api/v1/analyses/patients/{patientId}/history`); case-only (`analysisId != null`) chỉ mở đúng ca đó (bị chặn trên `CanAccessRegistryPatientAsync` và `PatientHistoryService`).
   - Mời thành viên vào clinic (`INVITED`) chỉ tạo membership chưa hoạt động; bắt buộc verified email khớp + one-time token 72h qua `POST /api/v1/clinics/invitations/{membershipId}/accept`. Không tự cấp global role `DOCTOR` — phải qua `PUT /api/v1/admin/accounts/{accountId}/doctor-capability` của `SYSTEM_ADMIN`.
   - M5 dùng đúng IDs do API trả về (`clinicId`, `patientId`, `assignmentId`, `accountId`), không tự suy từ input.

### 3.2. Đặc tả ràng buộc đầu vào M6 chốt cho M2 (Worklist & Personal History)

> **Lưu ý cho M2:** Cập nhật `contracts/analysis-openapi-0.9.yaml` (hoặc additive parameters/routes) và cung cấp payload examples trước khi M5 nối UI.

1. **Worklist bác sĩ (`GET /api/v1/doctor/worklist`)**:
   - **Vấn đề cần M2 sửa**: `DoctorWorklistService.GetAsync` hiện cắt `patientIds.Take(200)`, giới hạn 100 ca/bệnh nhân và gọi `access.ResolveAsync` + `analyses.GetAsync` lặp theo từng item.
   - **Ràng buộc M6 chốt bắt buộc**:
     - `clinicContextId` bắt buộc qua query (`Guid`), xác thực doctor capability (`DOCTOR` global role) + membership `DOCTOR` `ACTIVE` + clinic `ACTIVE` + danh sách `patientIds` / `analysisIds` được phân công hiện hành qua `Profile` (không cache dương tính stale; nếu `Profile` lỗi/timeout trả `503`, không trả dữ liệu cũ).
     - **Cursor pagination (`limit`, `cursor`)**: Không bỏ sót từ bệnh nhân thứ 201 trở đi. Cursor phải ổn định (ví dụ `(created_at, id)` hoặc keyset tương đương) và **ràng buộc chặt với `(doctorAccountId, clinicContextId)`** — cursor từ bác sĩ/clinic này không thể dùng cho bác sĩ/clinic khác; trang 2 phải tiếp tục kiểm tra authority hiện hành (nếu assignment vừa bị revoke giữa trang 1 và trang 2 thì ca đó biến mất ngay ở trang 2).
     - Giữ phân biệt patient-wide assignment (`analysis_id IS NULL`) với case-only assignment (`analysis_id IS NOT NULL`) khi lọc tập `analysis` đủ điều kiện trong SQL.
     - Không mở đường cho `SYSTEM_ADMIN` dùng worklist (`403 ADMIN_NO_PHI_WILDCARD`).

2. **Lịch sử cá nhân (Personal Analysis History)**:
   - **Vấn đề cần M2 bổ sung**: Hiện mới có `GET /api/v1/analyses/patients/{patientId}/history` bắt buộc `clinicContextId` (`TenantKind == "CLINIC"`). Chưa có API liệt kê các ca phân tích cá nhân cho tài khoản đang đăng nhập.
   - **Ràng buộc M6 chốt bắt buộc**:
     - **Không** sửa `GET /api/v1/analyses/patients/{patientId}/history` thành endpoint bỏ qua kiểm tra `clinicContextId`.
     - Endpoint mới cho cá nhân (ví dụ `GET /api/v1/analyses` hoặc `GET /api/v1/analyses/me/history`):
       - Tự suy `actorAccountId` từ Identity context (không nhận `accountId`/`patientId` tùy ý từ query/header để xem dữ liệu người khác).
       - Nếu client truyền `clinicContextId` vào endpoint cá nhân hoặc cố dùng tham số clinic để đổi phạm vi → từ chối (`400`/`403`/`404`, không lọt sang dữ liệu clinic).
       - Chỉ truy vấn các ảnh thuộc `PERSONAL` tenant của chính actor (`r.owner_id = actorAccountId AND r.clinic_context_id IS NULL`), kiểm tra quyền hiện hành qua Profile (`ANALYSIS_READ` trên personal patient hoặc kiểm account ACTIVE + chưa tombstone) trước khi trả danh sách.
       - Nếu dùng `GET /api/v1/analyses`, kiểm tra khớp route YARP tại [appsettings.json](../../src/gateway/AURA.ApiGateway/appsettings.json) (hiện có `POST /api/v1/analyses` và catch-all `/api/v1/analyses/{**catch-all}`).
       - Hỗ trợ phân trang cursor (`limit` 1..100, `cursor`/`beforeId`), khóa cursor theo `personalTenantId`/`actorAccountId`.

3. **Upload Recovery & Review/Report**:
   - Recovery: Khi authority thay đổi/bị revoke/tombstone giữa trạng thái `PENDING`/`FINALIZING`/`UNKNOWN`, reconciler không được tự động cấp kết quả mới hoặc trả nhầm dữ liệu sang user khác; replay cùng `Idempotency-Key` với payload khác trả `409`.
   - Review/Report: giữ bind chặt `resultId/resultVersion` và `reviewId/reviewVersion`; concurrent review cùng `baseVersion` trả `409 ERR_CONCURRENT_REVIEW`; download bytes (`/content`) luôn kiểm quyền hiện hành qua `Profile` và ghi audit log bắt buộc.

---

## 4. Việc 2 — Kiểm hành trình mới từ đầu bằng bốn vai trò (Sau khi M2 & M5 tích hợp)

- **Thành phần:** `PATIENT`, `DOCTOR`, `CLINIC_ADMIN` và `SYSTEM_ADMIN`; hai clinic Alpha/Beta; synthetic accounts/patients/images.
- **Hành trình chuẩn:**
  1. User đăng ký clinic qua web (`PENDING`); `SYSTEM_ADMIN` phê duyệt (`ACTIVE`).
  2. Clinic admin mời doctor, đăng ký patient, phân công đúng scope (`patient` / `analysis`).
  3. Upload → processing → terminal outcome → Result/ảnh/report.
  4. Doctor chọn clinic từ danh sách, thấy worklist (kể cả sau bệnh nhân thứ 200), review, xem lịch sử và chat khi quan hệ patient-account hợp lệ.
  5. Thu hồi assignment/membership/doctor capability; kiểm lần đọc/gửi/push tiếp theo và UI dọn dữ liệu.
  6. Cấp lại quyền hợp lệ; lấy authority mới trước khi mở lại, không khôi phục bản nháp PHI đã bị dọn do revoke.
- **Checklist kiểm thử (chờ M2 + M5 hoàn thành phần nối):**
  - [ ] Chạy chính chủ có dữ liệu thành công trước; danh sách rỗng không tự chứng minh scope đúng.
  - [ ] Cross-clinic, forged headers, expired/stale token, disabled account, suspended clinic và thiếu doctor capability đều xử lý đúng contract.
  - [ ] Chặn `SYSTEM_ADMIN` đọc PHI khi không có quyền tài nguyên; vẫn cho phép chức năng quản trị hợp lệ.
  - [ ] Profile/Identity outage trả lỗi rõ (`503`) và không giữ quyền đọc/gửi trái phép; phân biệt transport disconnect với revoke đã xác nhận.
  - [ ] Chạy target conversation ở trang 2, bệnh nhân thứ 201 và personal history nhiều trang sau các bản sửa của M2.
  - [ ] Hai browser submit review cùng `baseVersion`: một thành công (`201`), một `409`; PDF/ảnh đúng `result`/`review` version.
  - [ ] Test expired/revoked/cross-tenant private download bằng bytes thật trong TEST, không chỉ kiểm nút bị ẩn.
  - [ ] Ghi live Firebase/Gateway/backend/browser rõ; không gọi synthetic-token/in-process tests là bốn phiên đăng nhập thật.

---

## 5. Việc 3 — Privacy, retention và restore

Source và CI hiện tại đã có durable progress/lease, owner cleanup Blob/token và tombstone ([PrivacyOrchestrator.cs](../../src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs), [AnalysisPrivacyService.cs](../../src/services/AURA.Analysis.Api/Privacy/AnalysisPrivacyService.cs), [Test-PrivacyRestoreReconcile.ps1](../../scripts/backup/Test-PrivacyRestoreReconcile.ps1)).

- [x] Self export/erase không nhận `accountId` tùy ý; export đúng chủ, hết hạn bị chặn (`W7M603PrivacyChecks` + `W7M603PrivacyDbChecks`).
- [x] Worker crash/restart, owner `503` và replay giữ progress/lease, không ký completed khi còn bước chưa xác minh (`W7M603PrivacyChecks`).
- [x] Giữ dữ liệu clinic/người khác và ledger retention theo policy (`BillingPrivacyPostgresTests`, `Test-PrivacyRestoreReconcile.ps1`).
- [x] Đã bổ sung **Redis thật** vào restore test: snapshot cũ → tombstone → cleanup Blob/token/cache (`--privacy-reconcile`) → mới mở traffic.
- [x] Đã kiểm bytes/cache thật và cleanup lần hai với Redis + Postgres cô lập; pending blobs/cache/token đều 0, sáu khóa unrelated được giữ. Xem [biên bản 05/12](../testing/m2_m4_m6_completion_20261205.md). CI mới vẫn cần chạy.
- [ ] Không gọi privacy software tests là chứng nhận HIPAA/GDPR.

---

## 6. Việc 4 — Cập nhật báo cáo hiện hành và RTM

- [x] Dùng key Jira thật `SCRUM-431` / `SCRUM-432` trong phần hiện hành của [w8_m6_01_coursework_report_and_evidence_index.md](../testing/w8_m6_01_coursework_report_and_evidence_index.md) (bỏ placeholder `<JIRA_KEY>`).
- [x] Cập nhật trạng thái M1 đã merge (`ae2da13`, PR #135) và pointer tới `develop` hiện hành (`289cd4c`); giữ nguyên hash receipt lịch sử (`e97241c`).
- [x] Ghi nhận M4 registry/contract hiện hành (`ai-openapi-1.4.yaml`, `ai-response-1.4.schema.json`, `ResNet34 APTOS A` `FUNDUS_FOV_PAD_384_V1` 384x384), gắn nhãn lịch sử cho `ai-openapi-1.3` / `224x224` HRF224.
- [x] Giữ đủ 62 ID RTM v0.2, giữ `SCRUM-373 = OPEN`, giữ `OCT`/`DICOM/FHIR`/`Production Billing`/hiệu năng ở trạng thái đúng thực tế.
- [ ] Sau khi M2/M5 xong Đợt B–C: cập nhật thêm receipts live worklist, personal history, E2E 4 vai trò và Redis privacy restore vào RTM/báo cáo (không đổi hàng loạt thành `VERIFIED` khi chưa có evidence cùng candidate).

---

## 7. Phối hợp cuối với M1 (Đợt D — sau khi M2/M4/M5 hội tụ)

- [ ] Xác nhận lỗi ảnh hưởng hành trình mới đã đóng bằng bằng chứng, không chỉ có PR merge.
- [ ] Kiểm manifest của một candidate chung và required tests không skip.
- [ ] Người nhận khác dựng/diễn lại; M6 kiểm receipt, M1 sửa gói/runbook khi thiếu.
- [ ] Slide/video của M5 khớp source/model và không lộ bí mật.
- [ ] Hiệu năng `<5ms`, Result `<3s` và soak 24h chưa có nghiệm thu phải giữ trạng thái thực; giữ `SCRUM-373` độc lập.
