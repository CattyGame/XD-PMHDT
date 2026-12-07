# 31. Phản hồi bác sĩ gắn đúng kết quả AI

**Nhóm:** Nghiên cứu · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-19

## Activity

![Activity — Phản hồi bác sĩ gắn đúng kết quả AI](../svg/31-doctor-feedback-activity.svg)

[Mở HTML](../html/31-doctor-feedback-activity.html) · [PlantUML](../plantuml/31-doctor-feedback-activity.puml)

## Sequence

![Sequence — Phản hồi bác sĩ gắn đúng kết quả AI](../svg/31-doctor-feedback-sequence.svg)

[Mở HTML](../html/31-doctor-feedback-sequence.html) · [PlantUML](../plantuml/31-doctor-feedback-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Snapshot còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Web → Analysis API | POST /api/v1/analyses/{analysisId}/feedback |
| Trước điều kiện | Analysis API → Profile Authority | Role + assignment hiện hành |
| Trước điều kiện | Analysis API → Analysis DB | Result ID/model/review version khớp current result |
| CÓ | Analysis API → Analysis DB | Lưu kind/comment cùng provenance |
| CÓ | Analysis API → Doctor / Web | 201 receipt |
| KHÔNG | Analysis API → Doctor / Web | 409 ERR_CONFLICT; không gắn phản hồi vào model sai |

## Ràng buộc và ngoại lệ

- Kinds: SEGMENTATION, VESSEL_TYPE, CALIBER, QUALITY, OTHER.
- Thu feedback không chạy retraining và không tự chuyển đầu ra máy thành nhãn bác sĩ/ground truth.
- Research export chỉ có summary ẩn danh, chặn raw mask khi chưa có nguồn chấp thuận. Feedback/comment và review TEST/SYNTHETIC không là bộ nhãn train; cần curator duyệt quyền dùng, nhãn và split rồi mới train/evaluate/rollout.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/FeedbackEndpoints.cs:11](../../../../src/services/AURA.Analysis.Api/Http/FeedbackEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Feedback/FeedbackService.cs:18](../../../../src/services/AURA.Analysis.Api/Feedback/FeedbackService.cs#L18)
- [src/services/AURA.Analysis.Api/Feedback/PostgresFeedbackRepository.cs:8](../../../../src/services/AURA.Analysis.Api/Feedback/PostgresFeedbackRepository.cs#L8)

[Về danh mục](../README.md)
