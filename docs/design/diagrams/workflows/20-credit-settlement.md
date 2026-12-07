# 20. Reserve, capture và release credit phân tích

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Reserve, capture và release credit phân tích](../svg/20-credit-settlement-activity.svg)

[Mở HTML](../html/20-credit-settlement-activity.html) · [PlantUML](../plantuml/20-credit-settlement-activity.puml)

## Sequence

![Sequence — Reserve, capture và release credit phân tích](../svg/20-credit-settlement-sequence.svg)

[Mở HTML](../html/20-credit-settlement-sequence.html) · [PlantUML](../plantuml/20-credit-settlement-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Có credit và đúng generation?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis API → Billing API | POST /internal/v1/billing/reservations; UUID key |
| Trước điều kiện | Billing API → Profile Authority | Authoritative ANALYSIS_CREATE, tenant và actor |
| CÓ | Billing API → Billing DB | Wallet -1; RESERVE ledger -1; generation hợp lệ |
| CÓ | Billing API → Analysis API | ReservationId + generation |
| CÓ | Analysis API → Billing API | Capture/release có bằng chứng authoritative outcome |
| CÓ | Billing API → Billing DB | CAPTURE ledger 0 hoặc RELEASE wallet +1 |
| CÓ | Billing API → Analysis API | Same key/payload replay an toàn |
| KHÔNG | Billing API → Analysis API | 402 thiếu credit; 409 generation/key/state conflict |

## Ràng buộc và ngoại lệ

- Reserve đã trừ credit; capture không trừ lần nữa. Release chỉ cộng lại reservation đang RESERVED.
- Terminal settlement thực tế qua inbox/Analysis resolver (hình tiếp theo); direct compensation chỉ dùng trong abort có bằng chứng.
- Các route capture/release trực tiếp kiểm service scope, key và binding. Luồng terminal event dùng inbox/resolver để lấy authoritative outcome; không tuyên bố mọi route trực tiếp tự gọi resolver.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:40](../../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L40)
- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:657](../../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L657)
- [src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs:163](../../../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs#L163)

[Về danh mục](../README.md)
