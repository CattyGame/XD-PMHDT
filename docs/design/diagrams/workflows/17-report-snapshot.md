# 17. Tạo PDF/CSV/ZIP và tải snapshot bảo vệ

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-7, FR-26

## Activity

![Activity — Tạo PDF/CSV/ZIP và tải snapshot bảo vệ](../svg/17-report-snapshot-activity.svg)

[Mở HTML](../html/17-report-snapshot-activity.html) · [PlantUML](../plantuml/17-report-snapshot-activity.puml)

## Sequence

![Sequence — Tạo PDF/CSV/ZIP và tải snapshot bảo vệ](../svg/17-report-snapshot-sequence.svg)

[Mở HTML](../html/17-report-snapshot-sequence.html) · [PlantUML](../plantuml/17-report-snapshot-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Nguồn/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Analysis API | POST /api/v1/analyses/{analysisId}/reports hoặc /batches/{id}/reports |
| Trước điều kiện | Analysis API → Profile API | Analysis/batch authority hiện hành |
| Trước điều kiện | Analysis API → DB + Private Blob | Result/review versions; original/overlay SHA |
| CÓ | Analysis API → DB + Private Blob | Render PDF/CSV/ZIP; private bytes + metadata expiry 15 phút |
| CÓ | Analysis API → Người dùng / Web | Protected API URL; không public SAS |
| CÓ | Người dùng / Web → Analysis API | GET /api/v1/reports/{reportId}/content |
| CÓ | Analysis API → Profile API | Requester/clinic/expiry và authority hiện hành |
| CÓ | Analysis API → Người dùng / Web | Audit thành công rồi stream bytes |
| KHÔNG | Analysis API → Người dùng / Web | Nguồn đã đổi/chưa terminal/không có result; nêu lỗi |

## Ràng buộc và ngoại lệ

- Report expiry không làm mất AI result gốc; người có quyền có thể tạo snapshot mới.
- Lost DB acknowledgment không được xóa blob có thể đã được tham chiếu.
- DICOM/FHIR chưa triển khai; không gắn nhãn PDF/CSV là định dạng y tế chuẩn đó.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:63](../../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L63)
- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:240](../../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L240)

[Về danh mục](../README.md)
