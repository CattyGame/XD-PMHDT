# Phủ yêu cầu chức năng FR-1–FR-39

> Bảng trạng thái dưới đây là baseline của bộ sơ đồ06/12. Đối chiếu hiện hành và phần UI phân công mới xem [62 yêu cầu09/12](../../requirements/current_status_20261209.md); không đọc PLANNED lịch sử thành chức năng chưa được triển khai hiện tại.

Đối chiếu SRS v0.2 với baseline source b37d390. Cột SRS giữ nguyên trạng thái gốc theo tài liệu, không phải đánh giá Done mới. Hình `00` chỉ tổng quan; bảng dưới chỉ tính các hình chi tiết.

| Yêu cầu | Nội dung SRS | Sơ đồ chi tiết | Trạng thái SRS được bảo toàn |
|---|---|---|---|
| FR-1 | Cho phép đăng ký và đăng nhập bằng email, Google hoặc phương thức social authentication được lựa chọn. | [01](workflows/01-auth-bootstrap.md), [02](workflows/02-session-logout.md) | PARTIAL: Google login/session đã có evidence M6; kiểm đầy đủ email/expiry ở bản cuối. |
| FR-2 | Cho phép gửi một hoặc nhiều ảnh võng mạc Fundus/OCT để phân tích theo modality được hỗ trợ. | [09](workflows/09-bulk-upload.md), [10](workflows/10-upload-recovery.md), [11](workflows/11-outbox.md), [12](workflows/12-worker.md), [14](workflows/14-worker-retry.md), [35](workflows/35-camera.md) | PARTIAL: Fundus/batch đã tích hợp; OCT inference DEFERRED, input không hỗ trợ bị từ chối. |
| FR-3 | Cho phép xem kết quả AI và mức nguy cơ khi có kết quả hợp lệ; phân biệt kết quả AI với đánh giá của bác sĩ. | [12](workflows/12-worker.md), [13](workflows/13-ai-inference.md), [14](workflows/14-worker-retry.md), [15](workflows/15-history-results.md) | PARTIAL: AI nghiên cứu V2 đã tích hợp; không có xác nhận nguy cơ lâm sàng. |
| FR-4 | Cho phép xem ảnh chú thích thể hiện khu vực mạch cần xem xét và các yếu tố giải thích được hỗ trợ. | [12](workflows/12-worker.md), [13](workflows/13-ai-inference.md), [15](workflows/15-history-results.md) | PARTIAL: Protected annotation/layers đã có; hoàn thiện Doctor UI/version mapping. |
| FR-5 | Cung cấp khuyến nghị hoặc cảnh báo sức khỏe theo chính sách nội dung và kết quả hợp lệ. | [13](workflows/13-ai-inference.md), [27](workflows/27-alerts.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-6 | Cho phép xem lịch sử phân tích cá nhân và các báo cáo trước đó được phép truy cập. | [15](workflows/15-history-results.md) | PARTIAL: Có lookup/history nền; xác nhận mọi vai trò và pagination cuối. |
| FR-7 | Cho phép tải hoặc xuất báo cáo dưới dạng PDF/CSV theo quyền truy cập. | [17](workflows/17-report-snapshot.md), [32](workflows/32-research-export.md) | PARTIAL: PDF/CSV/ZIP có bằng chứng baseline; bổ sung campaign và regression. |
| FR-8 | Cho phép quản lý và cập nhật các trường hồ sơ cá nhân, thông tin y tế được phép. | [03](workflows/03-profile-update.md) | PARTIAL: Profile API có nền; hoàn thiện UI/validation/lifecycle. |
| FR-9 | Thông báo khi kết quả AI sẵn sàng; nội dung thông báo phải tuân thủ chính sách bảo vệ dữ liệu. | [02](workflows/02-session-logout.md), [24](workflows/24-notification-events.md), [25](workflows/25-push-inbox.md) | PARTIAL: Đã có FCM receipt thật M5; kiểm event/click/revoke ở candidate cuối. |
| FR-10 | Cho phép trao đổi với bác sĩ được phân công qua chức năng nhắn tin trong ứng dụng. | [23](workflows/23-consultation-chat.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-11 | Cho phép mua hoặc gia hạn gói dịch vụ phân tích. | [18](workflows/18-purchase-order.md), [19](workflows/19-sandbox-payment.md) | PARTIAL: Sandbox và order/credit đã tích hợp; catalog authority/renew thủ công cần chốt. |
| FR-12 | Cho phép xem lịch sử thanh toán và credit còn lại. | [18](workflows/18-purchase-order.md), [19](workflows/19-sandbox-payment.md), [20](workflows/20-credit-settlement.md), [21](workflows/21-settlement-inbox.md), [22](workflows/22-refund.md) | PARTIAL: Có order detail và wallet; lịch sử/usage cần bổ sung. |
| FR-13 | Cho phép Doctor đăng nhập và quản lý hồ sơ bệnh nhân được phân công trong phạm vi được phép. | [01](workflows/01-auth-bootstrap.md), [06](workflows/06-patient-registry.md), [07](workflows/07-doctor-assignment.md), [15](workflows/15-history-results.md) | PARTIAL: M6 authority/assignment/history đã tích hợp; hồi quy bản cuối. |
| FR-14 | Cho phép Doctor xem kết quả AI và annotation của bệnh nhân được phép truy cập. | [15](workflows/15-history-results.md), [16](workflows/16-doctor-review.md) | PARTIAL: Doctor private content đã sửa; bổ sung layer/trend. |
| FR-15 | Cho phép Doctor xác nhận hoặc chỉnh sửa nhận định qua doctor review; không ghi đè AI result gốc. | [16](workflows/16-doctor-review.md) | PARTIAL: Review/revision/409 có bằng chứng; kiểm snapshot nhiều version. |
| FR-16 | Cho phép Doctor thêm ghi chú y tế, chẩn đoán hoặc khuyến nghị theo quyền được cấp. | [16](workflows/16-doctor-review.md) | PARTIAL: Review persistence có nền; final UI/audit còn trong backlog. |
| FR-17 | Cho phép Doctor xem lịch sử, các phân tích trước và dữ liệu xu hướng của bệnh nhân được phép truy cập. | [15](workflows/15-history-results.md), [26](workflows/26-analytics.md) | PARTIAL: History đã có; trend theo model/config cần bổ sung. |
| FR-18 | Cho phép tìm kiếm/lọc bệnh nhân theo ID, tên hoặc mức nguy cơ hợp lệ trong phạm vi được phân công. | [06](workflows/06-patient-registry.md), [07](workflows/07-doctor-assignment.md), [15](workflows/15-history-results.md) | PARTIAL: Worklist/filter đã có; kiểm phạm vi truy vấn ở final suite. |
| FR-19 | Cho phép Doctor gửi phản hồi để hỗ trợ cải thiện AI và quy trình retraining. | [31](workflows/31-doctor-feedback.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-20 | Cho phép Doctor trao đổi tư vấn với Patient qua chat trong phạm vi quan hệ được phép. | [23](workflows/23-consultation-chat.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-21 | Cho phép Doctor xem tổng hợp hoạt động hoặc thống kê phân tích theo quyền. | [26](workflows/26-analytics.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-22 | Cho phép đăng ký Clinic và thực hiện quy trình xác minh tổ chức. | [04](workflows/04-clinic-registration.md) | PARTIAL: Clinic lifecycle backend có nền; hoàn thiện Admin UI. |
| FR-23 | Cho phép Clinic quản lý các tài khoản Doctor/Patient và quan hệ thành viên trong phạm vi tổ chức theo quyền. | [05](workflows/05-clinic-invitation.md), [06](workflows/06-patient-registry.md), [07](workflows/07-doctor-assignment.md) | PARTIAL: Membership/invitation/registry đã sửa; hồi quy revoke. |
| FR-24 | Cho phép Clinic gửi nhiều ảnh theo batch và theo dõi trạng thái từng ảnh. | [08](workflows/08-campaign.md), [09](workflows/09-bulk-upload.md), [10](workflows/10-upload-recovery.md), [11](workflows/11-outbox.md), [12](workflows/12-worker.md), [14](workflows/14-worker-retry.md), [35](workflows/35-camera.md) | PARTIAL: 100-image upload/resume có tests; cần đo workload thật cùng AI capacity. |
| FR-25 | Cho phép Clinic theo dõi báo cáo phân tích bệnh nhân và dữ liệu nguy cơ tổng hợp được phép. | [08](workflows/08-campaign.md), [26](workflows/26-analytics.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-26 | Cho phép tạo báo cáo cho các chiến dịch sàng lọc của Clinic. | [08](workflows/08-campaign.md), [17](workflows/17-report-snapshot.md), [32](workflows/32-research-export.md) | PARTIAL: Có batch report; campaign report cần AC riêng. |
| FR-27 | Cho phép theo dõi số ảnh đã phân tích và mức sử dụng gói dịch vụ. | [20](workflows/20-credit-settlement.md), [21](workflows/21-settlement-inbox.md), [22](workflows/22-refund.md), [26](workflows/26-analytics.md) | PARTIAL: Có wallet/ledger; usage dashboard cần bổ sung. |
| FR-28 | Cho phép Clinic mua hoặc gia hạn gói dịch vụ cấp tổ chức. | [18](workflows/18-purchase-order.md), [19](workflows/19-sandbox-payment.md) | PARTIAL: Clinic Sandbox đã có; public catalog/version cần thống nhất. |
| FR-29 | Cho phép Clinic nhận cảnh báo bệnh nhân có nguy cơ cao hoặc xu hướng bất thường khi có dữ liệu và quy tắc hợp lệ. | [24](workflows/24-notification-events.md), [27](workflows/27-alerts.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-30 | Cho phép xuất thống kê tổng hợp phục vụ nghiên cứu hoặc quản lý theo quyền và chính sách bảo vệ dữ liệu. | [32](workflows/32-research-export.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-31 | Cho phép Admin quản lý tài khoản User, Doctor và Clinic, gồm bật, tắt và chỉnh sửa theo quyền. | [28](workflows/28-admin-accounts.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-32 | Cho phép Admin định nghĩa hoặc cập nhật vai trò và quyền truy cập theo chính sách. | [28](workflows/28-admin-accounts.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-33 | Cho phép quản lý tham số AI, threshold và chính sách retraining có version và audit. | [29](workflows/29-admin-ai-config.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-34 | Cho phép quản lý package, giá và mô hình tính phí. | [30](workflows/30-admin-catalog.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-35 | Cung cấp dashboard tổng hợp sử dụng, doanh thu và hiệu năng AI trong phạm vi dữ liệu được phép. | [26](workflows/26-analytics.md), [30](workflows/30-admin-catalog.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-36 | Cung cấp thống kê số ảnh, phân bố nguy cơ và tỷ lệ lỗi với định nghĩa phép đo rõ ràng. | [26](workflows/26-analytics.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-37 | Cho phép quản lý audit log, privacy settings và các quy trình liên quan đến bảo vệ dữ liệu. | [02](workflows/02-session-logout.md), [33](workflows/33-privacy.md), [34](workflows/34-audit-templates.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-38 | Cho phép Admin phê duyệt hoặc tạm ngừng đăng ký Clinic theo quy trình. | [04](workflows/04-clinic-registration.md) | PARTIAL: Có PATCH clinic status; hoàn thiện UI và audit. |
| FR-39 | Cho phép quản lý mẫu thông báo và chính sách giao tiếp. | [25](workflows/25-push-inbox.md), [34](workflows/34-audit-templates.md) | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |

## Những phần chỉ được phủ một phần trong implementation

- FR-2: FUNDUS có luồng, OCT inference bị từ chối; không có sơ đồ giả cho OCT.
- FR-5/29: hiển thị khuyến nghị/cảnh báo chỉ khi có dữ liệu/quy tắc hợp lệ; integrated research không có mức nguy cơ lâm sàng được chứng nhận.
- FR-7: PDF/CSV/ZIP có luồng; DICOM/FHIR ngoài phạm vi hiện hành.
- FR-19/33: có feedback và cấu hình versioned; không có pipeline retraining tự động được suy ra từ đó.
- FR-23: có registry/membership/assignment; không có self-service link clinic patient-account.
- FR-30: research summary pseudonymized, không phải xuất mask/ảnh để train.
- FR-39: có safe templates và device subscription; không suy ra có API lưu preferences cho mọi kênh.
