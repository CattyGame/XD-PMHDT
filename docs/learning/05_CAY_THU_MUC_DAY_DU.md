# Cây thư mục đầy đủ theo develop

Ngày lập: 07/12/2026 (Việt Nam). Snapshot: 4e9e066ca2e62f9c3c0f05215d8d050de1c1119a.

Danh mục gồm **1782 tệp được Git theo dõi**, xuất từ đúng checkout develop dùng cho bộ học. Không in nội dung .env, token, .review-evidence, file ảnh private, thư viện cài sẵn hoặc trọng số ngoài Git. Các nhóm local không được theo dõi được giải thích trong [cây tổng quan](04_CAY_THU_MUC_TONG_QUAN.md). Bộ học mới nằm ở checkout tài liệu, nên không được cộng vào số tệp của snapshot này.

**Cách đọc chú thích:** [V] là vai trò đã đối chiếu ở các điểm vào/cấu hình/luồng cốt lõi trong lượt soạn hoặc nguồn đã đọc; [T] lấy tiêu đề thực của tài liệu; [N] phân loại theo tên, đuôi và vị trí. [N] là hướng tra cứu, không phải thẩm định từng dòng hoặc kết luận file đang được gọi. Với mọi file, xem import/DI/caller và cấu hình để biết có chạy không. Các tệp lịch sử vẫn được giữ trong danh mục.

Dùng Ctrl+F tên file, ví dụ JobProcessor.cs, hoặc mở [cây tổng quan](04_CAY_THU_MUC_TONG_QUAN.md) trước. Mỗi mục thư mục cho biết nhóm, mỗi dòng lá cho biết tệp và vai trò. Đường dẫn được ghép từ các cấp thụt vào.

| Nhóm | Số tệp Git theo dõi |
|---|---:|
| [gốc] | 24 |
| .github | 8 |
| contracts | 71 |
| data-assets | 13 |
| docs | 614 |
| infra | 157 |
| scripts | 94 |
| src | 698 |
| tests | 96 |
| tools | 7 |

~~~text
XD-PMHDT/
├── .github/  # Cấu hình tự động hóa phát triển trên GitHub.
│   ├── workflows/  # Nhóm workflows trong .github/mục cha; theo các tệp con.
│   │   ├── adr005-postgres.yml  # [N] Workflow GitHub Actions adr005-postgres: các điều kiện/kịch bản tự động hóa được khai báo trong file.
│   │   ├── ci.yml  # [V] GitHub Actions build/test .NET, Python, web và các kiểm tra hợp đồng theo job.
│   │   ├── m1-sprint7-security.yml  # [V] Build/scan và kiểm cấu hình security theo các job khai báo; không tự chứng minh mọi image đang chạy đã đạt.
│   │   ├── release-candidate.yml  # [V] Workflow tạo/kiểm candidate theo các bước release khai báo.
│   │   ├── repository-checks.yml  # [N] Workflow GitHub Actions repository-checks: các điều kiện/kịch bản tự động hóa được khai báo trong file.
│   │   └── sprint3-handoff.yml  # [N] Workflow GitHub Actions sprint3-handoff: các điều kiện/kịch bản tự động hóa được khai báo trong file.
│   ├── CODEOWNERS  # [V] Khai báo chủ sở hữu/nhóm được đề nghị review cho các đường dẫn mã.
│   └── pull_request_template.md  # [V] Mẫu mô tả pull request để người gửi ghi mục đích, thay đổi và kiểm tra.
├── contracts/  # Hợp đồng HTTP/event, JSON Schema và dữ liệu ví dụ.
│   ├── baselines/  # Nhóm baselines trong contracts/mục cha; theo các tệp con.
│   │   └── w1-v0.2/  # Nhóm w1-v0.2 trong contracts/mục cha; theo các tệp con.
│   │       ├── analysis-openapi.yaml  # [N] Đặc tả API/hợp đồng analysis-openapi; xem version và caller, có cả bản lịch sử.
│   │       ├── README.md  # [N] Ghi chú hợp đồng README; xem version và caller, có cả bản lịch sử.
│   │       └── validate_analysis_contract.py  # [N] Công cụ kiểm hợp đồng validate_analysis_contract; xem version và caller, có cả bản lịch sử.
│   ├── examples/  # Nhóm examples trong contracts/mục cha; theo các tệp con.
│   │   ├── analysis-completed-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-completed-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-duplicate-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-duplicate-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-failed-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-failed-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-low-quality-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-low-quality-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-processing-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-processing-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-reviewed-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-reviewed-200; xem version và caller, có cả bản lịch sử.
│   │   ├── analysis-warning-200.json  # [N] Ví dụ dữ liệu cho hợp đồng analysis-warning-200; xem version và caller, có cả bản lịch sử.
│   │   ├── batch-200.json  # [N] Ví dụ dữ liệu cho hợp đồng batch-200; xem version và caller, có cả bản lịch sử.
│   │   ├── clinic-membership-add-201.json  # [N] Ví dụ dữ liệu cho hợp đồng clinic-membership-add-201; xem version và caller, có cả bản lịch sử.
│   │   ├── clinic-membership-add-request.json  # [N] Ví dụ dữ liệu cho hợp đồng clinic-membership-add-request; xem version và caller, có cả bản lịch sử.
│   │   ├── clinic-membership-list-200.json  # [N] Ví dụ dữ liệu cho hợp đồng clinic-membership-list-200; xem version và caller, có cả bản lịch sử.
│   │   ├── create-analysis-202.json  # [N] Ví dụ dữ liệu cho hợp đồng create-analysis-202; xem version và caller, có cả bản lịch sử.
│   │   ├── error-400.json  # [N] Ví dụ dữ liệu cho hợp đồng error-400; xem version và caller, có cả bản lịch sử.
│   │   ├── error-401.json  # [N] Ví dụ dữ liệu cho hợp đồng error-401; xem version và caller, có cả bản lịch sử.
│   │   ├── error-403.json  # [N] Ví dụ dữ liệu cho hợp đồng error-403; xem version và caller, có cả bản lịch sử.
│   │   ├── error-404.json  # [N] Ví dụ dữ liệu cho hợp đồng error-404; xem version và caller, có cả bản lịch sử.
│   │   ├── error-409.json  # [N] Ví dụ dữ liệu cho hợp đồng error-409; xem version và caller, có cả bản lịch sử.
│   │   ├── error-413.json  # [N] Ví dụ dữ liệu cho hợp đồng error-413; xem version và caller, có cả bản lịch sử.
│   │   ├── error-415.json  # [N] Ví dụ dữ liệu cho hợp đồng error-415; xem version và caller, có cả bản lịch sử.
│   │   ├── error-429.json  # [N] Ví dụ dữ liệu cho hợp đồng error-429; xem version và caller, có cả bản lịch sử.
│   │   ├── event-completed.json  # [N] Ví dụ dữ liệu cho hợp đồng event-completed; xem version và caller, có cả bản lịch sử.
│   │   ├── event-failed.json  # [N] Ví dụ dữ liệu cho hợp đồng event-failed; xem version và caller, có cả bản lịch sử.
│   │   ├── event-requested.json  # [N] Ví dụ dữ liệu cho hợp đồng event-requested; xem version và caller, có cả bản lịch sử.
│   │   ├── event-reviewed.json  # [N] Ví dụ dữ liệu cho hợp đồng event-reviewed; xem version và caller, có cả bản lịch sử.
│   │   ├── file-access-200.json  # [N] Ví dụ dữ liệu cho hợp đồng file-access-200; xem version và caller, có cả bản lịch sử.
│   │   ├── job-run.json  # [N] Ví dụ dữ liệu cho hợp đồng job-run; xem version và caller, có cả bản lịch sử.
│   │   ├── review-approve-request.json  # [N] Ví dụ dữ liệu cho hợp đồng review-approve-request; xem version và caller, có cả bản lịch sử.
│   │   ├── review-correct-request.json  # [N] Ví dụ dữ liệu cho hợp đồng review-correct-request; xem version và caller, có cả bản lịch sử.
│   │   ├── scrum385-alert-change-request.json  # [N] Ví dụ dữ liệu cho hợp đồng scrum385-alert-change-request; xem version và caller, có cả bản lịch sử.
│   │   ├── scrum385-alerts-page-200.json  # [N] Ví dụ dữ liệu cho hợp đồng scrum385-alerts-page-200; xem version và caller, có cả bản lịch sử.
│   │   ├── scrum385-feedback-create-request.json  # [N] Ví dụ dữ liệu cho hợp đồng scrum385-feedback-create-request; xem version và caller, có cả bản lịch sử.
│   │   └── scrum385-research-export-receipt-202.json  # [N] Ví dụ dữ liệu cho hợp đồng scrum385-research-export-receipt-202; xem version và caller, có cả bản lịch sử.
│   ├── admin-decisions-openapi.yaml  # [N] Đặc tả API/hợp đồng admin-decisions-openapi; xem version và caller, có cả bản lịch sử.
│   ├── ai_service_openapi.json  # [N] Đặc tả API/hợp đồng ai_service_openapi; xem version và caller, có cả bản lịch sử.
│   ├── ai_service_openapi.yaml  # [N] Đặc tả API/hợp đồng ai_service_openapi; xem version và caller, có cả bản lịch sử.
│   ├── ai-error.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-error.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-openapi-1.2.yaml  # [N] Đặc tả API/hợp đồng ai-openapi-1.2; xem version và caller, có cả bản lịch sử.
│   ├── ai-openapi-1.3.yaml  # [N] Đặc tả API/hợp đồng ai-openapi-1.3; xem version và caller, có cả bản lịch sử.
│   ├── ai-openapi-1.4.yaml  # [N] Đặc tả API/hợp đồng ai-openapi-1.4; xem version và caller, có cả bản lịch sử.
│   ├── ai-request-1.2.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-request-1.2.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-request-1.3.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-request-1.3.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-request-1.4.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-request-1.4.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-response-1.2.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-response-1.2.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-response-1.3.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-response-1.3.schema; xem version và caller, có cả bản lịch sử.
│   ├── ai-response-1.4.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu ai-response-1.4.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-events-0.7.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu analysis-events-0.7.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-events-0.8.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu analysis-events-0.8.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-events.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu analysis-events.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-job-0.6.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu analysis-job-0.6.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-job.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu analysis-job.schema; xem version và caller, có cả bản lịch sử.
│   ├── analysis-openapi-0.8.yaml  # [N] Đặc tả API/hợp đồng analysis-openapi-0.8; xem version và caller, có cả bản lịch sử.
│   ├── analysis-openapi-0.9.yaml  # [N] Đặc tả API/hợp đồng analysis-openapi-0.9; xem version và caller, có cả bản lịch sử.
│   ├── analysis-openapi.yaml  # [N] Đặc tả API/hợp đồng analysis-openapi; xem version và caller, có cả bản lịch sử.
│   ├── audit-openapi.yaml  # [N] Đặc tả API/hợp đồng audit-openapi; xem version và caller, có cả bản lịch sử.
│   ├── BASELINE-W1-v0.1.md  # [N] Ghi chú hợp đồng BASELINE-W1-v0.1; xem version và caller, có cả bản lịch sử.
│   ├── BASELINE-W1-v0.2.md  # [N] Ghi chú hợp đồng BASELINE-W1-v0.2; xem version và caller, có cả bản lịch sử.
│   ├── billing-openapi.yaml  # [N] Đặc tả API/hợp đồng billing-openapi; xem version và caller, có cả bản lịch sử.
│   ├── campaign-openapi.yaml  # [N] Đặc tả API/hợp đồng campaign-openapi; xem version và caller, có cả bản lịch sử.
│   ├── clinical-decision-support-v1.md  # [N] Ghi chú hợp đồng clinical-decision-support-v1; xem version và caller, có cả bản lịch sử.
│   ├── clinical-decision-support.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu clinical-decision-support.schema; xem version và caller, có cả bản lịch sử.
│   ├── consultation-hub-v1.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu consultation-hub-v1.schema; xem version và caller, có cả bản lịch sử.
│   ├── doctor-review-openapi.yaml  # [N] Đặc tả API/hợp đồng doctor-review-openapi; xem version và caller, có cả bản lịch sử.
│   ├── identity-openapi.yaml  # [N] Đặc tả API/hợp đồng identity-openapi; xem version và caller, có cả bản lịch sử.
│   ├── internal-analysis-openapi.yaml  # [N] Đặc tả API/hợp đồng internal-analysis-openapi; xem version và caller, có cả bản lịch sử.
│   ├── notification-context.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu notification-context.schema; xem version và caller, có cả bản lịch sử.
│   ├── notification-openapi.yaml  # [N] Đặc tả API/hợp đồng notification-openapi; xem version và caller, có cả bản lịch sử.
│   ├── payment-success-1.0.schema.json  # [N] JSON Schema kiểm cấu trúc dữ liệu payment-success-1.0.schema; xem version và caller, có cả bản lịch sử.
│   └── profile-openapi.yaml  # [N] Đặc tả API/hợp đồng profile-openapi; xem version và caller, có cả bản lịch sử.
├── data-assets/  # Metadata/tài sản dữ liệu theo gói, không phải mã ứng dụng web.
│   ├── CHASE_DB1/  # Nhóm CHASE_DB1 trong data-assets/mục cha; theo các tệp con.
│   │   ├── CHASEDB1.zip  # [N] Gói/tài liệu nhị phân CHASEDB1; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   └── README.md  # [T] Tài liệu CHASE_DB1 — Dataset dùng chung cho AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── HRF/  # Nhóm HRF trong data-assets/mục cha; theo các tệp con.
│   │   ├── HRF_annotations.zip  # [N] Gói/tài liệu nhị phân HRF_annotations; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── HRF_images_part1.zip  # [N] Gói/tài liệu nhị phân HRF_images_part1; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── HRF_images_part2.zip  # [N] Gói/tài liệu nhị phân HRF_images_part2; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   └── README.md  # [T] Tài liệu HRF (High-Resolution Fundus) — Dataset Bệnh Võng Mạc Đái Tháo Đường & Mạch Máu cho AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── INSPIRE_AVR/  # Nhóm INSPIRE_AVR trong data-assets/mục cha; theo các tệp con.
│   │   ├── INSPIRE_AVR_part1.zip  # [N] Gói/tài liệu nhị phân INSPIRE_AVR_part1; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── INSPIRE_AVR_part2.zip  # [N] Gói/tài liệu nhị phân INSPIRE_AVR_part2; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── INSPIRE_AVR_part3.zip  # [N] Gói/tài liệu nhị phân INSPIRE_AVR_part3; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── INSPIRE_AVR_part4.zip  # [N] Gói/tài liệu nhị phân INSPIRE_AVR_part4; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   └── README.md  # [T] Tài liệu INSPIRE-AVR — Dataset Bệnh Võng Mạc Tăng Huyết Áp & Nguy Cơ Biến Cố Tim Mạch / Đột Quỵ cho AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── synthetic-black-smoke.png  # [N] Tài sản ảnh synthetic-black-smoke dùng trong data-assets; không phải mã hoặc trọng số model.
│   └── synthetic-fundus-smoke.png  # [N] Tài sản ảnh synthetic-fundus-smoke dùng trong data-assets; không phải mã hoặc trọng số model.
├── docs/  # Tài liệu thiết kế, runbook, kiểm thử, bàn giao và hạn chế.
│   ├── adr/  # Quyết định kiến trúc cùng lý do và giới hạn.
│   │   ├── ADR-004-private-storage.md  # [T] Tài liệu ADR-004 — Private storage và quyền truy cập service; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── ADR-005-shared-design-decisions-d1-d6.md  # [T] Tài liệu ADR-005 — Chuẩn thiết kế dùng chung D1–D6 cho AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── ai/  # Phạm vi, kết quả, hạn chế, nguồn dữ liệu và runbook AI.
│   │   ├── ai_review_and_risk_plan.md  # [T] Tài liệu REVIEW AI VÀ KẾ HOẠCH QUẢN TRỊ RỦI RO — MODULE M4; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── avr_native_caliper_v9.md  # [T] Tài liệu Native caliper v9; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── DOI_CHIEU_DE_TAI_VA_CDS_20261207.md  # [T] Tài liệu Đối chiếu đề tài với bộ AI và luồng hỗ trợ bác sĩ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── feasibility_risk_model_and_oct_v1.0.md  # [T] Tài liệu AURA — Khả thi risk model và OCT; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── IOWA40_BASELINE_20261207.md  # [T] Tài liệu Iowa40 baseline thực tế — 07/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── IOWA40_NGUON_VA_HUONG_KHAC_PHUC_GATE_20261207.md  # [T] Tài liệu Iowa40: nguồn dữ liệu và hướng khắc phục gate — 07/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m4_aptos_candidate_vi.md  # [T] Tài liệu APTOS A: so sánh baseline và tích hợp nghiên cứu có rollback; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── oct_modality_feasibility_study_v1.0.md  # [T] Tài liệu Khảo sát Kỹ thuật & Đánh giá Tính khả thi Định dạng Ảnh Cắt lớp Võng mạc OCT (v1.0); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── resnet34_a_only.md  # [T] Tài liệu AI hiện hành — chỉ dùng ResNet34 A cho DR; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── ret_amrita_kaggle_design.md  # [T] Tài liệu Thiết kế lượt RET-Amrita V2 trên Kaggle; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── ret_amrita_kaggle_guide.md  # [T] Tài liệu Chạy RET-Amrita V2 trên Kaggle; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM373_COMPLETION_20261207.md  # [T] Tài liệu SCRUM-373 — nghiệm thu Iowa40 trong phạm vi nghiên cứu; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM373_IMPLEMENTATION_PLAN_20261207.md  # [T] Tài liệu SCRUM-373 — kế hoạch nối gate và kiểm ca sai số lớn; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── systemic_data_acquisition_20261207.md  # [T] Tài liệu Bổ sung dữ liệu bệnh mạch vành và tiền sử đột quỵ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── systemic_data_requests_20261207.md  # [T] Tài liệu Nội dung xin dữ liệu cho model nhận định AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── systemic_data_sources_20261207.json  # [N] Metadata/cấu hình/dữ liệu systemic_data_sources_20261207 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── systemic_findings_model_design.md  # [T] Tài liệu Model nhận định gợi ý bệnh hệ thống — thiết kế; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── systemic_findings_model.md  # [T] Tài liệu Model nhận định gợi ý cho bác sĩ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w7_m4_research_limitations_handover.md  # [T] Tài liệu Bàn giao Giới hạn Nghiên cứu & Regression Ảnh khó — Module M4 (Sprint 7 / W7-M4-03 / SCRUM-407); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w7_m4_v2_evaluation_inventory.md  # [T] Tài liệu Inventory Đánh giá V2, Phạm vi Hiện hành vs. Lịch sử & Hồ sơ Latency/RAM — Module M4 (Sprint 7); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w8_m4_3min_defense_script_and_cases.md  # [T] Tài liệu Bài nói AI Nghiên cứu 3 Phút & Minh họa Ca Đo được vs. Không Đo được (W8-M4-03 / SCRUM-425); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── w8_m4_v2_software_and_scientific_acceptance.md  # [T] Tài liệu Biên bản Nghiệm thu Phần mềm AI V2 & Báo cáo Khoa học Trung thực (W8-M4-02 / SCRUM-424); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── api/  # Nhóm api trong docs/mục cha; theo các tệp con.
│   │   ├── ai_service_contract.md  # [T] Tài liệu HỢP ĐỒNG GIAO TIẾP AI NỘI BỘ — MODULE M4; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── billing_analysis_integration_contract_v0.1.md  # [T] Tài liệu AURA — Billing–Analysis Integration Contract v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── gateway_sprint2.md  # [T] Tài liệu AURA — Gateway Sprint 2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── identity_profile_sequences_sprint3.md  # [T] Tài liệu AURA — Sơ đồ Tuần tự Phân quyền Đa Tenant (Sequence Diagrams Sprint 3); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── identity_profile_sequences.md  # [T] Tài liệu AURA — Sơ đồ Tuần tự Tương tác (Sequence Diagrams): Identity & Profile Services; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M3_Sprint3_billing_decision_table_and_contract.md  # [T] Tài liệu AURA Sprint 3 — Billing Credit Decision Table & Integration Contract; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M3_Sprint3_notification_event_mapping.md  # [T] Tài liệu AURA Sprint 3 — Notification Inbox Event Mapping & Integration Specification; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── notification_service_contract_v0.1.md  # [T] Tài liệu AURA — Notification Service Contract v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── notification-inbox-examples.md  # [T] Tài liệu AURA Notification Inbox API — Request & Response Examples; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-333-result-inbox-api-mapping.md  # [T] Tài liệu SCRUM-333 — API mapping: Analysis Result & Notification Inbox; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── worker_ai_contract_integration_v1.0.md  # [T] Tài liệu Hợp đồng tích hợp Worker–AI Core — Sprint 3 (AI Contract v1.2.0); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── benchmarks/  # Kết quả đo dạng dữ liệu, gắn với môi trường/cách đo.
│   │   ├── ai_core_soak_test_report_v1.0.json  # [N] Metadata/cấu hình/dữ liệu ai_core_soak_test_report_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── avr_native_caliper_v9_20261205.json  # [N] Metadata/cấu hình/dữ liệu avr_native_caliper_v9_20261205 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── baseline_benchmark_v0.1.json  # [N] Metadata/cấu hình/dữ liệu baseline_benchmark_v0.1 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── chase_db1_frangi_benchmark_v1.0.json  # [N] Metadata/cấu hình/dữ liệu chase_db1_frangi_benchmark_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── dr_screening_hrf_benchmark_v1.0.json  # [N] Metadata/cấu hình/dữ liệu dr_screening_hrf_benchmark_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_baseline_v0.2.md  # [T] Tài liệu AURA — Baseline phân vùng mạch máu Frangi v0.2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── frangi_hrf_benchmark_v1.0.json  # [N] Metadata/cấu hình/dữ liệu frangi_hrf_benchmark_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_runtime_api_v1.2.json  # [N] Metadata/cấu hình/dữ liệu frangi_runtime_api_v1.2 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_runtime_api_v1.3.json  # [N] Metadata/cấu hình/dữ liệu frangi_runtime_api_v1.3 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_test_v0.2_reproduced.json  # [N] Metadata/cấu hình/dữ liệu frangi_test_v0.2_reproduced thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_test_v0.2.json  # [N] Metadata/cấu hình/dữ liệu frangi_test_v0.2 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_validation_v0.1.json  # [N] Metadata/cấu hình/dữ liệu frangi_validation_v0.1 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── frangi_validation_v0.2.json  # [N] Metadata/cấu hình/dữ liệu frangi_validation_v0.2 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── inspire_avr_benchmark_v1.0.json  # [N] Metadata/cấu hình/dữ liệu inspire_avr_benchmark_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── iowa40_baseline_20261207.json  # [N] Metadata/cấu hình/dữ liệu iowa40_baseline_20261207 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── m4_aptos_promotion_20261128.json  # [N] Metadata/cấu hình/dữ liệu m4_aptos_promotion_20261128 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── m4_aptos_trial_20261128.json  # [N] Metadata/cấu hình/dữ liệu m4_aptos_trial_20261128 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── m4_develop_integration_20261201.json  # [N] Metadata/cấu hình/dữ liệu m4_develop_integration_20261201 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── model_card_v2_registry.json  # [N] Metadata/cấu hình/dữ liệu model_card_v2_registry thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── resnet34_a_rollout_20261201.json  # [N] Metadata/cấu hình/dữ liệu resnet34_a_rollout_20261201 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── retired_ai_cleanup_20261201.json  # [N] Metadata/cấu hình/dữ liệu retired_ai_cleanup_20261201 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── segmentation_training_smoke_v0.1.json  # [N] Metadata/cấu hình/dữ liệu segmentation_training_smoke_v0.1 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── v2_evaluation_report_s7.json  # [N] Metadata/cấu hình/dữ liệu v2_evaluation_report_s7 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── w7_latency_ram_profile_v1.0.json  # [N] Metadata/cấu hình/dữ liệu w7_latency_ram_profile_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── w8_artifact_registry_v1.0.json  # [N] Metadata/cấu hình/dữ liệu w8_artifact_registry_v1.0 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── w8_current_serving_registry_v1.1.json  # [N] Metadata/cấu hình/dữ liệu w8_current_serving_registry_v1.1 thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── w8_current_serving_registry_v1.2.json  # [N] Metadata/cấu hình/dữ liệu w8_current_serving_registry_v1.2 thuộc docs; không mặc định là output runtime mới nhất.
│   │   └── w8_v2_acceptance_summary.json  # [N] Metadata/cấu hình/dữ liệu w8_v2_acceptance_summary thuộc docs; không mặc định là output runtime mới nhất.
│   ├── billing/  # Nhóm billing trong docs/mục cha; theo các tệp con.
│   │   ├── clinic_batch_billing_reconciliation.md  # [T] Tài liệu Clinic Batch Billing Reconciliation (SCRUM-370); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M3_SCRUM_326_execution_evidence.md  # [T] Tài liệu AURA Sprint 3 — SCRUM-326 (W3-M3-01) Formal Execution Evidence; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── M3_SCRUM_328_reconciliation_report.md  # [T] Tài liệu Báo cáo Đối soát Dữ liệu và Kiểm thử Toàn luồng — Sprint 3 (SCRUM-328); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── contracts/  # Nhóm contracts trong docs/mục cha; theo các tệp con.
│   │   ├── resource-authorization-m6-to-m2.md  # [T] Tài liệu Tài liệu Hợp đồng Phân giải Quyền Tài nguyên (Resource Authorization Contract); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── screening-campaign-integration-spec.md  # [T] Tài liệu Tài liệu Tích hợp Phân hệ Chiến dịch Tầm soát Sức khỏe Mắt (Screening Campaign Integration Spec); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── data_cards/  # Nhóm data_cards trong docs/mục cha; theo các tệp con.
│   │   ├── dataset_card.md  # [T] Tài liệu 1. Dataset thực tế và phạm vi sử dụng; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── model_card_v1.3.md  # [T] Tài liệu Model Card — AURA Retinal Vessel Segmentation & Heuristic Risk Pipeline (v1.3.0); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── w8_artifact_reproducibility_guide.md  # [T] Tài liệu Artifact Registry & Hướng dẫn Tái lập Đúng Giấy phép — Module M4 (W8-M4-01 / SCRUM-423); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── datasets/  # Nhóm datasets trong docs/mục cha; theo các tệp con.
│   │   ├── chase_db1/  # Nhóm chase_db1 trong docs/mục cha; theo các tệp con.
│   │   │   ├── manifest.csv  # [N] Dữ liệu/bảng manifest thuộc docs; cần đọc schema và nguồn để biết train/test/bằng chứng.
│   │   │   └── validation_report.json  # [N] Metadata/cấu hình/dữ liệu validation_report thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── hrf/  # Nhóm hrf trong docs/mục cha; theo các tệp con.
│   │   │   ├── manifest.csv  # [N] Dữ liệu/bảng manifest thuộc docs; cần đọc schema và nguồn để biết train/test/bằng chứng.
│   │   │   └── validation_report.json  # [N] Metadata/cấu hình/dữ liệu validation_report thuộc docs; không mặc định là output runtime mới nhất.
│   │   └── inspire_avr/  # Nhóm inspire_avr trong docs/mục cha; theo các tệp con.
│   │       ├── manifest.csv  # [N] Dữ liệu/bảng manifest thuộc docs; cần đọc schema và nguồn để biết train/test/bằng chứng.
│   │       └── validation_report.json  # [N] Metadata/cấu hình/dữ liệu validation_report thuộc docs; không mặc định là output runtime mới nhất.
│   ├── design/  # Thiết kế kiến trúc, OOP và luồng chức năng.
│   │   ├── diagrams/  # Nhóm diagrams trong docs/mục cha; theo các tệp con.
│   │   │   ├── html/  # Nhóm html trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── 00-system-overview-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 00-system-overview-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 00-system-overview-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 00-system-overview-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 01-auth-bootstrap-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-auth-bootstrap-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 01-auth-bootstrap-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-auth-bootstrap-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 02-session-logout-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-session-logout-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 02-session-logout-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-session-logout-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 03-profile-update-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-profile-update-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 03-profile-update-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-profile-update-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 04-clinic-registration-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-clinic-registration-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 04-clinic-registration-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-clinic-registration-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 05-clinic-invitation-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-clinic-invitation-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 05-clinic-invitation-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-clinic-invitation-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 06-patient-registry-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 06-patient-registry-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 06-patient-registry-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 06-patient-registry-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 07-doctor-assignment-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 07-doctor-assignment-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 07-doctor-assignment-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 07-doctor-assignment-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 08-campaign-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 08-campaign-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 08-campaign-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 08-campaign-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 09-bulk-upload-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 09-bulk-upload-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 09-bulk-upload-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 09-bulk-upload-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 10-upload-recovery-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 10-upload-recovery-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 10-upload-recovery-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 10-upload-recovery-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 11-outbox-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 11-outbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 11-outbox-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 11-outbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 12-worker-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 12-worker-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 12-worker-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 12-worker-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 13-ai-inference-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 13-ai-inference-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 13-ai-inference-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 13-ai-inference-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 14-worker-retry-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 14-worker-retry-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 14-worker-retry-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 14-worker-retry-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 15-history-results-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 15-history-results-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 15-history-results-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 15-history-results-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 16-doctor-review-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 16-doctor-review-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 16-doctor-review-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 16-doctor-review-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 17-report-snapshot-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 17-report-snapshot-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 17-report-snapshot-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 17-report-snapshot-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 18-purchase-order-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 18-purchase-order-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 18-purchase-order-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 18-purchase-order-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 19-sandbox-payment-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 19-sandbox-payment-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 19-sandbox-payment-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 19-sandbox-payment-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 20-credit-settlement-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 20-credit-settlement-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 20-credit-settlement-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 20-credit-settlement-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 21-settlement-inbox-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 21-settlement-inbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 21-settlement-inbox-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 21-settlement-inbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 22-refund-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 22-refund-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 22-refund-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 22-refund-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 23-consultation-chat-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 23-consultation-chat-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 23-consultation-chat-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 23-consultation-chat-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 24-notification-events-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 24-notification-events-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 24-notification-events-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 24-notification-events-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 25-push-inbox-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 25-push-inbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 25-push-inbox-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 25-push-inbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 26-analytics-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 26-analytics-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 26-analytics-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 26-analytics-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 27-alerts-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 27-alerts-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 27-alerts-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 27-alerts-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 28-admin-accounts-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 28-admin-accounts-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 28-admin-accounts-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 28-admin-accounts-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 29-admin-ai-config-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 29-admin-ai-config-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 29-admin-ai-config-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 29-admin-ai-config-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 30-admin-catalog-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 30-admin-catalog-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 30-admin-catalog-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 30-admin-catalog-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 31-doctor-feedback-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 31-doctor-feedback-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 31-doctor-feedback-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 31-doctor-feedback-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 32-research-export-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 32-research-export-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 32-research-export-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 32-research-export-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 33-privacy-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 33-privacy-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 33-privacy-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 33-privacy-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 34-audit-templates-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 34-audit-templates-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 34-audit-templates-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 34-audit-templates-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 35-camera-activity.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 35-camera-activity; không mặc định là trang web runtime.
│   │   │   │   └── 35-camera-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 35-camera-sequence; không mặc định là trang web runtime.
│   │   │   ├── plantuml/  # Nhóm plantuml trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── 00-system-overview-activity.puml  # [N] Nguồn sơ đồ 00-system-overview-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 00-system-overview-sequence.puml  # [N] Nguồn sơ đồ 00-system-overview-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 01-auth-bootstrap-activity.puml  # [N] Nguồn sơ đồ 01-auth-bootstrap-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 01-auth-bootstrap-sequence.puml  # [N] Nguồn sơ đồ 01-auth-bootstrap-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 02-session-logout-activity.puml  # [N] Nguồn sơ đồ 02-session-logout-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 02-session-logout-sequence.puml  # [N] Nguồn sơ đồ 02-session-logout-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 03-profile-update-activity.puml  # [N] Nguồn sơ đồ 03-profile-update-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 03-profile-update-sequence.puml  # [N] Nguồn sơ đồ 03-profile-update-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 04-clinic-registration-activity.puml  # [N] Nguồn sơ đồ 04-clinic-registration-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 04-clinic-registration-sequence.puml  # [N] Nguồn sơ đồ 04-clinic-registration-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 05-clinic-invitation-activity.puml  # [N] Nguồn sơ đồ 05-clinic-invitation-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 05-clinic-invitation-sequence.puml  # [N] Nguồn sơ đồ 05-clinic-invitation-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 06-patient-registry-activity.puml  # [N] Nguồn sơ đồ 06-patient-registry-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 06-patient-registry-sequence.puml  # [N] Nguồn sơ đồ 06-patient-registry-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 07-doctor-assignment-activity.puml  # [N] Nguồn sơ đồ 07-doctor-assignment-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 07-doctor-assignment-sequence.puml  # [N] Nguồn sơ đồ 07-doctor-assignment-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 08-campaign-activity.puml  # [N] Nguồn sơ đồ 08-campaign-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 08-campaign-sequence.puml  # [N] Nguồn sơ đồ 08-campaign-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 09-bulk-upload-activity.puml  # [N] Nguồn sơ đồ 09-bulk-upload-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 09-bulk-upload-sequence.puml  # [N] Nguồn sơ đồ 09-bulk-upload-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 10-upload-recovery-activity.puml  # [N] Nguồn sơ đồ 10-upload-recovery-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 10-upload-recovery-sequence.puml  # [N] Nguồn sơ đồ 10-upload-recovery-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 11-outbox-activity.puml  # [N] Nguồn sơ đồ 11-outbox-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 11-outbox-sequence.puml  # [N] Nguồn sơ đồ 11-outbox-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 12-worker-activity.puml  # [N] Nguồn sơ đồ 12-worker-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 12-worker-sequence.puml  # [N] Nguồn sơ đồ 12-worker-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 13-ai-inference-activity.puml  # [N] Nguồn sơ đồ 13-ai-inference-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 13-ai-inference-sequence.puml  # [N] Nguồn sơ đồ 13-ai-inference-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 14-worker-retry-activity.puml  # [N] Nguồn sơ đồ 14-worker-retry-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 14-worker-retry-sequence.puml  # [N] Nguồn sơ đồ 14-worker-retry-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 15-history-results-activity.puml  # [N] Nguồn sơ đồ 15-history-results-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 15-history-results-sequence.puml  # [N] Nguồn sơ đồ 15-history-results-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 16-doctor-review-activity.puml  # [N] Nguồn sơ đồ 16-doctor-review-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 16-doctor-review-sequence.puml  # [N] Nguồn sơ đồ 16-doctor-review-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 17-report-snapshot-activity.puml  # [N] Nguồn sơ đồ 17-report-snapshot-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 17-report-snapshot-sequence.puml  # [N] Nguồn sơ đồ 17-report-snapshot-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 18-purchase-order-activity.puml  # [N] Nguồn sơ đồ 18-purchase-order-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 18-purchase-order-sequence.puml  # [N] Nguồn sơ đồ 18-purchase-order-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 19-sandbox-payment-activity.puml  # [N] Nguồn sơ đồ 19-sandbox-payment-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 19-sandbox-payment-sequence.puml  # [N] Nguồn sơ đồ 19-sandbox-payment-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 20-credit-settlement-activity.puml  # [N] Nguồn sơ đồ 20-credit-settlement-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 20-credit-settlement-sequence.puml  # [N] Nguồn sơ đồ 20-credit-settlement-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 21-settlement-inbox-activity.puml  # [N] Nguồn sơ đồ 21-settlement-inbox-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 21-settlement-inbox-sequence.puml  # [N] Nguồn sơ đồ 21-settlement-inbox-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 22-refund-activity.puml  # [N] Nguồn sơ đồ 22-refund-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 22-refund-sequence.puml  # [N] Nguồn sơ đồ 22-refund-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 23-consultation-chat-activity.puml  # [N] Nguồn sơ đồ 23-consultation-chat-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 23-consultation-chat-sequence.puml  # [N] Nguồn sơ đồ 23-consultation-chat-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 24-notification-events-activity.puml  # [N] Nguồn sơ đồ 24-notification-events-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 24-notification-events-sequence.puml  # [N] Nguồn sơ đồ 24-notification-events-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 25-push-inbox-activity.puml  # [N] Nguồn sơ đồ 25-push-inbox-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 25-push-inbox-sequence.puml  # [N] Nguồn sơ đồ 25-push-inbox-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 26-analytics-activity.puml  # [N] Nguồn sơ đồ 26-analytics-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 26-analytics-sequence.puml  # [N] Nguồn sơ đồ 26-analytics-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 27-alerts-activity.puml  # [N] Nguồn sơ đồ 27-alerts-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 27-alerts-sequence.puml  # [N] Nguồn sơ đồ 27-alerts-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 28-admin-accounts-activity.puml  # [N] Nguồn sơ đồ 28-admin-accounts-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 28-admin-accounts-sequence.puml  # [N] Nguồn sơ đồ 28-admin-accounts-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 29-admin-ai-config-activity.puml  # [N] Nguồn sơ đồ 29-admin-ai-config-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 29-admin-ai-config-sequence.puml  # [N] Nguồn sơ đồ 29-admin-ai-config-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 30-admin-catalog-activity.puml  # [N] Nguồn sơ đồ 30-admin-catalog-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 30-admin-catalog-sequence.puml  # [N] Nguồn sơ đồ 30-admin-catalog-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 31-doctor-feedback-activity.puml  # [N] Nguồn sơ đồ 31-doctor-feedback-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 31-doctor-feedback-sequence.puml  # [N] Nguồn sơ đồ 31-doctor-feedback-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 32-research-export-activity.puml  # [N] Nguồn sơ đồ 32-research-export-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 32-research-export-sequence.puml  # [N] Nguồn sơ đồ 32-research-export-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 33-privacy-activity.puml  # [N] Nguồn sơ đồ 33-privacy-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 33-privacy-sequence.puml  # [N] Nguồn sơ đồ 33-privacy-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 34-audit-templates-activity.puml  # [N] Nguồn sơ đồ 34-audit-templates-activity để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 34-audit-templates-sequence.puml  # [N] Nguồn sơ đồ 34-audit-templates-sequence để sửa/render tài liệu thiết kế.
│   │   │   │   ├── 35-camera-activity.puml  # [N] Nguồn sơ đồ 35-camera-activity để sửa/render tài liệu thiết kế.
│   │   │   │   └── 35-camera-sequence.puml  # [N] Nguồn sơ đồ 35-camera-sequence để sửa/render tài liệu thiết kế.
│   │   │   ├── svg/  # Nhóm svg trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── 00-system-overview-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 00-system-overview-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 00-system-overview-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 00-system-overview-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 01-auth-bootstrap-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-auth-bootstrap-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 01-auth-bootstrap-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-auth-bootstrap-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 02-session-logout-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-session-logout-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 02-session-logout-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-session-logout-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 03-profile-update-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-profile-update-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 03-profile-update-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-profile-update-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 04-clinic-registration-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-clinic-registration-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 04-clinic-registration-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-clinic-registration-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 05-clinic-invitation-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-clinic-invitation-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 05-clinic-invitation-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-clinic-invitation-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 06-patient-registry-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 06-patient-registry-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 06-patient-registry-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 06-patient-registry-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 07-doctor-assignment-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 07-doctor-assignment-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 07-doctor-assignment-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 07-doctor-assignment-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 08-campaign-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 08-campaign-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 08-campaign-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 08-campaign-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 09-bulk-upload-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 09-bulk-upload-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 09-bulk-upload-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 09-bulk-upload-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 10-upload-recovery-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 10-upload-recovery-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 10-upload-recovery-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 10-upload-recovery-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 11-outbox-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 11-outbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 11-outbox-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 11-outbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 12-worker-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 12-worker-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 12-worker-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 12-worker-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 13-ai-inference-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 13-ai-inference-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 13-ai-inference-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 13-ai-inference-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 14-worker-retry-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 14-worker-retry-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 14-worker-retry-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 14-worker-retry-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 15-history-results-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 15-history-results-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 15-history-results-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 15-history-results-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 16-doctor-review-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 16-doctor-review-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 16-doctor-review-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 16-doctor-review-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 17-report-snapshot-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 17-report-snapshot-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 17-report-snapshot-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 17-report-snapshot-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 18-purchase-order-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 18-purchase-order-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 18-purchase-order-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 18-purchase-order-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 19-sandbox-payment-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 19-sandbox-payment-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 19-sandbox-payment-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 19-sandbox-payment-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 20-credit-settlement-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 20-credit-settlement-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 20-credit-settlement-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 20-credit-settlement-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 21-settlement-inbox-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 21-settlement-inbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 21-settlement-inbox-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 21-settlement-inbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 22-refund-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 22-refund-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 22-refund-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 22-refund-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 23-consultation-chat-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 23-consultation-chat-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 23-consultation-chat-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 23-consultation-chat-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 24-notification-events-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 24-notification-events-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 24-notification-events-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 24-notification-events-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 25-push-inbox-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 25-push-inbox-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 25-push-inbox-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 25-push-inbox-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 26-analytics-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 26-analytics-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 26-analytics-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 26-analytics-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 27-alerts-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 27-alerts-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 27-alerts-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 27-alerts-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 28-admin-accounts-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 28-admin-accounts-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 28-admin-accounts-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 28-admin-accounts-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 29-admin-ai-config-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 29-admin-ai-config-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 29-admin-ai-config-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 29-admin-ai-config-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 30-admin-catalog-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 30-admin-catalog-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 30-admin-catalog-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 30-admin-catalog-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 31-doctor-feedback-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 31-doctor-feedback-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 31-doctor-feedback-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 31-doctor-feedback-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 32-research-export-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 32-research-export-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 32-research-export-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 32-research-export-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 33-privacy-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 33-privacy-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 33-privacy-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 33-privacy-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 34-audit-templates-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 34-audit-templates-activity; không mặc định là trang web runtime.
│   │   │   │   ├── 34-audit-templates-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 34-audit-templates-sequence; không mặc định là trang web runtime.
│   │   │   │   ├── 35-camera-activity.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 35-camera-activity; không mặc định là trang web runtime.
│   │   │   │   └── 35-camera-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 35-camera-sequence; không mặc định là trang web runtime.
│   │   │   ├── workflows/  # Nhóm workflows trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── 00-system-overview.md  # [T] Tài liệu 00. Toàn hệ thống: từ ảnh đến báo cáo; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 01-auth-bootstrap.md  # [T] Tài liệu 01. Đăng ký, đăng nhập và cấp phiên backend; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 02-session-logout.md  # [T] Tài liệu 02. Khôi phục phiên, retry và đăng xuất; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 03-profile-update.md  # [T] Tài liệu 03. Xem và cập nhật hồ sơ cá nhân; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 04-clinic-registration.md  # [T] Tài liệu 04. Đăng ký và xét duyệt phòng khám; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 05-clinic-invitation.md  # [T] Tài liệu 05. Mời và chấp nhận thành viên phòng khám; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 06-patient-registry.md  # [T] Tài liệu 06. Danh bạ và hồ sơ bệnh nhân phòng khám; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 07-doctor-assignment.md  # [T] Tài liệu 07. Phân công, thu hồi và chuyển bác sĩ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 08-campaign.md  # [T] Tài liệu 08. Quản lý chiến dịch và gắn batch; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 09-bulk-upload.md  # [T] Tài liệu 09. Tải nhiều ảnh: manifest, item và finalize; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 10-upload-recovery.md  # [T] Tài liệu 10. Khôi phục tải ảnh và kết quả chưa rõ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 11-outbox.md  # [T] Tài liệu 11. Outbox và giao nhận công việc bền vững; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 12-worker.md  # [T] Tài liệu 12. Worker: claim, gọi AI và commit kết quả; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 13-ai-inference.md  # [T] Tài liệu 13. AI tích hợp đã bật: mạch, AVR và DR; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 14-worker-retry.md  # [T] Tài liệu 14. Lỗi AI, retry và trạng thái kết thúc; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 15-history-results.md  # [T] Tài liệu 15. Xem kết quả, lịch sử và ảnh chú thích; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 16-doctor-review.md  # [T] Tài liệu 16. Bác sĩ đánh giá kết quả với version binding; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 17-report-snapshot.md  # [T] Tài liệu 17. Tạo PDF/CSV/ZIP và tải snapshot bảo vệ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 18-purchase-order.md  # [T] Tài liệu 18. Chọn gói dịch vụ và tạo đơn hàng; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 19-sandbox-payment.md  # [T] Tài liệu 19. Thanh toán Sandbox và cộng credit một lần; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 20-credit-settlement.md  # [T] Tài liệu 20. Reserve, capture và release credit phân tích; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 21-settlement-inbox.md  # [T] Tài liệu 21. Inbox đối soát tài chính từ terminal event; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 22-refund.md  # [T] Tài liệu 22. Hoàn credit có bằng chứng và chống lặp; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 23-consultation-chat.md  # [T] Tài liệu 23. Chat: gửi REST, nhận SignalR và chống lặp; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 24-notification-events.md  # [T] Tài liệu 24. Từ sự kiện đến inbox và giao FCM; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 25-push-inbox.md  # [T] Tài liệu 25. Bật push, nhận nền và mở thông báo an toàn; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 26-analytics.md  # [T] Tài liệu 26. Dashboard, thống kê và xu hướng theo quyền; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 27-alerts.md  # [T] Tài liệu 27. Danh sách cảnh báo và xác nhận xử lý; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 28-admin-accounts.md  # [T] Tài liệu 28. Quản trị tài khoản, vai trò và doctor capability; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 29-admin-ai-config.md  # [T] Tài liệu 29. Cập nhật cấu hình AI có version và smoke; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 30-admin-catalog.md  # [T] Tài liệu 30. Quản trị gói dịch vụ và phiên bản giá; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 31-doctor-feedback.md  # [T] Tài liệu 31. Phản hồi bác sĩ gắn đúng kết quả AI; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 32-research-export.md  # [T] Tài liệu 32. Xuất campaign và thống kê nghiên cứu; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 33-privacy.md  # [T] Tài liệu 33. Yêu cầu xuất hoặc xóa dữ liệu cá nhân; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   ├── 34-audit-templates.md  # [T] Tài liệu 34. Audit và mẫu thông báo an toàn; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   │   └── 35-camera.md  # [T] Tài liệu 35. Camera/NiFi: tiếp nhận ảnh bằng service principal; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── .gitattributes  # [N] Tệp thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   ├── AURA_ACTIVITY_SEQUENCE.md  # [T] Tài liệu AURA — Bộ sơ đồ Activity và Sequence; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── catalog.json  # [N] Metadata/cấu hình/dữ liệu catalog thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── COVERAGE.md  # [T] Tài liệu Phủ yêu cầu chức năng FR-1–FR-39; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── FILE_MANIFEST.json  # [N] Metadata/cấu hình/dữ liệu FILE_MANIFEST thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── index.html  # [N] Bản xem/render tài liệu hoặc sơ đồ index; không mặc định là trang web runtime.
│   │   │   ├── MAINTENANCE.md  # [T] Tài liệu Dựng lại và sử dụng bộ sơ đồ; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── README.md  # [T] Tài liệu AURA — Activity và Sequence theo implementation; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── THIRD_PARTY_NOTICES.md  # [T] Tài liệu Nguồn thiết kế và giấy phép; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   └── VERIFICATION.md  # [T] Tài liệu Kiểm tra bộ sơ đồ AURA — 06/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── analysis_worker_report_architecture.md  # [T] Tài liệu Analysis, Worker and Report Architecture; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── AURA-Sprint8-Defense.pptx  # [N] Tệp AURA-Sprint8-Defense thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── campaign_management_sequence.md  # [T] Tài liệu THIẾT KẾ NGHIỆP VỤ & PHÂN QUYỀN ĐA KHÁCH THUÊ PHÂN HỆ CHIẾN DỊCH TẦM SOÁT (SCREENING CAMPAIGN); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── identity_profile_clinic_erd_and_data_dictionary.md  # [T] Tài liệu AURA — Sơ đồ Thực thể Liên kết (ERD) & Từ điển Dữ liệu (Data Dictionary v1.2); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sad_v1.0.md  # [T] Tài liệu SAD v1.0 — kiến trúc AURA theo mã nguồn và candidate TEST; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum404_backend_oop_design.md  # [T] Tài liệu SCRUM-404 — Backend defects and OOP design from current source; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── sprint8-defense-script.md  # [T] Tài liệu Kịch bản bảo vệ AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── development/  # Kế hoạch, audit, sửa lỗi và bàn giao phát triển theo đợt.
│   │   ├── analysis_upload_recovery.md  # [T] Tài liệu Durable upload recovery — foundation for Sprint 2 acceptance; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── aura_technologies_masterclass_guide.md  # [T] Tài liệu Cẩm Nang Toàn Diện Về 7 Công Nghệ Cốt Lõi Trong Dự Án AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── BAN_GIAO_M5_HOAN_THIEN_GIAO_DIEN_WEB_20261206.md  # [T] Tài liệu BÀN GIAO M5 — HOÀN THIỆN GIAO DIỆN WEB AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── camera_tls_runbook.md  # [T] Tài liệu SCRUM-382 — Vận hành camera qua HTTPS; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── installation_and_operations_manual.md  # [T] Tài liệu Hướng dẫn Cài đặt và Vận hành Hệ thống AURA (Installation & Operations Manual); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── KE_HOACH_CHI_TIET_SPRINT_5_6_7.md  # [T] Tài liệu AURA — KẾ HOẠCH HÀNH ĐỘNG VỀ ĐÍCH TIẾP NỐI 4 SPRINT JIRA (SPRINT 5, 6, 7 & 8); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md  # [T] Tài liệu M1 Sprint 7 — bàn giao tích hợp develop ngày 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint7_runbook_v2.md  # [T] Tài liệu M1 Sprint 7 — runbook v2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_fresh_install_runbook.md  # [T] Tài liệu SCRUM-427 — cài TEST trên máy nhận; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_handoff_status_20261130.md  # [T] Tài liệu M1 Sprint 8 — trạng thái bàn giao ngày30/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_handoff_status_20261202.md  # [T] Tài liệu M1 Sprint 8 — trạng thái bàn giao hiện hành, 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_handoff_status_20261204.md  # [T] Tài liệu M1 Sprint 8 — đối soát local ngày 04/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_local_completion_20261204_r2.md  # [T] Tài liệu M1 Sprint 8 — hoàn thiện và xác minh local, R2 ngày 04/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_release_runbook.md  # [T] Tài liệu M1 Sprint 8 — SCRUM-416: candidate và rollback ứng dụng; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_scrum416_rollback_20261129.md  # [T] Tài liệu SCRUM-416 — diễn tập rollback TEST ngày 29/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_scrum427_rehearsal_20261130.md  # [T] Tài liệu SCRUM-427 — đối soát cài mới ngày 30/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m2_m4_m6_receiver_handoff_20261205.md  # [T] Tài liệu Bàn giao kiểm tra M2/M4/M6 sau sửa — 05/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m4_develop_integration_20261201.md  # [T] Tài liệu Tích hợp ResNet34 A và gỡ AI cũ vào develop — 01/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_backend_context.md  # [T] Tài liệu M5 — Backend context: bước 8A; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_backend_session.md  # [T] Tài liệu M5 — Phiên đăng nhập được xác nhận bởi backend (8B); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_page_restore.md  # [T] Tài liệu M5 — khôi phục tài liệu sau Back/logout; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_personal_upload.md  # [T] Tài liệu M5 — Upload cá nhân và replay cùng lượt gửi (8C); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_session_home.md  # [T] Tài liệu M5 — Trang chủ tài khoản thật và đường logout chung (8M); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m5_sprint2_acceptance.md  # [T] Tài liệu M5 Sprint2 — phạm vi nghiệm thu sau8Q5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m6_m2_coordination_and_acceptance_plan.md  # [T] Tài liệu M6 — Kế hoạch hoàn thiện quyền truy cập, phối hợp M2/M5 và hồ sơ nghiệm thu; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── operations_runbook_v1.2.md  # [T] Tài liệu Sổ tay Vận hành Hạ tầng Hệ thống AURA (Operations Runbook v1.2); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── profile_identity_resolution.md  # [T] Tài liệu Profile public identity resolution — bản sửa M1 ngày 6–7; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── project_completion_operations_20261206.md  # [T] Tài liệu Vận hành bản sửa toàn dự án — 06/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── resnet34_a_rollout_20261130.md  # [T] Tài liệu ResNet34 A rollout — 30/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── ret_amrita_kaggle_plan.md  # [T] Tài liệu Kế hoạch chuẩn bị RET-Amrita Kaggle V2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum398_completion_plan_20261201.md  # [T] Tài liệu SCRUM-398 — kế hoạch hoàn thiện ngày01/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum419_analysis_worker_report_guide.md  # [T] Tài liệu SCRUM-419 — Hướng dẫn Analysis, Worker và Report; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── service_auth_fail_closed.md  # [T] Tài liệu Service authentication: explicit provisioned material; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint2_local_setup.md  # [T] Tài liệu AURA — Môi trường phát triển Sprint 2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint3_integrated_environment_handover.md  # [T] Tài liệu Bàn giao Môi trường Tích hợp Sprint 3 & Sổ tay Vận hành Khởi động; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint4_5_integrated_task_breakdown.md  # [T] Tài liệu AURA Phân công Sprint 4–5 Kết hợp (Sprint Tích hợp Tăng tốc); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── systemic_findings_model_plan.md  # [T] Tài liệu Kế hoạch tạo model nhận định gợi ý; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── integration/  # Nhóm integration trong docs/mục cha; theo các tệp con.
│   │   ├── M1_Sprint3_camera_demo_plan.md  # [T] Tài liệu Kế hoạch Diễn tập Demo Toàn luồng: Camera -> NiFi -> Worker -> AI -> Web UI; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M1_Sprint3_rabbitmq_broker_handover.md  # [T] Tài liệu Bàn giao Kiến trúc Broker & Topology RabbitMQ — Sprint 3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M2_Sprint2_upload_integration_status.md  # [T] Tài liệu M2 Sprint 2 — trạng thái tích hợp upload/file access; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M2_Sprint3_broker_and_database_handover.md  # [T] Tài liệu Thông số Kỹ thuật & Bàn giao Kết nối Broker / Database cho M2 (Outbox & Worker); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M3_Sprint2_billing_integration_status.md  # [T] Tài liệu M3 Sprint2 — Billing integration actual result tới6F; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M4_Sprint2_integration_status.md  # [T] Tài liệu M4 Sprint 2 — trạng thái sau 7A/7B và bản rà soát 7C; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M4_Sprint3_code_review_and_action_items.md  # [T] Tài liệu Báo cáo Code Review & Hướng dẫn hoàn thiện Sprint 3 cho M4 (AI Core); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M4_Sprint3_integration_status.md  # [T] Tài liệu Báo cáo trạng thái tích hợp và bàn giao Sprint 3 — Thành viên M4 (AI Core); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-343_batch-processing.md  # [T] Tài liệu SCRUM-343: Batch processing integration checklist; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint2_closeout_plan.md  # [T] Tài liệu Kế hoạch sửa và nghiệm thu Sprint 2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── sprint3_team_handoff.md  # [T] Tài liệu Bàn giao chung Sprint 3 — mã nguồn, contract, cấu hình; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── nifi/  # Runbook và sơ đồ nhánh NiFi/camera.
│   │   ├── diagrams/  # Nhóm diagrams trong docs/mục cha; theo các tệp con.
│   │   │   ├── .gitattributes  # [N] Tệp thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   ├── 01-gui-anh-toan-he-thong.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-gui-anh-toan-he-thong; không mặc định là trang web runtime.
│   │   │   ├── 01-gui-anh-toan-he-thong.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 01-gui-anh-toan-he-thong; không mặc định là trang web runtime.
│   │   │   ├── 02-luong-xu-ly-trong-nifi.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-luong-xu-ly-trong-nifi; không mặc định là trang web runtime.
│   │   │   ├── 02-luong-xu-ly-trong-nifi.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 02-luong-xu-ly-trong-nifi; không mặc định là trang web runtime.
│   │   │   ├── 03-reporting-receipt.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-reporting-receipt; không mặc định là trang web runtime.
│   │   │   ├── 03-reporting-receipt.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 03-reporting-receipt; không mặc định là trang web runtime.
│   │   │   ├── 04-camera-nifi-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-camera-nifi-sequence; không mặc định là trang web runtime.
│   │   │   ├── 04-camera-nifi-sequence.puml  # [N] Nguồn sơ đồ 04-camera-nifi-sequence để sửa/render tài liệu thiết kế.
│   │   │   ├── 04-camera-nifi-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 04-camera-nifi-sequence; không mặc định là trang web runtime.
│   │   │   ├── 05-camera-ai-async-sequence.html  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-camera-ai-async-sequence; không mặc định là trang web runtime.
│   │   │   ├── 05-camera-ai-async-sequence.puml  # [N] Nguồn sơ đồ 05-camera-ai-async-sequence để sửa/render tài liệu thiết kế.
│   │   │   ├── 05-camera-ai-async-sequence.svg  # [N] Bản xem/render tài liệu hoặc sơ đồ 05-camera-ai-async-sequence; không mặc định là trang web runtime.
│   │   │   ├── FILE_MANIFEST.json  # [N] Metadata/cấu hình/dữ liệu FILE_MANIFEST thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   └── README.md  # [T] Tài liệu Luồng NiFi từ khi người vận hành bắt đầu gửi ảnh; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── camera_ingestion_runbook_v1.2.md  # [T] Tài liệu Sổ tay Vận hành Camera Ingestion Pipeline v1.2 — AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── CAMERA_SIMULATOR_DEMO.md  # [V] Runbook camera giả lập: NiFi tới backend/AI thật, receipt khác kết quả AI.
│   │   └── nifi_runbook.md  # [T] Tài liệu Runbook NiFi Camera Ingestion — AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── notification/  # Nhóm notification trong docs/mục cha; theo các tệp con.
│   │   └── M3_SCRUM_327_execution_evidence.md  # [T] Tài liệu AURA Sprint 3 — SCRUM-327 (W3-M3-02) Formal Execution Evidence; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── outbox/  # Nhóm outbox trong docs/mục cha; theo các tệp con.
│   │   ├── examples/  # Nhóm examples trong docs/mục cha; theo các tệp con.
│   │   │   ├── event-completed.json  # [N] Metadata/cấu hình/dữ liệu event-completed thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── event-failed-terminal.json  # [N] Metadata/cấu hình/dữ liệu event-failed-terminal thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── event-requested.json  # [N] Metadata/cấu hình/dữ liệu event-requested thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   └── job-run.json  # [N] Metadata/cấu hình/dữ liệu job-run thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── M1_SCRUM_323_execution_evidence.md  # [T] Tài liệu Bằng chứng Thực thi & Nghiệm thu Kỹ thuật: SCRUM-323 (W3-M2-01); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── outbox_publisher.md  # [T] Tài liệu Outbox publisher – SCRUM-323 (W3-M2-01); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── test_results_scrum323.txt  # [N] Kiểm thử/fixture cho test_results_scrum323 trong docs; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── qa/  # Nhóm qa trong docs/mục cha; theo các tệp con.
│   │   ├── m1_sprint2_local_verification_2026-10-18.md  # [T] Tài liệu Kết quả đã xác nhận; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m2_m4_alignment_verification_2026-10-11.md  # [T] Tài liệu AURA — Kiểm chứng đồng bộ M2/M4 ngày 2026-10-11; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m2_sprint3_scrum325_review_and_action_items.md  # [T] Tài liệu Phiếu Thẩm định Kỹ thuật & Yêu cầu Bổ sung: SCRUM-325 (W3-M2-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m4_m3_verification_handover.md  # [T] Tài liệu KIỂM CHỨNG KỸ THUẬT VÀ BÀN GIAO QA — M4; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── m5_wireframe_review_checklist.md  # [T] Tài liệu AURA — Checklist review wireframe M5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── releases/  # Nhóm releases trong docs/mục cha; theo các tệp con.
│   │   ├── m1_sprint8_research_candidate_20261130.md  # [T] Tài liệu Release notes — AURA M1 Sprint 8, research candidate; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── m1_sprint8_research_candidate_20261202.md  # [T] Tài liệu M1 Sprint 8 — candidate nghiên cứu hiện hành, 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── requirements/  # Nhóm requirements trong docs/mục cha; theo các tệp con.
│   │   ├── admin_configuration_use_cases_v0.1.md  # [T] Tài liệu AURA — Admin và Configuration Use Cases v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── clinic_campaign_use_cases_v0.1.md  # [T] Tài liệu AURA — Clinic và Campaign Use Cases v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── identity_profile_erd_data_dictionary.md  # [T] Tài liệu AURA — Đặc tả ERD và Data Dictionary: Identity & Profile Services; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── nfr9_xts128_amendment_20261130.md  # [T] Tài liệu NFR-9 / SCRUM-398 — sửa đổi yêu cầu mã hóa; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── notification_chat_business_design_v0.1.md  # [T] Tài liệu AURA — Notification and Consultation/Chat Business Design v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── profile_billing_notification_design_v0.1.md  # [T] Tài liệu AURA — Profile, Billing và Notification Design v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── requirements_traceability_matrix_v0.1.md  # [T] Tài liệu AURA — Requirements Traceability Matrix v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── requirements_traceability_matrix_v0.2.md  # [T] Tài liệu AURA — Requirements Traceability Matrix v0.2 (W7-M6-05 / SCRUM-415); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── srs_v0.1.md  # [T] Tài liệu AURA — Software Requirements Specification v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── srs_v0.2.md  # [T] Tài liệu AURA — SRS v0.2, baseline môn học trước Sprint 6; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── security/  # Nhóm security trong docs/mục cha; theo các tệp con.
│   │   └── disaster_recovery_drill_report.md  # [T] Tài liệu AURA Báo cáo Diễn tập Phục hồi Thảm họa & Xoay vòng Khóa JWT (Task SCRUM-340 / W4-M1-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── testing/  # Kế hoạch/kết quả kiểm thử theo phạm vi cụ thể.
│   │   ├── evidence/  # Nhóm evidence trong docs/mục cha; theo các tệp con.
│   │   │   ├── m1_sprint8_20261202/  # Nhóm m1_sprint8_20261202 trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── .gitattributes  # [N] Tệp thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   │   ├── ci-status.json  # [N] Metadata/cấu hình/dữ liệu ci-status thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── install.json  # [N] Metadata/cấu hình/dữ liệu install thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── release-controls.log  # [N] Tệp release-controls thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   │   ├── rollback.json  # [N] Metadata/cấu hình/dữ liệu rollback thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── sandbox.json  # [N] Metadata/cấu hình/dữ liệu sandbox thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── security-summary.json  # [N] Metadata/cấu hình/dữ liệu security-summary thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── shared-restored.json  # [N] Metadata/cấu hình/dữ liệu shared-restored thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── smoke.json  # [N] Metadata/cấu hình/dữ liệu smoke thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   └── SUMMARY.json  # [N] Metadata/cấu hình/dữ liệu SUMMARY thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── m1_sprint8_20261204/  # Nhóm m1_sprint8_20261204 trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── .gitattributes  # [N] Tệp thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   │   ├── bundle-receipt.json  # [N] Metadata/cấu hình/dữ liệu bundle-receipt thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── business-smoke.json  # [N] Metadata/cấu hình/dữ liệu business-smoke thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── chat-browser.json  # [N] Metadata/cấu hình/dữ liệu chat-browser thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── ci-identity.json  # [N] Metadata/cấu hình/dữ liệu ci-identity thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── ci.json  # [N] Metadata/cấu hình/dữ liệu ci thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fcm-browser.json  # [N] Metadata/cấu hình/dữ liệu fcm-browser thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fcm-operator-response.json  # [N] Metadata/cấu hình/dữ liệu fcm-operator-response thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fixture-stopped.json  # [N] Metadata/cấu hình/dữ liệu fixture-stopped thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── migrations-source-equivalence.json  # [N] Metadata/cấu hình/dữ liệu migrations-source-equivalence thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── migrations.json  # [N] Metadata/cấu hình/dữ liệu migrations thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── negative-observations.json  # [N] Metadata/cấu hình/dữ liệu negative-observations thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── required-tests.json  # [N] Metadata/cấu hình/dữ liệu required-tests thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── rollback-current-restored.json  # [N] Metadata/cấu hình/dữ liệu rollback-current-restored thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── rollback.json  # [N] Metadata/cấu hình/dữ liệu rollback thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── runtime-identity.json  # [N] Metadata/cấu hình/dữ liệu runtime-identity thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── sandbox.json  # [N] Metadata/cấu hình/dữ liệu sandbox thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── security.json  # [N] Metadata/cấu hình/dữ liệu security thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── shared-restored.json  # [N] Metadata/cấu hình/dữ liệu shared-restored thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── SUMMARY.json  # [N] Metadata/cấu hình/dữ liệu SUMMARY thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── transport-log-check.json  # [N] Metadata/cấu hình/dữ liệu transport-log-check thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── trust-cleanup.json  # [N] Metadata/cấu hình/dữ liệu trust-cleanup thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   └── worker-source-equivalence.json  # [N] Metadata/cấu hình/dữ liệu worker-source-equivalence thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── m1_sprint8_20261204_r2/  # Nhóm m1_sprint8_20261204_r2 trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── .gitattributes  # [N] Tệp thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   │   ├── bundle-receipt.json  # [N] Metadata/cấu hình/dữ liệu bundle-receipt thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── chat-access-regrant.json  # [N] Metadata/cấu hình/dữ liệu chat-access-regrant thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── chat-browser.json  # [N] Metadata/cấu hình/dữ liệu chat-browser thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── chat-outage-recovery.json  # [N] Metadata/cấu hình/dữ liệu chat-outage-recovery thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── ci-identity.json  # [N] Metadata/cấu hình/dữ liệu ci-identity thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── ci.json  # [N] Metadata/cấu hình/dữ liệu ci thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fcm-browser.json  # [N] Metadata/cấu hình/dữ liệu fcm-browser thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fcm-operator-response.json  # [N] Metadata/cấu hình/dữ liệu fcm-operator-response thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── fixture-stopped.json  # [N] Metadata/cấu hình/dữ liệu fixture-stopped thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── historical-report-diagnostic.json  # [N] Metadata/cấu hình/dữ liệu historical-report-diagnostic thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── native-readback.json  # [N] Metadata/cấu hình/dữ liệu native-readback thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── outage-harness-correction.json  # [N] Metadata/cấu hình/dữ liệu outage-harness-correction thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── required-tests.json  # [N] Metadata/cấu hình/dữ liệu required-tests thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── rollback-current-restored.json  # [N] Metadata/cấu hình/dữ liệu rollback-current-restored thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── rollback.json  # [N] Metadata/cấu hình/dữ liệu rollback thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── runtime-identity.json  # [N] Metadata/cấu hình/dữ liệu runtime-identity thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── security.json  # [N] Metadata/cấu hình/dữ liệu security thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── shared-restored.json  # [N] Metadata/cấu hình/dữ liệu shared-restored thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── SUMMARY.json  # [N] Metadata/cấu hình/dữ liệu SUMMARY thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── targeted-tests.json  # [N] Metadata/cấu hình/dữ liệu targeted-tests thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   └── trust-cleanup.json  # [N] Metadata/cấu hình/dữ liệu trust-cleanup thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── m2_m4_m6_20261205/  # Nhóm m2_m4_m6_20261205 trong docs/mục cha; theo các tệp con.
│   │   │   │   └── verification.json  # [N] Metadata/cấu hình/dữ liệu verification thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   └── scrum398_20261201_summary.json  # [N] Metadata/cấu hình/dữ liệu scrum398_20261201_summary thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── project-completion-20261205/  # Nhóm project-completion-20261205 trong docs/mục cha; theo các tệp con.
│   │   │   ├── FILE_MANIFEST.json  # [N] Metadata/cấu hình/dữ liệu FILE_MANIFEST thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── README.md  # [T] Tài liệu Bản sửa toàn dự án AURA — đối soát 05–06/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   └── verification.json  # [N] Metadata/cấu hình/dữ liệu verification thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── project-wide-audit-20261205/  # Nhóm project-wide-audit-20261205 trong docs/mục cha; theo các tệp con.
│   │   │   ├── evidence/  # Nhóm evidence trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── ai-release-reproductions.json  # [N] Metadata/cấu hình/dữ liệu ai-release-reproductions thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── backend-probes.json  # [N] Metadata/cấu hình/dữ liệu backend-probes thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── ci-current.json  # [N] Metadata/cấu hình/dữ liệu ci-current thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   ├── demo-harness-probe.json  # [N] Metadata/cấu hình/dữ liệu demo-harness-probe thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   │   └── runtime-inventory.json  # [N] Metadata/cấu hình/dữ liệu runtime-inventory thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── audit.json  # [N] Metadata/cấu hình/dữ liệu audit thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── AURA_PROJECT_AUDIT_SPRINT1_8_20261205.zip  # [N] Gói/tài liệu nhị phân AURA_PROJECT_AUDIT_SPRINT1_8_20261205; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   │   ├── AURA_PROJECT_AUDIT_SPRINT1_8_20261205.zip.sha256  # [N] Tệp AURA_PROJECT_AUDIT_SPRINT1_8_20261205.zip thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   ├── FILE_MANIFEST.json  # [N] Metadata/cấu hình/dữ liệu FILE_MANIFEST thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   ├── README.md  # [T] Tài liệu AURA — rà soát toàn dự án Sprint1–8; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── REQUIREMENTS_MATRIX.md  # [T] Tài liệu Đối chiếu đề tài gốc —39FR và23NFR; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   └── TASK_MATRIX.md  # [T] Tài liệu Ma trận 177 task — Sprint 1 đến Sprint 8; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint8-m5/  # Nhóm sprint8-m5 trong docs/mục cha; theo các tệp con.
│   │   │   ├── screenshots/  # Nhóm screenshots trong docs/mục cha; theo các tệp con.
│   │   │   │   ├── admin-1366.jpg  # [N] Tài sản ảnh admin-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── after-1366x768.jpg  # [N] Tài sản ảnh after-1366x768 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── after-1440x900.jpg  # [N] Tài sản ảnh after-1440x900 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── after-1920x1080.jpg  # [N] Tài sản ảnh after-1920x1080 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── after-390x844.jpg  # [N] Tài sản ảnh after-390x844 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── after-768x1024.jpg  # [N] Tài sản ảnh after-768x1024 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── before-1366x768.jpg  # [N] Tài sản ảnh before-1366x768 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── before-1440x900.jpg  # [N] Tài sản ảnh before-1440x900 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── before-1920x1080.jpg  # [N] Tài sản ảnh before-1920x1080 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── before-390x844.jpg  # [N] Tài sản ảnh before-390x844 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── before-768x1024.jpg  # [N] Tài sản ảnh before-768x1024 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── billing-1366.jpg  # [N] Tài sản ảnh billing-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── chat-1366.jpg  # [N] Tài sản ảnh chat-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── clinic-upload-1366.jpg  # [N] Tài sản ảnh clinic-upload-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── doctor-1366.jpg  # [N] Tài sản ảnh doctor-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── doctor-image-1366.jpg  # [N] Tài sản ảnh doctor-image-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── full-1440x900.jpg  # [N] Tài sản ảnh full-1440x900 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── full-390x844.jpg  # [N] Tài sản ảnh full-390x844 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── login-390.jpg  # [N] Tài sản ảnh login-390 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── notifications-1366.jpg  # [N] Tài sản ảnh notifications-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── patient-1366.jpg  # [N] Tài sản ảnh patient-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── profile-1366.jpg  # [N] Tài sản ảnh profile-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── queue-1366.jpg  # [N] Tài sản ảnh queue-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── report-1366.jpg  # [N] Tài sản ảnh report-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── result-1366.jpg  # [N] Tài sản ảnh result-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   ├── sandbox-1366.jpg  # [N] Tài sản ảnh sandbox-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   │   └── upload-1366.jpg  # [N] Tài sản ảnh upload-1366 dùng trong docs; không phải mã hoặc trọng số model.
│   │   │   ├── aura-demo-test.webm  # [N] Tệp aura-demo-test thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   │   ├── demo-dry-run.md  # [T] Tài liệu Kịch bản demo và phương án mất mạng; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── jira-comments.md  # [T] Tài liệu Nội dung comment Jira Sprint 8 M5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── loopback-checks.json  # [N] Metadata/cấu hình/dữ liệu loopback-checks thuộc docs; không mặc định là output runtime mới nhất.
│   │   │   └── README.md  # [T] Tài liệu Evidence AURA Sprint 8 M5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── 2026-11-26-m5-sprint6-contract-integration.md  # [T] Tài liệu Sprint 6 M5 · Kiểm thử tích hợp hợp đồng; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── CDS_LOCAL_ACCEPTANCE_20261207.md  # [T] Tài liệu Kiểm tra phần mềm CDS local — 07/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── CI_PROFILE_SECURITY_FIX_20261206.md  # [T] Tài liệu Sửa CI Profile security — 06/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_batch_infrastructure_stress_report.md  # [T] Tài liệu Báo cáo Kiểm thử Tải Hạ tầng Batch, Diễn tập Sự cố Broker & Nghiệm thu Sprint 4; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_docker_storage_recovery_plan_20261124.md  # [T] Tài liệu M1 Sprint 7 — phương án phục hồi Docker ngày 24/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M1_Sprint3_ci_verification_report.md  # [T] Tài liệu Báo cáo Kiểm định CI & Bàn giao Vận hành Sprint 3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint6_completion_20261127.md  # [T] Tài liệu M1 Sprint 6 — bản sửa và kết quả kiểm tra ngày 27/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint7_acceptance_20261123.md  # [T] Tài liệu M1 Sprint 7 — đối soát candidate ngày 23/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint7_acceptance_20261202.md  # [T] Tài liệu M1 Sprint 7 — nghiệm thu bổ sung ngày 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint7_merge_20261202.md  # [T] Tài liệu M1 Sprint 7 — đối soát merge ngày 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_demo_receipts.template.json  # [N] Metadata/cấu hình/dữ liệu m1_sprint8_demo_receipts.template thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── m1_sprint8_demo_runbook.md  # [T] Tài liệu SCRUM-422 — kịch bản demo Sandbox / Chat / FCM; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_runtime_rehearsal_20261202.md  # [T] Tài liệu M1 Sprint 8 — bằng chứng runtime ngày 02/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_scrum422_rehearsal_20261130.md  # [T] Tài liệu SCRUM-422 — Sandbox receipts và chuẩn bị demo ngày30/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_scrum428_rehearsal_20261130.md  # [T] Tài liệu SCRUM-428 — đối soát smoke TEST ngày 30/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m1_sprint8_smoke_runbook.md  # [T] Tài liệu SCRUM-428 — smoke nghiệp vụ trên candidate TEST; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m2_m4_m6_completion_20261205.md  # [T] Tài liệu Báo cáo khắc phục M2, M4 và M6 — 05/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m2_m5_notification_verification_2026-10-11.md  # [T] Tài liệu AURA — Kiểm chứng Notification trong đợt sửa M2–M5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M2_Sprint2_patch_validation_commands.txt  # [N] Tệp M2_Sprint2_patch_validation_commands thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── M2_Sprint2_patch_validation.md  # [T] Tài liệu M2 Sprint 2 patch — validation record; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M2_SPRINT7_QA_HANDOFF_2026-12-02.md  # [T] Tài liệu M2 Sprint 7 — QA handoff after 2026-12-02 review; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_billing_resilience_report.md  # [T] Tài liệu Báo Cáo Kiểm Thử Khả Năng Phục Hồi Billing/FCM & Ma Trận Đối Soát Tài Chính — Sprint 4 (SCRUM-349); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M3_SCRUM_328_execution_evidence.md  # [T] Tài liệu Bằng chứng Thực thi Nghiệm thu — SCRUM-328 (W3-M3-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_sprint3_defect_log.md  # [T] Tài liệu Nhật ký Lỗi và Tái kiểm thử — Sprint 3 (SCRUM-328 Defect Log); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_sprint3_e2e_and_reconciliation_matrix.md  # [T] Tài liệu Ma trận Kiểm thử Toàn luồng và Đối soát Dữ liệu — Sprint 3 (SCRUM-328); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_sprint3_rtm_update.md  # [T] Tài liệu Cập nhật Ma trận Truy vết Yêu cầu (RTM Update) — Sprint 3 (SCRUM-328); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_sprint4_rtm_update.md  # [T] Tài liệu Cập Nhật Ma Trận Truy Vết Yêu Cầu (RTM Update) — Sprint 4 (SCRUM-349); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m3_test_plan_and_measurements_v0.1.md  # [T] Tài liệu AURA — Test plan và định nghĩa phép đo M3 v0.1; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m4_evaluation_plan.md  # [T] Tài liệu M4 — Kế hoạch đánh giá và báo cáo bàn giao Sprint 3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── M4_Sprint4_5_stress_test_report.md  # [T] Tài liệu Báo cáo Kiểm thử Tải AI Core (Stress Test), Tối ưu Hiệu năng Frangi v1.3 & Bàn giao Contract 1.3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── m6_multitenancy_security_report.md  # [T] Tài liệu AURA — Báo cáo Kiểm thử Bảo mật Phân quyền Đa Tenant & Bàn giao Thiết kế (Task W4-M6-04); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── PROJECT_COMPLETION_WORKLOG_20261207.md  # [T] Tài liệu Hoàn thiện hệ thống trong lúc chờ RET V2 — 07/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── RUNTIME_SYNC_INTEGRATION_20261206.md  # [T] Tài liệu Đồng bộ runtime và kiểm thử tích hợp local — 06/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-334-e2e-report.md  # [T] Tài liệu SCRUM-334 — Báo cáo kiểm thử giao diện toàn luồng và demo NiFi; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-357-ui-e2e-report.md  # [T] Tài liệu SCRUM-357 – Báo cáo kiểm thử UI Doctor / Payment / Batch; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-374-bulk-upload-report.md  # [T] Tài liệu SCRUM-374 · Nghiệm thu Bulk Upload UI; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-376-batch-frontend-tests-report.md  # [T] Tài liệu Nghiệm thu SCRUM-376; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-389-local-integration-2026-11-20.md  # [T] Tài liệu SCRUM-389 local integration evidence — 2026-11-20; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-393-local-integration-2026-11-20.md  # [T] Tài liệu SCRUM-393 integration verification — 2026-11-20; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-394-local-integration-2026-11-20.md  # [T] Tài liệu SCRUM-394 live integration evidence — 2026-11-20; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-408-accessibility-responsive.md  # [T] Tài liệu SCRUM-408 · Accessibility và responsive; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-409-2026-12-02-local-timings.json  # [N] Metadata/cấu hình/dữ liệu SCRUM-409-2026-12-02-local-timings thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── SCRUM-409-web-vitals.md  # [T] Tài liệu SCRUM-409 · Web Vitals và hành trình ba click; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-410-browser-regression.md  # [T] Tài liệu SCRUM-410 · Browser regression; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SCRUM-420-demo-manifest.json  # [N] Metadata/cấu hình/dữ liệu SCRUM-420-demo-manifest thuộc docs; không mặc định là output runtime mới nhất.
│   │   ├── SCRUM-420-demo-runbook.md  # [T] Tài liệu SCRUM-420 — Demo manifest and failure/recovery runbook; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum304_upload_test_results.txt  # [N] Tệp scrum304_upload_test_results thuộc docs; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── scrum397_test_acceptance_20261129.md  # [T] Tài liệu SCRUM-397 — candidate TEST, đối soát ngày 29/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum398_security_completion_20261201.md  # [T] Tài liệu SCRUM-398 — bản vá và bằng chứng bảo mật ngày 01/12/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── scrum402-performance-profile.md  # [T] Tài liệu SCRUM-402 query and pagination profile; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── SPRINT-7-M5-SUMMARY.md  # [T] Tài liệu AURA · Sprint 7 M5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── sprint6_completion_20261129.md  # [T] Tài liệu Sprint 6 repair and acceptance handoff — 29/11/2026; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── test_results_scrum303.txt  # [N] Kiểm thử/fixture cho test_results_scrum303 trong docs; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── w2_m6_03_verification_report.md  # [T] Tài liệu AURA — Báo cáo Kiểm chứng Toàn diện Task W2-M6-03 (SCRUM-316); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w2_m6_identity_verification_2026-10-15.md  # [T] Tài liệu AURA — Báo cáo Kiểm chứng Task W2-M6-01 (SCRUM-314); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w2_m6_profile_verification_2026-10-16.md  # [T] Tài liệu AURA — Báo cáo Kiểm chứng Task W2-M6-02 (SCRUM-315); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w3_m6_03_verification_report.md  # [T] Tài liệu AURA — Báo cáo Kiểm chứng Quyền Đa Tenant & Bàn giao Thiết kế (Task W3-M6-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w5_m6_03_verification_report.md  # [T] Tài liệu AURA — Báo cáo Kiểm chứng Quản lý Chiến dịch Tầm soát Đa Tenant & Bàn giao Kỹ thuật (Task W5-M6-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w6_m6_04_verification_report.md  # [T] Tài liệu Báo cáo kiểm thử chéo Chat / FCM / Alert & Revoke Socket (W6-M6-04 / TC-W6-M6-04); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w7_m6_04_defect_log.md  # [T] Tài liệu Nhật ký Lỗi & Rào cản Kiểm thử — W7-M6-04 (Single-SHA E2E & Regression); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w7_m6_04_verification_report.md  # [T] Tài liệu Báo cáo Kiểm thử E2E & Hồi quy 4 Vai trò trên Một SHA (W7-M6-04 / TC-W7-M6-04); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w7_m6_05_rtm_verification_report.md  # [T] Tài liệu Báo cáo Kiểm định RTM v0.2 & Cổng Phát hành (W7-M6-05 / TC-W7-M6-05); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w8_m1_architecture_acceptance.md  # [T] Tài liệu TC-W8-M1-03 — đối chiếu kiến trúc, ADR và release notes; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w8_m2_04_billing_fcm_consultation.md  # [T] Tài liệu W8-M2-04 — Thuyết minh Billing, FCM và Consultation Chat; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w8_m4_rtm_and_acceptance_verification.md  # [T] Tài liệu Đối chiếu RTM & Bằng chứng Nghiệm thu Module M4 (Sprint 6–8); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── w8_m6_01_coursework_report_and_evidence_index.md  # [T] Tài liệu Báo cáo Môn học & Evidence Index Thống nhất — AURA (W8-M6-01 / TC-W8-M6-01); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── w8_m6_03_multitenant_admin_profile_demo.md  # [T] Tài liệu Kịch bản Demo Đa Tenant, Admin, Profile & Thu hồi Quyền (W8-M6-03 / TC-W8-M6-03); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   └── ux/  # Nhóm ux trong docs/mục cha; theo các tệp con.
│       ├── wireframes/  # Nhóm wireframes trong docs/mục cha; theo các tệp con.
│       │   ├── clinic_admin_wireframes_v0.1.drawio  # [N] Nguồn sơ đồ clinic_admin_wireframes_v0.1 để sửa/render tài liệu thiết kế.
│       │   ├── clinic_admin_wireframes_v0.1.pdf  # [N] Gói/tài liệu nhị phân clinic_admin_wireframes_v0.1; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│       │   ├── patient_wireframes_v0.2.pdf  # [N] Gói/tài liệu nhị phân patient_wireframes_v0.2; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│       │   └── README.md  # [T] Tài liệu AURA — Wireframes Patient, Clinic và System Admin; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│       └── user_guide_sprint4_5.md  # [T] Tài liệu AURA – Hướng dẫn sử dụng giao diện Sprint 4 / Module 5; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
├── infra/  # Cấu hình hạ tầng, database, security, storage, NiFi và monitoring.
│   ├── monitoring/  # Prometheus, Grafana, Alertmanager và cấu hình exporter/cảnh báo.
│   │   ├── alertmanager/  # Nhóm alertmanager trong hạ tầng/mục cha; theo các tệp con.
│   │   │   └── alertmanager.yml  # [N] Cấu hình alertmanager cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── grafana/  # Nhóm grafana trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── dashboards/  # Nhóm dashboards trong hạ tầng/mục cha; theo các tệp con.
│   │   │   │   ├── aura_microservices_red.json  # [N] Metadata/cấu hình/dữ liệu aura_microservices_red thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   │   ├── aura_rabbitmq_worker_health.json  # [N] Metadata/cấu hình/dữ liệu aura_rabbitmq_worker_health thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   │   └── aura_system_overview.json  # [N] Metadata/cấu hình/dữ liệu aura_system_overview thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   └── provisioning/  # Nhóm provisioning trong hạ tầng/mục cha; theo các tệp con.
│   │   │       ├── dashboards/  # Nhóm dashboards trong hạ tầng/mục cha; theo các tệp con.
│   │   │       │   └── dashboards.yaml  # [N] Cấu hình dashboards cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │       └── datasources/  # Nhóm datasources trong hạ tầng/mục cha; theo các tệp con.
│   │   │           └── prometheus.yaml  # [N] Cấu hình prometheus cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── prometheus/  # Nhóm prometheus trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── alert.rules.test.yml  # [N] Kiểm thử/fixture cho alert trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── alert.rules.yml  # [N] Cấu hình alert.rules cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   └── prometheus.yml  # [N] Cấu hình prometheus cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   └── compose.monitoring.yaml  # [N] Cấu hình compose.monitoring cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   ├── nifi/  # Cấu hình/flow/compose/script nhánh camera ingestion và reporting.
│   │   ├── camera_ingestion_flow_v2.json  # [N] Metadata/cấu hình/dữ liệu camera_ingestion_flow_v2 thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── camera_ingestion_flow.json  # [N] Metadata/cấu hình/dữ liệu camera_ingestion_flow thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── camera-ingress.conf  # [N] Cấu hình camera-ingress cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── docker-compose.camera-tls.yml  # [N] Cấu hình docker-compose.camera-tls cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── docker-compose.nifi.yml  # [N] Cấu hình docker-compose.nifi cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── docker-compose.reporting.yml  # [N] Cấu hình docker-compose.reporting cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── flow.json.gz  # [N] Gói/tài liệu nhị phân flow.json; chỉ phân loại định dạng, chưa mở thẩm định nội dung.
│   │   ├── RecordCameraReceiptSafeV2.groovy  # [N] Tệp RecordCameraReceiptSafeV2 thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   └── SendCameraToGateway.groovy  # [N] Tệp SendCameraToGateway thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   ├── postgres/  # Khởi tạo và migration PostgreSQL.
│   │   ├── migrations/  # Các bước thay đổi schema, dữ liệu khởi tạo và quyền theo initializer.
│   │   │   ├── analysis/  # Nhóm analysis trong hạ tầng/mục cha; theo các tệp con.
│   │   │   │   ├── tests/  # Nhóm tests trong hạ tầng/mục cha; theo các tệp con.
│   │   │   │   │   ├── outbox_sql_test.py  # [N] Kiểm thử/fixture cho outbox_sql_test trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   │   ├── test_001_result.txt  # [N] Kiểm thử/fixture cho test_001_result trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   │   └── test_001.sql  # [N] Kiểm thử/fixture cho test_001 trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── 001_analysis_core.sql  # [N] Migration PostgreSQL 001_analysis_core; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 002_outbox_publisher.sql  # [N] Migration PostgreSQL 002_outbox_publisher; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 002_upload_recovery.sql  # [N] Migration PostgreSQL 002_upload_recovery; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 003_outbox_claim_generation.sql  # [N] Migration PostgreSQL 003_outbox_claim_generation; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 004_batch_processing.sql  # [N] Migration PostgreSQL 004_batch_processing; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 005_doctor_review_concurrency.sql  # [N] Migration PostgreSQL 005_doctor_review_concurrency; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 006_screening_campaigns.sql  # [N] Migration PostgreSQL 006_screening_campaigns; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 007_batch_engine_progress.sql  # [N] Migration PostgreSQL 007_batch_engine_progress; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 007_worker_fencing_and_lease.sql  # [N] Migration PostgreSQL 007_worker_fencing_and_lease; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 008_doctor_review_icdr.sql  # [N] Migration PostgreSQL 008_doctor_review_icdr; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 008_worker_consistency.sql  # [N] Migration PostgreSQL 008_worker_consistency; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 009_upload_sessions.sql  # [N] Migration PostgreSQL 009_upload_sessions; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 010_report_snapshots.sql  # [N] Migration PostgreSQL 010_report_snapshots; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 011_research_annotations.sql  # [N] Migration PostgreSQL 011_research_annotations; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 012_scrum385_alert_feedback_exports.sql  # [N] Migration PostgreSQL 012_scrum385_alert_feedback_exports; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 013_ai_config_commands.sql  # [N] Migration PostgreSQL 013_ai_config_commands; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 014_analysis_privacy_tombstones.sql  # [N] Migration PostgreSQL 014_analysis_privacy_tombstones; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 015_analysis_privacy_hardening.sql  # [N] Migration PostgreSQL 015_analysis_privacy_hardening; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 016_analysis_privacy_restore_cleanup.sql  # [N] Migration PostgreSQL 016_analysis_privacy_restore_cleanup; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 017_upload_recovery_hold.sql  # [N] Migration PostgreSQL 017_upload_recovery_hold; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   ├── 018_upload_recovery_hold_provenance.sql  # [N] Migration PostgreSQL 018_upload_recovery_hold_provenance; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   │   └── 019_clinical_review.sql  # [N] Migration PostgreSQL 019_clinical_review; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── tests/  # Nhóm tests trong hạ tầng/mục cha; theo các tệp con.
│   │   │   │   ├── test_004_billing_price_versions.sql  # [N] Kiểm thử/fixture cho test_004_billing_price_versions trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_004_billing_reservations.sql  # [N] Kiểm thử/fixture cho test_004_billing_reservations trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_005_clinic_memberships_fixtures.sql  # [N] Kiểm thử/fixture cho test_005_clinic_memberships_fixtures trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_006_camera_authorization_fixtures.sql  # [N] Kiểm thử/fixture cho test_006_camera_authorization_fixtures trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_007_billing_settlement_inbox.sql  # [N] Kiểm thử/fixture cho test_007_billing_settlement_inbox trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_007_sprint3_billing_fixtures.sql  # [N] Kiểm thử/fixture cho test_007_sprint3_billing_fixtures trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── test_007_sprint3_billing_verification.sql  # [N] Kiểm thử/fixture cho test_007_sprint3_billing_verification trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   └── test_008_billing_settlement_conflict_audit.sql  # [N] Kiểm thử/fixture cho test_008_billing_settlement_conflict_audit trong hạ tầng; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── 001_notification_devices.sql  # [N] Migration PostgreSQL 001_notification_devices; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 002_identity_and_profile.sql  # [N] Migration PostgreSQL 002_identity_and_profile; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 002_service_database_roles.sql  # [N] Migration PostgreSQL 002_service_database_roles; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 003_billing_poc_packages.sql  # [N] Migration PostgreSQL 003_billing_poc_packages; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 003_doctor_assignments.sql  # [N] Migration PostgreSQL 003_doctor_assignments; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 004_billing_business_schema.sql  # [N] Migration PostgreSQL 004_billing_business_schema; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 005_camera_grants.sql  # [N] Migration PostgreSQL 005_camera_grants; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 005_notification_inbox.sql  # [N] Migration PostgreSQL 005_notification_inbox; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 006_billing_settlement_inbox.sql  # [N] Migration PostgreSQL 006_billing_settlement_inbox; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 008_billing_payments.sql  # [N] Migration PostgreSQL 008_billing_payments; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 009_billing_clinic_and_reconciliation.sql  # [N] Migration PostgreSQL 009_billing_clinic_and_reconciliation; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 010_billing_clinic_campaign_packages.sql  # [N] Migration PostgreSQL 010_billing_clinic_campaign_packages; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 010_clinic_lifecycle_and_memberships.sql  # [N] Migration PostgreSQL 010_clinic_lifecycle_and_memberships; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 011_clinic_patients_and_assignments.sql  # [N] Migration PostgreSQL 011_clinic_patients_and_assignments; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 012_clinic_invitations.sql  # [N] Migration PostgreSQL 012_clinic_invitations; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 013_billing_refunds.sql  # [N] Migration PostgreSQL 013_billing_refunds; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 014_identity_doctor_capability_audit.sql  # [N] Migration PostgreSQL 014_identity_doctor_capability_audit; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 015_runtime_boundary_hardening.sql  # [N] Migration PostgreSQL 015_runtime_boundary_hardening; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 016_billing_event_compatibility.sql  # [N] Migration PostgreSQL 016_billing_event_compatibility; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 017_notification_payment_and_delivery_jobs.sql  # [N] Migration PostgreSQL 017_notification_payment_and_delivery_jobs; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 018_billing_payment_outbox.sql  # [N] Migration PostgreSQL 018_billing_payment_outbox; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 019_admin_lifecycle_and_chat_authority.sql  # [N] Migration PostgreSQL 019_admin_lifecycle_and_chat_authority; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 019_shared_audit.sql  # [N] Migration PostgreSQL 019_shared_audit; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 020_camera_clinic_binding.sql  # [N] Migration PostgreSQL 020_camera_clinic_binding; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 020_notification_consultations.sql  # [N] Migration PostgreSQL 020_notification_consultations; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 021_versioned_catalog_and_push_templates.sql  # [N] Migration PostgreSQL 021_versioned_catalog_and_push_templates; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 022_outbox_publisher_role.sql  # [N] Migration PostgreSQL 022_outbox_publisher_role; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 022_release_runtime_audit_hardening.sql  # [N] Migration PostgreSQL 022_release_runtime_audit_hardening; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 023_admin_decision_notifications.sql  # [N] Migration PostgreSQL 023_admin_decision_notifications; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 024_privacy_requests_and_tombstones.sql  # [N] Migration PostgreSQL 024_privacy_requests_and_tombstones; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   ├── 025_privacy_durable_lease_and_progress.sql  # [N] Migration PostgreSQL 025_privacy_durable_lease_and_progress; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   └── 026_privacy_restore_cleanup.sql  # [N] Migration PostgreSQL 026_privacy_restore_cleanup; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   ├── reporting/  # Nhóm reporting trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── 001_camera_receipts.sql  # [N] Script PostgreSQL 001_camera_receipts; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   │   └── 002_writer_login.sh  # [N] Script 002_writer_login phục vụ hạ tầng; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   └── README.md  # [T] Tài liệu Sprint 2 — Phân quyền PostgreSQL theo service; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── rabbitmq/  # Nhóm rabbitmq trong hạ tầng/mục cha; theo các tệp con.
│   │   ├── enabled_plugins  # [N] Tệp enabled_plugins thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   └── m1.topology.json  # [N] Metadata/cấu hình/dữ liệu m1.topology thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   ├── redis/  # Nhóm redis trong hạ tầng/mục cha; theo các tệp con.
│   │   └── redis.conf  # [N] Cấu hình redis cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   ├── security/  # Cấu hình/build image và quy tắc kiểm bảo mật.
│   │   ├── images/  # Nhóm images trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── azurite.Dockerfile  # [N] Công thức build image cho images; không tự là container đang chạy.
│   │   │   ├── postgres.Dockerfile  # [N] Công thức build image cho images; không tự là container đang chạy.
│   │   │   ├── rabbitmq.Dockerfile  # [N] Công thức build image cho images; không tự là container đang chạy.
│   │   │   └── redis.Dockerfile  # [N] Công thức build image cho images; không tự là container đang chạy.
│   │   ├── nginx_tls.conf  # [N] Cấu hình nginx_tls cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── pg_hba_tls.conf  # [N] Cấu hình pg_hba_tls cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── rabbitmq_tls.conf  # [N] Cấu hình rabbitmq_tls cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── README.md  # [T] Tài liệu SCRUM-398 — security candidate TEST; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── trivy-secret.yaml  # [N] Cấu hình trivy-secret cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   ├── service-auth/  # Nhóm service-auth trong hạ tầng/mục cha; theo các tệp con.
│   │   ├── clients.example.json  # [N] Metadata/cấu hình/dữ liệu clients.example thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── clients.sprint3.example.json  # [N] Metadata/cấu hình/dữ liệu clients.sprint3.example thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   └── README.md  # [T] Tài liệu Service identity — Sprint 2; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── sprint3/  # Hồ sơ/cấu hình/legacy của Sprint 3; kiểm caller trước khi dùng.
│   │   ├── contracts/  # Nhóm contracts trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── ai-error.schema.json  # [N] Metadata/cấu hình/dữ liệu ai-error.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── ai-openapi-1.2.yaml  # [N] Cấu hình ai-openapi-1.2 cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── ai-request-1.2.schema.json  # [N] Metadata/cấu hình/dữ liệu ai-request-1.2.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── ai-response-1.2.schema.json  # [N] Metadata/cấu hình/dữ liệu ai-response-1.2.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── analysis-events-0.7.schema.json  # [N] Metadata/cấu hình/dữ liệu analysis-events-0.7.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── analysis-job-0.6.schema.json  # [N] Metadata/cấu hình/dữ liệu analysis-job-0.6.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── analysis-openapi-0.7.yaml  # [N] Cấu hình analysis-openapi-0.7 cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── billing-openapi-0.1.yaml  # [N] Cấu hình billing-openapi-0.1 cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── internal-analysis-openapi.yaml  # [N] Cấu hình internal-analysis-openapi cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── internal-resolve-request.schema.json  # [N] Metadata/cấu hình/dữ liệu internal-resolve-request.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── notification-context.schema.json  # [N] Metadata/cấu hình/dữ liệu notification-context.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── notification-openapi.yaml  # [N] Cấu hình notification-openapi cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   └── settlement-resolution.schema.json  # [N] Metadata/cấu hình/dữ liệu settlement-resolution.schema thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── docker/  # Nhóm docker trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── ai-core.Dockerfile  # [N] Công thức build image cho docker; không tự là container đang chạy.
│   │   │   ├── global.json  # [N] Metadata/cấu hình/dữ liệu global thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   └── identity.Dockerfile  # [N] Công thức build image cho docker; không tự là container đang chạy.
│   │   ├── examples/  # Nhóm examples trong hạ tầng/mục cha; theo các tệp con.
│   │   │   ├── ai-request-shape.json  # [N] Metadata/cấu hình/dữ liệu ai-request-shape thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── ai-response-shape.json  # [N] Metadata/cấu hình/dữ liệu ai-response-shape thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── analysis-completed-shape.json  # [N] Metadata/cấu hình/dữ liệu analysis-completed-shape thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── billing-reserve.json  # [N] Metadata/cấu hình/dữ liệu billing-reserve thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── event-completed.json  # [N] Metadata/cấu hình/dữ liệu event-completed thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── event-failed-terminal.json  # [N] Metadata/cấu hình/dữ liệu event-failed-terminal thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── event-requested.json  # [N] Metadata/cấu hình/dữ liệu event-requested thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── job-run.json  # [N] Metadata/cấu hình/dữ liệu job-run thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── notification-context.json  # [N] Metadata/cấu hình/dữ liệu notification-context thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── public-result-shape.json  # [N] Metadata/cấu hình/dữ liệu public-result-shape thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   ├── README.md  # [T] Tài liệu Ví dụ wire shape; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   │   ├── settlement-capture.json  # [N] Metadata/cấu hình/dữ liệu settlement-capture thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   │   └── settlement-stale.json  # [N] Metadata/cấu hình/dữ liệu settlement-stale thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── legacy-contracts/  # Hợp đồng lịch sử, không mặc định là phiên bản hiện hành.
│   │   │   └── contracts/  # Nhóm contracts trong hạ tầng/mục cha; theo các tệp con.
│   │   │       └── analysis-openapi.yaml  # [N] Cấu hình analysis-openapi cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── legacy-source/  # Bản source lịch sử, không thay source hiện hành trong src/.
│   │   │   ├── services/  # Nhóm services trong hạ tầng/mục cha; theo các tệp con.
│   │   │   │   ├── AURA.Analysis.Api/  # Nhóm AURA.Analysis.Api trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   │   └── Outbox/  # Nhóm Outbox trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   │       ├── Adapters/  # Nhóm Adapters trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   │       │   └── NpgsqlOutboxStore.cs  # [N] Adapter truy cập/lưu dữ liệu NpgsqlOutboxStore thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │       ├── Models.cs  # [N] Kiểu dữ liệu/hợp đồng Models thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │       ├── OutboxOptions.cs  # [N] Kiểu cấu hình và kiểm cấu hình OutboxOptions thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │       ├── OutboxPublisher.cs  # [N] Thành phần xử lý nền/message OutboxPublisher thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │       ├── OutboxSql.cs  # [N] Mã C# OutboxSql thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │       └── Ports.cs  # [N] Mã C# Ports thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── AURA.Analysis.Api.Tests/  # Nhóm AURA.Analysis.Api.Tests trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │       ├── Outbox/  # Nhóm Outbox trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │       │   ├── OutboxFakes.cs  # [N] Mã C# OutboxFakes thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │       │   ├── OutboxPublisherTests.cs  # [N] Kiểm thử/fixture cho OutboxPublisherTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │       │   └── OutboxRepair84Tests.cs  # [N] Kiểm thử/fixture cho OutboxRepair84Tests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │       ├── AURA.Analysis.Api.Tests.csproj  # [N] Project .NET AURA.Analysis.Api.Tests: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   │       └── xunit.runner.json  # [N] Metadata/cấu hình/dữ liệu xunit.runner thuộc Analysis: ảnh/kết quả/review; không mặc định là output runtime mới nhất.
│   │   │   ├── OutboxContractValidator.cs  # [N] Kiểu dữ liệu/hợp đồng OutboxContractValidator thuộc hạ tầng; theo caller và DI để xác định đường chạy.
│   │   │   └── OutboxMessageMapper.cs  # [N] Mã C# OutboxMessageMapper thuộc hạ tầng; theo caller và DI để xác định đường chạy.
│   │   ├── .env.example  # [N] Tệp .env thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── appsettings.publisher.example.json  # [N] Cấu hình mặc định/theo môi trường cho hạ tầng; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   ├── common.reference.yaml  # [N] Cấu hình common.reference cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── compose.auth-ai.example.yaml  # [N] Cấu hình compose.auth-ai.example cho hạ tầng; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── CONTRACT_SPRINT3.md  # [T] Tài liệu Chốt contract và cấu hình Sprint 3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── handoff.json  # [N] Metadata/cấu hình/dữ liệu handoff thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── rabbitmq.topology.reference.json  # [N] Metadata/cấu hình/dữ liệu rabbitmq.topology.reference thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   │   ├── README.md  # [T] Tài liệu Cấu hình bàn giao Sprint 3; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   └── source-validation.json  # [N] Metadata/cấu hình/dữ liệu source-validation thuộc hạ tầng; không mặc định là output runtime mới nhất.
│   └── storage/  # Nhóm storage trong hạ tầng/mục cha; theo các tệp con.
│       ├── README.md  # [T] Tài liệu Private storage local — Sprint 2 / SCRUM-300; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│       ├── storage.docker.env.example  # [N] Tệp storage.docker.env thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│       └── storage.host.env.example  # [N] Tệp storage.host.env thuộc hạ tầng; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
├── scripts/  # Công cụ tự động hóa thao tác/kiểm tra; chỉ chạy đúng môi trường.
│   ├── backup/  # Backup, restore, lập lịch và đối soát phục hồi.
│   │   ├── Backup-AuraDatabase.ps1  # [N] Script Backup-AuraDatabase phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Backup.Common.ps1  # [N] Script Backup.Common phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Install-AuraDailyBackup.ps1  # [V] Tạo tác vụ backup hằng ngày bằng Windows Task Scheduler.
│   │   ├── Invoke-AuraScheduledBackup.ps1  # [N] Script Invoke-AuraScheduledBackup phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Reconcile-PrivacyTombstones.ps1  # [N] Script Reconcile-PrivacyTombstones phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Restore-AuraDatabase.ps1  # [N] Script Restore-AuraDatabase phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-AuraDailyBackup.Checks.ps1  # [N] Script Test-AuraDailyBackup.Checks phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-BackupRecovery.ps1  # [N] Script Test-BackupRecovery phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-PrivacyRestoreReconcile.Checks.ps1  # [N] Script Test-PrivacyRestoreReconcile.Checks phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   └── Test-PrivacyRestoreReconcile.ps1  # [N] Script Test-PrivacyRestoreReconcile phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   ├── dev/  # Fixture/demo và kiểm thử local; đọc tham số trước khi chạy.
│   │   ├── capacity_budget.py  # [N] Module/công cụ Python capacity_budget thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Check-SyncDatabase.ps1  # [N] Script Check-SyncDatabase phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Clear-NiFiQueues.ps1  # [N] Script Clear-NiFiQueues phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Grant-AuditScopes.py  # [N] Module/công cụ Python Grant-AuditScopes thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Grant-NotificationBillingScope.py  # [N] Module/công cụ Python Grant-NotificationBillingScope thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Initialize-AuraDevDatabase.ps1  # [N] Script Initialize-AuraDevDatabase phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Initialize-M1RabbitTopology.ps1  # [N] Script Initialize-M1RabbitTopology phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Invoke-W7M604Regression.ps1  # [N] Script Invoke-W7M604Regression phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Invoke-W8M603DemoReplay.ps1  # [N] Script Invoke-W8M603DemoReplay phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Load-AuraAnalysisCredential.ps1  # [N] Script Load-AuraAnalysisCredential phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── reader_capacity.py  # [N] Module/công cụ Python reader_capacity thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Register-AuraProfileServiceClient.py  # [N] Module/công cụ Python Register-AuraProfileServiceClient thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Repair-AuraLegacyProfile.ps1  # [N] Script Repair-AuraLegacyProfile phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── seed_reader_capacity.sql  # [N] Script PostgreSQL seed_reader_capacity; đọc thứ tự initializer và môi trường trước khi chạy.
│   │   ├── Send-WebImageToNiFi.ps1  # [N] Script Send-WebImageToNiFi phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Set-AuraDevEnvironment.ps1  # [N] Script Set-AuraDevEnvironment phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── smoke_candidate.py  # [N] Module/công cụ Python smoke_candidate thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Start-AuraDemo.ps1  # [N] Script Start-AuraDemo phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Stop-AuraDemo.ps1  # [N] Script Stop-AuraDemo phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── test_audit_registry.py  # [N] Kiểm thử/fixture cho test_audit_registry trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_camera_flow.py  # [N] Kiểm thử/fixture cho test_camera_flow trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_camera_simulator.py  # [N] Kiểm thử/fixture cho test_camera_simulator trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_capacity_budget.py  # [N] Kiểm thử/fixture cho test_capacity_budget trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_dependency_recovery_controls.py  # [N] Kiểm thử/fixture cho test_dependency_recovery_controls trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_dependency_recovery.py  # [N] Kiểm thử/fixture cho test_dependency_recovery trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_m1_harnesses.py  # [N] Kiểm thử/fixture cho test_m1_harnesses trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_monitoring_settings.py  # [N] Kiểm thử/fixture cho test_monitoring_settings trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_nfr_samples.py  # [N] Kiểm thử/fixture cho test_nfr_samples trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_nifi_persistence.py  # [N] Kiểm thử/fixture cho test_nifi_persistence trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_profile_client_registration.py  # [N] Kiểm thử/fixture cho test_profile_client_registration trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_reader_capacity_controls.py  # [N] Kiểm thử/fixture cho test_reader_capacity_controls trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_real_batch.py  # [N] Kiểm thử/fixture cho test_real_batch trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_transport_tls.py  # [N] Kiểm thử/fixture cho test_transport_tls trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Test-AuraAnalysisBatches.py  # [N] Module/công cụ Python Test-AuraAnalysisBatches thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Test-AuraAnalysisDecoder.Linux.sh  # [N] Script Test-AuraAnalysisDecoder.Linux phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-AuraAnalysisJournal.py  # [N] Module/công cụ Python Test-AuraAnalysisJournal thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Test-AuraAnalysisPersistence.py  # [N] Module/công cụ Python Test-AuraAnalysisPersistence thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Test-AuraAnalysisStorage.py  # [N] Module/công cụ Python Test-AuraAnalysisStorage thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── Test-AuraDevEnvironment.ps1  # [N] Script Test-AuraDevEnvironment phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-AuraRealAiSmoke.Checks.ps1  # [N] Script Test-AuraRealAiSmoke.Checks phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-AuraRealAiSmoke.ps1  # [N] Script Test-AuraRealAiSmoke phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-BatchInfrastructureStress.ps1  # [N] Script Test-BatchInfrastructureStress phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-BillingReservationSchema.ps1  # [N] Script Test-BillingReservationSchema phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-BillingSettlementInboxSchema.ps1  # [N] Script Test-BillingSettlementInboxSchema phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-BrokerFailureAndRecovery.ps1  # [N] Script Test-BrokerFailureAndRecovery phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-M1IsolatedAcceptance.ps1  # [N] Script Test-M1IsolatedAcceptance phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-RabbitMqScaling.ps1  # [N] Script Test-RabbitMqScaling phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-RedisRuntime.ps1  # [N] Script Test-RedisRuntime phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-Sprint4-Task5-NiFi-Ingestion.ps1  # [N] Script Test-Sprint4-Task5-NiFi-Ingestion phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-Sprint5-Task2-NiFi-Ingestion.ps1  # [N] Script Test-Sprint5-Task2-NiFi-Ingestion phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-W8M603DemoReplay.Checks.ps1  # [N] Script Test-W8M603DemoReplay.Checks phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── transport_tls.py  # [N] Module/công cụ Python transport_tls thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   └── validate_monitoring.py  # [N] Công cụ đánh giá/kiểm tra validate_monitoring thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── docs/  # Sinh/render sơ đồ và tài liệu.
│   │   ├── render_aura_diagrams.py  # [N] Module/công cụ Python render_aura_diagrams thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   └── render_nifi_flow.py  # [N] Module/công cụ Python render_nifi_flow thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── release/  # Đóng gói, xác minh điều kiện release và kiểm triển khai.
│   │   ├── create_candidate_manifest.py  # [N] Module/công cụ Python create_candidate_manifest thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── install_candidate.py  # [N] Module/công cụ Python install_candidate thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── release_candidate.py  # [V] Đóng gói/xác minh candidate và manifest source/contract/image/model.
│   │   ├── rollback_candidate.py  # [N] Module/công cụ Python rollback_candidate thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── security_gate.py  # [V] Quét source/image bằng Trivy và tổng hợp điều kiện gate theo cấu hình.
│   │   ├── sprint7-entry-gate.json  # [N] Metadata/cấu hình/dữ liệu sprint7-entry-gate thuộc công cụ tự động hóa; không mặc định là output runtime mới nhất.
│   │   ├── test_install_candidate.py  # [N] Kiểm thử/fixture cho test_install_candidate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_release_candidate.py  # [N] Kiểm thử/fixture cho test_release_candidate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_rollback_candidate.py  # [N] Kiểm thử/fixture cho test_rollback_candidate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_security_gate.py  # [N] Kiểm thử/fixture cho test_security_gate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_smoke_candidate.py  # [N] Kiểm thử/fixture cho test_smoke_candidate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_sprint7_entry_gate.py  # [N] Kiểm thử/fixture cho test_sprint7_entry_gate trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── test_w8_m6_01_report.py  # [N] Kiểm thử/fixture cho test_w8_m6_01_report trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Test-AuraAtRestEncryption.Checks.ps1  # [N] Script Test-AuraAtRestEncryption.Checks phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   │   ├── Test-AuraAtRestEncryption.ps1  # [V] Thu trạng thái mã hóa ổ đã khai báo để kiểm gate at rest; không xuất recovery key.
│   │   ├── verify_sprint7_entry_gate.py  # [N] Công cụ đánh giá/kiểm tra verify_sprint7_entry_gate thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   └── verify_w8_m6_01_report.py  # [N] Công cụ đánh giá/kiểm tra verify_w8_m6_01_report thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── sprint3/  # Nhóm sprint3 trong công cụ tự động hóa/mục cha; theo các tệp con.
│   │   └── validate_handoff.py  # [N] Công cụ đánh giá/kiểm tra validate_handoff thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── storage/  # Nhóm storage trong công cụ tự động hóa/mục cha; theo các tệp con.
│   │   ├── initialize_local_storage.py  # [N] Module/công cụ Python initialize_local_storage thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   └── verify_local_storage.py  # [N] Công cụ đánh giá/kiểm tra verify_local_storage thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── test_contract_regressions.py  # [N] Kiểm thử/fixture cho test_contract_regressions trong công cụ tự động hóa; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── validate_adr005_contracts.py  # [N] Công cụ đánh giá/kiểm tra validate_adr005_contracts thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── validate_analysis_contract.py  # [N] Công cụ đánh giá/kiểm tra validate_analysis_contract thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── validate_analysis_responses.cjs  # [N] Module mã validate_analysis_responses thuộc công cụ tự động hóa; kiểm import/điều kiện bật trước khi coi là runtime.
│   ├── validate_billing_responses.cjs  # [N] Module mã validate_billing_responses thuộc công cụ tự động hóa; kiểm import/điều kiện bật trước khi coi là runtime.
│   ├── validate_cds_contract.py  # [N] Công cụ đánh giá/kiểm tra validate_cds_contract thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── validate_openapi.py  # [N] Công cụ đánh giá/kiểm tra validate_openapi thuộc công cụ tự động hóa; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   ├── verify_m6_test_suite.ps1  # [N] Script verify_m6_test_suite phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
│   └── verify_profile_api.ps1  # [N] Script verify_profile_api phục vụ công cụ tự động hóa; có thể thay trạng thái môi trường, đọc tham số trước khi chạy.
├── src/  # Mã ứng dụng web, backend, AI, worker và thư viện chung.
│   ├── ai-core/  # Dịch vụ suy luận Python và công cụ nghiên cứu AI.
│   │   ├── app/  # Mã ứng dụng FastAPI.
│   │   │   ├── auth/  # Xác minh service JWT/khóa công khai theo cấu hình.
│   │   │   │   ├── __init__.py  # [N] Đánh dấu/khởi tạo package Python, tùy nội dung có thể export tên dùng chung.
│   │   │   │   └── service_jwt.py  # [N] Xác thực dịch vụ service_jwt thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── schemas/  # Pydantic request/response và kiểu dữ liệu API.
│   │   │   │   ├── __init__.py  # [N] Đánh dấu/khởi tạo package Python, tùy nội dung có thể export tên dùng chung.
│   │   │   │   ├── analysis.py  # [N] Schema Pydantic/dữ liệu API analysis thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   ├── common.py  # [N] Schema Pydantic/dữ liệu API common thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   └── health.py  # [N] Schema Pydantic/dữ liệu API health thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── services/  # Thuật toán/suy luận, xử lý ảnh và quản lý runtime AI.
│   │   │   │   ├── third_party/  # Nhóm third_party trong AI Core/mục cha; theo các tệp con.
│   │   │   │   │   ├── pvbm/  # Nhóm pvbm trong AI Core/mục cha; theo các tệp con.
│   │   │   │   │   │   └── LICENSE  # [N] Điều khoản giấy phép/ghi công cho thành phần liên quan; cần đọc trước khi phân phối.
│   │   │   │   │   ├── rrwnet/  # Nhóm rrwnet trong AI Core/mục cha; theo các tệp con.
│   │   │   │   │   │   ├── LICENSE  # [N] Điều khoản giấy phép/ghi công cho thành phần liên quan; cần đọc trước khi phân phối.
│   │   │   │   │   │   └── model.py  # [V] Kiến trúc mạng RRWNet bên thứ ba; trọng số là artifact riêng.
│   │   │   │   │   └── NOTICE  # [N] Điều khoản giấy phép/ghi công cho thành phần liên quan; cần đọc trước khi phân phối.
│   │   │   │   ├── __init__.py  # [N] Đánh dấu/khởi tạo package Python, tùy nội dung có thể export tên dùng chung.
│   │   │   │   ├── avr_geometry.py  # [V] Các phép hình học và cấu trúc hỗ trợ đo mạch.
│   │   │   │   ├── avr_model.py  # [V] Nạp/kiểm descriptor và artifact của pipeline AVR.
│   │   │   │   ├── avr_optic_disc.py  # [V] Chạy mô hình định vị đĩa thị bằng ONNX Runtime.
│   │   │   │   ├── avr_rrwnet.py  # [V] Xác minh/nạp RRWNet RITE và suy luận xác suất/mask A/V.
│   │   │   │   ├── avr_service.py  # [V] Đo/tổng hợp CRAE, CRVE, AVR và xử lý không đủ điều kiện đo.
│   │   │   │   ├── dr_aptos_service.py  # [V] Suy luận ResNet34 A/DR và tạo Grad-CAM với preprocessing phù hợp.
│   │   │   │   ├── dr_screening_service.py  # [N] Thuật toán/dịch vụ Python dr_screening_service thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   ├── frangi_service.py  # [V] Kiểm ảnh/chất lượng và xử lý mạch bằng thuật toán Frangi.
│   │   │   │   ├── image_preprocessor.py  # [N] Thuật toán/dịch vụ Python image_preprocessor thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   ├── integrated_inference.py  # [V] Nối Frangi, AVR và ResNet34 A, kiểm artifact và tạo response tích hợp.
│   │   │   │   ├── preprocessing.py  # [N] Thuật toán/dịch vụ Python preprocessing thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   ├── runtime_registry.py  # [V] Metadata/đăng ký và quản lý cấu hình runtime AI.
│   │   │   │   ├── tortuosity.py  # [N] Thuật toán/dịch vụ Python tortuosity thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   │   └── vision_runtime.py  # [N] Thuật toán/dịch vụ Python vision_runtime thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── __init__.py  # [N] Đánh dấu/khởi tạo package Python, tùy nội dung có thể export tên dùng chung.
│   │   │   ├── inference_admission.py  # [N] Module/công cụ Python inference_admission thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── main.py  # [V] FastAPI endpoints và điều phối AI, xác thực và kiểm soát runtime.
│   │   │   └── systemic_findings.py  # [N] Module/công cụ Python systemic_findings thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── config/  # Nhóm config trong AI Core/mục cha; theo các tệp con.
│   │   │   ├── ai-frangi-hrf.yaml  # [N] Cấu hình ai-frangi-hrf cho AI Core; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── ai-frangi-v1.3.yaml  # [N] Cấu hình ai-frangi-v1.3 cho AI Core; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── ai-frangi.yaml  # [N] Cấu hình ai-frangi cho AI Core; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   │   ├── artifact-manifests.json  # [N] Metadata/cấu hình/dữ liệu artifact-manifests thuộc AI Core; không mặc định là output runtime mới nhất.
│   │   │   ├── dr_screening_weights.json  # [N] Metadata/cấu hình/dữ liệu dr_screening_weights thuộc AI Core; không mặc định là output runtime mới nhất.
│   │   │   └── segmentation-training-smoke.yaml  # [N] Cấu hình segmentation-training-smoke cho AI Core; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── scripts/  # Chuẩn bị dữ liệu, train, evaluate và kiểm artifact; không mặc định chạy trong request.
│   │   │   ├── accept_avr_container.py  # [N] Module/công cụ Python accept_avr_container thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── accept_m4_container.py  # [N] Module/công cụ Python accept_m4_container thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── avr_mask_reference.py  # [N] Module/công cụ Python avr_mask_reference thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── baseline_benchmark.py  # [N] Công cụ đánh giá/kiểm tra baseline_benchmark thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_avrdb.py  # [N] Công cụ đánh giá/kiểm tra benchmark_avrdb thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_chase_frangi.py  # [N] Công cụ đánh giá/kiểm tra benchmark_chase_frangi thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_expert_references.py  # [N] Công cụ đánh giá/kiểm tra benchmark_expert_references thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_frangi_runtime_api.py  # [N] Công cụ đánh giá/kiểm tra benchmark_frangi_runtime_api thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_hrf_frangi.py  # [N] Công cụ đánh giá/kiểm tra benchmark_hrf_frangi thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_inspire_avr.py  # [N] Công cụ đánh giá/kiểm tra benchmark_inspire_avr thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── benchmark_w7_latency_ram.py  # [N] Công cụ đánh giá/kiểm tra benchmark_w7_latency_ram thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── calibrate_avr_vessel_threshold.py  # [N] Module/công cụ Python calibrate_avr_vessel_threshold thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── evaluate_frangi_test.py  # [N] Công cụ đánh giá/kiểm tra evaluate_frangi_test thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── evaluate_v2_protocol.py  # [N] Công cụ đánh giá/kiểm tra evaluate_v2_protocol thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── fetch_avr_rrwnet.py  # [N] Module/công cụ Python fetch_avr_rrwnet thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── manage_w8_artifact_registry.py  # [N] Module/công cụ Python manage_w8_artifact_registry thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── package_ret_amrita_kaggle.py  # [N] Công cụ chuẩn bị/đóng gói package_ret_amrita_kaggle thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── prepare_avrdb.py  # [N] Công cụ chuẩn bị/đóng gói prepare_avrdb thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── prepare_chase_db1.py  # [N] Công cụ chuẩn bị/đóng gói prepare_chase_db1 thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── prepare_hrf.py  # [N] Công cụ chuẩn bị/đóng gói prepare_hrf thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── prepare_inspire_avr.py  # [N] Công cụ chuẩn bị/đóng gói prepare_inspire_avr thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── prepare_systemic_findings.py  # [N] Công cụ chuẩn bị/đóng gói prepare_systemic_findings thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── run_training_smoke.py  # [N] Công cụ huấn luyện run_training_smoke thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── simulate_camera_nifi.py  # [N] Module/công cụ Python simulate_camera_nifi thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── smoke_w6_m4_e2e_runtime.py  # [N] Module/công cụ Python smoke_w6_m4_e2e_runtime thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── stress_test_ai_core.py  # [N] Module/công cụ Python stress_test_ai_core thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── sync_openapi_contracts.py  # [N] Module/công cụ Python sync_openapi_contracts thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── train_dr_screening.py  # [N] Công cụ huấn luyện train_dr_screening thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── train_ret_amrita_kaggle.py  # [N] Công cụ huấn luyện train_ret_amrita_kaggle thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── train_systemic_findings.py  # [N] Công cụ huấn luyện train_systemic_findings thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── verify_iowa_gate.py  # [N] Công cụ đánh giá/kiểm tra verify_iowa_gate thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── verify_model_card_v2_registry.py  # [N] Công cụ đánh giá/kiểm tra verify_model_card_v2_registry thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   ├── verify_w8_defense_script.py  # [N] Công cụ đánh giá/kiểm tra verify_w8_defense_script thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   │   └── verify_w8_v2_acceptance.py  # [N] Công cụ đánh giá/kiểm tra verify_w8_v2_acceptance thuộc AI Core; kiểm tham số/entrypoint và dữ liệu cần dùng.
│   │   ├── tests/  # pytest cho logic/API/auth/pipeline AI, theo fixture mỗi test.
│   │   │   ├── conftest.py  # [N] Kiểm thử/fixture cho conftest trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_adr005_runtime_safety.py  # [N] Kiểm thử/fixture cho test_adr005_runtime_safety trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_avr_caliper_geometry.py  # [N] Kiểm thử/fixture cho test_avr_caliper_geometry trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_avr_inspire.py  # [N] Kiểm thử/fixture cho test_avr_inspire trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_avr_validation_calibration.py  # [N] Kiểm thử/fixture cho test_avr_validation_calibration trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_avrdb_runtime.py  # [N] Kiểm thử/fixture cho test_avrdb_runtime trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_chase_frangi_benchmark.py  # [N] Kiểm thử/fixture cho test_chase_frangi_benchmark trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_container_recipe.py  # [N] Kiểm thử/fixture cho test_container_recipe trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_current_artifact_handoff.py  # [N] Kiểm thử/fixture cho test_current_artifact_handoff trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_dataset_manifests.py  # [N] Kiểm thử/fixture cho test_dataset_manifests trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_dr_aptos_candidate.py  # [N] Kiểm thử/fixture cho test_dr_aptos_candidate trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_dr_screening_gradcam.py  # [N] Kiểm thử/fixture cho test_dr_screening_gradcam trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_frangi_sprint3.py  # [N] Kiểm thử/fixture cho test_frangi_sprint3 trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_frangi_sprint4.py  # [N] Kiểm thử/fixture cho test_frangi_sprint4 trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_gradcam.py  # [N] Kiểm thử/fixture cho test_gradcam trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_hrf_frangi_clahe.py  # [N] Kiểm thử/fixture cho test_hrf_frangi_clahe trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_inference_admission.py  # [N] Kiểm thử/fixture cho test_inference_admission trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_inference_reuse.py  # [N] Kiểm thử/fixture cho test_inference_reuse trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_integrated_inference.py  # [N] Kiểm thử/fixture cho test_integrated_inference trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_iowa_gate.py  # [N] Kiểm thử/fixture cho test_iowa_gate trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_m4_repairs.py  # [N] Kiểm thử/fixture cho test_m4_repairs trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_mixed_profile_admission.py  # [N] Kiểm thử/fixture cho test_mixed_profile_admission trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_platform.py  # [N] Kiểm thử/fixture cho test_platform trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_preprocessing_configuration.py  # [N] Kiểm thử/fixture cho test_preprocessing_configuration trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_preprocessing.py  # [N] Kiểm thử/fixture cho test_preprocessing trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_research_http_metrics.py  # [N] Kiểm thử/fixture cho test_research_http_metrics trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_resnet34_a_rollout.py  # [N] Kiểm thử/fixture cho test_resnet34_a_rollout trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_ret_amrita_kaggle.py  # [N] Kiểm thử/fixture cho test_ret_amrita_kaggle trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_retired_models.py  # [N] Kiểm thử/fixture cho test_retired_models trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_runtime_registry_concurrency.py  # [N] Kiểm thử/fixture cho test_runtime_registry_concurrency trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_s373_acceptance.py  # [N] Kiểm thử/fixture cho test_s373_acceptance trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_s373_measurement.py  # [N] Kiểm thử/fixture cho test_s373_measurement trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_schemas.py  # [N] Kiểm thử/fixture cho test_schemas trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_systemic_findings.py  # [N] Kiểm thử/fixture cho test_systemic_findings trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_w6_m4_sprint6.py  # [N] Kiểm thử/fixture cho test_w6_m4_sprint6 trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── test_w7_m4_sprint7.py  # [N] Kiểm thử/fixture cho test_w7_m4_sprint7 trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   └── test_w8_m4_sprint8.py  # [N] Kiểm thử/fixture cho test_w8_m4_sprint8 trong AI Core; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── .dockerignore  # [N] Tệp thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── .python-version  # [N] Tệp thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── Dockerfile  # [N] Công thức build image cho ai-core; không tự là container đang chạy.
│   │   ├── pytest.ini  # [N] Cấu hình pytest cho AI Core; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│   │   ├── README.md  # [T] Tài liệu AURA AI Core Service (Module M4); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   │   ├── requirements-avr.txt  # [N] Tệp requirements-avr thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements-baseline.txt  # [N] Tệp requirements-baseline thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements-cnn.txt  # [N] Tệp requirements-cnn thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements-data.txt  # [N] Tệp requirements-data thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements-dev.txt  # [N] Tệp requirements-dev thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements-systemic.txt  # [N] Tệp requirements-systemic thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   │   ├── requirements.lock  # [V] Ràng buộc phiên bản dependency của môi trường AI core.
│   │   └── requirements.txt  # [N] Tệp requirements thuộc AI Core; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│   ├── common/  # Các thành phần dùng chung cho dịch vụ .NET.
│   │   ├── AURA.Common.Audit/  # Nhóm AURA.Common.Audit trong src/mục cha; theo các tệp con.
│   │   │   ├── AdminDecisionStore.cs  # [N] Adapter truy cập/lưu dữ liệu AdminDecisionStore thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditEvent.cs  # [N] Mã C# AuditEvent thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditHttpTransport.cs  # [N] Mã C# AuditHttpTransport thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditProjection.cs  # [N] Mã C# AuditProjection thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditPublisher.cs  # [N] Thành phần xử lý nền/message AuditPublisher thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditRead.cs  # [N] Mã C# AuditRead thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditRegistration.cs  # [N] Mã C# AuditRegistration thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditStore.cs  # [N] Adapter truy cập/lưu dữ liệu AuditStore thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   ├── AuditView.cs  # [N] Mã C# AuditView thuộc src; theo caller và DI để xác định đường chạy.
│   │   │   └── AURA.Common.Audit.csproj  # [N] Project .NET AURA.Common.Audit: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── AURA.Common.Cache/  # Nhóm AURA.Common.Cache trong src/mục cha; theo các tệp con.
│   │       ├── AURA.Common.Cache.csproj  # [N] Project .NET AURA.Common.Cache: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │       ├── AuraCacheNamespaces.cs  # [N] Mã C# AuraCacheNamespaces thuộc src; theo caller và DI để xác định đường chạy.
│   │       ├── AuraRedisCacheService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AuraRedisCacheService thuộc src; theo caller và DI để xác định đường chạy.
│   │       └── BatchRedisProgressService.cs  # [V] Cache tiến độ batch trên Redis; không thay kết quả bền vững trong DB.
│   ├── gateway/  # Cửa vào HTTP và reverse proxy YARP.
│   │   └── AURA.ApiGateway/  # Nhóm AURA.ApiGateway trong src/mục cha; theo các tệp con.
│   │       ├── Properties/  # Nhóm Properties trong src/mục cha; theo các tệp con.
│   │       │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │       ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho src; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │       ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho src; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │       ├── AURA.ApiGateway.csproj  # [N] Project .NET AURA.ApiGateway: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │       ├── AuraPrometheusMetrics.cs  # [N] Mã C# AuraPrometheusMetrics thuộc src; theo caller và DI để xác định đường chạy.
│   │       ├── Dockerfile  # [N] Công thức build image cho AURA.ApiGateway; không tự là container đang chạy.
│   │       ├── GatewayFirebaseAuthMiddleware.cs  # [N] Mã C# GatewayFirebaseAuthMiddleware thuộc src; theo caller và DI để xác định đường chạy.
│   │       └── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc src; theo caller và DI để xác định đường chạy.
│   ├── services/  # Các miền nghiệp vụ .NET và Analysis Worker.
│   │   ├── AURA.Analysis.Api/  # Tiếp nhận ảnh, kết quả, bác sĩ review, báo cáo và outbox.
│   │   │   ├── Alerts/  # Nhóm Alerts trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── AlertModels.cs  # [N] Kiểu dữ liệu/hợp đồng AlertModels thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AlertService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AlertService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── PostgresAlertRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresAlertRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Analytics/  # Nhóm Analytics trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── AnalyticsAccessClient.cs  # [N] Client/provider cho phụ thuộc AnalyticsAccessClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalyticsBillingClient.cs  # [N] Client/provider cho phụ thuộc AnalyticsBillingClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalyticsModels.cs  # [N] Kiểu dữ liệu/hợp đồng AnalyticsModels thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalyticsRepository.cs  # [N] Adapter truy cập/lưu dữ liệu AnalyticsRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── AnalyticsService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AnalyticsService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Auth/  # Nhóm Auth trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── AnalysisUserIdentityResolver.cs  # [N] Mã C# AnalysisUserIdentityResolver thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── ServiceAuthValidator.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceAuthValidator thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Campaign/  # Nhóm Campaign trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── CampaignCsvWriter.cs  # [N] Mã C# CampaignCsvWriter thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CampaignModels.cs  # [N] Kiểu dữ liệu/hợp đồng CampaignModels thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CampaignRepository.cs  # [N] Adapter truy cập/lưu dữ liệu CampaignRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── ICampaignRepository.cs  # [N] Adapter truy cập/lưu dữ liệu ICampaignRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Exports/  # Nhóm Exports trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── ExportModels.cs  # [N] Kiểu dữ liệu/hợp đồng ExportModels thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ExportService.cs  # [N] Dịch vụ xử lý/điều phối chức năng ExportService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresExportRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresExportRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── ResearchExportWriter.cs  # [N] Mã C# ResearchExportWriter thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Feedback/  # Nhóm Feedback trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── FeedbackModels.cs  # [N] Kiểu dữ liệu/hợp đồng FeedbackModels thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── FeedbackService.cs  # [N] Dịch vụ xử lý/điều phối chức năng FeedbackService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── PostgresFeedbackRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresFeedbackRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Http/  # Endpoint và lắp ghép runtime cho Analysis.
│   │   │   │   ├── AlertEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP AlertEndpoints thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalysisEndpoints.cs  # [V] Endpoint upload/session/finalize/query/review và nối tới service.
│   │   │   │   ├── AnalysisReadiness.cs  # [N] Mã C# AnalysisReadiness thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalysisRuntime.cs  # [V] Đăng ký DI và cấu hình các thành phần Analysis runtime.
│   │   │   │   ├── AnalyticsEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP AnalyticsEndpoints thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CampaignEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP CampaignEndpoints thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ExportEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP ExportEndpoints thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── FeedbackEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP FeedbackEndpoints thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Outbox/  # Phát sự kiện bền vững từ DB tới broker.
│   │   │   │   ├── Adapters/  # Nhóm Adapters trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   │   ├── NpgsqlOutboxStore.cs  # [N] Adapter truy cập/lưu dữ liệu NpgsqlOutboxStore thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │   ├── OutboxPublisherService.cs  # [N] Dịch vụ xử lý/điều phối chức năng OutboxPublisherService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │   ├── OutboxServiceCollectionExtensions.cs  # [N] Dịch vụ xử lý/điều phối chức năng OutboxServiceCollectionExtensions thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   │   └── RabbitMqBrokerPublisher.cs  # [N] Thành phần xử lý nền/message RabbitMqBrokerPublisher thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── Models.cs  # [N] Kiểu dữ liệu/hợp đồng Models thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OutboxContractValidator.cs  # [N] Kiểu dữ liệu/hợp đồng OutboxContractValidator thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OutboxMessageMapper.cs  # [N] Mã C# OutboxMessageMapper thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OutboxOptions.cs  # [N] Kiểu cấu hình và kiểm cấu hình OutboxOptions thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OutboxPublisher.cs  # [V] Điều phối publish sự kiện outbox với chính sách retry/ghi nhận.
│   │   │   │   ├── OutboxSql.cs  # [N] Mã C# OutboxSql thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── Ports.cs  # [N] Mã C# Ports thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Privacy/  # Nhóm Privacy trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   └── AnalysisPrivacyService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AnalysisPrivacyService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Properties/  # Nhóm Properties trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │   │   ├── Upload/  # Nghiệp vụ upload/result/review/report và adapter liên quan.
│   │   │   │   ├── AiConfigCommandJournal.cs  # [N] Mã C# AiConfigCommandJournal thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AiConfigService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AiConfigService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalysisQueryService.cs  # [N] Dịch vụ xử lý/điều phối chức năng AnalysisQueryService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalysisReportService.cs  # [V] Tạo/lấy báo cáo, snapshot và quyền truy cập theo luồng dịch vụ.
│   │   │   │   ├── AnalysisResultMapper.cs  # [N] Mã C# AnalysisResultMapper thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AnalysisServiceClients.cs  # [N] Dịch vụ xử lý/điều phối chức năng AnalysisServiceClients thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── AzureBlobPrivateFileStorage.cs  # [V] Adapter lưu/đọc private file qua Azure Blob SDK/Azurite.
│   │   │   │   ├── BatchStatusService.cs  # [N] Dịch vụ xử lý/điều phối chức năng BatchStatusService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── BillingReservationsClient.cs  # [N] Client/provider cho phụ thuộc BillingReservationsClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CameraDelegationClient.cs  # [N] Client/provider cho phụ thuộc CameraDelegationClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ClinicalDecisionSupport.cs  # [V] Tạo gợi ý theo bằng chứng/phạm vi hỗ trợ, không suy bệnh từ dữ liệu thiếu.
│   │   │   │   ├── DoctorReviewService.cs  # [V] Xử lý quyết định bác sĩ với quyền và phiên bản dữ liệu.
│   │   │   │   ├── DurableUploadService.cs  # [V] Điều phối upload bền vững với journal/recovery và các phụ thuộc.
│   │   │   │   ├── FileAccessService.cs  # [V] Phối hợp quyền và truy cập tệp theo tài nguyên/ngữ cảnh.
│   │   │   │   ├── ImageInspector.cs  # [N] Mã C# ImageInspector thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── InternalResolversService.cs  # [N] Dịch vụ xử lý/điều phối chức năng InternalResolversService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── IPrivateStorageReadiness.cs  # [N] Mã C# IPrivateStorageReadiness thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ItemUploadService.cs  # [V] Tiếp nhận item upload theo trạng thái và hợp đồng đã thiết kế.
│   │   │   │   ├── LocalPrivateFileStorage.cs  # [N] Mã C# LocalPrivateFileStorage thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── MedicalReportPdfRenderer.cs  # [V] Render PDF bằng QuestPDF, SkiaSharp và QRCoder.
│   │   │   │   ├── PatientHistoryService.cs  # [N] Dịch vụ xử lý/điều phối chức năng PatientHistoryService thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── Ports.cs  # [V] Interface/record cho quyền bệnh nhân, credit, storage và persistence.
│   │   │   │   ├── PostgresAnalysisQueryRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresAnalysisQueryRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresBatchStatusRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresBatchStatusRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresDoctorReviewRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresDoctorReviewRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresFileAccessRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresFileAccessRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresUploadRecoveryRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresUploadRecoveryRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresUploadRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresUploadRepository thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ProfileAccessClient.cs  # [N] Client/provider cho phụ thuộc ProfileAccessClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ProfileClinicAccessClient.cs  # [N] Client/provider cho phụ thuộc ProfileClinicAccessClient thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ReportSnapshotDigest.cs  # [N] Mã C# ReportSnapshotDigest thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── RequestFingerprint.cs  # [N] Mã C# RequestFingerprint thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ServiceTokenProvider.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceTokenProvider thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── UploadFailure.cs  # [N] Mã C# UploadFailure thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── UploadOptions.cs  # [N] Kiểu cấu hình và kiểm cấu hình UploadOptions thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── UploadPlanningService.cs  # [V] Lập kế hoạch tiếp nhận lô/item upload trước các bước tiếp theo.
│   │   │   │   ├── UploadRecovery.cs  # [N] Mã C# UploadRecovery thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── UploadRecoveryReconciler.cs  # [N] Mã C# UploadRecoveryReconciler thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   └── UploadService.cs  # [V] Điều phối tiếp nhận upload và bù trừ theo các caller tương ứng.
│   │   │   ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho Analysis: ảnh/kết quả/review; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Analysis: ảnh/kết quả/review; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.Outbox.example.json  # [N] Cấu hình mặc định/theo môi trường cho Analysis: ảnh/kết quả/review; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── AURA.Analysis.Api.csproj  # [N] Project .NET AURA.Analysis.Api: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── AuraPrometheusMetrics.cs  # [N] Mã C# AuraPrometheusMetrics thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── Dockerfile  # [N] Công thức build image cho AURA.Analysis.Api; không tự là container đang chạy.
│   │   │   └── Program.cs  # [V] Lắp host Analysis, đăng ký runtime/outbox, middleware và endpoint.
│   │   ├── AURA.Analysis.Api.Tests/  # Nhóm AURA.Analysis.Api.Tests trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   ├── Fixtures/  # Nhóm Fixtures trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   └── scrum386-golden.json  # [N] Metadata/cấu hình/dữ liệu scrum386-golden thuộc Analysis: ảnh/kết quả/review; không mặc định là output runtime mới nhất.
│   │   │   ├── Outbox/  # Nhóm Outbox trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   │   │   ├── OutboxFakes.cs  # [N] Mã C# OutboxFakes thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OutboxPublisherTests.cs  # [N] Kiểm thử/fixture cho OutboxPublisherTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   ├── OutboxRepair84Tests.cs  # [N] Kiểm thử/fixture cho OutboxRepair84Tests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   └── RabbitTlsTests.cs  # [N] Kiểm thử/fixture cho RabbitTlsTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AiConfigAdminTests.cs  # [N] Kiểm thử/fixture cho AiConfigAdminTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AiConfigCommandJournalPostgresTests.cs  # [N] Kiểm thử/fixture cho AiConfigCommandJournalPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AlertCrossClinicIntegrationTests.cs  # [N] Kiểm thử/fixture cho AlertCrossClinicIntegrationTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AlertServiceTests.cs  # [N] Kiểm thử/fixture cho AlertServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AlertSourceRuleTests.cs  # [N] Kiểm thử/fixture cho AlertSourceRuleTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisContractResponseTests.cs  # [N] Kiểm thử/fixture cho AnalysisContractResponseTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisHttpTests.cs  # [N] Kiểm thử/fixture cho AnalysisHttpTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisPrivacyPostgresTests.cs  # [N] Kiểm thử/fixture cho AnalysisPrivacyPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisQueryTests.cs  # [N] Kiểm thử/fixture cho AnalysisQueryTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisReadinessTests.cs  # [N] Kiểm thử/fixture cho AnalysisReadinessTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisResultM1Tests.cs  # [N] Kiểm thử/fixture cho AnalysisResultM1Tests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalysisUserIdentityTests.cs  # [N] Kiểm thử/fixture cho AnalysisUserIdentityTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsAccessClientTests.cs  # [N] Kiểm thử/fixture cho AnalyticsAccessClientTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsBillingClientTests.cs  # [N] Kiểm thử/fixture cho AnalyticsBillingClientTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsHttpTests.cs  # [N] Kiểm thử/fixture cho AnalyticsHttpTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsRepositoryPostgresTests.cs  # [N] Kiểm thử/fixture cho AnalyticsRepositoryPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsServiceTests.cs  # [N] Kiểm thử/fixture cho AnalyticsServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AnalyticsSummaryTests.cs  # [N] Kiểm thử/fixture cho AnalyticsSummaryTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AURA.Analysis.Api.Tests.csproj  # [N] Project .NET AURA.Analysis.Api.Tests: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── AzureBlobPrivateFileStorageTests.cs  # [N] Kiểm thử/fixture cho AzureBlobPrivateFileStorageTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BatchIntegrationTests.cs  # [N] Kiểm thử/fixture cho BatchIntegrationTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BatchProcessingTests.cs  # [N] Kiểm thử/fixture cho BatchProcessingTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BatchReportProjectionTests.cs  # [N] Kiểm thử/fixture cho BatchReportProjectionTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BatchStatusTests.cs  # [N] Kiểm thử/fixture cho BatchStatusTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BillingReservationsClientTests.cs  # [N] Kiểm thử/fixture cho BillingReservationsClientTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── CampaignConcurrencyTests.cs  # [N] Kiểm thử/fixture cho CampaignConcurrencyTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── CampaignCsvWriterTests.cs  # [N] Kiểm thử/fixture cho CampaignCsvWriterTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── CampaignMultiTenantHttpTests.cs  # [N] Kiểm thử/fixture cho CampaignMultiTenantHttpTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ClinicalDecisionSupportTests.cs  # [N] Kiểm thử/fixture cho ClinicalDecisionSupportTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DoctorAssignmentClientTests.cs  # [N] Kiểm thử/fixture cho DoctorAssignmentClientTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DoctorReviewServiceTests.cs  # [N] Kiểm thử/fixture cho DoctorReviewServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DoctorReviewTests.cs  # [N] Kiểm thử/fixture cho DoctorReviewTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DoctorWorklistServiceTests.cs  # [N] Kiểm thử/fixture cho DoctorWorklistServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DuplicateReferenceTests.cs  # [N] Kiểm thử/fixture cho DuplicateReferenceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── DurableUploadTests.cs  # [N] Kiểm thử/fixture cho DurableUploadTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ExportAlertRepositoryPostgresTests.cs  # [N] Kiểm thử/fixture cho ExportAlertRepositoryPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ExportRequestValidationTests.cs  # [N] Kiểm thử/fixture cho ExportRequestValidationTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ExportServiceTests.cs  # [N] Kiểm thử/fixture cho ExportServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── Fakes.cs  # [N] Mã C# Fakes thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── FeedbackServiceTests.cs  # [N] Kiểm thử/fixture cho FeedbackServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── FeedbackValidationTests.cs  # [N] Kiểm thử/fixture cho FeedbackValidationTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── FileAccessTests.cs  # [N] Kiểm thử/fixture cho FileAccessTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── FingerprintTests.cs  # [N] Kiểm thử/fixture cho FingerprintTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ImageDecoderRegressionTests.cs  # [N] Kiểm thử/fixture cho ImageDecoderRegressionTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ImageInspectorTests.cs  # [N] Kiểm thử/fixture cho ImageInspectorTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ItemUploadPostgresTests.cs  # [N] Kiểm thử/fixture cho ItemUploadPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── LocalPrivateFileStorageTests.cs  # [N] Kiểm thử/fixture cho LocalPrivateFileStorageTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── MedicalReportPdfRendererTests.cs  # [N] Kiểm thử/fixture cho MedicalReportPdfRendererTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── PatientHistoryPostgresTests.cs  # [N] Kiểm thử/fixture cho PatientHistoryPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── PatientHistoryTests.cs  # [N] Kiểm thử/fixture cho PatientHistoryTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── PersonalAnalysisHistoryServiceTests.cs  # [N] Kiểm thử/fixture cho PersonalAnalysisHistoryServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── PostgresFactAttribute.cs  # [N] Mã C# PostgresFactAttribute thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfileAccessClientTests.cs  # [N] Kiểm thử/fixture cho ProfileAccessClientTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ReportSnapshotPostgresTests.cs  # [N] Kiểm thử/fixture cho ReportSnapshotPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ResearchExportWriterTests.cs  # [N] Kiểm thử/fixture cho ResearchExportWriterTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── Scrum385SchemaPostgresTests.cs  # [N] Kiểm thử/fixture cho Scrum385SchemaPostgresTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── Scrum386GoldenTests.cs  # [N] Kiểm thử/fixture cho Scrum386GoldenTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── Scrum402AnalyticsPerformanceTests.cs  # [N] Kiểm thử/fixture cho Scrum402AnalyticsPerformanceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ServiceClientTestDoubles.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceClientTestDoubles thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── ServiceTokenProviderTests.cs  # [N] Kiểm thử/fixture cho ServiceTokenProviderTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── TestImages.cs  # [N] Mã C# TestImages thuộc Analysis: ảnh/kết quả/review; theo caller và DI để xác định đường chạy.
│   │   │   ├── UploadScenarioTests.cs  # [N] Kiểm thử/fixture cho UploadScenarioTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── UploadServiceTests.cs  # [N] Kiểm thử/fixture cho UploadServiceTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── W7M601MultiTenantAuditHttpTests.cs  # [N] Kiểm thử/fixture cho W7M601MultiTenantAuditHttpTests trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   └── xunit.runner.json  # [N] Metadata/cấu hình/dữ liệu xunit.runner thuộc Analysis: ảnh/kết quả/review; không mặc định là output runtime mới nhất.
│   │   ├── AURA.Billing.Api/  # Credit, reservation, ledger và thanh toán Sandbox.
│   │   │   ├── Auth/  # Nhóm Auth trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── AnalysisSettlementResolverClient.cs  # [N] Client/provider cho phụ thuộc AnalysisSettlementResolverClient thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── BillingOwnerAuthorizer.cs  # [N] Mã C# BillingOwnerAuthorizer thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ProfileAccessClient.cs  # [N] Client/provider cho phụ thuộc ProfileAccessClient thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── ServiceTokenValidator.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceTokenValidator thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   └── SystemAdminAuthorizer.cs  # [N] Mã C# SystemAdminAuthorizer thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── Data/  # Nhóm Data trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── BillingHistoryRepository.cs  # [N] Adapter truy cập/lưu dữ liệu BillingHistoryRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CreditReservationRepository.cs  # [N] Adapter truy cập/lưu dữ liệu CreditReservationRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OrderRepository.cs  # [N] Adapter truy cập/lưu dữ liệu OrderRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PackageRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PackageRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PaymentNotificationRepository.cs  # [N] Adapter truy cập/lưu dữ liệu PaymentNotificationRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   └── SettlementInboxRepository.cs  # [N] Adapter truy cập/lưu dữ liệu SettlementInboxRepository thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── Models/  # Nhóm Models trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── BatchRefundModels.cs  # [N] Kiểu dữ liệu/hợp đồng BatchRefundModels thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OrderModels.cs  # [N] Kiểu dữ liệu/hợp đồng OrderModels thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PackageModels.cs  # [N] Kiểu dữ liệu/hợp đồng PackageModels thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   └── ReservationModels.cs  # [N] Kiểu dữ liệu/hợp đồng ReservationModels thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── Properties/  # Nhóm Properties trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── BillingTestsAccess.cs  # [N] Kiểm tra dữ liệu/quyền/authority BillingTestsAccess thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │   │   ├── Services/  # Nhóm Services trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── AnalysisSettlementWorker.cs  # [N] Thành phần xử lý nền/message AnalysisSettlementWorker thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── BillingPaymentEventPublisher.cs  # [N] Thành phần xử lý nền/message BillingPaymentEventPublisher thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── BillingPrivacyService.cs  # [N] Dịch vụ xử lý/điều phối chức năng BillingPrivacyService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── CreditSettlementService.cs  # [N] Dịch vụ xử lý/điều phối chức năng CreditSettlementService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── OrderService.cs  # [N] Dịch vụ xử lý/điều phối chức năng OrderService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PackageCatalogService.cs  # [N] Dịch vụ xử lý/điều phối chức năng PackageCatalogService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PaymentSignatureService.cs  # [N] Dịch vụ xử lý/điều phối chức năng PaymentSignatureService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── StaleReservationReconciliationService.cs  # [N] Dịch vụ xử lý/điều phối chức năng StaleReservationReconciliationService thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   │   └── StaleReservationReconciliationWorker.cs  # [N] Thành phần xử lý nền/message StaleReservationReconciliationWorker thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho Billing: credit/thanh toán; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Billing: credit/thanh toán; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── AURA.Billing.Api.csproj  # [N] Project .NET AURA.Billing.Api: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── AuraPrometheusMetrics.cs  # [N] Mã C# AuraPrometheusMetrics thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── BillingCatalogEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP BillingCatalogEndpoints thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   │   ├── Dockerfile  # [N] Công thức build image cho AURA.Billing.Api; không tự là container đang chạy.
│   │   │   ├── packages.lock.json  # [N] Khóa dependency hoặc snapshot packages.lock thuộc Billing: credit/thanh toán; không mặc định là output runtime mới nhất.
│   │   │   └── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc Billing: credit/thanh toán; theo caller và DI để xác định đường chạy.
│   │   ├── AURA.Billing.Api.Tests/  # Nhóm AURA.Billing.Api.Tests trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   ├── Auth/  # Nhóm Auth trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   │   │   ├── AnalysisSettlementResolverClientTests.cs  # [N] Kiểm thử/fixture cho AnalysisSettlementResolverClientTests trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   │   └── StaleReconciliationSafetyTests.cs  # [N] Kiểm thử/fixture cho StaleReconciliationSafetyTests trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AURA.Billing.Api.Tests.csproj  # [N] Project .NET AURA.Billing.Api.Tests: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── BatchCreditReconciliationTests.cs  # [N] Kiểm thử/fixture cho BatchCreditReconciliationTests trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BillingPrivacyPostgresTests.cs  # [N] Kiểm thử/fixture cho BillingPrivacyPostgresTests trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── PostgresBillingInvariantsTests.cs  # [N] Kiểm thử/fixture cho PostgresBillingInvariantsTests trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   └── xunit.runner.json  # [N] Metadata/cấu hình/dữ liệu xunit.runner thuộc Billing: credit/thanh toán; không mặc định là output runtime mới nhất.
│   │   ├── AURA.Identity.Api/  # Tài khoản, vai trò và danh tính dịch vụ.
│   │   │   ├── Models/  # Nhóm Models trong Identity: tài khoản/danh tính/mục cha; theo các tệp con.
│   │   │   │   └── IdentityModels.cs  # [N] Kiểu dữ liệu/hợp đồng IdentityModels thuộc Identity: tài khoản/danh tính; theo caller và DI để xác định đường chạy.
│   │   │   ├── Properties/  # Nhóm Properties trong Identity: tài khoản/danh tính/mục cha; theo các tệp con.
│   │   │   │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │   │   ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho Identity: tài khoản/danh tính; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Identity: tài khoản/danh tính; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── AURA.Identity.Api.csproj  # [N] Project .NET AURA.Identity.Api: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── Dockerfile  # [N] Công thức build image cho AURA.Identity.Api; không tự là container đang chạy.
│   │   │   ├── IdentityRepository.cs  # [N] Adapter truy cập/lưu dữ liệu IdentityRepository thuộc Identity: tài khoản/danh tính; theo caller và DI để xác định đường chạy.
│   │   │   ├── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc Identity: tài khoản/danh tính; theo caller và DI để xác định đường chạy.
│   │   │   └── ServiceTokenIssuer.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceTokenIssuer thuộc Identity: tài khoản/danh tính; theo caller và DI để xác định đường chạy.
│   │   ├── AURA.Notification.Api/  # Inbox, push FCM và tư vấn/chat SignalR.
│   │   │   ├── Properties/  # Nhóm Properties trong Notification: inbox/chat/push/mục cha; theo các tệp con.
│   │   │   │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │   │   ├── AccountResolver.cs  # [N] Mã C# AccountResolver thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── AdminDecisionNotificationWorker.cs  # [N] Thành phần xử lý nền/message AdminDecisionNotificationWorker thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho Notification: inbox/chat/push; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Notification: inbox/chat/push; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── AURA.Notification.Api.csproj  # [N] Project .NET AURA.Notification.Api: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── AuthorityClients.cs  # [N] Client/provider cho phụ thuộc AuthorityClients thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationDeliveryAuthorization.cs  # [N] Kiểm tra dữ liệu/quyền/authority ConsultationDeliveryAuthorization thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP ConsultationEndpoints thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationHub.cs  # [V] Hub SignalR cho kết nối tư vấn/chat theo quy tắc dịch vụ.
│   │   │   ├── ConsultationModels.cs  # [N] Kiểu dữ liệu/hợp đồng ConsultationModels thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationOutbox.cs  # [N] Mã C# ConsultationOutbox thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationRepository.cs  # [N] Adapter truy cập/lưu dữ liệu ConsultationRepository thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationService.cs  # [N] Dịch vụ xử lý/điều phối chức năng ConsultationService thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── ConsultationTokenQuery.cs  # [N] Mã C# ConsultationTokenQuery thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── DeviceRegistrationRepository.cs  # [N] Adapter truy cập/lưu dữ liệu DeviceRegistrationRepository thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── Dockerfile  # [N] Công thức build image cho AURA.Notification.Api; không tự là container đang chạy.
│   │   │   ├── FirebaseAdminFcmClient.cs  # [V] Adapter gọi Firebase Admin để gửi FCM.
│   │   │   ├── IFcmClient.cs  # [N] Client/provider cho phụ thuộc IFcmClient thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationDatabaseConfiguration.cs  # [N] Kiểu cấu hình và kiểm cấu hình NotificationDatabaseConfiguration thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationDeliveryJobs.cs  # [N] Mã C# NotificationDeliveryJobs thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationDeliveryWorker.cs  # [N] Thành phần xử lý nền/message NotificationDeliveryWorker thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationEventConsumer.cs  # [N] Thành phần xử lý nền/message NotificationEventConsumer thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationInboxModels.cs  # [N] Kiểu dữ liệu/hợp đồng NotificationInboxModels thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationInboxRepository.cs  # [N] Adapter truy cập/lưu dữ liệu NotificationInboxRepository thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationPrivacyService.cs  # [N] Dịch vụ xử lý/điều phối chức năng NotificationPrivacyService thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── NotificationTestPushEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP NotificationTestPushEndpoints thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── packages.lock.json  # [N] Khóa dependency hoặc snapshot packages.lock thuộc Notification: inbox/chat/push; không mặc định là output runtime mới nhất.
│   │   │   ├── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   ├── PushTemplates.cs  # [N] Mã C# PushTemplates thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   │   └── TokenCipher.cs  # [N] Mã C# TokenCipher thuộc Notification: inbox/chat/push; theo caller và DI để xác định đường chạy.
│   │   ├── AURA.Profile.Api/  # Clinic, bệnh nhân, phân công và authority tài nguyên.
│   │   │   ├── Models/  # Nhóm Models trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   │   │   └── ProfileModels.cs  # [N] Kiểu dữ liệu/hợp đồng ProfileModels thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── Privacy/  # Nhóm Privacy trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   │   │   ├── HttpPrivacyOwnerClient.cs  # [N] Client/provider cho phụ thuộc HttpPrivacyOwnerClient thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── IPrivacyStore.cs  # [N] Adapter truy cập/lưu dữ liệu IPrivacyStore thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PostgresPrivacyStore.cs  # [N] Adapter truy cập/lưu dữ liệu PostgresPrivacyStore thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PrivacyEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP PrivacyEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   │   ├── PrivacyModels.cs  # [N] Kiểu dữ liệu/hợp đồng PrivacyModels thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   │   └── PrivacyOrchestrator.cs  # [N] Mã C# PrivacyOrchestrator thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── Properties/  # Nhóm Properties trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   │   │   └── launchSettings.json  # [N] Profile khởi chạy local của project .NET; không phải toàn bộ cấu hình Docker.
│   │   │   ├── AccountAuthority.cs  # [V] Quy tắc/kiểm tra authority tài khoản trong Profile.
│   │   │   ├── AdminDecisionEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP AdminDecisionEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── AnalysisBindingAuthority.cs  # [V] Kiểm tra binding/quyền liên quan analysis theo dữ liệu Profile.
│   │   │   ├── appsettings.Development.json  # [N] Cấu hình mặc định/theo môi trường cho Profile: clinic/bệnh nhân/quyền; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Profile: clinic/bệnh nhân/quyền; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │   │   ├── AuditEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP AuditEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── AURA.Profile.Api.csproj  # [N] Project .NET AURA.Profile.Api: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   │   ├── CameraDelegationEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP CameraDelegationEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── Dockerfile  # [N] Công thức build image cho AURA.Profile.Api; không tự là container đang chạy.
│   │   │   ├── ProfileCoreEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP ProfileCoreEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfileHttpErrors.cs  # [N] Mã C# ProfileHttpErrors thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfilePatientEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP ProfilePatientEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfilePublicMembershipEndpoints.cs  # [N] Khai báo/xử lý endpoint HTTP ProfilePublicMembershipEndpoints thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfileRepository.cs  # [N] Adapter truy cập/lưu dữ liệu ProfileRepository thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ProfileRepository.Security.cs  # [N] Adapter truy cập/lưu dữ liệu ProfileRepository.Security thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   ├── ServiceTokenValidator.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceTokenValidator thuộc Profile: clinic/bệnh nhân/quyền; theo caller và DI để xác định đường chạy.
│   │   │   └── UserIdentityResolver.cs  # [V] Ánh xạ danh tính người dùng sang account/ngữ cảnh Profile.
│   │   └── Aura.Worker.Analysis/  # Nhận job, gọi AI và ghi nhận kết quả theo lease/fencing.
│   │       ├── Configuration/  # Nhóm Configuration trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── AiClientOptions.cs  # [N] Kiểu cấu hình và kiểm cấu hình AiClientOptions thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── WorkerOptions.cs  # [N] Kiểu cấu hình và kiểm cấu hình WorkerOptions thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       ├── Data/  # Nhóm Data trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── Entities/  # Nhóm Entities trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   │   └── JobRecord.cs  # [N] Mã C# JobRecord thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── Repositories/  # Nhóm Repositories trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   │   ├── AnalysisRepository.cs  # [N] Adapter truy cập/lưu dữ liệu AnalysisRepository thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   │   ├── JobLease.cs  # [N] Mã C# JobLease thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   │   └── JobRepository.cs  # [N] Adapter truy cập/lưu dữ liệu JobRepository thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── WorkerDbContext.cs  # [V] DbContext EF Core ánh xạ dữ liệu dùng bởi Worker.
│   │       ├── Domain/  # Nhóm Domain trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── AnalysisStatus.cs  # [N] Mã C# AnalysisStatus thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── JobStatus.cs  # [N] Mã C# JobStatus thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       ├── Messaging/  # Nhóm Messaging trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── BatchCompletedEventPublisher.cs  # [N] Thành phần xử lý nền/message BatchCompletedEventPublisher thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── DomainEventEnvelope.cs  # [N] Mã C# DomainEventEnvelope thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── JobRunConsumer.cs  # [V] Consumer RabbitMQ nhận job, gọi processor và xử lý outcome.
│   │       │   ├── JobRunMessage.cs  # [N] Mã C# JobRunMessage thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── RabbitMqConnectionProvider.cs  # [N] Client/provider cho phụ thuộc RabbitMqConnectionProvider thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       ├── Processing/  # Nhóm Processing trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── AiResultValidator.cs  # [N] Kiểm tra dữ liệu/quyền/authority AiResultValidator thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── AnnotationMetadata.cs  # [N] Mã C# AnnotationMetadata thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── JobProcessor.cs  # [V] Claim/lease, kiểm quyền, đọc ảnh, gọi AI và commit kết quả theo lượt hợp lệ.
│   │       │   ├── LeaseHeartbeat.cs  # [N] Mã C# LeaseHeartbeat thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── OutboxEventFactory.cs  # [N] Mã C# OutboxEventFactory thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       ├── Services/  # Nhóm Services trong Analysis Worker/mục cha; theo các tệp con.
│   │       │   ├── AiHttpClient.cs  # [V] HTTP client Worker gọi AI theo xác thực/timeout/hợp đồng.
│   │       │   ├── AiModels.cs  # [N] Kiểu dữ liệu/hợp đồng AiModels thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── BlobStorageService.cs  # [N] Dịch vụ xử lý/điều phối chức năng BlobStorageService thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   ├── ProfileResolveClient.cs  # [N] Client/provider cho phụ thuộc ProfileResolveClient thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       │   └── ServiceTokenProvider.cs  # [N] Dịch vụ xử lý/điều phối chức năng ServiceTokenProvider thuộc Analysis Worker; theo caller và DI để xác định đường chạy.
│   │       ├── appsettings.json  # [N] Cấu hình mặc định/theo môi trường cho Analysis Worker; giá trị triển khai có thể bị ghi đè, không suy secret từ mẫu.
│   │       ├── Aura.Worker.Analysis.csproj  # [N] Project .NET Aura.Worker.Analysis: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │       ├── Dockerfile  # [N] Công thức build image cho Aura.Worker.Analysis; không tự là container đang chạy.
│   │       └── Program.cs  # [V] Lắp Worker: options, DB, Redis, broker, client, repository, processor.
│   └── web/  # Ứng dụng giao diện chạy trong browser sau khi build.
│       └── aura-web/  # Nhóm aura-web trong web/mục cha; theo các tệp con.
│           ├── docs/  # Nhóm docs trong web/mục cha; theo các tệp con.
│           │   ├── component-usage.md  # [T] Tài liệu AURA Frontend — Component Usage hiện tại (8M); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│           │   └── web-release.md  # [T] Tài liệu Triển khai Web Release AURA; đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│           ├── e2e/  # Các kịch bản kiểm thử bằng trình duyệt.
│           │   ├── batch-frontend.mock.e2e.ts  # [N] Kiểm thử/fixture cho batch-frontend.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── bulk-upload.mock.e2e.ts  # [N] Kiểm thử/fixture cho bulk-upload.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── m5-workflows.mock.e2e.ts  # [N] Kiểm thử/fixture cho m5-workflows.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── scrum357.e2e.ts  # [N] Kiểm thử/fixture cho scrum357.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── scrum375-live.mjs  # [N] Kiểm thử/fixture cho scrum375-live trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── scrum376-live.mjs  # [N] Kiểm thử/fixture cho scrum376-live trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── w7-m6-01-multitenant-audit.mock.e2e.ts  # [N] Kiểm thử/fixture cho w7-m6-01-multitenant-audit.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── w7-m6-04-four-role-regression.mock.e2e.ts  # [N] Kiểm thử/fixture cho w7-m6-04-four-role-regression.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   └── w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts  # [N] Kiểm thử/fixture cho w8-m6-03-multitenant-admin-profile-demo.mock.e2e trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           ├── public/  # Nhóm public trong web/mục cha; theo các tệp con.
│           │   ├── media/  # Nhóm media trong web/mục cha; theo các tệp con.
│           │   │   └── retinal-ambient.webm  # [N] Tệp retinal-ambient thuộc web; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│           │   ├── favicon.svg  # [N] Tài sản/giao diện favicon; không mặc định là trang web runtime.
│           │   └── icons.svg  # [N] Tài sản/giao diện icons; không mặc định là trang web runtime.
│           ├── scripts/  # Nhóm scripts trong web/mục cha; theo các tệp con.
│           │   ├── build-web.mjs  # [N] Module mã build-web thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── capture-w8-release.mjs  # [N] Module mã capture-w8-release thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── check-fixtures.mjs  # [N] Module mã check-fixtures thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   └── validate-schema.mjs  # [N] Module mã validate-schema thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── src/  # Nhóm src trong web/mục cha; theo các tệp con.
│           │   ├── api/  # Gọi API, kiểu dữ liệu và mapping phía frontend.
│           │   │   ├── adminManagement.test.ts  # [N] Kiểm thử/fixture cho quản trị trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── adminManagement.ts  # [N] Gọi/mapping API quản trị thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── analysisResult.test.ts  # [N] Kiểm thử/fixture cho kết quả phân tích trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── analysisResult.ts  # [V] Kiểu/mapping và thao tác API kết quả, gồm trường không đo được.
│           │   │   ├── analysisUpload.test.ts  # [N] Kiểm thử/fixture cho upload phân tích trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── analysisUpload.ts  # [V] Mã hỗ trợ request upload phân tích theo hợp đồng.
│           │   │   ├── aptosIntegration.test.ts  # [N] Kiểm thử/fixture cho aptosIntegration trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── backendContext.test.ts  # [N] Kiểm thử/fixture cho ngữ cảnh phiên backend trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── backendContext.ts  # [V] Ngữ cảnh phiên/xác thực dùng cho các request tương ứng.
│           │   │   ├── batchLocalPreviews.ts  # [N] Gọi/mapping API batchLocalPreviews thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── batchProgress.test.ts  # [N] Kiểm thử/fixture cho tiến độ batch trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── batchProgress.ts  # [N] Gọi/mapping API tiến độ batch thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── billing.test.ts  # [N] Kiểm thử/fixture cho gói/credit/thanh toán trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── billing.ts  # [N] Gọi/mapping API gói/credit/thanh toán thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── bulkUploadUi.test.ts  # [N] Kiểm thử/fixture cho bulkUploadUi trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── bulkUploadUi.ts  # [N] Gọi/mapping API bulkUploadUi thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── campaignManagement.test.ts  # [N] Kiểm thử/fixture cho quản lý chiến dịch trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── campaignManagement.ts  # [N] Gọi/mapping API quản lý chiến dịch thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── client.ts  # [N] Gọi/mapping API client thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── clinicalDecisionSupport.ts  # [N] Gọi/mapping API nhận định gợi ý AI thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── clinicManagement.test.ts  # [N] Kiểm thử/fixture cho quản lý clinic trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── clinicManagement.ts  # [N] Gọi/mapping API quản lý clinic thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── clinicUpload.ts  # [N] Gọi/mapping API upload theo clinic thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── consultations.ts  # [N] Gọi/mapping API tư vấn/chat thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── doctorFileAccess.test.ts  # [N] Kiểm thử/fixture cho doctorFileAccess trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── doctorReview.test.ts  # [N] Kiểm thử/fixture cho quyết định bác sĩ trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── doctorReview.ts  # [V] Mã gọi và mô tả dữ liệu quyết định bác sĩ.
│           │   │   ├── fcmDemo.ts  # [N] Gọi/mapping API fcmDemo thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── itemUpload.test.ts  # [N] Kiểm thử/fixture cho upload item trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── itemUpload.ts  # [V] Mã hỗ trợ upload item/session theo luồng frontend.
│           │   │   ├── notificationDevices.session.test.ts  # [N] Kiểm thử/fixture cho đăng ký thiết bị push trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── notificationDevices.ts  # [N] Gọi/mapping API đăng ký thiết bị push thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── notificationInbox.test.ts  # [N] Kiểm thử/fixture cho inbox thông báo trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── notificationInbox.ts  # [N] Gọi/mapping API inbox thông báo thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── notificationTestPush.ts  # [N] Gọi/mapping API notificationTestPush thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── personalHistory.test.ts  # [N] Kiểm thử/fixture cho lịch sử cá nhân trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── personalHistory.ts  # [N] Gọi/mapping API lịch sử cá nhân thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── personalUploadWorkspace.ts  # [N] Gọi/mapping API personalUploadWorkspace thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── profile.test.ts  # [N] Kiểm thử/fixture cho hồ sơ/ngữ cảnh Profile trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── profile.ts  # [N] Gọi/mapping API hồ sơ/ngữ cảnh Profile thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── reportDownload.test.ts  # [N] Kiểm thử/fixture cho tải báo cáo trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── reportDownload.ts  # [N] Gọi/mapping API tải báo cáo thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── sprint6Portal.test.ts  # [N] Kiểm thử/fixture cho sprint6Portal trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   └── sprint6Portal.ts  # [N] Gọi/mapping API sprint6Portal thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── assets/  # Nhóm assets trong web/mục cha; theo các tệp con.
│           │   │   ├── doctor-clinical-review.jpg  # [N] Tài sản ảnh doctor-clinical-review dùng trong web; không phải mã hoặc trọng số model.
│           │   │   ├── hero-retinal-optics.jpg  # [N] Tài sản ảnh hero-retinal-optics dùng trong web; không phải mã hoặc trọng số model.
│           │   │   ├── hero.png  # [N] Tài sản ảnh hero dùng trong web; không phải mã hoặc trọng số model.
│           │   │   ├── react.svg  # [N] Tài sản/giao diện react; không mặc định là trang web runtime.
│           │   │   ├── retinal-exam-small.webp  # [N] Tài sản ảnh retinal-exam-small dùng trong web; không phải mã hoặc trọng số model.
│           │   │   ├── retinal-exam.webp  # [N] Tài sản ảnh retinal-exam dùng trong web; không phải mã hoặc trọng số model.
│           │   │   └── vite.svg  # [N] Tài sản/giao diện vite; không mặc định là trang web runtime.
│           │   ├── auth/  # Phiên đăng nhập/backend session và vòng đời trạng thái.
│           │   │   ├── backendSession.ts  # [N] Trạng thái/logic phiên backendSession thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── backendSessionFlow.test.tsx  # [N] Kiểm thử/fixture cho backendSessionFlow trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── BackendSessionNotice.tsx  # [N] Trạng thái/logic phiên BackendSessionNotice thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── BackendSessionProvider.tsx  # [V] Điều phối trạng thái phiên backend cho cây React.
│           │   │   ├── backendSessionRestore.test.tsx  # [N] Kiểm thử/fixture cho backendSessionRestore trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── backendSessionStore.ts  # [N] Trạng thái/logic phiên backendSessionStore thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   └── sessionPageLifecycle.ts  # [N] Trạng thái/logic phiên sessionPageLifecycle thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── components/  # Thành phần giao diện dùng chung hoặc thuộc một chức năng.
│           │   │   ├── common/  # Nhóm common trong web/mục cha; theo các tệp con.
│           │   │   │   ├── AppModal.css  # [N] Quy tắc trình bày AppModal; tìm className/import ở component dùng nó.
│           │   │   │   ├── AppModal.tsx  # [N] Component UI AppModal thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── AuraIcons.tsx  # [N] Component UI AuraIcons thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── DataTable.css  # [N] Quy tắc trình bày DataTable; tìm className/import ở component dùng nó.
│           │   │   │   ├── DataTable.tsx  # [N] Component UI DataTable thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── FormField.css  # [N] Quy tắc trình bày FormField; tìm className/import ở component dùng nó.
│           │   │   │   ├── FormField.tsx  # [N] Component UI FormField thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   └── LoadingState.tsx  # [N] Component UI LoadingState thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── layout/  # Nhóm layout trong web/mục cha; theo các tệp con.
│           │   │   │   ├── WorkspaceShell.css  # [N] Quy tắc trình bày WorkspaceShell; tìm className/import ở component dùng nó.
│           │   │   │   ├── WorkspaceShell.test.tsx  # [N] Kiểm thử/fixture cho WorkspaceShell trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   └── WorkspaceShell.tsx  # [N] Component UI WorkspaceShell thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── clinicalDecisionSupport.module.css  # [N] Quy tắc trình bày clinicalDecisionSupport.module; tìm className/import ở component dùng nó.
│           │   │   ├── ClinicalDecisionSupportCard.tsx  # [V] Trình bày gợi ý AI, phạm vi hỗ trợ và thông tin cần bác sĩ xem.
│           │   │   ├── FcmDemoPanel.test.tsx  # [N] Kiểm thử/fixture cho FcmDemoPanel trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── FcmDemoPanel.tsx  # [N] Component UI FcmDemoPanel thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── fcmToast.module.css  # [N] Quy tắc trình bày fcmToast.module; tìm className/import ở component dùng nó.
│           │   │   ├── FcmToastHost.test.tsx  # [N] Kiểm thử/fixture cho FcmToastHost trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── FcmToastHost.tsx  # [N] Component UI FcmToastHost thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ItemUploadProgress.tsx  # [N] Component UI ItemUploadProgress thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── NotificationPushTestPanel.test.tsx  # [N] Kiểm thử/fixture cho NotificationPushTestPanel trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── NotificationPushTestPanel.tsx  # [N] Component UI NotificationPushTestPanel thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── NotificationSettings.test.tsx  # [N] Kiểm thử/fixture cho NotificationSettings trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── NotificationSettings.tsx  # [N] Component UI NotificationSettings thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── QuickConsultationThread.tsx  # [N] Component UI QuickConsultationThread thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── QuickConsultationWidget.css  # [N] Quy tắc trình bày QuickConsultationWidget; tìm className/import ở component dùng nó.
│           │   │   ├── QuickConsultationWidget.test.tsx  # [N] Kiểm thử/fixture cho QuickConsultationWidget trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── QuickConsultationWidget.tsx  # [N] Component UI QuickConsultationWidget thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ReportDownloadButton.test.tsx  # [N] Kiểm thử/fixture cho ReportDownloadButton trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   └── ReportDownloadButton.tsx  # [N] Component UI ReportDownloadButton thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── firebase/  # Firebase Auth, FCM, token và service worker.
│           │   │   ├── auth.ts  # [N] Tích hợp Firebase/Auth/FCM auth thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── config.ts  # [V] Khởi tạo Firebase web từ cấu hình build/runtime tương ứng.
│           │   │   ├── firebaseMessagingWorker.js  # [V] Service worker FCM cho push nền và click theo sự kiện browser.
│           │   │   ├── firebaseMessagingWorker.test.ts  # [N] Kiểm thử/fixture cho firebaseMessagingWorker trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── foreground.test.ts  # [N] Kiểm thử/fixture cho foreground trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── foreground.ts  # [N] Tích hợp Firebase/Auth/FCM foreground thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── messaging.ts  # [N] Tích hợp Firebase/Auth/FCM messaging thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── notificationNavigation.test.ts  # [N] Kiểm thử/fixture cho notificationNavigation trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── notificationNavigation.ts  # [V] Xử lý đích điều hướng của notification theo quy tắc frontend.
│           │   │   ├── notificationPermission.ts  # [N] Tích hợp Firebase/Auth/FCM notificationPermission thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── serviceWorker.test.ts  # [N] Kiểm thử/fixture cho serviceWorker trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── serviceWorker.ts  # [N] Tích hợp Firebase/Auth/FCM serviceWorker thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── tokenLifecycle.test.ts  # [N] Kiểm thử/fixture cho tokenLifecycle trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   └── tokenLifecycle.ts  # [N] Tích hợp Firebase/Auth/FCM tokenLifecycle thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── hooks/  # Nhóm hooks trong web/mục cha; theo các tệp con.
│           │   │   ├── useConsultationThread.ts  # [N] Hook React useConsultationThread thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── useFcmNotification.test.tsx  # [N] Kiểm thử/fixture cho useFcmNotification trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   └── useFcmNotification.ts  # [N] Hook React useFcmNotification thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── layouts/  # Nhóm layouts trong web/mục cha; theo các tệp con.
│           │   │   ├── AppLayout.css  # [N] Quy tắc trình bày AppLayout; tìm className/import ở component dùng nó.
│           │   │   ├── AppLayout.tsx  # [N] Module mã AppLayout thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   └── Sidebar.tsx  # [N] Module mã Sidebar thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── mocks/  # API giả phục vụ test/demo có điều kiện, không chứng minh runtime là mock.
│           │   │   ├── fixtures/  # Nhóm fixtures trong web/mục cha; theo các tệp con.
│           │   │   │   ├── completed.json  # [N] Metadata/cấu hình/dữ liệu completed thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── empty-list.json  # [N] Metadata/cấu hình/dữ liệu empty-list thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── error-400.json  # [N] Metadata/cấu hình/dữ liệu error-400 thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── error-401.json  # [N] Metadata/cấu hình/dữ liệu error-401 thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── error-402.json  # [N] Metadata/cấu hình/dữ liệu error-402 thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── error-403.json  # [N] Metadata/cấu hình/dữ liệu error-403 thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── failed.json  # [N] Metadata/cấu hình/dữ liệu failed thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── processing.json  # [N] Metadata/cấu hình/dữ liệu processing thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   ├── quality-reject.json  # [N] Metadata/cấu hình/dữ liệu quality-reject thuộc web; không mặc định là output runtime mới nhất.
│           │   │   │   └── queued.json  # [N] Metadata/cấu hình/dữ liệu queued thuộc web; không mặc định là output runtime mới nhất.
│           │   │   ├── fcmHandlers.ts  # [N] API giả cho test/demo có điều kiện fcmHandlers thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── handlers.test.ts  # [N] Kiểm thử/fixture cho handlers trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── handlers.ts  # [N] API giả cho test/demo có điều kiện handlers thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   └── notificationDemo.ts  # [N] API giả cho test/demo có điều kiện notificationDemo thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── pages/  # Màn hình theo chức năng và workspace.
│           │   │   ├── billing/  # Nhóm billing trong web/mục cha; theo các tệp con.
│           │   │   │   ├── billing.module.css  # [N] Quy tắc trình bày billing.module; tìm className/import ở component dùng nó.
│           │   │   │   ├── BillingPage.test.tsx  # [N] Kiểm thử/fixture cho BillingPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   ├── BillingPage.tsx  # [N] Màn hình BillingPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── CreditBalanceBadge.tsx  # [N] Màn hình CreditBalanceBadge thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── PaymentPage.test.tsx  # [N] Kiểm thử/fixture cho PaymentPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   ├── PaymentPage.tsx  # [N] Màn hình PaymentPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── PaymentSuccessPage.test.tsx  # [N] Kiểm thử/fixture cho PaymentSuccessPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   └── PaymentSuccessPage.tsx  # [N] Màn hình PaymentSuccessPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── consultations/  # Nhóm consultations trong web/mục cha; theo các tệp con.
│           │   │   │   ├── consultations.module.css  # [N] Quy tắc trình bày consultations.module; tìm className/import ở component dùng nó.
│           │   │   │   ├── ConsultationsPage.tsx  # [N] Màn hình ConsultationsPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   └── ConsultationsPage.w6m604.test.tsx  # [N] Kiểm thử/fixture cho ConsultationsPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── doctor/  # Nhóm doctor trong web/mục cha; theo các tệp con.
│           │   │   │   ├── doctor.module.css  # [N] Quy tắc trình bày doctor.module; tìm className/import ở component dùng nó.
│           │   │   │   ├── DoctorFeedbackForm.tsx  # [N] Màn hình DoctorFeedbackForm thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── DoctorReviewForm.test.tsx  # [N] Kiểm thử/fixture cho DoctorReviewForm trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   ├── DoctorReviewForm.tsx  # [N] Màn hình DoctorReviewForm thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── DoctorWorkspacePage.test.tsx  # [N] Kiểm thử/fixture cho DoctorWorkspacePage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   ├── DoctorWorkspacePage.tsx  # [N] Màn hình DoctorWorkspacePage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── InteractiveImageViewer.test.tsx  # [N] Kiểm thử/fixture cho InteractiveImageViewer trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   └── InteractiveImageViewer.tsx  # [N] Màn hình InteractiveImageViewer thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── portal/  # Nhóm portal trong web/mục cha; theo các tệp con.
│           │   │   │   ├── AdminPortalPage.tsx  # [N] Màn hình AdminPortalPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── display.ts  # [N] Màn hình display thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── OwnerViewsPage.tsx  # [N] Màn hình OwnerViewsPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   │   ├── portal.module.css  # [N] Quy tắc trình bày portal.module; tìm className/import ở component dùng nó.
│           │   │   │   ├── PortalPages.test.tsx  # [N] Kiểm thử/fixture cho PortalPages trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   │   └── PortalSection.tsx  # [N] Màn hình PortalSection thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── AdminManagementPage.css  # [N] Quy tắc trình bày AdminManagementPage; tìm className/import ở component dùng nó.
│           │   │   ├── AdminManagementPage.test.tsx  # [N] Kiểm thử/fixture cho AdminManagementPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── AdminManagementPage.tsx  # [N] Màn hình AdminManagementPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── AnalysisResultPage.css  # [N] Quy tắc trình bày AnalysisResultPage; tìm className/import ở component dùng nó.
│           │   │   ├── AnalysisResultPage.test.tsx  # [N] Kiểm thử/fixture cho AnalysisResultPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── AnalysisResultPage.tsx  # [V] Màn hình kết quả AI và các thao tác theo quyền/review.
│           │   │   ├── BatchProgressPage.css  # [N] Quy tắc trình bày BatchProgressPage; tìm className/import ở component dùng nó.
│           │   │   ├── BatchProgressPage.regression.test.tsx  # [N] Kiểm thử/fixture cho BatchProgressPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── BatchProgressPage.test.tsx  # [N] Kiểm thử/fixture cho BatchProgressPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── BatchProgressPage.tsx  # [V] Màn hình theo dõi tiến độ lô ảnh và trạng thái kết thúc.
│           │   │   ├── BillingOrderPage.test.tsx  # [N] Kiểm thử/fixture cho đơn/giao dịch Sandbox trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── BillingOrderPage.tsx  # [N] Màn hình đơn/giao dịch Sandbox thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── BulkUploadPage.css  # [N] Quy tắc trình bày BulkUploadPage; tìm className/import ở component dùng nó.
│           │   │   ├── CampaignManagementPage.css  # [N] Quy tắc trình bày CampaignManagementPage; tìm className/import ở component dùng nó.
│           │   │   ├── CampaignManagementPage.test.tsx  # [N] Kiểm thử/fixture cho CampaignManagementPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── CampaignManagementPage.tsx  # [N] Màn hình CampaignManagementPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ClinicInvitationPage.tsx  # [N] Màn hình ClinicInvitationPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ClinicMemberPage.css  # [N] Quy tắc trình bày ClinicMemberPage; tìm className/import ở component dùng nó.
│           │   │   ├── ClinicMemberPage.test.tsx  # [N] Kiểm thử/fixture cho ClinicMemberPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ClinicMemberPage.tsx  # [N] Màn hình ClinicMemberPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ClinicPatientPage.css  # [N] Quy tắc trình bày ClinicPatientPage; tìm className/import ở component dùng nó.
│           │   │   ├── ClinicPatientPage.test.tsx  # [N] Kiểm thử/fixture cho ClinicPatientPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ClinicPatientPage.tsx  # [V] Danh bạ bệnh nhân theo clinic, tìm kiếm và điều hướng hồ sơ.
│           │   │   ├── ClinicRegistrationPage.test.tsx  # [N] Kiểm thử/fixture cho ClinicRegistrationPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ClinicRegistrationPage.tsx  # [N] Màn hình ClinicRegistrationPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ClinicUploadPage.test.tsx  # [N] Kiểm thử/fixture cho ClinicUploadPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ClinicUploadPage.tsx  # [N] Màn hình ClinicUploadPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── FeaturePage.tsx  # [N] Màn hình FeaturePage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ForbiddenPage.tsx  # [N] Màn hình ForbiddenPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── FormDemoPage.css  # [N] Quy tắc trình bày FormDemoPage; tìm className/import ở component dùng nó.
│           │   │   ├── FormDemoPage.tsx  # [N] Màn hình FormDemoPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── HomePage.css  # [N] Quy tắc trình bày trang giới thiệu; tìm className/import ở component dùng nó.
│           │   │   ├── HomePage.tsx  # [N] Màn hình trang giới thiệu thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── LoginPage.css  # [N] Quy tắc trình bày đăng nhập; tìm className/import ở component dùng nó.
│           │   │   ├── LoginPage.test.tsx  # [N] Kiểm thử/fixture cho đăng nhập trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── LoginPage.tsx  # [N] Màn hình đăng nhập thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── M6SecurityRegressions.test.tsx  # [N] Kiểm thử/fixture cho M6SecurityRegressions trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ModalDemoPage.tsx  # [N] Màn hình ModalDemoPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── NotFoundPage.tsx  # [N] Màn hình NotFoundPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── NotificationInboxPage.css  # [N] Quy tắc trình bày danh sách thông báo; tìm className/import ở component dùng nó.
│           │   │   ├── NotificationInboxPage.test.tsx  # [N] Kiểm thử/fixture cho danh sách thông báo trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── NotificationInboxPage.tsx  # [N] Màn hình danh sách thông báo thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── PatientHistoryPage.test.tsx  # [N] Kiểm thử/fixture cho PatientHistoryPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── PatientHistoryPage.tsx  # [V] Lịch sử phân tích bệnh nhân trong ngữ cảnh clinic.
│           │   │   ├── PersonalHistoryPage.css  # [N] Quy tắc trình bày PersonalHistoryPage; tìm className/import ở component dùng nó.
│           │   │   ├── PersonalHistoryPage.test.tsx  # [N] Kiểm thử/fixture cho PersonalHistoryPage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── PersonalHistoryPage.tsx  # [N] Màn hình PersonalHistoryPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ProfilePage.css  # [N] Quy tắc trình bày hồ sơ người dùng; tìm className/import ở component dùng nó.
│           │   │   ├── ProfilePage.test.tsx  # [N] Kiểm thử/fixture cho hồ sơ người dùng trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ProfilePage.tsx  # [N] Màn hình hồ sơ người dùng thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ServerErrorPage.tsx  # [N] Màn hình ServerErrorPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── SessionHomePage.css  # [N] Quy tắc trình bày SessionHomePage; tìm className/import ở component dùng nó.
│           │   │   ├── SessionHomePage.test.tsx  # [N] Kiểm thử/fixture cho SessionHomePage trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── SessionHomePage.tsx  # [N] Màn hình SessionHomePage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── TableDemoPage.tsx  # [N] Màn hình TableDemoPage thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── UploadPage.css  # [N] Quy tắc trình bày tải ảnh; tìm className/import ở component dùng nó.
│           │   │   ├── UploadPage.protocol.test.tsx  # [N] Kiểm thử/fixture cho tải ảnh trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── UploadPage.regression.test.tsx  # [N] Kiểm thử/fixture cho tải ảnh trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── UploadPage.test.tsx  # [N] Kiểm thử/fixture cho tải ảnh trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   └── UploadPage.tsx  # [N] Màn hình tải ảnh thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── routes/  # Ánh xạ URL, điều hướng và điều kiện vào trang.
│           │   │   ├── ApplicationRoutes.test.tsx  # [N] Kiểm thử/fixture cho ApplicationRoutes trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   │   ├── ApplicationRoutes.tsx  # [V] Định tuyến ứng dụng, phiên, lazy loading và ranh giới demo/route.
│           │   │   ├── AppRouter.tsx  # [V] Router có phần demo, phải xem điều kiện nạp từ ApplicationRoutes.
│           │   │   ├── ClinicUploadNavigation.tsx  # [N] Điều hướng/route ClinicUploadNavigation thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── ProtectedRoute.tsx  # [V] Bảo vệ điều hướng phía web theo phiên; server vẫn quyết định quyền dữ liệu.
│           │   │   ├── roleMenus.ts  # [N] Điều hướng/route roleMenus thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   ├── roles.ts  # [N] Điều hướng/route roles thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   │   └── RouteGuard.tsx  # [N] Điều hướng/route RouteGuard thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           │   ├── testFixtures/  # Nhóm testFixtures trong web/mục cha; theo các tệp con.
│           │   │   └── clinicalDecisionSupport.ts  # [N] Kiểm thử/fixture cho nhận định gợi ý AI trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── App.css  # [N] Quy tắc trình bày App; tìm className/import ở component dùng nó.
│           │   ├── App.test.tsx  # [N] Kiểm thử/fixture cho App trong web; cần đọc setup để biết fake hay phụ thuộc thật.
│           │   ├── App.tsx  # [V] Component có phần dữ liệu mẫu; đọc điều kiện route nạp, không mặc định là đường chính.
│           │   ├── index.css  # [N] Quy tắc trình bày index; tìm className/import ở component dùng nó.
│           │   └── main.tsx  # [V] Điểm khởi tạo React: BackendSessionProvider, BrowserRouter, ApplicationRoutes.
│           ├── .dockerignore  # [N] Tệp thuộc web; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│           ├── .env.example  # [N] Tệp .env thuộc web; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│           ├── .gitignore  # [N] Tệp thuộc web; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│           ├── .nvmrc  # [N] Tệp thuộc web; phân loại theo tên/vị trí, xem nội dung và caller để xác định công dụng chi tiết.
│           ├── .oxlintrc.json  # [N] Metadata/cấu hình/dữ liệu .oxlintrc thuộc web; không mặc định là output runtime mới nhất.
│           ├── Dockerfile  # [V] Build bằng Node rồi phục vụ tệp web bằng NGINX.
│           ├── index.html  # [V] HTML gốc để React gắn cây giao diện.
│           ├── nginx-policy.conf  # [N] Cấu hình nginx-policy cho web; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│           ├── nginx-release.conf  # [N] Cấu hình nginx-release cho web; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│           ├── nginx-site.conf  # [N] Cấu hình nginx-site cho web; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│           ├── nginx.conf  # [N] Cấu hình nginx cho web; cần xem công cụ/caller nào nạp và overlay nào ghi đè.
│           ├── package-lock.json  # [V] Khóa cây phiên bản dependency npm để cài lặp lại.
│           ├── package.json  # [V] Dependency và script dev/build/test/lint của web.
│           ├── playwright.batch-mock.config.ts  # [N] Cấu hình build/test playwright.batch-mock.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.bulk-upload-mock.config.ts  # [N] Cấu hình build/test playwright.bulk-upload-mock.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.config.ts  # [N] Cấu hình build/test playwright.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.m5-browsers.config.ts  # [N] Cấu hình build/test playwright.m5-browsers.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.m5-mock.config.ts  # [N] Cấu hình build/test playwright.m5-mock.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.w7-m6-04.config.ts  # [N] Cấu hình build/test playwright.w7-m6-04.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── playwright.w8-m6-03.config.ts  # [N] Cấu hình build/test playwright.w8-m6-03.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           ├── README.md  # [T] Tài liệu Cấu hình hiện hành (01/12/2026); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│           ├── tsconfig.app.json  # [N] Metadata/cấu hình/dữ liệu tsconfig.app thuộc web; không mặc định là output runtime mới nhất.
│           ├── tsconfig.json  # [N] Metadata/cấu hình/dữ liệu tsconfig thuộc web; không mặc định là output runtime mới nhất.
│           ├── tsconfig.node.json  # [N] Metadata/cấu hình/dữ liệu tsconfig.node thuộc web; không mặc định là output runtime mới nhất.
│           ├── vite.config.ts  # [N] Cấu hình build/test vite.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
│           └── vite.firebase-sw.config.ts  # [N] Cấu hình build/test vite.firebase-sw.config thuộc web; kiểm import/điều kiện bật trước khi coi là runtime.
├── tests/  # Project kiểm thử và chương trình Checks ngoài mã ứng dụng.
│   ├── AURA.Analysis.BatchChecks/  # Nhóm AURA.Analysis.BatchChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.BatchChecks.csproj  # [N] Project .NET AURA.Analysis.BatchChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Analysis.CampaignChecks/  # Nhóm AURA.Analysis.CampaignChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.CampaignChecks.csproj  # [N] Project .NET AURA.Analysis.CampaignChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Analysis.JournalChecks/  # Nhóm AURA.Analysis.JournalChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.JournalChecks.csproj  # [N] Project .NET AURA.Analysis.JournalChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Analysis.JournalStateChecks/  # Nhóm AURA.Analysis.JournalStateChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.JournalStateChecks.csproj  # [N] Project .NET AURA.Analysis.JournalStateChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Analysis.PersistenceChecks/  # Nhóm AURA.Analysis.PersistenceChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.PersistenceChecks.csproj  # [N] Project .NET AURA.Analysis.PersistenceChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Analysis.StorageChecks/  # Nhóm AURA.Analysis.StorageChecks trong Analysis: ảnh/kết quả/review/mục cha; theo các tệp con.
│   │   ├── AURA.Analysis.StorageChecks.csproj  # [N] Project .NET AURA.Analysis.StorageChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Analysis: ảnh/kết quả/review; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.BackupRecovery.Checks/  # Nhóm AURA.BackupRecovery.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.BackupRecovery.Checks.csproj  # [N] Project .NET AURA.BackupRecovery.Checks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Billing.ReservationChecks/  # Nhóm AURA.Billing.ReservationChecks trong Billing: credit/thanh toán/mục cha; theo các tệp con.
│   │   ├── AURA.Billing.ReservationChecks.csproj  # [N] Project .NET AURA.Billing.ReservationChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Billing: credit/thanh toán; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.DevEnvironment.Checks/  # Nhóm AURA.DevEnvironment.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   └── Run-Checks.ps1  # [N] Kiểm thử/fixture cho Run-Checks trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.E2E.ReconciliationChecks/  # Nhóm AURA.E2E.ReconciliationChecks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.E2E.ReconciliationChecks.csproj  # [N] Project .NET AURA.E2E.ReconciliationChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.M1.RegressionTests/  # Nhóm AURA.M1.RegressionTests trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AdminDecisionTests.cs  # [N] Kiểm thử/fixture cho AdminDecisionTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditContractTests.cs  # [N] Kiểm thử/fixture cho AuditContractTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditDeliveryTests.cs  # [N] Kiểm thử/fixture cho AuditDeliveryTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditHttpTests.cs  # [N] Kiểm thử/fixture cho AuditHttpTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditMutationTests.cs  # [N] Kiểm thử/fixture cho AuditMutationTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditPersistenceTests.cs  # [N] Kiểm thử/fixture cho AuditPersistenceTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AuditUpgradeTests.cs  # [N] Kiểm thử/fixture cho AuditUpgradeTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AURA.M1.RegressionTests.csproj  # [N] Project .NET AURA.M1.RegressionTests: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── BillingTests.cs  # [N] Kiểm thử/fixture cho BillingTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── CameraGrantTests.cs  # [N] Kiểm thử/fixture cho CameraGrantTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── CatalogVersionTests.cs  # [N] Kiểm thử/fixture cho CatalogVersionTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Database.cs  # [N] Kiểm thử/fixture cho Database trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── DoctorNameSearchTests.cs  # [N] Kiểm thử/fixture cho DoctorNameSearchTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── GatewayHeaderTests.cs  # [N] Kiểm thử/fixture cho GatewayHeaderTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── MetricsTests.cs  # [N] Kiểm thử/fixture cho MetricsTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── NotificationAuthorityTokenTests.cs  # [N] Kiểm thử/fixture cho NotificationAuthorityTokenTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── NotificationDatabaseTlsTests.cs  # [N] Kiểm thử/fixture cho NotificationDatabaseTlsTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── NotificationTests.cs  # [N] Kiểm thử/fixture cho NotificationTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── PrivateStorageTests.cs  # [N] Kiểm thử/fixture cho PrivateStorageTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── PublisherRoleTests.cs  # [N] Kiểm thử/fixture cho PublisherRoleTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── RabbitTransportTests.cs  # [N] Kiểm thử/fixture cho RabbitTransportTests trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Monitoring.Checks/  # Nhóm AURA.Monitoring.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.Monitoring.Checks.csproj  # [N] Project .NET AURA.Monitoring.Checks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Notification.ConsultationChecks/  # Nhóm AURA.Notification.ConsultationChecks trong Notification: inbox/chat/push/mục cha; theo các tệp con.
│   │   ├── AURA.Notification.ConsultationChecks.csproj  # [N] Project .NET AURA.Notification.ConsultationChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── AuthorityChecks.cs  # [N] Kiểm thử/fixture cho AuthorityChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── CrossServiceSocketAndFcmChecks.cs  # [N] Kiểm thử/fixture cho CrossServiceSocketAndFcmChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── PrivacyDbChecks.cs  # [N] Kiểm thử/fixture cho PrivacyDbChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Program.cs  # [N] Kiểm thử/fixture cho Program trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── RepositoryChecks.cs  # [N] Kiểm thử/fixture cho RepositoryChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── RuleChecks.cs  # [N] Kiểm thử/fixture cho RuleChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Notification.CryptoChecks/  # Nhóm AURA.Notification.CryptoChecks trong Notification: inbox/chat/push/mục cha; theo các tệp con.
│   │   ├── AURA.Notification.CryptoChecks.csproj  # [N] Project .NET AURA.Notification.CryptoChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── DatabaseChecks.cs  # [N] Kiểm thử/fixture cho DatabaseChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Notification.InboxChecks/  # Nhóm AURA.Notification.InboxChecks trong Notification: inbox/chat/push/mục cha; theo các tệp con.
│   │   ├── AURA.Notification.InboxChecks.csproj  # [N] Project .NET AURA.Notification.InboxChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── AuthorityBoundaryChecks.cs  # [N] Kiểm thử/fixture cho AuthorityBoundaryChecks trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Notification: inbox/chat/push; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Profile.AuthorizationChecks/  # Nhóm AURA.Profile.AuthorizationChecks trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   ├── AURA.Profile.AuthorizationChecks.csproj  # [N] Project .NET AURA.Profile.AuthorizationChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Profile.ClinicMembershipChecks/  # Nhóm AURA.Profile.ClinicMembershipChecks trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   ├── AURA.Profile.ClinicMembershipChecks.csproj  # [N] Project .NET AURA.Profile.ClinicMembershipChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Profile.IdentityChecks/  # Nhóm AURA.Profile.IdentityChecks trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   ├── AURA.Profile.IdentityChecks.csproj  # [N] Project .NET AURA.Profile.IdentityChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Profile.MultiTenantChecks/  # Nhóm AURA.Profile.MultiTenantChecks trong Profile: clinic/bệnh nhân/quyền/mục cha; theo các tệp con.
│   │   ├── AURA.Profile.MultiTenantChecks.csproj  # [N] Project .NET AURA.Profile.MultiTenantChecks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── AuthorityChecks.cs  # [N] Kiểm thử/fixture cho AuthorityChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── ConcurrencyChecks.cs  # [N] Kiểm thử/fixture cho ConcurrencyChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── DatabaseChecks.cs  # [N] Kiểm thử/fixture cho DatabaseChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── HttpChecks.cs  # [N] Kiểm thử/fixture cho HttpChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── HttpErrorChecks.cs  # [N] Kiểm thử/fixture cho HttpErrorChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── IdentityConnectionChecks.cs  # [N] Kiểm thử/fixture cho IdentityConnectionChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── ParallelAccessChecks.cs  # [N] Kiểm thử/fixture cho ParallelAccessChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── PendingClinicDiscoveryChecks.cs  # [N] Kiểm thử/fixture cho PendingClinicDiscoveryChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Program.cs  # [N] Kiểm thử/fixture cho Program trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── SelfMedicalProfileChecks.cs  # [N] Kiểm thử/fixture cho SelfMedicalProfileChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── W7M601MultiTenantAuditChecks.cs  # [N] Kiểm thử/fixture cho W7M601MultiTenantAuditChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── W7M602ResolverBenchmark.cs  # [N] Kiểm thử/fixture cho W7M602ResolverBenchmark trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── W7M603PrivacyChecks.cs  # [N] Kiểm thử/fixture cho W7M603PrivacyChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── W7M603PrivacyDbChecks.cs  # [N] Kiểm thử/fixture cho W7M603PrivacyDbChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── W8M603DemoHttpDbChecks.cs  # [N] Kiểm thử/fixture cho W8M603DemoHttpDbChecks trong Profile: clinic/bệnh nhân/quyền; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.Redis.Checks/  # Nhóm AURA.Redis.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.Redis.Checks.csproj  # [N] Project .NET AURA.Redis.Checks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.ServiceAuth.Checks/  # Nhóm AURA.ServiceAuth.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.ServiceAuth.Checks.csproj  # [N] Project .NET AURA.ServiceAuth.Checks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── AURA.StressRunbook.Checks/  # Nhóm AURA.StressRunbook.Checks trong kiểm thử/Checks/mục cha; theo các tệp con.
│   │   ├── AURA.StressRunbook.Checks.csproj  # [N] Project .NET AURA.StressRunbook.Checks: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Kiểm thử/fixture cho Program trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
│   ├── Aura.Worker.Analysis.Tests/  # Nhóm Aura.Worker.Analysis.Tests trong Analysis Worker/mục cha; theo các tệp con.
│   │   ├── Processing/  # Nhóm Processing trong Analysis Worker/mục cha; theo các tệp con.
│   │   │   └── JobProcessorTests.cs  # [N] Kiểm thử/fixture cho JobProcessorTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Services/  # Nhóm Services trong Analysis Worker/mục cha; theo các tệp con.
│   │   │   ├── AiHttpClientAdmissionTests.cs  # [N] Kiểm thử/fixture cho AiHttpClientAdmissionTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── AiHttpClientStreamingTests.cs  # [N] Kiểm thử/fixture cho AiHttpClientStreamingTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── BlobStorageCompatibilityTests.cs  # [N] Kiểm thử/fixture cho BlobStorageCompatibilityTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   ├── ProfileResolveClientTests.cs  # [N] Kiểm thử/fixture cho ProfileResolveClientTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   │   └── ServiceTokenProviderTests.cs  # [N] Kiểm thử/fixture cho ServiceTokenProviderTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── AiResultValidatorTests.cs  # [N] Kiểm thử/fixture cho AiResultValidatorTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── Aura.Worker.Analysis.Tests.csproj  # [N] Project .NET Aura.Worker.Analysis.Tests: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── CanonicalOutboxTests.cs  # [N] Kiểm thử/fixture cho CanonicalOutboxTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── PostgresWorkerTests.cs  # [N] Kiểm thử/fixture cho PostgresWorkerTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   ├── TransportRecoveryTests.cs  # [N] Kiểm thử/fixture cho TransportRecoveryTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   │   └── WorkerServiceIdentityTests.cs  # [N] Kiểm thử/fixture cho WorkerServiceIdentityTests trong Analysis Worker; cần đọc setup để biết fake hay phụ thuộc thật.
│   └── research/  # Nhóm research trong kiểm thử/Checks/mục cha; theo các tệp con.
│       └── m4_compose_checks.cjs  # [N] Kiểm thử/fixture cho m4_compose_checks trong kiểm thử/Checks; cần đọc setup để biết fake hay phụ thuộc thật.
├── tools/  # Công cụ vận hành/đo kiểm .NET, không phải API nghiệp vụ thường trực.
│   ├── AURA.M1.ResolverBench/  # Nhóm AURA.M1.ResolverBench trong tools/mục cha; theo các tệp con.
│   │   ├── AURA.M1.ResolverBench.csproj  # [N] Project .NET AURA.M1.ResolverBench: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   ├── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc tools; theo caller và DI để xác định đường chạy.
│   │   └── README.md  # [T] Tài liệu Profile resolver benchmark (SCRUM-400); đọc phạm vi/ngày/commit, không coi mọi ghi nhận lịch sử là trạng thái hiện tại.
│   ├── AURA.PrivateStorage.Backup/  # Nhóm AURA.PrivateStorage.Backup trong tools/mục cha; theo các tệp con.
│   │   ├── AURA.PrivateStorage.Backup.csproj  # [N] Project .NET AURA.PrivateStorage.Backup: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│   │   └── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc tools; theo caller và DI để xác định đường chạy.
│   └── AURA.ServiceIdentity.Setup/  # Nhóm AURA.ServiceIdentity.Setup trong tools/mục cha; theo các tệp con.
│       ├── AURA.ServiceIdentity.Setup.csproj  # [N] Project .NET AURA.ServiceIdentity.Setup: framework, dependency và tham chiếu; đọc TargetFramework để biết phiên bản.
│       └── Program.cs  # [N] Điểm lắp host hoặc chạy công cụ Program thuộc tools; theo caller và DI để xác định đường chạy.
├── .dockerignore  # [V] Loại file khỏi Docker build context, giảm dữ liệu gửi vào build.
├── .env.example  # [V] Mẫu tên biến môi trường để cấu hình, không phải toàn bộ secret triển khai.
├── .gitattributes  # [V] Quy tắc Git cho nội dung như chuẩn hóa line ending.
├── .gitignore  # [V] Quy định file/thư mục Git bỏ qua; không tự xóa các file đó.
├── AURA.sln  # [V] Solution gom project .NET để mở, restore, build và test theo cấu hình.
├── compose.adr005.yaml  # [V] Overlay liên quan các quyết định triển khai ADR-005.
├── compose.camera-tls.yaml  # [V] Overlay liên quan TLS cho nhánh camera.
├── compose.capacity.local.yaml  # [V] Điều chỉnh capacity cho môi trường local theo cấu hình.
├── compose.capacity.yaml  # [V] Cấu hình ngân sách tài nguyên/capacity theo bài kiểm và triển khai.
├── compose.dev.yaml  # [V] Overlay phát triển; không mặc định là cấu hình demo hiện hành.
├── compose.monitoring.yaml  # [V] Stack Prometheus, Grafana, Alertmanager và exporter theo cấu hình riêng.
├── compose.pipeline.yaml  # [V] Nối cấu hình pipeline và các phụ thuộc giữa dịch vụ.
├── compose.research-aptos-candidate.yaml  # [V] Overlay thử candidate APTOS; không tự chứng minh được promote.
├── compose.research-avr.yaml  # [V] Bật dependency nghiên cứu CNN/AVR và gắn artifact AVR đã xác minh.
├── compose.research-integrated.yaml  # [V] Chọn ResNet34 A/aptos_a, gắn checkpoint và giới hạn pipeline tích hợp.
├── compose.security.yaml  # [V] Pin image theo digest trong cấu hình security của snapshot này.
├── compose.web-release.yaml  # [V] Overlay cho triển khai web release.
├── compose.workers.yaml  # [V] Bổ sung/cấu hình các service xử lý nền theo overlay.
├── compose.yaml  # [V] Stack Docker cơ sở: DB, cache, broker, storage và các dịch vụ theo khai báo.
├── global.json  # [V] Chọn .NET SDK cho CLI; không phải cấu hình AI.
├── QUY_TRINH_DEMO_SPRINT3.md  # [V] Runbook Sprint 3 lịch sử, cần đối chiếu runbook demo mới.
├── README.md  # [V] Cửa vào tài liệu dự án; đối chiếu ngày và bản mã trước khi dùng hướng dẫn.
├── requirements-contract.txt  # [V] Dependency Python cho công cụ kiểm hợp đồng API/schema.
└── Simulate-CameraCapture.bat  # [V] Điểm gọi script mô phỏng thiết bị gửi ảnh camera.
~~~

Đã kiểm tự động: số dòng lá khớp danh sách Git, không trùng đường dẫn, mỗi tệp có chú thích. Phân bố: 95 mục [V], 248 mục [T], 1439 mục [N]. Chưa đọc thẩm định toàn bộ mã, chưa chạy lại hệ thống trong lượt lập cây.
