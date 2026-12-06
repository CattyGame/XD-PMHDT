# 16. Bác sĩ đánh giá kết quả với version binding

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-14, FR-15, FR-16

## Activity

![Activity — Bác sĩ đánh giá kết quả với version binding](../svg/16-doctor-review-activity.svg)

[Mở HTML](../html/16-doctor-review-activity.html) · [PlantUML](../plantuml/16-doctor-review-activity.puml)

## Sequence

![Sequence — Bác sĩ đánh giá kết quả với version binding](../svg/16-doctor-review-sequence.svg)

[Mở HTML](../html/16-doctor-review-sequence.html) · [PlantUML](../plantuml/16-doctor-review-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** BaseVersion còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Web → Analysis API | GET /api/v1/doctor/worklist; clinicContextId |
| Trước điều kiện | Analysis API → Profile API | DOCTOR role + current assignment |
| Trước điều kiện | Doctor / Web → Analysis API | POST /api/v1/doctor/analyses/{analysisId}/reviews; BaseVersion |
| Trước điều kiện | Analysis API → Profile API | Sau POST review: resolve lại DOCTOR_REVIEW, không tái dùng worklist grant |
| Trước điều kiện | Analysis API → Analysis DB | COMPLETED + latest result; compare BaseVersion |
| CÓ | Analysis API → Analysis DB | Immutable review gắn AI result; image review_status REVIEWED |
| CÓ | Analysis API → Doctor / Web | Kết quả review không ghi đè AI result |
| KHÔNG | Analysis API → Doctor / Web | 409 ERR_CONCURRENT_REVIEW; không last-write-wins |

## Ràng buộc và ngoại lệ

- Approve và correction đều ghi image.review_status=REVIEWED; PDF/report projection mới diễn giải correction thành CORRECTION_REQUIRED.
- Correction yêu cầu reason và LOW/MODERATE/HIGH; approve có thể có doctor ICDR. AI không tự tạo ICDR.
- Repository review không phát analysis.reviewed outbox event; sơ đồ không thêm event này.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs:56](../../../../src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs#L56)
- [src/services/AURA.Analysis.Api/Upload/PostgresDoctorReviewRepository.cs:81](../../../../src/services/AURA.Analysis.Api/Upload/PostgresDoctorReviewRepository.cs#L81)
- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:95](../../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L95)

[Về danh mục](../README.md)
