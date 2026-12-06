# Luồng NiFi từ khi người vận hành bắt đầu gửi ảnh

**Đối chiếu source ngày 06/12/2026.** Đây là bản mô tả flow cấu hình, không phải bằng chứng profile NiFi đang chạy trên bộ demo 13 service.

## 1. Từ người dùng đến kết quả AI

![Luồng gửi ảnh toàn hệ thống](01-gui-anh-toan-he-thong.svg)

[Mở hình HTML](01-gui-anh-toan-he-thong.html)

Người dùng upload trên Web đi thẳng vào Gateway/Analysis qua manifest → PUT item → finalize. Người vận hành camera/simulator có thể gửi ảnh vào nhánh NiFi; hai đường gặp nhau tại durable admission của Analysis. Sau đó outbox → RabbitMQ → Worker → AI Core → kết quả riêng tư → Web đọc qua API có quyền.

## 2. Bên trong NiFi

![Các bước xử lý NiFi](02-luong-xu-ly-trong-nifi.svg)

[Mở hình HTML](02-luong-xu-ly-trong-nifi.html)

| Bước | Processor/source hiện hành | Nội dung |
|---|---|---|
| Nhận dữ liệu | HTTPS ingress và `ListenHTTP-CameraSimulator` | Camera gửi JSON có ảnh Base64, metadata và chữ ký thiết bị tới `/ingest/camera`. TLS ingress tùy chọn proxy tới listener nội bộ 8081. |
| Metadata | `EvaluateJsonPath-Metadata` → `RouteOnAttribute-Validation` | Trích request/patient/device/modality/eye; route FUNDUS hợp lệ. Route validation invalid/unmatched và Evaluate failure đi Quarantine. Riêng relationship `unmatched` của EvaluateJsonPath được cấu hình auto-terminate; không coi mọi lỗi đều đã được lưu cách ly. |
| Kiểm ảnh | `ExecuteScript-ValidateImage` | Base64 chuẩn; decode JPEG/PNG thật bằng ImageIO; kích thước/pixel hợp lệ; SHA-256. Giới hạn script: ảnh tối đa 10 MiB, 16 triệu pixel; giới hạn ingress có thể chặt hơn. |
| Kiểm thiết bị và đóng gói | `ExecuteScript-PrepareMultipart` | Verify HMAC riêng từng device, gắn tenant/clinic/patient/request/ảnh vào dữ liệu ký. Chuẩn bị multipart; key giữ nguyên `request_id`. |
| Gửi API | `Send-Camera-To-Gateway` | Xin service JWT từ Identity, gọi `POST /api/v1/analyses/camera`; Analysis/Profile kiểm registry và delegation hiện hành. |
| Nhận 202 | Sender kiểm receipt | So request/device/version/hash/count/status/IDs/acceptedAt. Chỉ receipt khớp mới chuyển sang `Accepted-Camera-Receipt`. |
| Thất bại | `Route-Camera-Retry` → `Bounded-Camera-Retry-Delivery-v2` | Retry network, 5xx, 401, 408, 429 hoặc 409 có `ERR_REQUEST_IN_PROGRESS`; tối đa 10 lượt, giữ key/bytes. Lỗi không retry được hoặc hết lượt vào Quarantine. |
| Cách ly | `UpdateAttribute-Quarantine` → `PutFile-QuarantinePersistence` | Ghi lý do và lưu file lỗi. Không biến lỗi tiếp nhận thành kết quả AI thành công. |

**HTTP 200 từ ListenHTTP chỉ xác nhận NiFi đã nhận request. HTTP 202 từ Analysis xác nhận tiếp nhận bền vững. Cả hai đều chưa có nghĩa AI đã phân tích xong.** Kết quả sau đó được đọc qua status/result API của ứng dụng.

Flow v2 hiện dùng sender script, không có processor `InvokeHTTP-PostToGateway` hoặc `Deduplicate-By-Hash` như mô tả Sprint cũ. Chống lặp authoritative nằm ở key/receipt và durable admission của backend; không thêm một cache hash tưởng tượng vào sơ đồ.

## 3. Reporting sau tiếp nhận

![Luồng ghi nhận Reporting](03-reporting-receipt.svg)

[Mở hình HTML](03-reporting-receipt.html)

`Record-Camera-Receipt-Safe-v2` kiểm receipt contract/SQL arguments và dùng prepared statement `CALL reporting.record_camera_receipt(...)`. Kết quả commit rõ ràng, cleanup thành công mới đi `Recorded-Receipt`. Lỗi transient chưa commit và cleanup sạch mới được retry Reporting. Commit chưa rõ, contract sai hoặc lỗi cần đối soát đi `Reporting-Reconcile`; hết lượt retry đi `Reporting-Exhausted`.

Reporting retry xử lý receipt hiện có, không gọi gửi lại ảnh lên Gateway. Receipt COMMITTED không phải trạng thái AI COMPLETED và không phải đồng bộ toàn bộ hồ sơ bệnh nhân.

## 4. Sequence: camera gửi ảnh qua NiFi

![Tuần tự gửi ảnh qua NiFi](04-camera-nifi-sequence.svg)

[Mở HTML](04-camera-nifi-sequence.html) · [Nguồn PlantUML](04-camera-nifi-sequence.puml)

| Thứ tự | Trao đổi | Ý nghĩa |
|---|---|---|
| 1 | Camera → NiFi: POST `/ingest/camera` | Gửi metadata, ảnh Base64 và chữ ký thiết bị. |
| 2 | NiFi → Camera: HTTP 200 | Listener nhận request; chưa xác nhận Analysis tiếp nhận và chưa có kết quả AI. |
| 3 | NiFi xử lý cục bộ | Metadata, FUNDUS, decode ảnh/SHA-256, xác minh HMAC và chuẩn bị multipart. Dữ liệu/chữ ký sai dừng trước call backend theo routing đã mô tả ở hình 02. |
| 4–5 | NiFi ↔ Identity: service token | Xin JWT `aura-profile` / `profile:camera` bằng service credentials; token lỗi đi sender retry, không gửi request Analysis với token giả. |
| 6–7 | NiFi ↔ Gateway/Analysis: camera upload | Giữ key `request_id`; backend kiểm delegation/quyền/credit/binding rồi tiếp nhận bền vững hoặc trả lỗi. |
| 8 | NiFi kiểm response | HTTP 202 phải có receipt khớp request, device, hash, version, count, IDs và thời điểm tiếp nhận. |
| Nhánh CÓ | NiFi ↔ Reporting DB | Ghi receipt bằng prepared statement; phân biệt COMMITTED, retry chưa commit và HOLD khi outcome chưa rõ. |
| Nhánh KHÔNG | NiFi retry/cách ly | Retryable delivery giữ key và bytes, tối đa 10 lượt; lỗi khác/hết lượt vào Quarantine. Receipt sai khi HTTP 202 cũng không được coi là đã ghi Reporting thành công. |

Sơ đồ này ưu tiên một quyết định chính ở response của Analysis. Các lỗi kiểm ảnh/chữ ký/token xảy ra sớm được thể hiện trong hình flow và bảng trên; không hiểu nhánh chính là cho mọi input đi qua tất cả lời gọi.

## 5. Sequence: xử lý AI sau tiếp nhận

![Worker và AI sau tiếp nhận](05-camera-ai-async-sequence.svg)

[Mở HTML](05-camera-ai-async-sequence.html) · [Nguồn PlantUML](05-camera-ai-async-sequence.puml)

Sau durable admission, outbox publisher giao job qua RabbitMQ; Worker claim lease/fence, kiểm quyền hiện hành, đọc original và gọi `POST /api/v1/analyze`. Output được validate, quyền được kiểm lại và kết quả/outbox được commit có điều kiện trước ACK.

Nhánh này có thể bắt đầu trong lúc NiFi đang ghi Reporting receipt; không có điều kiện bắt buộc Reporting COMMITTED rồi mới được chạy AI. `HTTP 200` listener, `HTTP 202` acceptance, `COMMITTED` Reporting và `COMPLETED` analysis là bốn mốc khác nhau.

Thiếu AVR vẫn có thể trả kết quả nghiên cứu và kết thúc COMPLETED với `avr=null` + reason. AI 422, retry, authority denial và commit fencing xem thêm [thuyết minh Worker](../../design/diagrams/workflows/12-worker.md) và [luồng lỗi AI](../../design/diagrams/workflows/14-worker-retry.md).

## Nguồn và cách dựng

- [Flow v2](../../../infra/nifi/camera_ingestion_flow_v2.json)
- [Sender](../../../infra/nifi/SendCameraToGateway.groovy)
- [Reporting writer](../../../infra/nifi/RecordCameraReceiptSafeV2.groovy)
- [TLS ingress](../../../infra/nifi/camera-ingress.conf) và [Compose TLS](../../../infra/nifi/docker-compose.camera-tls.yml)
- [Camera endpoint](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L25)
- [Web upload protocol](../../../src/web/aura-web/src/api/itemUpload.ts#L10)
- [Camera Activity/Sequence trong bộ UML](../../design/diagrams/workflows/35-camera.md)

Chạy `python scripts/docs/render_nifi_flow.py` tại repo root để dựng HTML. Xuất SVG bằng helper `export_svg.py` của Diagram Design; xem [cách kiểm/xuất](../../design/diagrams/MAINTENANCE.md). Dùng phong cách mặc định đã được chọn và [giấy phép template](../../design/diagrams/THIRD_PARTY_NOTICES.md).

NiFi/Reporting là profile tùy chọn. Bản `flow.json.gz` trong repo còn có nhóm seed/fixture phục vụ kiểm thử Reporting; không gọi nó là ảnh chụp cấu hình production đã kiểm chứng. Tài liệu này không bật profile, đổi flow hay chạy inference mới.

## Kiểm tra bản vẽ

Năm HTML qua `self_check.py` và `verify_geometry.py` của Diagram Design; các bản render được kiểm bounding box chữ, không chồng nhãn, không cắt canvas, có local scroll trên mobile. Hai nguồn Sequence được kiểm cú pháp bằng PlantUML local. PNG được xuất đúng kích thước toàn hình và kiểm trực quan. Bộ test `scripts.dev.test_camera_flow` đạt 3/3, xác minh sender/writer trong export và nối accepted receipt sang đúng consumer Reporting.

Đây là kiểm source và hình vẽ; chưa chạy lại pipeline NiFi/camera thật trong lượt bổ sung tài liệu này.
