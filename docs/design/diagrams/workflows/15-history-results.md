# 15. Xem kết quả, lịch sử và ảnh chú thích

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-3, FR-4, FR-6, FR-13, FR-14, FR-17, FR-18

## Activity

![Activity — Xem kết quả, lịch sử và ảnh chú thích](../svg/15-history-results-activity.svg)

[Mở HTML](../html/15-history-results-activity.html) · [PlantUML](../plantuml/15-history-results-activity.puml)

## Sequence

![Sequence — Xem kết quả, lịch sử và ảnh chú thích](../svg/15-history-results-sequence.svg)

[Mở HTML](../html/15-history-results-sequence.html) · [PlantUML](../plantuml/15-history-results-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Còn quyền trên case?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Patient / Doctor / Web → Analysis API | GET /api/v1/analyses/{analysisId} |
| Trước điều kiện | Analysis API → Profile API | Quyền hiện hành và owner/tenant binding |
| CÓ | Analysis API → DB + Private Blob | Result/review version và metadata |
| CÓ | Analysis API → Patient / Doctor / Web | Processing/review status; AVR null không thành 0 |
| CÓ | Patient / Doctor / Web → Analysis API | GET /api/v1/analyses/patients/{patientId}/history |
| CÓ | Patient / Doctor / Web → Analysis API | GET /analyses/{id}/files/{fileId}/access rồi /content |
| CÓ | Analysis API → Profile API | Kiểm lại quyền trước stream và audit |
| CÓ | Analysis API → Patient / Doctor / Web | Không trả SAS/public object key |
| KHÔNG | Analysis API → Patient / Doctor / Web | 403/404; không lộ bản ghi ngoài phạm vi |

## Ràng buộc và ngoại lệ

- History toàn patient cần patient-wide assignment; case-only assignment không cấp quyền lịch sử toàn bộ.
- Cursor beforeId + limit, đọc limit+1 để xác định trang tiếp; UI cần giữ model/config của từng kết quả.
- Artifact GRAD_CAM theo FOV384, không kéo geometry crop224 lịch sử thành full-native.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs:82](../../../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs#L82)
- [src/services/AURA.Analysis.Api/Upload/PatientHistoryService.cs:18](../../../../src/services/AURA.Analysis.Api/Upload/PatientHistoryService.cs#L18)
- [src/services/AURA.Analysis.Api/Upload/FileAccessService.cs:61](../../../../src/services/AURA.Analysis.Api/Upload/FileAccessService.cs#L61)

[Về danh mục](../README.md)
