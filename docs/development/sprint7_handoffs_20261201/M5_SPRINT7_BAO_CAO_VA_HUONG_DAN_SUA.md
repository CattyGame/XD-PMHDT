# M5 — Rà soát và hướng hoàn thiện từng task Sprint 7

**Thành viên:** Lâm Trần Nguyễn Hoàng. **Cập nhật:** 02/12/2026, UTC+7.  
**Snapshot:** `develop@dcfe5667ec3de3591b8f989b804b1a8897109981`. Jira: SCRUM-408–410 đều **In Review**. Báo cáo thay bản 01/12; không thay UI/source trong lượt kiểm.

## 1. Kết luận từng task

| Task | Phần đã có | Phần cần hoàn thiện |
|---|---|---|
| [SCRUM-408 — Accessibility/responsive](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-408) | Có semantic/focus/reflow và test mock; modal race đã sửa | Manual keyboard/zoom/contrast/screen reader theo màn hình và trạng thái trên build tích hợp |
| [SCRUM-409 — Web vitals/≤3click](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-409) | Có lazy routes, flow và số đo lịch sử | Result readiness cũ vượt3s; chưa đo candidate cuối. Chủ dự án đã hoãn đo lại hiệu năng |
| [SCRUM-410 — Browser regression](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-410) | Unit/mock regression; privacy export download và clinic modal hiện chạy đạt | Bốn vai trò/real API/bytes/report/push trên cùng artifact; cập nhật ma trận browser và log lỗi cũ |

**Bản mới không còn kết luận modal race đang mở.** Những ca PDF503/worklist thiếu/chat chưa merge ở report25/11 cần được ghi đúng là lịch sử, không tự coi là lỗi develop hôm nay.

## 2. Xác minh mới ngày 02/12

Chạy trên source dcfe566 với Vitest, một worker:

```powershell
cd src/web/aura-web
node node_modules/vitest/vitest.mjs run src/pages/ClinicPatientPage.test.tsx src/pages/ProfilePage.test.tsx --maxWorkers=1 --reporter=verbose
```

**2 file, 7 test PASS, 0 fail/skip**: clinic scope/list/detail/register; profile conflict/reload, self privacy request/retention và download ACCESS_EXPORT.

Đối chiếu `ClinicPatientPage.tsx:47–72`: previousScope nhận biết lần đầu chọn clinic từ rỗng, giữ modal đang mở; đổi scope thực sự vẫn reset. Đây là sửa đúng nguyên nhân cũ. Bộ ba test ClinicPatientPage hiện chưa có một case riêng điều khiển promise getActorClinics resolve muộn; nếu mở rộng regression, thêm đúng ca này và ca đổi clinic/account, không thêm sleep/retry để che race.

Các test vừa chạy dùng fetch fixture/jsdom, **không chứng minh browser live hay server authorization**.

## 3. SCRUM-408 — Phần còn thiếu và cách làm

Nguồn: `docs/testing/SCRUM-408-accessibility-responsive.md`, login/upload/batch/result/doctor/admin/chat, component `AppModal.tsx` và CSS chung.

### Thiếu ở đâu

Checklist manual zoom200%, focus/screen reader, contrast đầy đủ và trạng thái error/null/409/deny chưa có bằng chứng hoàn chỉnh trên candidate hiện tại. Lighthouse login100 hoặc test reflow một số viewport không đủ kết luận mọi màn hình đạt accessibility.

### Hướng hoàn thiện

1. Pin build/config; ma trận login/upload/batch/result/doctor/admin/chat, mobile390×844/tablet768×1024/desktop và zoom200%.
2. Keyboard: Tab/Shift+Tab, focus visible, Enter/Space, Escape, dialog trap/return focus, Arrow/Home/End cho tab; không mất focus sau loading/reload409.
3. Kiểm label/name/error description/live region cho controls và loading/error/empty. Thông tin không chỉ dựa màu; null AVR đọc được cùng lý do.
4. Kiểm contrast trên nền thực tế cho text/UI, hover/focus/error/disabled phù hợp; không dùng duy nhất màu CSS mẫu để ký cả trang.
5. Bảng/chat/toolbar ở viewport nhỏ không che thao tác; bảng cuộn dùng được bằng keyboard; tên/tin nhắn dài không phá layout.
6. Nếu tái hiện lỗi, sửa component/CSS nhỏ nhất rồi test đúng behavior. Không thêm ARIA thay semantic native khi không cần.
7. Manual record ghi browser/device/viewport/zoom/role/steps/actual/screenshot/người kiểm; thiếu screen reader ghi NOT_TESTED.

**Chốt408:** đủ ma trận theo phạm vi task, không blocker keyboard/focus, manual evidence truy vết build. Không đánh dấu manual PASS trước khi thao tác.

## 4. SCRUM-409 — Hiệu năng và hành trình clinician

### Dữ liệu cần sửa cách diễn giải

Report25/11: dashboard p95 **2.970 ms**, result p95 **5.207 ms >3.000 ms**; kết quả seed có nhãn mock. Đây là **kết quả lịch sử**, không phải benchmark model A/build mới.

Không quy lỗi cho M2 chỉ từ số này. Không dùng bundle size/LCP của login thay result readiness. LCP<1,8s là stretch, khác SRS readiness<3s.

### Hướng xử lý hiện tại

- Ghi KNOWN_LIMITATION/DEFERRED_REMEASUREMENT cho performance; chủ dự án sẽ đo lại khi hoàn thiện dự án. Giữ ngưỡng3s, không “chốt PASS” từ quyết định hoãn.
- Giữ flow clinician đã login/chọn bệnh nhân: mở chọn file → gửi → xem kết quả, ≤3click theo quy tắc đã chốt; không tính thao tác hộp file OS.
- Cập nhật handoff sau merge, không ghi chat/worklist chưa có PR từ snapshot cũ.

### Khi mở lại đo

1. Pin candidate images/model/config, browser/device/network/cold/warm và định nghĩa ready.
2. Waterfall navigation → session → result API → image grant → private bytes/decode → UI ready; tách thời gian AI job chạy với mở trang kết quả đã có.
3. Gắn correlation ID cho M2/M6, lấy p50/p95/count/error, không chọn lượt đẹp nhất hoặc cộng p95 các hop.
4. Tối ưu điểm chậm có evidence: dependency tuần tự/duplicate fetch/decode/render; giữ auth trước bytes, cancellation và current scope.
5. Không cache PHI công khai/service worker, không stale positive grant. Logout/revoke/context change abort và revoke Blob URLs.
6. F5/offline/lost ACK/UNKNOWN không spinner mãi hoặc tạo thêm batch/finalize/charge; thiếu AVR giữ null+reason.

**Chốt409:** ≤3click có behavior test; performance đạt profile đúng hoặc vẫn ghi chưa đạt/hoãn, không thay tiêu chí.

## 5. SCRUM-410 — Browser/live regression

### Phần thiếu bằng chứng

`docs/testing/SCRUM-410-browser-regression.md` là snapshot25/11. Các số FAIL và giới hạn chat/PDF/FCM ở đó phải giữ ngày/SHA, thêm kết quả retest nếu có; không đổi dòng cũ thành PASS.

Gate còn `S7-CLUSTER-E2E-GAP`: cần deployment đủ service từ một candidate. Mock request interception không chứng minh quyền DB, push cloud hay PDF thật.

### Các bước hoàn thiện

1. Với M1 lấy exact candidate/source tree, images và config; với M6 chuẩn bị tài khoản TEST/fixture tổng hợp cho patient, doctor, clinicadmin, systemadmin.
2. Chạy lint/unit/build; preview **production build**, chỉ dùng Firebase TEST config đã quản lý ngoài Git. Không trộn session thật vào harness mock.
3. Ma trận Chrome/Edge/Firefox phải đúng binary/channel; thiếu binary ghi thiếu. Không gọi ba cấu hình Chromium là ba trình duyệt đã kiểm.
4. Live suite không fake API nghiệp vụ: upload mới tới terminal, worklist/review409, PDF/private bytes positive, revoke/cross-tenant negative, F5/offline/reconnect/chat/billing sandbox replay.
5. AI unavailable/LOW_QUALITY không bị hiểu là low risk; terminal error dừng polling. Render current384/historical224 đúng transform/caption, Grad-CAM không là lesion mask.
6. FCM tách server accepted, foreground receipt, background OS receipt, click và authorize lại sau revoke. Evidence người dùng đã gửi từ lượt cũ không tự chứng minh candidate mới.
7. Test optional APTOS skip phải ghi rõ điều kiện/scope; required live acceptance không lấy SKIP làm PASS.
8. Mỗi lỗi chuyển đúng owner bằng request/correlation ID, expected/actual/source/candidate; không nới assertion auth hoặc thêm mock runtime để vượt gate.

Lệnh browser mock có sẵn để tái lập sau build/preview:

```powershell
$env:AURA_BATCH_MOCK_BASE_URL='http://127.0.0.1:4180'
npx playwright test --config playwright.m5-mock.config.ts
npx playwright test --config playwright.w7-m6-04.config.ts
npx playwright test --config playwright.m5-browsers.config.ts
```

Chỉ chạy trên preview/fixture riêng đã cấu hình. Tên config không chứng minh live; đọc route mocks, baseURL và binary trước khi ghi kết quả.

## 6. M5 cần gửi lại

- Accessibility matrix manual theo trạng thái và viewport.
- Browser report đúng build, tách mock/live/REUSED/NOT_TESTED; source SHA/image manifest.
- Defect log cập nhật modal đã sửa; log live lịch sử giữ scope và retest riêng.
- Waterfall/correlation phục vụ giai đoạn đo lại; không ép M1/M2 chạy benchmark ngay.
- Phối hợp M2 report/worklist, M4 null/geometry, M6 roles/revoke/RTM, M1 HTTPS/build/storage.

**Giới hạn:** mới chạy 7 test mục tiêu bằng jsdom; chưa manual accessibility, Chrome/Edge/Firefox live, receipt FCM hoặc đo lại web vitals trên artifact cuối.
