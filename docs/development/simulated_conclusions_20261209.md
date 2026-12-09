# Bàn giao: kết luận bệnh giả lập, AI phân tích ảnh thật

Nhánh: `feat/m4-simulated-results`, xuất phát từ `develop@856fcfb`. Tính năng mặc định tắt trong mã nguồn; đã bật trên demo ngày 09/12/2026 theo yêu cầu người dùng.

## Phạm vi

Ảnh được gửi và xử lý qua pipeline hiện hành. Không sửa RRWNet, Frangi, ResNet34 A, systemic V1, CAD V2, worker, chất lượng ảnh, billing hoặc nguồn kết quả thật.

Chỉ có kết luận cuối cho **tăng huyết áp, bệnh mạch vành, tiền sử đột quỵ** là kịch bản. Không tạo xác suất bệnh, mức nguy cơ, nhãn DR, mask hoặc số đo thay thế. Nếu AI thật chưa COMPLETED hoặc là mock, API không tạo kết luận giả lập. Số đo không đo được vẫn giữ nguyên trạng thái thiếu.

Bốn kịch bản cố định có ca không gắn cờ, ca tăng huyết áp, ca CAD và ca gắn cờ cả ba nhánh. Kịch bản chọn theo mã ca, không theo ảnh hoặc điểm mô hình. Nguồn AI được khóa bằng result ID và version. Tải lại không đổi kịch bản; review thuộc riêng phiên bản kết quả nguồn.

## Luồng sử dụng sau khi bật

1. Gửi ảnh theo màn hình upload hiện có; đợi AI thật hoàn tất.
2. Trang kết quả và workspace bác sĩ hiển thị bảng kết luận riêng ở đầu vùng chi tiết, với nhãn **Kết quả giả lập**.
3. Bác sĩ đang được phân công chọn xác nhận/chỉnh sửa kịch bản và lưu. Việc này không thay trạng thái review lâm sàng thật; form review AI thật vẫn hoạt động riêng.
4. Chọn **Tải PDF có kết luận giả lập**. Mỗi trang có nhãn; kết luận kịch bản và xử lý của bác sĩ nằm trong mục riêng. Ảnh, các chỉ số, nguồn mô hình và phần review thật lấy từ hồ sơ thật.
5. Nút xuất PDF thông thường vẫn tạo báo cáo AI thật, không thêm kết luận kịch bản.

Review chỉ lưu trong `analysis.simulated_conclusion_reviews`; không đưa vào `doctor_reviews`, feedback hoặc nhãn train. Xung đột ghi hoặc kết quả AI mới trả 409, cần tải lại. Xóa nguồn ảnh/kết quả sẽ cascade dữ liệu review giả lập.

## Cấu hình và triển khai

- API: `Analysis__EnableSimulatedConclusions=true`.
- Web build argument: `VITE_ENABLE_SIMULATED_CONCLUSIONS=true`; cần build lại web, không chỉ đặt runtime environment.
- Áp dụng `infra/postgres/migrations/analysis/020_simulated_conclusion_reviews.sql` với quyền migrator sau các migration hiện có. Trình `Initialize-AuraDevDatabase.ps1` đã bao gồm migration mới.
- Overlay `compose.simulated-conclusions.yaml` bật hai cờ, khai báo build đúng source, dùng image API/web riêng để giữ các tag demo cũ. Dùng `--project-directory` trỏ đúng checkout của nhánh này.
- Hợp đồng bổ sung: `contracts/simulated-conclusions-openapi.json`.

Ví dụ dựng ứng viên từ cấu hình demo đã duyệt; thay đường dẫn cấu hình theo máy, giữ các build args Firebase và các lớp cấu hình đang dùng:

```powershell
$deployment = Join-Path $env:USERPROFILE '.aura/ops/systemic-v1/active.compose.private.json'
docker compose --project-directory "$PWD" -f $deployment -f compose.simulated-conclusions.yaml build analysis-api aura-web
```

Không lấy các image `aura-feature/*:test` đã build để kiểm thử làm image demo: web kiểm thử không chứa cấu hình Firebase triển khai. Khi rollout, build từ đầy đủ cấu hình demo thật và snapshot/tag API/web đang chạy trước khi thay. Chỉ cập nhật API/web; không đổi cấu hình/image/weights AI và worker. Kiểm tra một ca mới, quyền bác sĩ, lưu review và tải cả hai loại PDF trước khi nghiệm thu rollout.

Rollback: khôi phục hai image API/web đã ghi nhận và cấu hình gốc không bật hai cờ. Bảng mới có thể giữ nguyên; không xóa dữ liệu để rollback giao diện.

## Bằng chứng đã thu

Thư mục local: `.review-evidence/simulated-conclusions-20261209/`.

- 31/31 kiểm tra trọng tâm API, quyền bác sĩ, version/conflict, PostgreSQL Docker, snapshot và PDF: đạt.
- Bốn nhóm kiểm tra frontend trọng tâm và trang AnalysisResult: 44/44 đạt; sau cập nhật caller PDF, lượt kiểm lại 29/29 đạt.
- Build web mặc định tắt: đạt; build image API và image web bật tính năng: đạt.
- Hợp đồng OpenAPI: hợp lệ qua Swagger Parser.
- Trình duyệt Chromium: desktop/mobile 390 px, sửa kết luận và tải PDF qua đường riêng đạt; không tràn ngang, không có page error. Đây là UI fixture, không phải phiên bệnh nhân thật.
- PDF ba trang đã render và xem trực tiếp: nhãn lặp từng trang, phần giả lập tách riêng, chỉ số nguồn vẫn giữ nguyên.
- Hồi quy API rộng: 625 đạt, 1 bỏ qua, 1 lỗi analytics. Lỗi `Analytics_structured_correction_without_clinical_risk_never_reuses_legacy_AI_risk` cũng tái hiện trên bản `develop` nguyên gốc; không sửa chính sách nguy cơ trong lượt này.
- Hồi quy frontend cuối: **667 đạt, 5 bỏ qua, 0 thất bại** (70 file đạt, một file bỏ qua).

## Giới hạn nghiệm thu

Đã merge vào develop tại `476de67`, bật trên Docker demo và kiểm thử ca mới qua Firebase, web, queue, worker, AI thật, review bác sĩ và hai PDF. Xem [biên bản rollout và bằng chứng ca thật](simulated_conclusions_demo_rollout_20261209.md). Kết quả fixture ở trên là lượt kiểm trước rollout; biên bản mới ghi riêng nghiệm thu live.

Kết luận giả lập chỉ phục vụ trình diễn phần mềm, không cải thiện độ chính xác mô hình hoặc hoàn thành kiểm định lâm sàng FR-3.
