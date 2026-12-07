# 13. AI tích hợp đã bật: mạch, AVR và DR

**Nhóm:** AI · **Phạm vi source:** `IMPLEMENTED_CONFIGURED_PROFILE` · **SRS:** FR-3, FR-4, FR-5

## Activity

![Activity — AI tích hợp đã bật: mạch, AVR và DR](../svg/13-ai-inference-activity.svg)

[Mở HTML](../html/13-ai-inference-activity.html) · [PlantUML](../plantuml/13-ai-inference-activity.puml)

## Sequence

![Sequence — AI tích hợp đã bật: mạch, AVR và DR](../svg/13-ai-inference-sequence.svg)

[Mở HTML](../html/13-ai-inference-sequence.html) · [PlantUML](../plantuml/13-ai-inference-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Ảnh đủ chất lượng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis Worker → FastAPI / Runtime | POST /api/v1/analyze; admission + pinned config |
| Trước điều kiện | FastAPI / Runtime → FastAPI / Runtime | Decode RGB; chất lượng ảnh; đúng modality |
| CÓ | FastAPI / Runtime → Frangi + AVR | Frangi trước; RRWNet RITE + LU-Net nếu integrated enabled |
| CÓ | Frangi + AVR → FastAPI / Runtime | AVR đo được hoặc null + unavailable_reason |
| CÓ | FastAPI / Runtime → ResNet34 A | FOV pad384; verified A checkpoint |
| CÓ | ResNet34 A → FastAPI / Runtime | DR/NO_DR + xác suất nghiên cứu; Grad-CAM384 |
| CÓ | FastAPI / Runtime → Analysis Worker | Research payload; risk_available=false |
| KHÔNG | FastAPI / Runtime → Analysis Worker | HTTP 422; worker ghi LOW_QUALITY |

## Ràng buộc và ngoại lệ

- Toàn bộ hình này có tiền điều kiện AURA_INTEGRATED_RESEARCH_ENABLED=true. Nhánh plain Frangi của endpoint là cấu hình khác, không được đồng nhất với luồng này.
- Luồng đầy đủ cần AURA_INTEGRATED_RESEARCH_ENABLED=true, như cấu hình demo; plain Frangi không chạy toàn bộ nhánh.
- AVR không đủ sáu động mạch và sáu tĩnh mạch: measurement_available=false; AVR/CRAE/CRVE=null; vẫn chạy DR và có thể COMPLETED.
- NO_DR không đồng nghĩa mắt khỏe/nguy cơ thấp. Không phân độ ICDR 5 mức bằng ResNet34 A.
- AI Core trả bằng chứng DR/AVR; ClinicalDecisionSupport tại Analysis API mới dựng nhận định DR nghiên cứu theo hash/model/geometry. clinicalRiskAvailable=false; RET V2 chưa được promote.

## Truy vết mã nguồn

- [src/ai-core/app/main.py:530](../../../../src/ai-core/app/main.py#L530)
- [src/ai-core/app/services/integrated_inference.py:23](../../../../src/ai-core/app/services/integrated_inference.py#L23)
- [src/ai-core/app/services/avr_service.py:299](../../../../src/ai-core/app/services/avr_service.py#L299)
- [src/ai-core/app/services/dr_aptos_service.py:13](../../../../src/ai-core/app/services/dr_aptos_service.py#L13)

[Về danh mục](../README.md)
