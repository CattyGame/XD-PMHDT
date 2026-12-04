# Nội dung comment Jira Sprint 8 M5

## SCRUM-426

M5 đã triển khai Web Release và redesign giao diện trên branch `feature/sprint8-m5-release`. Candidate web `c00169090e7ced615ac38070efbd18634ab9ea65` đã tích hợp các sửa đổi M1. Nginx HTTPS trên loopback phục vụ deep link 200, Service Worker đúng MIME/scope và từ chối report/hub chưa xác thực với 401 no-store. Vitest 1.112 đạt và 5 replay skip. Playwright MOCK 18/18 đạt. Đính kèm ma trận ảnh 5 viewport. Giữ task mở cho callback Google, tải báo cáo được cấp quyền và WebSocket 101 trên môi trường triển khai có tài khoản TEST.

## SCRUM-429

Đã chuẩn bị PowerPoint 10 slide và kịch bản 10 phút, gồm phạm vi SRS, sơ đồ kiến trúc, UML, OOP/SOLID/pattern theo source, demo và evidence. Slide dùng ảnh chụp UI từ candidate và ghi rõ TEST, nghiên cứu và deferred. Số lượng slide là phương án bàn giao theo nội dung đề tài vì chưa có rubric quy định số slide. Cần đối chiếu buổi dry-run nhóm và xác nhận trạng thái SCRUM-417, SCRUM-419, SCRUM-424 khi nghiệm thu.

## SCRUM-430

Đã quay video dự phòng từ Web Release local, có nhãn TEST và ca tổng hợp. Các bước gồm trang chủ, Patient, upload, queue, kết quả, báo cáo, Doctor, Sandbox và Chat. Kèm script ghi lại và phương án mất mạng. Quay live với Google OAuth, báo cáo được cấp quyền và Chat thật còn chờ môi trường/tài khoản TEST theo SCRUM-422 và SCRUM-426. SCRUM-373 vẫn mở.
