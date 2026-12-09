# Kết luận bệnh giả lập trên kết quả AI thật

Phạm vi đã được người dùng chốt ngày 09/12/2026: chỉ kết luận bệnh HTN/CAD/tiền sử đột quỵ được giả lập. Ảnh vẫn qua pipeline thật; RRWNet/Frangi/ResNet34/systemic V1/V2, đầu ra, mask/Grad-CAM và các chỉ số giữ nguyên. Nhãn nhỏ chính xác là **Kết quả giả lập** trên màn hình và mọi trang PDF chứa kết luận này.

## Thiết kế đã chọn
- Feature flag mặc định tắt; overlay kết luận được lấy từ namespace API riêng trên một analysis thật đã COMPLETED, isMock=false.
- Kịch bản cố định theo analysis/result/version, không đổi khi tải lại. Không tự điền chỉ số thiếu, không tạo DR/mask/Grad-CAM giả, không phát sinh xác suất bệnh giả.
- Kết luận HTN/CAD/stroke và cảnh báo/khuyến nghị của kịch bản nằm ngoài đối tượng Result/Research/DecisionSupport thật.
- Bác sĩ có quyền DOCTOR_REVIEW xác nhận/chỉnh sửa trong bảng riêng gắn source_result_id. Không ghi giả vào doctor_reviews hoặc analysis_results.
- PDF giả lập tái sử dụng ảnh, chỉ số, kết quả model và báo cáo hiện có; thêm kết luận và review giả lập, nhãn ở header lặp mỗi trang và nguồn trong snapshot.
- UI dùng component chung cho trang kết quả và workspace bác sĩ. Luồng gửi ảnh và worker không đổi; kết luận chỉ xuất hiện sau khi AI thật hoàn tất.
- Không thay model; không làm yếu AiResultValidator mock hold; không thay billing/notifications/analytics.
- Đã merge vào develop và bật Docker demo theo yêu cầu tiếp theo ngày 09/12/2026; image cũ được giữ và rollback đã thử. Xem biên bản rollout riêng.

## Kiểm tra bắt buộc
- [x] Unit factory: ổn định, ba nhánh đủ nội dung, không sửa source thật, từ chối source chưa hoàn tất/mock.
- [x] Quyền xem/ghi, optimistic concurrency, result-version binding, chống ghi đè khi xác nhận; SQL review riêng và privacy cascade.
- [x] Unit PDF: nhãn trên mỗi trang, kết luận giả lập riêng, model/chỉ số thật vẫn hiện, PDF thường không có nhãn.
- [x] API/client/UI: mode off, API lỗi, tải lại, xác nhận/chỉnh, PDF đúng nguồn; không tự fallback khi AI lỗi.
- [x] Chạy regression phù hợp, build, kiểm toàn luồng trên fixture/demo khả dụng; ghi rõ giới hạn kiểm thử.

## Tệp dự kiến
- Upload/SimulatedConclusions.cs: DTO/factory/service và cổng review.
- Upload/PostgresSimulatedConclusionReviewRepository.cs và migration analysis mới: review riêng.
- Http/SimulatedConclusionEndpoints.cs; AnalysisRuntime registration/feature gate.
- AnalysisReportService/MedicalReportPdfRenderer: tham số overlay tùy chọn; đường thường giữ nguyên.
- Web api/simulatedConclusions.ts, component SimulatedConclusionPanel; hai trang dùng component.
- Hợp đồng API và compose overlay chỉ bật kết luận giả lập.

Kết quả và giới hạn cụ thể: [Bàn giao triển khai](simulated_conclusions_20261209.md). Kiểm tra fixture và một ca mới qua toàn bộ demo đã đạt; xem [biên bản rollout](simulated_conclusions_demo_rollout_20261209.md).
