# AURA — Activity và Sequence theo implementation

**Baseline:** `b37d390d4bc87b0de088f32598f3ddce04007a91` · **Ngày đối chiếu:** 2026-12-07 · **Số luồng:** 36 · **Số sơ đồ:** 72.

Bộ tài liệu dùng cho báo cáo môn học. Mỗi chức năng có Activity, Sequence, bảng thông điệp đầy đủ, ngoại lệ và đường dẫn mã nguồn. Sơ đồ mô tả source; không tự nâng trạng thái nghiệm thu SRS/RTM thành PASS.

[Mở thư viện HTML](index.html) · [Tài liệu ghép đầy đủ](AURA_ACTIVITY_SEQUENCE.md) · [Bảng phủ 39 yêu cầu](COVERAGE.md) · [Cách dựng và kiểm tra](MAINTENANCE.md) · [Nguồn công cụ và giấy phép](THIRD_PARTY_NOTICES.md)

## Cách đọc

- Activity dùng initial/final UML, action và decision có guards CÓ/KHÔNG. Trách nhiệm được ghi trong từng action; không phải sơ đồ swimlane đầy đủ. Các action được nhóm để một hình vẫn đọc được; bảng Sequence giữ chi tiết call.
- Sequence đọc từ trên xuống, tối đa 5 lifeline và 12 message/hình. `alt` hiển thị một quyết định chính. Đường liền là call; đường đứt đầu kín là response; đường đứt đầu mở là async event. Không có trục thời gian định lượng.
- Hình tổng quan nhóm nhiều dịch vụ trong một lifeline có tên rõ ràng; hình chi tiết mở các ranh giới phù hợp. Các lỗi phụ/retry và khác biệt source được ghi ở phần ràng buộc.
- `IMPLEMENTED` chỉ có nghĩa có luồng tương ứng trong source đã đối chiếu. `OPTIONAL_PROFILE` cần profile triển khai riêng. Cả hai không đồng nghĩa kiểm định production/lâm sàng.

## Danh mục chức năng

| ID | Chức năng | Activity | Sequence | Thuyết minh |
|---|---|---|---|---|
| 00 | Toàn hệ thống: từ ảnh đến báo cáo | [SVG](svg/00-system-overview-activity.svg) | [SVG](svg/00-system-overview-sequence.svg) | [Nguồn và ngoại lệ](workflows/00-system-overview.md) |
| 01 | Đăng ký, đăng nhập và cấp phiên backend | [SVG](svg/01-auth-bootstrap-activity.svg) | [SVG](svg/01-auth-bootstrap-sequence.svg) | [Nguồn và ngoại lệ](workflows/01-auth-bootstrap.md) |
| 02 | Khôi phục phiên, retry và đăng xuất | [SVG](svg/02-session-logout-activity.svg) | [SVG](svg/02-session-logout-sequence.svg) | [Nguồn và ngoại lệ](workflows/02-session-logout.md) |
| 03 | Xem và cập nhật hồ sơ cá nhân | [SVG](svg/03-profile-update-activity.svg) | [SVG](svg/03-profile-update-sequence.svg) | [Nguồn và ngoại lệ](workflows/03-profile-update.md) |
| 04 | Đăng ký và xét duyệt phòng khám | [SVG](svg/04-clinic-registration-activity.svg) | [SVG](svg/04-clinic-registration-sequence.svg) | [Nguồn và ngoại lệ](workflows/04-clinic-registration.md) |
| 05 | Mời và chấp nhận thành viên phòng khám | [SVG](svg/05-clinic-invitation-activity.svg) | [SVG](svg/05-clinic-invitation-sequence.svg) | [Nguồn và ngoại lệ](workflows/05-clinic-invitation.md) |
| 06 | Danh bạ và hồ sơ bệnh nhân phòng khám | [SVG](svg/06-patient-registry-activity.svg) | [SVG](svg/06-patient-registry-sequence.svg) | [Nguồn và ngoại lệ](workflows/06-patient-registry.md) |
| 07 | Phân công, thu hồi và chuyển bác sĩ | [SVG](svg/07-doctor-assignment-activity.svg) | [SVG](svg/07-doctor-assignment-sequence.svg) | [Nguồn và ngoại lệ](workflows/07-doctor-assignment.md) |
| 08 | Quản lý chiến dịch và gắn batch | [SVG](svg/08-campaign-activity.svg) | [SVG](svg/08-campaign-sequence.svg) | [Nguồn và ngoại lệ](workflows/08-campaign.md) |
| 09 | Tải nhiều ảnh: manifest, item và finalize | [SVG](svg/09-bulk-upload-activity.svg) | [SVG](svg/09-bulk-upload-sequence.svg) | [Nguồn và ngoại lệ](workflows/09-bulk-upload.md) |
| 10 | Khôi phục tải ảnh và kết quả chưa rõ | [SVG](svg/10-upload-recovery-activity.svg) | [SVG](svg/10-upload-recovery-sequence.svg) | [Nguồn và ngoại lệ](workflows/10-upload-recovery.md) |
| 11 | Outbox và giao nhận công việc bền vững | [SVG](svg/11-outbox-activity.svg) | [SVG](svg/11-outbox-sequence.svg) | [Nguồn và ngoại lệ](workflows/11-outbox.md) |
| 12 | Worker: claim, gọi AI và commit kết quả | [SVG](svg/12-worker-activity.svg) | [SVG](svg/12-worker-sequence.svg) | [Nguồn và ngoại lệ](workflows/12-worker.md) |
| 13 | AI tích hợp đã bật: mạch, AVR và DR | [SVG](svg/13-ai-inference-activity.svg) | [SVG](svg/13-ai-inference-sequence.svg) | [Nguồn và ngoại lệ](workflows/13-ai-inference.md) |
| 14 | Lỗi AI, retry và trạng thái kết thúc | [SVG](svg/14-worker-retry-activity.svg) | [SVG](svg/14-worker-retry-sequence.svg) | [Nguồn và ngoại lệ](workflows/14-worker-retry.md) |
| 15 | Xem kết quả, lịch sử và ảnh chú thích | [SVG](svg/15-history-results-activity.svg) | [SVG](svg/15-history-results-sequence.svg) | [Nguồn và ngoại lệ](workflows/15-history-results.md) |
| 16 | Bác sĩ đánh giá kết quả với version binding | [SVG](svg/16-doctor-review-activity.svg) | [SVG](svg/16-doctor-review-sequence.svg) | [Nguồn và ngoại lệ](workflows/16-doctor-review.md) |
| 17 | Tạo PDF/CSV/ZIP và tải snapshot bảo vệ | [SVG](svg/17-report-snapshot-activity.svg) | [SVG](svg/17-report-snapshot-sequence.svg) | [Nguồn và ngoại lệ](workflows/17-report-snapshot.md) |
| 18 | Chọn gói dịch vụ và tạo đơn hàng | [SVG](svg/18-purchase-order-activity.svg) | [SVG](svg/18-purchase-order-sequence.svg) | [Nguồn và ngoại lệ](workflows/18-purchase-order.md) |
| 19 | Thanh toán Sandbox và cộng credit một lần | [SVG](svg/19-sandbox-payment-activity.svg) | [SVG](svg/19-sandbox-payment-sequence.svg) | [Nguồn và ngoại lệ](workflows/19-sandbox-payment.md) |
| 20 | Reserve, capture và release credit phân tích | [SVG](svg/20-credit-settlement-activity.svg) | [SVG](svg/20-credit-settlement-sequence.svg) | [Nguồn và ngoại lệ](workflows/20-credit-settlement.md) |
| 21 | Inbox đối soát tài chính từ terminal event | [SVG](svg/21-settlement-inbox-activity.svg) | [SVG](svg/21-settlement-inbox-sequence.svg) | [Nguồn và ngoại lệ](workflows/21-settlement-inbox.md) |
| 22 | Hoàn credit có bằng chứng và chống lặp | [SVG](svg/22-refund-activity.svg) | [SVG](svg/22-refund-sequence.svg) | [Nguồn và ngoại lệ](workflows/22-refund.md) |
| 23 | Chat: gửi REST, nhận SignalR và chống lặp | [SVG](svg/23-consultation-chat-activity.svg) | [SVG](svg/23-consultation-chat-sequence.svg) | [Nguồn và ngoại lệ](workflows/23-consultation-chat.md) |
| 24 | Từ sự kiện đến inbox và giao FCM | [SVG](svg/24-notification-events-activity.svg) | [SVG](svg/24-notification-events-sequence.svg) | [Nguồn và ngoại lệ](workflows/24-notification-events.md) |
| 25 | Bật push, nhận nền và mở thông báo an toàn | [SVG](svg/25-push-inbox-activity.svg) | [SVG](svg/25-push-inbox-sequence.svg) | [Nguồn và ngoại lệ](workflows/25-push-inbox.md) |
| 26 | Dashboard, thống kê và xu hướng theo quyền | [SVG](svg/26-analytics-activity.svg) | [SVG](svg/26-analytics-sequence.svg) | [Nguồn và ngoại lệ](workflows/26-analytics.md) |
| 27 | Danh sách cảnh báo và xác nhận xử lý | [SVG](svg/27-alerts-activity.svg) | [SVG](svg/27-alerts-sequence.svg) | [Nguồn và ngoại lệ](workflows/27-alerts.md) |
| 28 | Quản trị tài khoản, vai trò và doctor capability | [SVG](svg/28-admin-accounts-activity.svg) | [SVG](svg/28-admin-accounts-sequence.svg) | [Nguồn và ngoại lệ](workflows/28-admin-accounts.md) |
| 29 | Cập nhật cấu hình AI có version và smoke | [SVG](svg/29-admin-ai-config-activity.svg) | [SVG](svg/29-admin-ai-config-sequence.svg) | [Nguồn và ngoại lệ](workflows/29-admin-ai-config.md) |
| 30 | Quản trị gói dịch vụ và phiên bản giá | [SVG](svg/30-admin-catalog-activity.svg) | [SVG](svg/30-admin-catalog-sequence.svg) | [Nguồn và ngoại lệ](workflows/30-admin-catalog.md) |
| 31 | Phản hồi bác sĩ gắn đúng kết quả AI | [SVG](svg/31-doctor-feedback-activity.svg) | [SVG](svg/31-doctor-feedback-sequence.svg) | [Nguồn và ngoại lệ](workflows/31-doctor-feedback.md) |
| 32 | Xuất campaign và thống kê nghiên cứu | [SVG](svg/32-research-export-activity.svg) | [SVG](svg/32-research-export-sequence.svg) | [Nguồn và ngoại lệ](workflows/32-research-export.md) |
| 33 | Yêu cầu xuất hoặc xóa dữ liệu cá nhân | [SVG](svg/33-privacy-activity.svg) | [SVG](svg/33-privacy-sequence.svg) | [Nguồn và ngoại lệ](workflows/33-privacy.md) |
| 34 | Audit và mẫu thông báo an toàn | [SVG](svg/34-audit-templates-activity.svg) | [SVG](svg/34-audit-templates-sequence.svg) | [Nguồn và ngoại lệ](workflows/34-audit-templates.md) |
| 35 | Camera/NiFi: tiếp nhận ảnh bằng service principal | [SVG](svg/35-camera-activity.svg) | [SVG](svg/35-camera-sequence.svg) | [Nguồn và ngoại lệ](workflows/35-camera.md) |

## Ranh giới nghiệp vụ cần giữ

- AI phục vụ: ResNet34 APTOS A cho DR/Không DR; RRWNet RITE + LU-Net v2 cho AVR khi bật integrated research. Không gán V4/SSL đang nghiên cứu thành model phục vụ.
- AVR thiếu giữ null và reason; COMPLETED không có nghĩa đã đo được AVR hay đã được bác sĩ duyệt. NO_DR không phải mắt khỏe/nguy cơ thấp.
- Thanh toán Sandbox; reserve trừ credit, capture không trừ lại, release chỉ khi có bằng chứng phù hợp.
- Tài nguyên riêng tư được kiểm quyền hiện hành; push/deep link không cấp quyền. Admin không có wildcard đọc mọi ảnh.
- OCT inference, DICOM/FHIR export, training tự động và tự liên kết clinic patient-account không được mô tả là đã hoàn thiện.
- Không sửa/xóa các sơ đồ Sprint cũ; SAD và README liên kết tới bộ hiện hành này.
