# 32. Xuất campaign và thống kê nghiên cứu

**Nhóm:** Nghiên cứu · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-7, FR-26, FR-30

## Activity

![Activity — Xuất campaign và thống kê nghiên cứu](../svg/32-research-export-activity.svg)

[Mở HTML](../html/32-research-export-activity.html) · [PlantUML](../plantuml/32-research-export-activity.puml)

## Sequence

![Sequence — Xuất campaign và thống kê nghiên cứu](../svg/32-research-export-sequence.svg)

[Mở HTML](../html/32-research-export-sequence.html) · [PlantUML](../plantuml/32-research-export-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Scope/consent hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người được cấp quyền → Analysis Export API | POST /api/v1/research/exports hoặc /campaigns/{id}/reports |
| Trước điều kiện | Analysis Export API → Profile Authority | RESEARCH_EXPORT hoặc CAMPAIGN_MANAGE; purpose |
| CÓ | Analysis Export API → DB + Private Blob | Đúng tenant/patient/result/model/config/review |
| CÓ | Analysis Export API → DB + Private Blob | Pseudonymize; safe CSV/PDF; private bytes + audit |
| CÓ | Analysis Export API → Người được cấp quyền | Export được render trong request; receipt có thể COMPLETED |
| CÓ | Người được cấp quyền → Analysis Export API | GET /api/v1/reports/{reportId}/content |
| CÓ | Analysis Export API → Profile Authority | Current scope vẫn bao phủ mọi snapshot patient |
| CÓ | Analysis Export API → Người được cấp quyền | Private report trong hạn |
| KHÔNG | Analysis Export API → Người được cấp quyền | includeMasks=true bị cấm; scope đổi/conflict hoặc không có quyền |

## Ràng buộc và ngoại lệ

- Research export là thống kê tối thiểu, không phải ảnh/mask training dataset hay job retraining.
- Giới hạn <500 authorized patient IDs và <=10000 rows; scope lạ không được tự fallback all-tenant.
- FR-19/30 chỉ được mô tả đúng phần code hiện có; không sửa trạng thái nghiệm thu SRS lịch sử.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/ExportEndpoints.cs:11](../../../../src/services/AURA.Analysis.Api/Http/ExportEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Exports/ExportService.cs:51](../../../../src/services/AURA.Analysis.Api/Exports/ExportService.cs#L51)

[Về danh mục](../README.md)
