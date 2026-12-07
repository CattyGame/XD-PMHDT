# 30. Quản trị gói dịch vụ và phiên bản giá

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-34, FR-35

## Activity

![Activity — Quản trị gói dịch vụ và phiên bản giá](../svg/30-admin-catalog-activity.svg)

[Mở HTML](../html/30-admin-catalog-activity.html) · [PlantUML](../plantuml/30-admin-catalog-activity.puml)

## Sequence

![Sequence — Quản trị gói dịch vụ và phiên bản giá](../svg/30-admin-catalog-sequence.svg)

[Mở HTML](../html/30-admin-catalog-sequence.html) · [PlantUML](../plantuml/30-admin-catalog-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Version/key khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Billing API | GET /api/v1/admin/billing/packages |
| Trước điều kiện | System Admin → Billing API | POST .../{id}/price-versions; UUID key + reason + version |
| Trước điều kiện | Billing API → Billing DB | Advisory lock; replay fingerprint và version |
| CÓ | Billing API → Billing DB | Retire prior ACTIVE; insert ACTIVE + publication + audit |
| CÓ | Billing API → System Admin | 201 mới / 200 replay |
| KHÔNG | Billing API → System Admin | 409; không thay đổi giá tùy tiện |

## Ràng buộc và ngoại lệ

- Retire package qua PATCH .../{id}/status, hiện nhận RETIRED. Existing order giữ immutable price snapshot.
- Admin finance summary là read-only tổng hợp; không suy ra đã có payout hoặc bank refund.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/BillingCatalogEndpoints.cs:22](../../../../src/services/AURA.Billing.Api/BillingCatalogEndpoints.cs#L22)
- [src/services/AURA.Billing.Api/Data/PackageRepository.cs:128](../../../../src/services/AURA.Billing.Api/Data/PackageRepository.cs#L128)

[Về danh mục](../README.md)
