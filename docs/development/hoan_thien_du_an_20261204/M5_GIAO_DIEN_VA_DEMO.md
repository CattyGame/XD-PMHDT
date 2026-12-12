# M5 — Hoàn thiện hành trình web, accessibility và demo

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Các checkbox là công việc đề xuất, chưa phải kết quả đã thực thi.

**Ngày đối soát:** 04/12/2026, Asia/Saigon.  
**Người phụ trách:** M5 — LÂM TRẦN NGUYỄN HOÀNG.  
**Baseline:** develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a.  
**Goal:** Người dùng mới đi hết hành trình qua web; không phải nhờ người kỹ thuật seed SQL, gọi API hộ hoặc cung cấp UUID thủ công.  
**Architecture:** Dùng routing, backend session, API clients, modal và trạng thái lỗi hiện có. Bổ sung các màn thiếu, nối API thật và giữ kiểm quyền ở server.  
**Tech Stack:** React/TypeScript/Vite, Firebase, REST/SignalR, Vitest/Playwright, Nginx/service worker.  
**Spec:** [SRS](../../requirements/srs_v0.2.md), [Profile contract](../../../contracts/profile-openapi.yaml), [Analysis contract](../../../contracts/analysis-openapi-0.9.yaml).

## 1. M5 làm trước và sau phần nào?

| Đợt | M5 thực hiện |
|---|---|
| A — ngay | Đăng ký clinic, phân công bác sĩ, chọn clinic bằng danh sách và ba lỗi UI. Các API nền đã có; phối hợp M6, không chờ M2 làm hết. |
| A — song song nhóm | M2/M6 sửa backend/quyền; M4 sửa hồ sơ AI; M1 chuẩn bị TEST. |
| B — sau contract M2 | Nối history cá nhân và worklist phân trang; hoàn thiện hành trình đầu-cuối. |
| C — sau tích hợp | Cùng M6 kiểm live bốn vai trò; sửa accessibility/responsive; khóa slide/video sau nội dung AI của M4. |
| D — bàn giao | Giao production web/config/test receipts cho M1; người nhận khác diễn lại với M6. |

**M5 là người nối luồng sau backend, nhưng có nhiều phần bắt đầu ngay.** Không chốt slide/video trước khi nội dung và màn hình ổn định.

## 2. Ràng buộc chung

- Tính năng mới dùng feat/; lỗi hiện có dùng fix/; không dùng codex/. Không commit chung source của người khác.
- Dùng backend session và authorized API clients. UI ẩn nút không thay server authorization.
- Dọn dữ liệu đang hiển thị khi đổi tài khoản/clinic, revoke hoặc authority fail-closed; hủy request cũ để tránh response cũ ghi vào scope mới.
- Thiếu AVR giữ null + reason; không biến thành 0, LOW hoặc vòng tải vô hạn. Giữ trạng thái processing và review riêng.
- Không lưu PHI/chat/token trong browser storage hoặc cache SW. Không đưa credential/dữ liệu thật vào slide/video.
- Demo placeholders có banner không được dùng làm bằng chứng chức năng thật.
- Không thay weights/threshold để có kết quả đẹp. Dùng ResNet34 A384 và giới hạn đã được M4 chốt.

## 3. Việc 1 — đăng ký phòng khám và theo dõi phê duyệt

**Hiện trạng:** backend POST /api/v1/clinics đã có; tạo PENDING và gán creator CLINIC_ADMIN. Web chưa có form/client/route tương ứng.

**Files:**

- [clinicManagement.ts](../../../src/web/aura-web/src/api/clinicManagement.ts)
- [ApplicationRoutes.tsx](../../../src/web/aura-web/src/routes/ApplicationRoutes.tsx)
- [SessionHomePage.tsx](../../../src/web/aura-web/src/pages/SessionHomePage.tsx)
- Backend tham chiếu: [ProfileCoreEndpoints.cs](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs).

**Tạo dự kiến:** ClinicRegistrationPage.tsx và test cùng thư mục pages; dùng CSS/components hiện có.

- [ ] Cùng M6 xác nhận request/response canonical, field validation và cách đọc lại clinic PENDING của chính creator.
- [ ] Thêm link và route đăng ký; gọi API thật, có submitting/success/error/retry.
- [ ] Hiển thị clinic PENDING và quyền bị giới hạn; chỉ sau server approve mới cho luồng clinic tương ứng.
- [ ] Khi refresh, lấy trạng thái từ server. Nếu contract chưa hỗ trợ đọc own PENDING thì M6 bổ sung tối thiểu, không dùng localStorage làm nguồn sự thật.
- [ ] Test validation, double-click, lỗi mạng, quyền người khác và chuyển PENDING → ACTIVE qua API quản trị.

**Đạt khi:** tài khoản mới đăng ký tổ chức, admin phê duyệt và creator nhìn thấy clinic qua web mà không cần seed SQL/API thủ công.

## 4. Việc 2 — phân công, xem và thu hồi bác sĩ

**Hiện trạng:** backend đã có POST/GET/DELETE assignments, batch và transfer. Web chưa có client /assignments; chi tiết bệnh nhân mới có upload/history.

**Files:** clinicManagement.ts, [ClinicPatientPage.tsx](../../../src/web/aura-web/src/pages/ClinicPatientPage.tsx), [ClinicMemberPage.tsx](../../../src/web/aura-web/src/pages/ClinicMemberPage.tsx) và tests tương ứng.

- [ ] Cùng M6 chốt đúng patient-level và analysis-level assignment, quyền CLINIC_ADMIN, doctor capability và payload.
- [ ] Thêm phần phân công trong chi tiết bệnh nhân; chọn bác sĩ từ membership hợp lệ, không yêu cầu gõ account UUID.
- [ ] Hiển thị danh sách assignment và thao tác thu hồi đúng phạm vi. Chức năng batch/transfer chỉ nối khi hành trình đã chốt cần dùng, không tự mở rộng ngoài yêu cầu.
- [ ] Xử lý 400/401/403/404/409/503 theo contract; không hiển thị đã phân công khi request chưa xác nhận.
- [ ] Đổi clinic/patient phải hủy request và dọn assignment cũ.
- [ ] Test bác sĩ chưa được duyệt, membership bị thu hồi, cross-clinic, scope patient/analysis và duplicate submission.
- [ ] Cùng M6 kiểm assignment mới mở đúng worklist/review; chat chỉ hoạt động khi patient có account/relationship hợp lệ theo contract, không mặc định mọi registry entry đều chat được.

**Đạt khi:** clinic admin phân công/thu hồi được qua web; bác sĩ có/mất quyền tương ứng ở lần đọc/gửi tiếp theo.

## 5. Việc 3 — chọn clinic và worklist phân trang

**Files:** [DoctorWorkspacePage.tsx](../../../src/web/aura-web/src/pages/doctor/DoctorWorkspacePage.tsx), [doctorReview.ts](../../../src/web/aura-web/src/api/doctorReview.ts), clinicManagement.ts.

- [ ] Reuse getActorClinics thay ô UUID thủ công và dòng “chưa có API chọn cơ sở”.
- [ ] Hiển thị tên clinic và trạng thái; nếu chỉ một clinic hợp lệ có thể chọn sẵn; không dùng selector để tự cấp quyền.
- [ ] Trong lúc M2 sửa backend, có thể làm selector và empty/error states ngay.
- [ ] Sau M2 chốt limit/cursor/nextCursor, nối tải tiếp; giữ filter/clinic/cursor nhất quán.
- [ ] Đổi clinic hoặc filter dọn ca/ảnh/review đang mở và reset pagination; response cũ không được khôi phục PHI.
- [ ] Test nhiều clinic, không clinic, authority503, revoke, trang thứ hai và timestamp trùng.

**Phụ thuộc:** worklist không bỏ bệnh nhân thứ201 do M2 sửa; M5 không bù bằng fetch mọi ca hoặc tăng giới hạn client.

## 6. Việc 4 — lịch sử cá nhân

**Nhận từ M2:** contract personal history đề xuất GET /api/v1/analyses/me/history, items nhỏ và nextCursor; chỉ dùng khi đã chốt/có implementation.

**Tạo dự kiến:** PersonalAnalysisHistoryPage.tsx và API client/test phù hợp; cập nhật ApplicationRoutes.tsx và SessionHomePage.tsx.

- [ ] Thêm mục “Lịch sử phân tích” cho người dùng đủ quyền; danh sách theo current account từ API.
- [ ] Hiển thị ngày, processing/review state và nút mở Result/batch được phép.
- [ ] Có empty/loading/error/retry/trang tiếp; không bắt nhớ Batch UUID.
- [ ] Kết quả unavailable/LOW_QUALITY/FAILED phải đọc được đúng ý nghĩa, không chỉ liệt kê ca thành công.
- [ ] Đổi tài khoản phải dọn list/cursor/ảnh; không đọc lịch sử clinic qua API personal.
- [ ] Test trang tiếp, account change, quyền hết hạn và Result/PDF vẫn kiểm quyền server.

**Phụ thuộc:** M2 + M6 bàn giao API trước khi ký PASS. Mock component test chỉ là bước phát triển, không thay E2E.

## 7. Việc 5 — sửa ba lỗi UI hiện có

### 7.1. Viewer phóng lớn không pan bằng bàn phím

**Files:** [InteractiveImageViewer.tsx](../../../src/web/aura-web/src/pages/doctor/InteractiveImageViewer.tsx), test cùng tên và doctor.module.css.

- [ ] Viết test focus viewport và Arrow keys đổi offset sau zoom.
- [ ] Dùng offset/state sẵn có cho keyboard pan; thêm focus dễ thấy và hướng dẫn ngắn.
- [ ] Giữ pointer drag, zoom, rotate, reset và overlay hoạt động; kiểm không kẹt focus.

### 7.2. Result → Batch mất clinicContextId

**Files:** [AnalysisResultPage.tsx](../../../src/web/aura-web/src/pages/AnalysisResultPage.tsx), [BatchProgressPage.tsx](../../../src/web/aura-web/src/pages/BatchProgressPage.tsx) và tests.

- [ ] Giữ query clinicContextId khi tạo link sang batch; không lấy context của clinic khác.
- [ ] Test từ result clinic được phép mở đúng batch; personal result vẫn dùng personal scope.

### 7.3. Deep link Chat ngoài 20 hội thoại đầu báo sai quyền

**Files:** [ConsultationsPage.tsx](../../../src/web/aura-web/src/pages/consultations/ConsultationsPage.tsx), [consultations.ts](../../../src/web/aura-web/src/api/consultations.ts), tests.

- [ ] Viết regression target ở trang2; không báo403 chỉ vì trang đầu chưa tìm thấy.
- [ ] Dùng cursor đến khi tìm thấy hoặc hết danh sách; có cancellation/dedup và giới hạn chống cursor lặp.
- [ ] Giữ quyền ở backend; không mở thread chỉ từ ID trong URL.
- [ ] Test target không tồn tại, đã revoke, account đổi trong lúc tải và lỗi503.

## 8. Việc 6 — deployment, accessibility và tài liệu trình diễn

Docker/Nginx/SW/proxy/Hub/TLS đã có triển khai đáng kể. Kiểm lại cấu hình hiện có trước khi viết thêm.

- [ ] Production build dùng đúng Firebase/public URL; SPA refresh, API proxy, Hub upgrade và SW scope hoạt động.
- [ ] Google login/callback, logout và click push qua auth được kiểm đúng domain/HTTPS của bản bàn giao.
- [ ] Kiểm desktop/tablet/mobile, keyboard/focus, zoom200%, labels/error và screen reader cho các luồng mới.
- [ ] Không đưa authenticated API/ảnh/report vào SW cache hoặc log query có bearer.
- [ ] Nhận tên model/geometry/metric/scope từ M4; kiến trúc và source identity từ M1/M2/M6.
- [ ] Cung cấp deck và video/link có thể mở được. Audit chưa tìm thấy artifact đó trong repo, chưa kết luận tài liệu bên ngoài không tồn tại.
- [ ] Dry-run có timing; video dự phòng ghi rõ bản ghi/phạm vi/candidate, không trình bày như live.
- [ ] Kiểm video/slide không lộ token, secret, thông tin bệnh nhân; dùng dữ liệu TEST tổng hợp.

## 9. Cách kiểm và bàn giao

Chạy tập test hiện có và bổ sung tests mới theo phần đã sửa:

~~~powershell
cd src/web/aura-web
npm run lint
npx vitest run src/api/clinicManagement.test.ts src/pages/ClinicPatientPage.test.tsx src/pages/doctor/DoctorWorkspacePage.test.tsx src/pages/doctor/InteractiveImageViewer.test.tsx src/pages/AnalysisResultPage.test.tsx src/pages/BatchProgressPage.test.tsx src/pages/consultations/ConsultationsPage.w6m604.test.tsx --maxWorkers=1
npm run build
~~~

Các lệnh là kế hoạch, chưa phải kết quả. M6 phối hợp Playwright/API thật trên TEST; HTTP mock PASS không được đổi thành full-stack PASS. Không chạy lại benchmark khi chưa có chỉ đạo mới.

**Review focus:** response chậm sau đổi clinic; assignment đã thu hồi; history trang2; deep link thread trang2; thiếu AVR vẫn mở Result/PDF được. Mỗi điểm cần regression/E2E phù hợp.

**Bàn giao:**

- [ ] PR/SHA, API contracts sử dụng và trang/route mới.
- [ ] Lint/build/regression + E2E receipts ghi đúng mock/live/browser/role.
- [ ] Deck/video/dry-run receipt khớp bản hiện hành.
- [ ] Danh sách chưa kiểm và hạn chế; không tự chuyển Jira Done.

**Hoàn thành khi:** người dùng mới đi được onboarding → phân công → upload → review → history/report bằng UI; M6 kiểm lại và M1 đưa đúng web build vào gói bàn giao.

**Tài liệu phối hợp:** [M1](M1_HA_TANG_VA_BAN_GIAO.md), [M2](M2_BACKEND_VA_PHUC_HOI.md), [M4](M4_AI_VA_TAI_LAP.md), [M6](M6_PHAN_QUYEN_VA_NGHIEM_THU.md).
