# 08. Quản lý chiến dịch và gắn batch

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-24, FR-25, FR-26

## Activity

![Activity — Quản lý chiến dịch và gắn batch](../svg/08-campaign-activity.svg)

[Mở HTML](../html/08-campaign-activity.html) · [PlantUML](../plantuml/08-campaign-activity.puml)

## Sequence

![Sequence — Quản lý chiến dịch và gắn batch](../svg/08-campaign-sequence.svg)

[Mở HTML](../html/08-campaign-sequence.html) · [PlantUML](../plantuml/08-campaign-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Có CAMPAIGN_MANAGE?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin / Web → Analysis API | POST /api/v1/campaigns?clinicContextId=... |
| Trước điều kiện | Analysis API → Profile API | CAMPAIGN_MANAGE; không SYSTEM_ADMIN bypass |
| CÓ | Analysis API → Analysis DB | Validate name/date/target; insert campaign |
| CÓ | Analysis API → Clinic Admin / Web | 201 |
| CÓ | Clinic Admin / Web → Analysis API | POST /api/v1/campaigns/{campaignId}/batches |
| CÓ | Analysis API → Analysis DB | Sau POST link: khóa campaign và batch; same tenant; CLOSED ->409, missing/cross-tenant ->404 |
| CÓ | Clinic Admin / Web → Analysis API | GET /api/v1/campaigns/{campaignId}/summary; status update qua PATCH |
| KHÔNG | Analysis API → Clinic Admin / Web | 403 không có CAMPAIGN_MANAGE; dependency 503 |

## Ràng buộc và ngoại lệ

- Các status PLANNED/IN_PROGRESS/COMPLETED/CLOSED được chấp nhận; source chưa áp transition graph chặt hơn.
- Xuất báo cáo campaign có snapshot riêng trong hình xuất dữ liệu; summary không thay doctor review.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/CampaignEndpoints.cs:13](../../../../src/services/AURA.Analysis.Api/Http/CampaignEndpoints.cs#L13)
- [src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs:143](../../../../src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs#L143)
- [src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs:182](../../../../src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs#L182)

[Về danh mục](../README.md)
