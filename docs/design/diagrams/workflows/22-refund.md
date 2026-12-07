# 22. Hoàn credit có bằng chứng và chống lặp

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Hoàn credit có bằng chứng và chống lặp](../svg/22-refund-activity.svg)

[Mở HTML](../html/22-refund-activity.html) · [PlantUML](../plantuml/22-refund-activity.puml)

## Sequence

![Sequence — Hoàn credit có bằng chứng và chống lặp](../svg/22-refund-sequence.svg)

[Mở HTML](../html/22-refund-sequence.html) · [PlantUML](../plantuml/22-refund-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Refund được phép?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Admin / Analysis → Billing API | POST /api/v1/admin/billing/reservations/batch-refund hoặc internal |
| Trước điều kiện | Billing API → Analysis Resolver | Internal phải resolve exact terminal RELEASE; admin audit alternative |
| CÓ | Billing API → Billing DB | Sorted IDs; derived per-item idempotency key |
| CÓ | Billing API → Billing DB | RESERVED -> RELEASED; CAPTURED append ADJUSTMENT |
| CÓ | Billing API → Admin / Analysis | Per-item: RELEASED / REFUNDED / ALREADY_REFUNDED / ALREADY_RELEASED |
| KHÔNG | Billing API → Admin / Analysis | Internal preflight lỗi -> từ chối toàn batch trước mutation; per-item results sau preflight/repository/admin path |

## Ràng buộc và ngoại lệ

- Refund CAPTURED giữ reservation ở CAPTURED và thêm ADJUSTMENT; không đổi state thành RELEASED.
- Mỗi reservation refund full units; không phải hoàn tiền ngân hàng. Một REFUND adjustment ngăn refund lại bằng key mới.
- Internal preflight abort toàn request khi thiếu reservation/scope/evidence hoặc evidence mismatch; không tự bỏ qua item sai rồi vẫn refund các item còn lại ở giai đoạn này.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Program.cs:724](../../../../src/services/AURA.Billing.Api/Program.cs#L724)
- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:285](../../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L285)

[Về danh mục](../README.md)
