# Tích hợp ResNet34 A và gỡ AI cũ vào develop — 01/12/2026

Đưa đúng4 commit của `feat/m4-resnet34-a-rollout` và `fix/m4-remove-retired-ai` vào develop qua `cherry-pick -x`. Hai nhánh gốc dựa trên M1 Sprint7; không merge38 commit M1 ngoài phạm vi. Nhánh tích hợp là `fix/m4-ai-develop-integration`, nền develop `c1fbf53`.

Xung đột main.py được giải quyết bằng cách giữ cơ chế BoundedSemaphore của develop, dùng env APTOS A và gỡ hai file HRF đã bị xóa ở nhánh nguồn. Không nhập FairInferenceSlot hoặc cấu hình bảo mật/hạ tầng M1 Sprint7 chưa chốt.

Bổ sung một sửa tương thích CI: bộ test APTOS dùng importorskip cho torch/torchvision. Đã tái hiện lỗi collection khi chặn thư viện CNN, rồi xác nhận collection267 bài thành công sau sửa. Bộ test có Torch vẫn kiểm tra checkpoint A thật.

## Kiểm thử trên mã tích hợp

- Python:282 đạt/3 bỏ qua có điều kiện; chạy với artifact A thật.
- Worker:38 đạt/5 bài cần PostgreSQL bỏ qua.
- Analysis API/PDF:485 đạt/28 bài cần dịch vụ tích hợp bỏ qua.
- Web:565 đạt/5 replay tùy chọn bỏ qua; chạy thêm2 replay từ REST thực cho A và lịch sử HRF đạt.
- Playwright M5:18 đạt; M6 bốn vai trò:4 đạt. Đây là fixture Firebase/API tổng hợp được khai báo rõ, không phải AI mock trong runtime hoặc bằng chứng lâm sàng.
- Production build, OpenAPI sync và lint đạt. Lint/.NET còn warning analyzer; không tuyên bố zero-warning.
- Các package Node đang cài khớp phiên bản trong lockfile đích; không dùng các nâng cấp dependency riêng của nhánh M1.

ResNet34 A là lựa chọn DR hiện hành; HRF/mock không còn đường suy luận. Worker/API/PDF/web hỗ trợ384 và vẫn đọc lịch sử224. RRWNet không đổi. Chỉ hợp nhất mã nguồn, giữ nguyên TEST deployment đã xác minh trước đó; không chứng nhận lại hiệu năng, bảo mật hoặc độ chính xác lâm sàng.

[Biên bản kiểm tra máy đọc được](../benchmarks/m4_develop_integration_20261201.json).
