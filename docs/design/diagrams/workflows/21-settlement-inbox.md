# 21. Inbox đối soát tài chính từ terminal event

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Inbox đối soát tài chính từ terminal event](../svg/21-settlement-inbox-activity.svg)

[Mở HTML](../html/21-settlement-inbox-activity.html) · [PlantUML](../plantuml/21-settlement-inbox-activity.puml)

## Sequence

![Sequence — Inbox đối soát tài chính từ terminal event](../svg/21-settlement-inbox-sequence.svg)

[Mở HTML](../html/21-settlement-inbox-sequence.html) · [PlantUML](../plantuml/21-settlement-inbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Outcome đủ bằng chứng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Billing Worker | analysis.completed/failed |
| Trước điều kiện | Billing Worker → Billing DB / Inbox | Unique consumer/event; hash payload |
| Trước điều kiện | Billing Worker → RabbitMQ | ACK sau ingest, chưa chờ settlement |
| Trước điều kiện | Billing Worker → Analysis Resolver | POST /internal/v1/analysis/settlements/resolve |
| CÓ | Analysis Resolver → Billing Worker | Bound tenant/analysis/reservation/generation; nonmock |
| CÓ | Billing Worker → Billing DB / Inbox | Capture/release + complete inbox cùng transaction |
| KHÔNG | Analysis Resolver → Billing Worker | Active/dependency/inconsistent outcome |
| KHÔNG | Billing Worker → Billing DB / Inbox | Backoff; age chỉ chọn candidate, không tự refund |

## Ràng buộc và ngoại lệ

- Event chỉ là trigger; quyết định tiền dựa resolver authoritative, không tin payload để debit/refund.
- NO_RESERVATION -> IGNORED; inconsistent/mock -> HOLD; đối soát stale cũng cần terminal evidence.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs:85](../../../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs#L85)
- [src/services/AURA.Billing.Api/Data/SettlementInboxRepository.cs:288](../../../../src/services/AURA.Billing.Api/Data/SettlementInboxRepository.cs#L288)
- [src/services/AURA.Billing.Api/Services/StaleReservationReconciliationService.cs:39](../../../../src/services/AURA.Billing.Api/Services/StaleReservationReconciliationService.cs#L39)

[Về danh mục](../README.md)
