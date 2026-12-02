# AI hiện hành — chỉ dùng ResNet34 A cho DR

Cập nhật 01/12/2026 theo yêu cầu loại bỏ AI mock và ResNet34 cũ.

- DR dùng ResNet34 A, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`, `FUNDUS_FOV_PAD_384_V1`. Model vẫn ở phạm vi nghiên cứu.
- Đã bỏ bộ suy luận mock, nhánh bỏ qua JWT, bộ nạp HRF224 và công cụ train HRF cũ. Grad-CAM dùng chung được chuyển vào adapter A.
- `AURA_INTEGRATED_DR_MODEL=hrf` hoặc engine `mock` không còn hoạt động. Thiếu/sai model trả lỗi, không sinh kết quả giả và không chuyển sang model khác.
- Compose và `Start-AuraDemo.ps1` chỉ dùng A; không còn mount hay tham số rollback HRF. Trình duyệt không khởi động MSW và không còn panel demo kết quả AI.
- RRWNet/OD/Frangi hiện hành, dataset và thông tin model trong kết quả phân tích cũ được giữ. Worker/API/PDF/web vẫn đọc được geometry224 của lịch sử; khả năng đọc này không phải model suy luận cũ.
- Test doubles chỉ phục vụ kiểm thử trong test suite; không được chọn làm AI runtime. Các báo cáo benchmark và commit cũ là bằng chứng lịch sử, không phải hướng dẫn cấu hình hiện hành.

Khởi động Docker Desktop, sau đó chạy `scripts/dev/Start-AuraDemo.ps1` từ checkout này với private Compose đã cập nhật. Web TEST: `https://127.0.0.1:5320`.

Xóa đường suy luận cũ cũng đồng nghĩa deployment này không còn rollback sang HRF. Muốn chạy lại một bản lịch sử cần khôi phục riêng mã nguồn và artifact tương ứng; không ghi đè kết quả bệnh nhân cũ.

## Verification

Python: 291 passed / 3 skipped; web: 565 passed / 5 skipped. Real TLS/JWT inference, A SHA/384px geometry, missing-auth401 and retired-path denial passed. See [cleanup evidence](../benchmarks/retired_ai_cleanup_20261201.json).
