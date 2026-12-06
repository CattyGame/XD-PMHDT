# 18. Chọn gói dịch vụ và tạo đơn hàng

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-11, FR-12, FR-28

## Activity

![Activity — Chọn gói dịch vụ và tạo đơn hàng](../svg/18-purchase-order-activity.svg)

[Mở HTML](../html/18-purchase-order-activity.html) · [PlantUML](../plantuml/18-purchase-order-activity.puml)

## Sequence

![Sequence — Chọn gói dịch vụ và tạo đơn hàng](../svg/18-purchase-order-sequence.svg)

[Mở HTML](../html/18-purchase-order-sequence.html) · [PlantUML](../plantuml/18-purchase-order-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Giá/key còn hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người mua / Web → Billing API | GET /api/v1/billing/packages |
| Trước điều kiện | Billing API → Người mua / Web | Active package + priceVersionId |
| Trước điều kiện | Người mua / Web → Billing API | POST /api/v1/billing/orders; UUID Idempotency-Key |
| Trước điều kiện | Billing API → Profile Authority | Resolve authoritative tenant/owner |
| Trước điều kiện | Billing API → Billing DB | Read active price version và idempotency fingerprint trước khi insert order |
| CÓ | Billing API → Billing DB | Price/name/credit/environment snapshot bất biến |
| CÓ | Billing API → Người mua / Web | New/replayed order; Web tới /billing/pay/{orderId} |
| KHÔNG | Billing API → Người mua / Web | ERR_PRICE_VERSION_CHANGED hoặc ERR_IDEMPOTENCY_CONFLICT |

## Ràng buộc và ngoại lệ

- Web giữ nguyên intent key nếu POST kết quả chưa rõ; không tự tạo key mới gây đơn trùng.
- Order lưu snapshot giá; admin đổi giá sau đó không sửa đơn đã tạo.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Services/OrderService.cs:39](../../../../src/services/AURA.Billing.Api/Services/OrderService.cs#L39)
- [src/services/AURA.Billing.Api/Data/OrderRepository.cs:141](../../../../src/services/AURA.Billing.Api/Data/OrderRepository.cs#L141)
- [src/web/aura-web/src/pages/billing/BillingPage.tsx:117](../../../../src/web/aura-web/src/pages/billing/BillingPage.tsx#L117)

[Về danh mục](../README.md)
