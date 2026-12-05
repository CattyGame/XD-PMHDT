# Kịch bản bảo vệ AURA

SCRUM-429 · TC-W8-M5-02 · NFR-17

Thời lượng đề xuất 10 phút, chưa tính hỏi đáp. Bản PowerPoint có lời dẫn và nguồn trong Speaker Notes. Tài liệu đề tài xác định phạm vi sản phẩm, tài liệu và UML 2.0. Số slide bên dưới là phương án trình bày của nhóm trong khi chưa có rubric quy định số lượng.

| Thời gian | Slide | Lời dẫn và thao tác |
|---|---|---|
| 0:00–0:35 | 1. AURA | “Một ảnh đáy mắt đi qua những bước nào trước khi bác sĩ có thể xem? Nhóm em xây dựng AURA để người gửi ảnh theo dõi từng bước và bác sĩ thẩm định ca trong phạm vi được cấp.” |
| 0:35–1:20 | 2. Bài toán | Đặt một ảnh tổng hợp vào ba bối cảnh. Bệnh nhân cần biết ảnh đã đến hay chưa. Bác sĩ cần đối chiếu ảnh và trạng thái thẩm định. Quản trị cần theo dõi cấu hình và nhật ký. |
| 1:20–2:15 | 3. SRS | Chỉ rõ phạm vi FUNDUS V2 và Sandbox. Đọc ví dụ “chưa đo được” giữ null và lý do. DR nhị phân là đầu ra nghiên cứu. OCT, DICOM/FHIR và thanh toán production đang hoãn. |
| 2:15–3:30 | 4. Kiến trúc | Đi theo Web, Nginx, YARP và nhóm dịch vụ. Worker nhận việc qua RabbitMQ và gọi AI Core bằng HTTP. PostgreSQL lưu trạng thái bền vững. Redis phục vụ đọc nhanh. Blob lưu ảnh và báo cáo riêng tư. |
| 3:30–4:40 | 5. UML trình tự | Chỉ biên nhận 202, trạng thái từ GET và bước kiểm quyền khi đọc báo cáo. Giải thích điểm commit trạng thái và sự kiện, rồi vì sao giao diện có thể đọc lại sau refresh. |
| 4:40–5:55 | 6. OOP và pattern | Mở `JobProcessor` và `IJobRepository` trong source. Chỉ constructor injection, repository adapter, `IPrivateFileStorage`, và transactional outbox. Dùng `JobProcessorTests.cs` làm đường dẫn tới test. |
| 5:55–7:15 | 7. Demo bệnh nhân | Từ trang chủ, vào luồng upload, chọn ảnh tổng hợp, đối chiếu biên nhận và lô. Mở kết quả và tải PDF fixture. Nếu demo live chưa được nghiệm thu, phát video có nhãn TEST. |
| 7:15–8:30 | 8. Demo bác sĩ | Mở danh sách ca, vùng thẩm định và ảnh gốc. Trình bày điều kiện quyền của báo cáo và hội thoại. Cho xem màn hình trả kết quả thanh toán Sandbox. |
| 8:30–9:25 | 9. Evidence | Nêu số Vitest, số skip và Playwright. Trình bày deep link, worker, cache và các phản hồi 401 qua gateway TEST. Nêu các phép thử live còn mở. |
| 9:25–10:00 | 10. Giới hạn | “Điểm nhóm em bàn giao là luồng hồ sơ có thể theo dõi và thẩm định. Kết quả AI dùng để tham khảo. Nhóm tiếp tục kiểm định khoa học và kiểm tra tích hợp theo origin triển khai.” |

## Tài liệu dùng khi vấn đáp

- [SRS v0.2](../requirements/srs_v0.2.md) và [RTM](../requirements/requirements_traceability_matrix_v0.2.md).
- [Kiến trúc Analysis, Worker và Report](analysis_worker_report_architecture.md) và [mô hình OOP từ source](scrum404_backend_oop_design.md).
- [SAD v1.0 của M1](sad_v1.0.md) và [bản đối chiếu runtime R2](../development/m1_sprint8_local_completion_20261204_r2.md).
- [Số liệu và evidence Sprint 8 M5](../testing/sprint8-m5/README.md).
