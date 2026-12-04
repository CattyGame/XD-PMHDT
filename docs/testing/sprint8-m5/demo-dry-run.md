# Kịch bản demo và phương án mất mạng

SCRUM-430 · TC-W8-M5-03

## Video dự phòng

Mở `aura-demo-test.webm` ở chế độ toàn màn hình và đọc lời dẫn bên dưới. Video dài 46,6 giây, 1366 × 768, đã phát và tua thử offline trong Chromium. Video quay trực tiếp image Web Release cục bộ. Nhãn TEST nằm trên video vì đăng nhập, dữ liệu nghiệp vụ, AI, Report, Billing và Chat sử dụng phản hồi tổng hợp do Playwright chặn và trả về. Ảnh dùng trong lượt tải là `data-assets/synthetic-fundus-smoke.png`.

| Phần | Lời dẫn |
|---|---|
| Trang chủ | “AURA hỗ trợ phân tích ảnh đáy mắt và theo dõi hồ sơ. Từ đây người dùng có thể đi thẳng đến luồng phân tích.” |
| Patient và Upload | “Tài khoản tổng hợp gửi một ảnh đáy mắt. Biên nhận xác nhận lượt gửi vừa đến.” |
| Queue và Result | “Tiến độ được đọc lại từ API. Sau khi xử lý, người dùng có thể mở ảnh gốc và xem thông tin hỗ trợ.” |
| Report và Doctor | “Hệ thống kiểm quyền tải PDF, và bác sĩ mở hồ sơ thẩm định qua danh sách ca.” |
| Billing và Chat | “Thanh toán chạy trong Sandbox TEST. Hội thoại minh họa cách trao đổi theo hồ sơ với WebSocket giả lập.” |
| Kết | “AURA giúp người dùng biết hồ sơ đang ở bước nào và bác sĩ biết dữ liệu nào đang xem.” |

## Dry-run trên máy trình bày

- Kiểm candidate SHA, image ID và chỉ dùng dữ liệu tổng hợp. Mở thử video offline trước khi bắt đầu, đặt ở mốc 0:00 và bật chế độ toàn màn hình.
- Chuẩn bị tab trang chủ và tab TEST đã đăng nhập trước buổi trình bày. Dùng profile trình duyệt riêng. Tắt thông báo hệ điều hành, tránh dùng công cụ Network hoặc mở thông tin tài khoản trong bản ghi.
- Diễn tập một lượt từ upload đến báo cáo và một lượt từ Doctor Workspace đến Chat. Đọc nhãn TEST trước khi bắt đầu. Nếu cần mở luồng OAuth hoặc dữ liệu thật, dùng origin và tài khoản TEST đã được cấp phép.
- Giả lập mất mạng trong trang TEST hoặc chạy các ca offline của Playwright. Quan sát giao diện hiện trạng thái chờ, kết nối lại và kiểm thử đọc lại trạng thái. Dừng thao tác nếu môi trường không xác nhận được quyền.
- Khi live mất mạng hoặc xác thực không tiếp tục được, chuyển sang video có nhãn TEST rồi mở [ảnh tĩnh](README.md#ảnh-chụp) nếu trình phát gặp lỗi. Chỉ quay về live sau khi kiểm kết nối và xác thực lại bằng profile TEST.

## Quay lại bằng công cụ có sẵn

Từ `src/web/aura-web`, chạy `node scripts/capture-w8-release.mjs https://localhost:5450` với Web Release loopback và gateway TEST đang chạy. Nếu dùng CA loopback riêng, đặt `AURA_LOOPBACK_CERT` thành đường dẫn tới chứng chỉ được dùng. Có thể đặt `AURA_CAPTURE_ONLY=demo` để ghi lại phần video. Script từ chối hostname ngoài loopback.

Kịch bản production cần origin OAuth đã đăng ký và tài khoản TEST có quyền dương và âm trên cùng một ca tổng hợp. Thực hiện cuộc gọi và tải báo cáo live sau khi các phụ thuộc SCRUM-422 và SCRUM-426 có evidence riêng.
