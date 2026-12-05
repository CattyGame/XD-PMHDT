# Evidence AURA Sprint 8 M5

- Baseline đầu phiên `c7af78bc9e36d3abe1b061360ae9f7f54d66e680`. Nhánh đã tích hợp lại trên `origin/develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a` sau khi M1 lên develop.
- Candidate web `c00169090e7ced615ac38070efbd18634ab9ea65`, tree `208f2e1e0e12b7e0af62e794a9c161bddde3d652`. Các commit bàn giao tiếp theo thêm slide, video, evidence và công cụ ghi.
- Image web cục bộ `sha256:e3702319476c9219330f9b0f6b137a2f781292751c172e7d217adc24d85afcaf`, Nginx 1.30.8. Gateway dùng môi trường AURA TEST đang chạy. Chứng chỉ loopback được xác minh riêng. Manifest chung cho toàn backend/model/migration cần owner release cung cấp.

## Quality gate frontend

| Kiểm tra | Kết quả thực tế |
|---|---|
| `npm test -- --maxWorkers=2` | 1.112 đạt, 5 skip trong `aptosIntegration.test.ts` do thiếu dữ liệu replay REST. |
| `npm run lint` | Exit 0 với 14 cảnh báo React trong code đã có. |
| `npm run build` | Exit 0, SPA và Firebase Service Worker build thành công. Image Docker cuối cũng build thành công. |
| `npx playwright test --config playwright.m5-mock.config.ts` | 18/18 đạt trên Chromium với mock fixtures. Lượt trước phát hiện thứ tự Tab, bản cuối đã sửa. |
| Chính sách Nginx | `nginx -t` qua. `docker compose config --quiet` qua với cấu hình khai báo tổng hợp. Bộ kiểm transport TLS 8/8 đạt. Giá trị bearer tổng hợp gửi tới Hub không xuất hiện trong access/error log. |
| TC-W8-M5-01 | HTTPS loopback và gateway TEST kiểm được deep link, no-store, worker, 401 tới report/hub và asset 404. Live dương còn mở. |
| TC-W8-M5-02 | Có PowerPoint, UML chỉnh sửa được, Speaker Notes và kịch bản 10 phút. Dry-run toàn nhóm chưa diễn ra. |
| TC-W8-M5-03 | Video TEST 46,6 giây từ image Web Release, đã phát và tua offline. Live trên origin rollout chưa chạy. |

[Kiểm tra trình duyệt và header](loopback-checks.json) ghi lại đúng origin loopback, viewport, thời gian LCP cục bộ, cache và scope. LCP lấy trên Chromium chạy local với cache được dùng lại sau viewport đầu. NFR-3 còn cần đo dashboard và kết quả qua mạng và dataset đại diện. Không có thay đổi giá trị ảnh gốc, mask, hash native hoặc quy tắc null khi tạo bản build.

Homepage cũng reflow ở 320 px. Kiểm tra cặp màu ở tiêu đề, nội dung hero, CTA chính và tiêu đề vùng bác sĩ đo lần lượt 14,29:1, 6,88:1, 6,83:1 và 11,79:1.

## Ảnh chụp

Baseline chuyển người dùng chưa đăng nhập từ `/` sang `/login`. Ảnh sau chụp trực tiếp `/` từ profile Web Release qua Nginx HTTPS. Chromium kiểm tra không tràn ngang, các liên kết neo trỏ đúng section, FAQ dùng được với Enter và không có lỗi console trên homepage ở cả 5 viewport.

| Viewport | Trước | Sau |
|---|---|---|
| 1920 × 1080 | [Trước](screenshots/before-1920x1080.jpg) | [Sau](screenshots/after-1920x1080.jpg) |
| 1440 × 900 | [Trước](screenshots/before-1440x900.jpg) | [Sau](screenshots/after-1440x900.jpg) |
| 1366 × 768 | [Trước](screenshots/before-1366x768.jpg) | [Sau](screenshots/after-1366x768.jpg) |
| 768 × 1024 | [Trước](screenshots/before-768x1024.jpg) | [Sau](screenshots/after-768x1024.jpg) |
| 390 × 844 | [Trước](screenshots/before-390x844.jpg) | [Sau](screenshots/after-390x844.jpg) |

[Toàn trang desktop](screenshots/full-1440x900.jpg) · [Toàn trang mobile](screenshots/full-390x844.jpg) · [Đăng nhập mobile](screenshots/login-390.jpg)

Ảnh nghiệp vụ từ bản build có nhãn TEST và chạy trên dữ liệu tổng hợp. [Patient](screenshots/patient-1366.jpg) · [Upload](screenshots/upload-1366.jpg) · [Batch Upload](screenshots/clinic-upload-1366.jpg) · [Queue](screenshots/queue-1366.jpg) · [Kết quả](screenshots/result-1366.jpg) · [Report](screenshots/report-1366.jpg) · [Doctor](screenshots/doctor-image-1366.jpg) · [Billing](screenshots/billing-1366.jpg) · [Sandbox](screenshots/sandbox-1366.jpg) · [Chat](screenshots/chat-1366.jpg) · [Notifications](screenshots/notifications-1366.jpg) · [Admin](screenshots/admin-1366.jpg) · [Profile](screenshots/profile-1366.jpg)

## Thiết kế và tài nguyên

Apple Health cho ví dụ về cách giải thích quyền riêng tư và quyền chia sẻ. Mayo Clinic và Cleveland Clinic cung cấp nội dung giáo dục về võng mạc. Stanford trình bày rõ luồng ảnh đến bác sĩ. Google Health mô tả AI trong bối cảnh công cụ hỗ trợ sàng lọc. AURA giữ bố cục và nhận diện riêng. [Apple Health](https://www.apple.com/legal/privacy/data/en/health-app/) · [Mayo Clinic](https://www.mayoclinic.org/diseases-conditions/diabetic-retinopathy/symptoms-causes/syc-20371611) · [Cleveland Clinic](https://my.clevelandclinic.org/health/body/22694-retina-eye) · [Stanford Health Care](https://stanfordhealthcare.org/stanford-health-care-now/virtual-visits/remote-diabetic-eye-care-program.html) · [Google Health](https://health.google/imaging-and-diagnostics/)

Ảnh hero minh họa được tạo bằng ImageGen tích hợp cho AURA và tối ưu thành hai tệp WebP 32–106 kB. Chỉ dẫn tạo ảnh là một bác sĩ nhãn khoa Việt Nam đang dùng máy chụp đáy mắt với bệnh nhân trưởng thành trong phòng khám, ánh sáng cửa sổ dịu, sắc xanh dịu, bố cục đủ rộng cho thiết bị và hai nhân vật, không chữ, logo hay watermark. Hero dùng ảnh tĩnh. Scroll reveal tắt khi trình duyệt yêu cầu giảm chuyển động.

## Bàn giao

[Hướng dẫn deploy](../../../src/web/aura-web/docs/web-release.md) · [PowerPoint](../../design/AURA-Sprint8-Defense.pptx) · [Kịch bản bảo vệ](../../design/sprint8-defense-script.md) · [Video TEST](aura-demo-test.webm) · [Dry-run](demo-dry-run.md) · [Bản nháp comment Jira](jira-comments.md)

Callback Google trên origin rollout, tải báo cáo được cấp quyền qua gateway và WebSocket 101 thật còn chờ origin và tài khoản TEST được cấp quyền. NFR-9 cho toàn bộ hệ thống cần thêm evidence TLS nội bộ và mã hóa lưu trữ từ các owner. SCRUM-373 vẫn mở.

[M1 đã xác minh Chat và Report trên candidate TEST riêng](../../development/m1_sprint8_local_completion_20261204_r2.md). Bằng chứng đó đi với SHA và image của M1. Candidate M5 xác minh lại phần Web Release độc lập.
