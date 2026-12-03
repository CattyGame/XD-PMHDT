# SCRUM-409 · Web Vitals và hành trình ba click

## Trạng thái ngày 03/12/2026

- **PASS mock** · Luồng clinician đã đăng nhập và chọn bệnh nhân vẫn thực hiện ba click trên Chrome, Edge và Firefox. Test kiểm mở hộp chọn tệp, gửi ảnh rồi mở đúng ca và phạm vi clinic.
- **DEFERRED_REMEASUREMENT / KNOWN_LIMITATION** · Chủ dự án hoãn đo lại theo hướng dẫn cập nhật ngày 02/12. Ngưỡng Dashboard và Result p95 dưới 3 giây vẫn áp dụng khi mở lại phép đo. LCP 1,8 giây là mục tiêu bổ sung. Số liệu 25/11 và 02/12 dưới đây là bằng chứng lịch sử với từng profile, backend và ca tổng hợp tương ứng.
- Khi thực hiện lại, ghim image/model/config, browser/mạng/cache và readiness. Dùng waterfall đã lưu để chuẩn hóa các hop và đối chiếu request ID của M2/M6. Giữ xác thực, grant và vòng đời ảnh riêng tư.

## Đo chẩn đoán ngày 02/12/2026

Build Vite production từ `f1d07c1` trên `develop@ecb8606`, mở bằng Chrome channel 158.0.8127.88 headless trên Windows ở 1366×768. Chạy Gateway local và đăng nhập bằng tài khoản bác sĩ TEST. Sau một lượt warm-up, tắt HTTP cache bằng Chrome DevTools Protocol và chạy 20 navigation mỗi route, 150 ms latency, 1,6 Mbps xuống và 0,75 Mbps lên. Backend và phiên đã được khởi động trước lượt đo. p95 lấy mẫu thứ 19 theo thứ tự tăng. Dashboard ready khi hiện heading tài khoản. Result ready khi ca tổng hợp `isMock=true` ở trạng thái đã xử lý và ảnh gốc riêng tư từ Blob có `naturalWidth > 0`. Phép đo không tính thời gian chạy job AI mới.

| Route | Mẫu lỗi | Ready p50 | Ready p95 | LCP p95 |
| --- | ---: | ---: | ---: | ---: |
| Dashboard | 0/20 | 3.629 ms | 4.127 ms | 3.852 ms |
| Result | 0/20 | 5.677 ms | 6.355 ms | 3.952 ms |

| Hop Result | p50 | p95 |
| --- | ---: | ---: |
| Bootstrap | 578 ms | 669 ms |
| Profile | 810 ms | 963 ms |
| Chunk riêng Result | 214 ms | 233 ms |
| GET kết quả | 632 ms | 786 ms |
| Cấp quyền ảnh | 624 ms | 787 ms |
| Tải byte ảnh | 630 ms | 865 ms |
| Sau khi nhận byte đến UI ready, gồm decode và lịch render | 176 ms | 530 ms |

Hai route vượt 3 giây trong lần đo local. Waterfall Resource Timing cho thấy các lượt kiểm phiên, trả kết quả và tải ảnh nằm nối tiếp. Chunk riêng Result nhỏ hơn từng lượt API chính. Giữ route splitting và quy trình cấp quyền hiện tại. Cần M2/M6 đối chiếu timing nội bộ theo request trên deployment đã chốt rồi chạy lại trước/sau cùng profile. Nghiệm thu live vẫn **BLOCKED** vì Gateway, Analysis và AI Core local thiếu metadata revision để xác nhận cùng candidate SCRUM-397. Các số ngày 25/11 dùng profile khác. [Dữ liệu 40 mẫu](./SCRUM-409-2026-12-02-local-timings.json).

## Bằng chứng lịch sử

**TC-W7-M5-02 · 25/11/2026 (UTC+7).** [Draft PR #114](https://github.com/CattyGame/XD-PMHDT/pull/114).

## Hành trình clinician

**PASS (Playwright mock).** Bắt đầu khi tài khoản DOCTOR đã đăng nhập và hồ sơ bệnh nhân đã mở tại `/clinics/patients`. Luồng trước đây điều hướng qua trang upload, bỏ qua `patientId` đã được truyền, và cần thêm click qua batch để mở kết quả. Luồng hiện tại có ba thao tác.

1. Click **Chụp / Gửi ảnh phân tích** để mở hộp chọn tệp. Playwright mô phỏng thao tác chọn PNG trong hộp hệ điều hành.
2. Click **Gửi ảnh phòng khám** sau khi trang gán bệnh nhân đã được kiểm tra quyền lại ở API.
3. Click **Xem kết quả phân tích**. Với một ảnh do backend tiếp nhận ở trạng thái QUEUED, link mở đúng analysis và clinic. Trang đọc trạng thái từ API và tự theo dõi tới khi có kết quả hoặc hết thời hạn theo dõi.

Test xác nhận bearer và clinic, patient ID trong manifest, bytes PNG trong PUT, một lần finalize, và trạng thái chưa có kết quả AI. Quy trình chọn bệnh nhân, xác nhận gửi, xử lý retry/restore và điều hướng batch vẫn dùng cơ chế hiện có. Handoff tệp nằm trong React state của hai route bảo vệ và được hủy theo phiên. Quyền truy cập cuối vẫn do backend kiểm tra.

## Production bundle

Windows x64, Intel Core i7-1065G7, 8 luồng, RAM 8 GiB. Node 24.21.0, npm 11.19.0, Vite 8.3.3. Một build production mỗi SHA bằng `npm run build`, `VITE_ENABLE_MOCK=false`, Firebase fixture. Đo file minified trong `dist/assets`. Tải ban đầu gồm JS/CSS được liên kết trong `dist/index.html`, kể cả modulepreload. Cột gzip cộng các asset đã nén riêng. Mạng/cache không tham gia phép đo byte.

| Chỉ số | Trước · `547f355` | Sau · `26cbed1` |
| --- | ---: | ---: |
| JS ban đầu, kB | 668,66 | 535,38 |
| JS ban đầu gzip, kB | 191,63 | 159,34 |
| CSS ban đầu, kB | 58,25 | 22,14 |
| CSS ban đầu gzip, kB | 12,19 | 4,74 |
| Toàn bộ JS, kB | 668,66 | 678,25 |
| Toàn bộ JS gzip, kB | 191,63 | 208,64 |
| Chunk JS lớn nhất, kB | 668,66 | 381,27 |
| Chunk riêng Result, kB | Gộp trong entry | 12,33 (4,39 gzip) |

Baseline `547f35592f1255c6bd034b056129eed212e0a6a6`, tree `d516826260b78d84b3461328f298cf70e9c089f9`. Code sau tối ưu `26cbed196f5f42790db67802eed92aa2bf95ae1d`, tree `77ee9ef5026b51327bbd131f04f56bd0cbb72636`. JS tải ban đầu giảm khoảng **20%**. Tổng gzip tăng vì chia chunk và thêm mã xử lý luồng. Login và trang chủ tải sẵn. Route lớn tải theo nhu cầu, có trạng thái chờ và nút tải lại khi import thất bại.

## Ảnh và phiên

- **PASS (RTL)** — Kết quả tải preview thứ nhất trước. Request cấp quyền và bytes cho các ảnh phụ chỉ bắt đầu khi preview cách viewport tối đa 200 px (hoặc tải ngay nếu thiếu IntersectionObserver). Giữ nguyên original, mask, hình học và hash. Tái dùng chống trùng theo file ID và GET có `cache: 'no-store'`.
- **PASS (RTL)** — Blob URL bị thu hồi tại hạn quyền thực tế, kể cả khi tải bytes tốn thời gian. Khi viewer unmount hoặc đổi scope, yêu cầu đang chạy bị abort và Blob URL được thu hồi. Viewer gắn key với UID, account, profile version, clinic và analysis.
- **PASS (targeted)** — `ApplicationRoutes.test.tsx` 17 ca. Sau cập nhật luồng clinician, 25 ca ở `ApplicationRoutes`, `ClinicPatientPage` và `ClinicUploadPage`. `AnalysisResultPage` và `analysisResult` 25 ca. Playwright chromium luồng ba click 1 ca.

## Đo trên Gateway TEST cục bộ

| Chỉ số | Trước · `547f355` | Sau · `beca9c6` |
| --- | --- | --- |
| Dashboard p95 < 3 s | 3.490 ms · FAIL mục tiêu cục bộ | 2.970 ms · PASS mục tiêu cục bộ |
| Dashboard LCP p95 < 1,8 s (stretch) | 3.076 ms · FAIL | 2.704 ms · FAIL |
| Result p95 < 3 s | 5.346 ms · FAIL | 5.207 ms · FAIL |
| Result LCP p95 < 1,8 s (stretch) | 2.860 ms · FAIL | 2.612 ms · FAIL |

Build production trước và sau dùng cùng Firebase TEST và Gateway `127.0.0.1:5000` qua Vite preview loopback. Google Chrome 158.0.8127.88 headless, viewport 1366×768, cùng máy Windows ghi ở trên, mạng máy hiện hành, không throttle mạng/CPU. Khởi tạo phiên DOCTOR trước phép đo, warm-up mỗi route một lượt rồi giữ cache HTTP ấm. Mỗi mẫu bắt đầu từ full navigation. Dashboard kết thúc khi heading danh tính được cấp quyền xuất hiện. Result kết thúc khi UI hiển thị trạng thái COMPLETED của ca tổng hợp cố định và ảnh gốc riêng tư decode từ Blob. LCP lấy từ PerformanceObserver kể từ navigation, đọc ở 250 ms sau assertion readiness. p95 là mẫu thứ 29 của 30 giá trị đã sắp tăng. Các GET bảo vệ vẫn dùng `no-store`. Tổng cộng 120 mẫu readiness. Chuỗi đo nằm trong `test-results/scrum7-live-evidence.json` và `test-results/scrum7-live-result-evidence.json` của frontend checkout.

**Nghiệm thu performance live Sprint 7 · BLOCKED.** Các image backend hiện chạy thiếu thông tin revision để ghép với SCRUM-397. Phép đo cục bộ dùng Gateway thật, ca TEST đã seed từ Sprint 6 và kết quả có nhãn `isMock=true`. Dashboard đạt mục tiêu cục bộ với biên 30 ms. Result vẫn vượt mục tiêu 2.207 ms khi tính đến lúc ảnh gốc sẵn sàng. Để nghiệm thu, dùng deployment HTTPS đã chốt manifest, lấy timing riêng từ navigation → kết quả → cấp quyền ảnh → bytes/decode và chạy lại cả hai build trên profile lạnh/giới hạn như 150 ms RTT, 1,6 Mbps tải xuống và 0,75 Mbps tải lên. Ghi các image/model/config digest. Candidate đo sau là `beca9c627556b15357c74032781e2a937685fac0`, tree `bd69ddec1d4efcaeb7b3028826b1962191bf033b`.
