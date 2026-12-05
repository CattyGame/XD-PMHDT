# AI hiện hành — chỉ dùng ResNet34 A cho DR

Cập nhật đối soát 05/12/2026; giữ nguyên cấu hình model của đợt loại bỏ AI mock và ResNet34 cũ ngày 01/12.

- DR dùng ResNet34 A, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`, `FUNDUS_FOV_PAD_384_V1`. Model vẫn ở phạm vi nghiên cứu.
- Đã bỏ bộ suy luận mock, nhánh bỏ qua JWT, bộ nạp HRF224 và công cụ train HRF cũ. Grad-CAM dùng chung được chuyển vào adapter A.
- `AURA_INTEGRATED_DR_MODEL=hrf` hoặc engine `mock` không còn hoạt động. Thiếu/sai model trả lỗi, không sinh kết quả giả và không chuyển sang model khác.
- Compose và `Start-AuraDemo.ps1` chỉ dùng A; không còn mount hay tham số rollback HRF. Trình duyệt không khởi động MSW và không còn panel demo kết quả AI.
- RRWNet/OD/Frangi hiện hành, dataset và thông tin model trong kết quả phân tích cũ được giữ. Worker/API/PDF/web vẫn đọc được geometry224 của lịch sử; khả năng đọc này không phải model suy luận cũ.
- Test doubles chỉ phục vụ kiểm thử trong test suite; không được chọn làm AI runtime. Các báo cáo benchmark và commit cũ là bằng chứng lịch sử, không phải hướng dẫn cấu hình hiện hành.

Khởi động Docker Desktop, sau đó chạy `scripts/dev/Start-AuraDemo.ps1` từ checkout này với private Compose đã cập nhật. Web TEST: `https://127.0.0.1:5320`.

Xóa đường suy luận cũ cũng đồng nghĩa deployment này không còn rollback sang HRF. Muốn chạy lại một bản lịch sử cần khôi phục riêng mã nguồn và artifact tương ứng; không ghi đè kết quả bệnh nhân cũ.

## Registry & Verification

- Điểm vào tài liệu hiện hành: [biên bản M4](w8_m4_v2_software_and_scientific_acceptance.md), [RTM M4 đã đối soát A384](../testing/w8_m4_rtm_and_acceptance_verification.md), [bài bảo vệ và ca mẫu có phân biệt 384/224](w8_m4_3min_defense_script_and_cases.md). Các biên bản 224/metric HRF cũ được bảo toàn như bằng chứng lịch sử, không đại diện model serving hiện hành.
- Registry phục vụ hiện hành (04/12/2026): [w8_current_serving_registry_v1.1.json](../benchmarks/w8_current_serving_registry_v1.1.json) (đầy đủ SHA-256 cho ResNet34 A, RRWNet RITE, LU-Net v2 ONNX, `runtime.json` `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa`, license và Frangi configs; giữ nguyên snapshot lịch sử [w8_artifact_registry_v1.0.json](../benchmarks/w8_artifact_registry_v1.0.json)).
- Hướng dẫn nhận artifact và kiểm readiness hai mức (`metadata-only` vs `serving-ready`): [w8_artifact_reproducibility_guide.md](../data_cards/w8_artifact_reproducibility_guide.md).
- Kiểm chứng rollout 01/12/2026: Python 291 passed / 3 skipped; web 565 passed / 5 skipped. Real TLS/JWT inference, A SHA/384px geometry, missing-auth 401 and retired-path denial passed. See [cleanup evidence](../benchmarks/retired_ai_cleanup_20261201.json).
- Sửa AUD-07 ngày 05/12: chuẩn bị/smoke config và rollback chạy ở worker ngoài reader lock, commit kiểm lại `expectedVersion` và receipt idempotency. Hủy HTTP request không nhả CNN slot khi worker còn chạy. Integrated smoke vẫn độc chiếm slot nghiên cứu; đây không phải chứng minh full-load zero-downtime. Không đổi model bytes/threshold; `clinicalValidation=false`, Iowa/SCRUM-373 vẫn mở.
