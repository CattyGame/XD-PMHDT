# Demo camera giả lập — AURA

**Hoàn tất kiểm tra local:** 07/12/2026 (giờ Việt Nam). **Nhánh:** `feat/camera-simulator-demo`.

Camera giả lập dùng ảnh đáy mắt có sẵn để tạo request thiết bị. NiFi, Gateway, Analysis, RabbitMQ, Worker, AI và Web xử lý thật. Không giả lập kết quả AI hoặc quyết định bác sĩ.

## 1. Các địa chỉ trên máy đã triển khai

| Mục | Địa chỉ / vị trí |
|---|---|
| Web | <https://localhost:5320/login> |
| NiFi UI | <https://localhost:5343/nifi/> |
| Camera HTTPS ingress | `https://localhost:5344/ingest/camera` — endpoint POST, không phải trang upload |
| Docker camera | `aura-camera-demo`: NiFi, camera-ingress, reporting-postgres; thêm init container kết thúc sau khi cấp owner volume |
| Docker ứng dụng | `aura-retinal-screening`: giữ nguyên 13 dịch vụ và dữ liệu |
| Tài khoản NiFi | `.review-evidence/camera-demo-20261206/NIFI_LOGIN.private.txt` — chỉ trên máy, không commit/chia sẻ |
| Cấu hình triển khai camera | `.review-evidence/camera-demo-20261206/compose.private.json` — chứa thông tin private, không commit |

HTTPS dùng chứng chỉ của CA AURA đã được người vận hành giữ lại cho demo. Client xác minh CA/hostname; không bỏ qua TLS. NiFi gửi tới Identity và Gateway qua HTTPS nội bộ. Chỉ các cổng loopback được công khai trên máy.

## 2. Gửi ảnh để demo

Mở PowerShell ở thư mục dự án:

```powershell
Set-Location 'C:\Users\nguye\.codex\worktrees\sprint6-completion\XD-PMHDT'
python .review-evidence/camera-demo-20261206/send_camera.py
```

Lệnh mặc định gửi đúng **một ca hợp lệ**, dùng `Image_03L.jpg`. Ảnh này đã được xử lý ở lượt nghiệm thu, nên gửi lại sẽ đi nhánh ảnh trùng, không tạo lần chạy AI mới. Đây là hành vi đúng để tránh trừ credit lặp.

Để gửi một ảnh khác:

```powershell
python .review-evidence/camera-demo-20261206/send_camera.py --image 'datasets/CHASE_DB1/raw/Image_04L.jpg'
```

Simulator hiện đặt `eye_side=left`; dùng ảnh mắt trái cho các lệnh này. Nếu ảnh đã có ở cùng bệnh nhân/ngữ cảnh, hệ thống cũng có thể nhận diện trùng. Chọn ảnh JPEG/PNG đáy mắt chưa dùng khi muốn minh họa một lần phân tích mới; cần có credit TEST khả dụng.

Lệnh local tự đọc binding và device key từ cấu hình private, chỉ truyền key cho tiến trình con. Không cần dán secret hoặc JWT vào terminal. Thiết bị `CAM-DEMO-20261206` chỉ được cấp quyền cho hồ sơ synthetic đã chọn; grant được provision với thời hạn bảy ngày, không phải quyền camera vô thời hạn.

## 3. Xem kết quả trên Web

Đăng nhập bằng tài khoản đang quản lý phòng khám demo, hoặc tài khoản bác sĩ synthetic đã được phân công. Người dùng khác không tự có quyền xem.

- Hồ sơ: **SYNTHETIC DEMO 20261206 d52a5aea**.
- [Mở lịch sử bệnh nhân demo](https://localhost:5320/clinics/patients/664ccd2a-35c9-4be5-ae7c-ddae7ce23edd/history?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4).
- [Mở kết quả camera đã kiểm](https://localhost:5320/analyses/67712051-618e-5e9f-83a4-d556a2d1a49f?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4).

HTTP 200 in ra ở simulator chỉ là NiFi đã nhận request. Sau đó mở lịch sử/tải lại để xem backend tiếp nhận và AI hoàn tất. Reporting COMMITTED cũng chỉ là ghi receipt, không phải kết quả AI.

## 4. Cách trình diễn luồng NiFi

Đăng nhập NiFi, mở process group **AURA Camera Demo**:

1. Gửi một ảnh bằng lệnh trên.
2. Chỉ đường đi `ListenHTTP-CameraSimulator` → metadata/validation → `ExecuteScript-ValidateImage` → `ExecuteScript-PrepareMultipart` → `Send-Camera-To-Gateway`.
3. Mở nhóm Reporting để giải thích receipt được ghi sau khi Analysis trả 202 hợp lệ.
4. Chuyển sang Web, mở ca và kết quả AI. Công việc chạy qua outbox/RabbitMQ/Worker; NiFi không trực tiếp chạy model.
5. Gửi lại ảnh để giải thích chống trùng và không trừ credit hai lần.

Số liệu NiFi là tổng hợp theo khoảng thời gian, có thể cập nhật chậm. Không dùng một snapshot queue cũ để khẳng định công việc còn treo. Các receipt thành công được giữ ở `Recorded-Receipt`; đó là đầu ra đã commit, không phải hàng đợi lỗi. Không xóa queue retry/HOLD để làm đẹp buổi demo.

[Flow và Sequence theo source](diagrams/README.md) · [Quy trình TLS/provision đầy đủ cho môi trường khác](../development/camera_tls_runbook.md).

## 5. Bằng chứng đã kiểm

| Kiểm tra | Kết quả local |
|---|---|
| Simulator chỉ chọn `ValidFundus`, mặc định vẫn giữ bộ bảy ca; HTTPS/credential guards | PASS — sáu test cùng flow contract |
| Service JWT và Profile delegation hiện hành | PASS — đúng thiết bị, tenant, clinic và bệnh nhân synthetic |
| Một ảnh mới qua HTTPS NiFi → Analysis → Worker → AI | PASS — `COMPLETED`, một job `SUCCEEDED`, một result `is_mock=false` |
| Receipt Reporting | PASS — request/device/hash/batch khớp; một dòng cho request gốc |
| Model DR trong kết quả | ResNet34 APTOS A, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` |
| AVR trong ca thử | Có phép đo nghiên cứu; không dùng ca này để chứng nhận độ chính xác AVR |
| Gửi lại nguyên request | PASS — không tăng số image/job/result/ledger; receipt gốc vẫn một dòng |
| Credit | PASS — một reservation `CAPTURED`, một đơn vị, không mock |
| Chữ ký thiết bị sai | PASS — `CAMERA_INGRESS_DENIED`, lưu Quarantine; không admission/receipt backend |
| Web thật, tài khoản bác sĩ được phân công | PASS — ca có trong lịch sử, mở được kết quả và ảnh gốc có bảo vệ; không bỏ xác minh TLS |

Các receipt chi tiết, ảnh chụp màn hình và cấu hình local nằm trong `.review-evidence/camera-demo-20261206/`, không đưa secrets hoặc payload ảnh vào Git.

Lượt đầu phát hiện Quarantine volume thuộc root nên NiFi không ghi được. Đã bổ sung `nifi-volume-init` cấp owner `nifi:nifi` trên đúng volume này; init không có mạng, filesystem chỉ đọc, chỉ giữ capability CHOWN. Gói lỗi ban đầu được đưa lại vào nhánh ghi, không bị xóa; routing HOLD gốc được khôi phục và queue lỗi đã được xác nhận trống.

## 6. Dừng / bật lại

```powershell
# Chỉ dừng bộ camera; không dừng ứng dụng AURA và không xóa volumes.
docker compose -f .review-evidence/camera-demo-20261206/compose.private.json stop

# Bật lại bộ camera và chờ NiFi sẵn sàng trước khi gửi ảnh.
docker compose -f .review-evidence/camera-demo-20261206/compose.private.json up -d
```

NiFi giới hạn heap 768 MiB và container 1.5 GiB. Máy đã có áp lực RAM; nên bật thêm bộ camera khi cần demo và tránh chạy nhiều ảnh song song. Có quan sát timeout kết nối DB tạm thời ở lượt đầu; outbox đã tự phục hồi và ca hoàn tất. Lượt này không benchmark hiệu năng/tải lớn.

Nếu grant hết hạn, không đổi UUID ngẫu nhiên hoặc bỏ kiểm quyền. Provision lại grant theo quy trình quản trị cho đúng hồ sơ synthetic. Bộ private local không phải gói cài độc lập cho máy khác; chuyển máy cần chuẩn bị TLS, registry, quyền camera và credentials riêng.

## 7. Câu trình bày khi vấn đáp

> Nhóm giả lập giao tiếp của camera bằng ảnh đáy mắt có sẵn. Thiết bị gửi ảnh có metadata và chữ ký qua HTTPS vào NiFi. NiFi kiểm dữ liệu, chữ ký và chuyển vào backend; backend kiểm quyền, credit, tiếp nhận bền vững rồi đưa job tới Worker và AI. Kết quả trên Web là kết quả xử lý thật. Phần kết nối và chụp bằng camera vật lý chưa được kiểm chứng.

Giữ nguyên giới hạn AI nghiên cứu, thanh toán Sandbox và trường hợp chỉ số không đo được; không dùng camera simulator để nâng các gate khoa học/release thành đạt.
