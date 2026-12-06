# 19. Thanh toán Sandbox và cộng credit một lần

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-11, FR-12, FR-28

## Activity

![Activity — Thanh toán Sandbox và cộng credit một lần](../svg/19-sandbox-payment-activity.svg)

[Mở HTML](../html/19-sandbox-payment-activity.html) · [PlantUML](../plantuml/19-sandbox-payment-activity.puml)

## Sequence

![Sequence — Thanh toán Sandbox và cộng credit một lần](../svg/19-sandbox-payment-sequence.svg)

[Mở HTML](../html/19-sandbox-payment-sequence.html) · [PlantUML](../plantuml/19-sandbox-payment-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** SUCCESS hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người mua / Web → Billing API | POST /api/v1/billing/sandbox/pay; TEST order |
| Trước điều kiện | Billing API → Billing API | Cùng callback processor như /billing/payments/callback |
| Trước điều kiện | Billing API → Redis Lock | Redis lock + DB row lock |
| CÓ | Billing API → Billing DB | Order COMPLETED + payment SUCCESS + CREDIT ledger + wallet |
| CÓ | Billing API → Payment Outbox | Payment obligation trong cùng commit |
| CÓ | Billing API → Người mua / Web | Replay đơn COMPLETED không cộng credit lần hai |
| KHÔNG | Billing API → Billing DB | PENDING giữ nguyên; FAILED/mismatch có thể CANCELLED |
| KHÔNG | Billing API → Người mua / Web | Sandbox trả HTTP 200 kèm domain outcome; callback trực tiếp trả 409 khi contention |

## Ràng buộc và ngoại lệ

- Đây là SANDBOX_MOCK trong môi trường TEST; không phải cổng ngân hàng LIVE.
- HMAC ký timestamp nhưng code hiện không kiểm freshness của timestamp; không mô tả anti-replay theo thời gian chưa có.
- Idempotent DB transition ngăn cộng credit hai lần cho order COMPLETED.
- Trước khi mô phỏng Sandbox: current account + BILLING_MANAGE + authoritative tenant matching được kiểm. HMAC không thay purchaser authorization.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Program.cs:434](../../../../src/services/AURA.Billing.Api/Program.cs#L434)
- [src/services/AURA.Billing.Api/Services/OrderService.cs:89](../../../../src/services/AURA.Billing.Api/Services/OrderService.cs#L89)
- [src/services/AURA.Billing.Api/Data/OrderRepository.cs:201](../../../../src/services/AURA.Billing.Api/Data/OrderRepository.cs#L201)

[Về danh mục](../README.md)
