# Đồng bộ runtime và kiểm thử tích hợp local — 06/12/2026

## Phạm vi và trạng thái

Thực hiện bước 2 (đồng bộ runtime, sao lưu và rollback) và bước 3 (kiểm thử luồng thật) theo yêu cầu của chủ dự án. Môi trường là project Docker `aura-resnet34-a`, web `https://localhost:5320`, Gateway `https://localhost:5319`; toàn bộ giao dịch thanh toán dùng `TEST`/`SANDBOX_MOCK`.

Ứng dụng đang chạy từ commit `86ed355ae7e90469a12b3a661548acf59d96e010`, tree `93b0fd7583854e9cee21b485132bc6362f9ca061`, trên nhánh `fix/runtime-live-integration-20261206`. Chín image có cùng nhãn source SHA/tree, bốn container hạ tầng và các named volume được giữ nguyên. Commit ứng dụng có hai sửa lỗi tìm thấy trong lượt kiểm thử; thay đổi còn lại ở bài test/tài liệu không thay đổi mã production đang chạy.

Các ca kiểm thử là fixture phần mềm có nhãn `SYNTHETIC`. Không dùng kết quả kiểm thử để xác nhận bác sĩ đã thẩm định, để bổ sung ground truth, hoặc để chứng nhận độ chính xác lâm sàng.

Trạng thái nghiệm thu: phần đồng bộ và các luồng local trong bảng dưới đã có bằng chứng đạt. FCM có bằng chứng nhận foreground/background trên commit cuối, nhưng **chưa xác minh cú bấm toast Windows**: hết thời gian chờ mà không quan sát được trang mới từ click. Kiểm riêng URL đích trong browser chưa đăng nhập đã chuyển về trang đăng nhập. Không gọi lượt này là hoàn tất toàn bộ nghiệm thu FCM thiết bị.

## Bước 2 — Đồng bộ, sao lưu, rollback

| Nội dung | Bằng chứng / kết quả |
|---|---|
| Nguồn ban đầu | `develop` tại `51662428777b65c9b91ae1a44ead6bff75bd0998`; archive Git sạch, loại dữ liệu/credential không được track khỏi build context |
| Chín ứng dụng | Gateway, Identity, Profile, Analysis, Worker, Billing, Notification, AI Core, Web cùng source ứng dụng cuối `86ed355` |
| Bốn hạ tầng | Giữ nguyên container PostgreSQL, Redis, RabbitMQ, Azurite và ánh xạ volume; không xóa volume/image cũ |
| Migrations | 54 entry của initializer, stop-on-error; đối soát số bản ghi nghiệp vụ không đổi qua migration/activation |
| Sao lưu | PostgreSQL custom dump đọc được; assets Azurite chụp khi dừng ghi; kèm cấu hình rollback riêng tư |
| Bảo vệ backup | `AURABK01`, AES-256-CBC + HMAC-SHA256; khóa lưu DPAPI của tài khoản Windows hiện tại; kiểm giải mã vòng về cùng hash thành công |
| Backup SHA-256 | `a57a5ce8e4487c9426e3c3ec50eed096ca769257619fe1e1fbe31e6bbe4b60ce` — 377.511.368 bytes |
| Diễn tập rollback | Trở về chín image trước nâng cấp trong 33,078 giây, giữ volume và bản ghi đối soát; sau thử đã kích hoạt lại bản mới |
| AI readiness | `/ready` trả 200 sau smoke inference thực, không chỉ dựa vào `/health` hoặc sự tồn tại của tệp weights |
| TLS | Xác minh chain và hostname/IP bằng CA đã chỉ định; không dùng bỏ kiểm tra chứng chỉ |

Backup và profile chứa bí mật được giữ trong thư mục evidence riêng tư, không đưa vào Git/bàn giao công khai. Chưa diễn tập khôi phục toàn bộ database/assets từ backup lên máy khác; kiểm giải mã và image rollback không thay thế phép thử đó.

## Các lỗi phát hiện và xử lý

### 1. Image AI build thành công dù tải PyTorch thất bại

Log build cũ có timeout khi tải wheel `torch`. Hai lệnh `pip` trong nhánh `INSTALL_RESEARCH_CNN=true` nối bằng dấu `;`, nên lần cài AVR thành công che mã lỗi cài CNN. Image vẫn chạy liveness nhưng inference trả 503 vì thiếu `torch`.

Đã nối các lệnh bằng `&&`, tăng timeout đọc wheel và bắt buộc import `torch`, `torchvision`, `safetensors`, `onnxruntime` ngay khi build. Bài test shell với `pip` giả lập lỗi cài CNN đã thất bại trước sửa và đạt sau sửa. Image cuối đã cài/import thực và qua `/ready`.

### 2. JSON bị cấm của Profile trả HTTP 500

`UpdateProfileRequest` chặn trường `roles` đúng, nhưng Minimal API ném `BadHttpRequestException`; exception middleware mặc định biến lỗi đầu vào thành 500 trong cấu hình đang chạy.

Đã thêm `ProfileHttpErrors.Options()` giữ status của `BadHttpRequestException`, các exception máy chủ khác vẫn trả 500 được làm sạch. Regression TestServer tái hiện với `ThrowOnBadRequest=true`: hai payload sai trả 400, lỗi máy chủ vẫn 500 và không lộ nội dung exception. Bài test được gọi trong lệnh Profile mặc định; kiểm API thật xác nhận role injection 400, optimistic concurrency 409.

### 3. Public origin của thông báo/báo cáo còn dùng cổng cũ

Runtime cũ đặt `Notification__PublicBaseUrl=http://localhost:5173`; FCM Webpush link yêu cầu HTTPS, job gửi báo `ArgumentException`. Đã cấu hình `Notification__PublicBaseUrl` và `Analysis__Report__PublicApiBaseUrl` cùng `https://localhost:5320` trong profile runtime riêng tư. Sau sửa đã nhận push thật ở foreground và khi đóng tab. URL tải PDF là đường dẫn tương đối có auth; public origin của báo cáo dùng cho liên kết/QR.

## Bước 3 — Kiểm thử nghiệp vụ thực

| Luồng | Kết quả đã quan sát |
|---|---|
| Firebase | Bốn actor TEST mới; đăng ký/đăng nhập Email/Password qua Google thật; bootstrap Identity/Profile; UI đăng nhập Email/Password đạt |
| Hồ sơ cá nhân | GET → PATCH → GET lưu được ngày sinh/giới tính/tiền sử; cờ chưa biết giữ `null`; stale version 409; thêm `roles` bị 400; actor khác không thấy hồ sơ đó |
| Quản trị/clinic | Tài khoản thường bị chặn API admin; duyệt clinic qua API; stale clinic version 409; phân công bác sĩ qua API |
| Lời mời | Email chưa xác minh bị từ chối 403 đúng; dùng API clinic admin thêm tài khoản bác sĩ TEST để tiếp tục bài test; không giả email đã xác minh |
| Thanh toán | Mua credit Sandbox cho ACCOUNT/CLINIC; gửi lại cùng intent/pay không cộng hai lần; ví luôn thuộc `TEST` |
| Upload | Native JPEG giữ nguyên SHA; declare → PUT item → inventory/finalize; gửi lại cùng intent không tạo lô thứ hai |
| AI sau sửa | Ba ca thực qua Gateway → storage → broker → Worker → AI → DB đạt `COMPLETED`, `isMock=false`; hai ca có AVR, một ca AVR unavailable có lý do |
| Kết quả thiếu AVR | `avr/crae_px/crve_px=null`, lý do `INSUFFICIENT_SIX_VESSEL_SETS`; `riskAvailable=false`, không ép đủ sáu mạch và không tự gán nguy cơ thấp |
| Nội dung riêng tư | Đọc thực 15 tệp original/annotated/heatmap/mask/overlay và ba PDF hợp lệ; actor lạ bị 403/404, ẩn danh bị 401 |
| Review | Hai review trên hồ sơ SYNTHETIC qua API DOCTOR; base version cũ bị 409; ghi rõ đây là test phần mềm, không phải quyết định lâm sàng |
| Credit thành công | Clinic mua 5, xử lý thành công 2 còn 3; tài khoản cá nhân mua 5, xử lý thành công 1 còn 4 |
| AI lỗi/chất lượng thấp | Ba ca lỗi CNN trước sửa hết ba attempt và terminal FAILED, một ca LOW_QUALITY; không trả kết quả giả; hoàn đủ credit cho cả ACCOUNT và CLINIC |
| UI | Hồ sơ, mua gói, thông báo, danh bạ phòng khám hiển thị hoàn tất; trang kết quả có ảnh và tải PDF; ca thiếu AVR giải thích rõ, ca FAILED không quay tải mãi; không có page error |
| Phân quyền | SYSTEM_ADMIN không có PHI wildcard; không đọc ví người khác; không tự phê duyệt bác sĩ; header giả actor không vượt scope |
| Chat | Hai Firebase browser session thật, SignalR hai chiều, peer read cursor, replay cùng client intent chỉ một tin, offline/reconnect giữ RAM draft và không trùng lịch sử |
| Revoke/regrant | Phiên Firebase cũ bị 403 đọc/gửi sau revoke, UI xóa composer; phân công được khôi phục; lượt cuối quan sát UI revoke trong 2.217 ms (~2,22 giây), không phải phép đo gate resolver p95 |
| Mất Profile | Dừng đúng container Profile đã kiểm image/project; chat read/send trả 503, không mở quyền khi dependency lỗi; khởi động lại và xác minh quyền mới, thread hoạt động lại |
| FCM | Đã nhận foreground và thông báo Service Worker khi đóng tab; payload chung, không chứa tên bệnh nhân/kết quả; cú bấm toast Windows được theo dõi riêng, không suy ra từ việc FCM chấp nhận gửi |

Fixture setup cấp SYSTEM_ADMIN bằng thao tác vận hành chỉ cho đúng UID/account TEST mới. Một hồ sơ clinic SYNTHETIC được liên kết tới đúng actor TEST bằng thao tác vận hành có guard để kiểm chat. Hai thao tác này không được tính là bằng chứng đã có tính năng tự cấp quyền hoặc liên kết bệnh nhân tự phục vụ. Review fixture không được nhập vào bộ nhãn AI/đối soát bác sĩ.

## Model hiện hành được bảo toàn

| Artifact | SHA-256 |
|---|---|
| ResNet34 A `model.pt` | `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` |
| RRWNet RITE `model.safetensors` | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` |
| LU-Net `lunetv2_odc.onnx` | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` |
| AVR descriptor `runtime.json` | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` |
| Giấy phép weights | `517acfe79046fca3d989a5a6f8b55b8c3919bb442609bd9ed0e81af6e25deb3a` |

`research.avr.model_sha256` là hash descriptor runtime; descriptor kiểm hash weights phụ thuộc. Không so nhầm trường này với hash riêng tệp safetensors. DR trả hash checkpoint ResNet34 A. Không thay weights trong lượt đồng bộ này.

## Giới hạn nghiệm thu

- Đây là kiểm thử tích hợp local trên máy hiện tại và một tập ca fixture, không phải khẳng định toàn bộ đầu vào/người dùng hoặc mọi chức năng đều không còn lỗi.
- Chưa xác nhận Google popup bằng thao tác người dùng mới trong lượt này; Firebase Email/Password UI và Firebase custom-token session TEST đã kiểm thật.
- Luồng chấp nhận lời mời với email đã xác minh và liên kết bệnh nhân tự phục vụ không được chứng minh bởi fixture vận hành ở trên.
- Không biến kết quả DR nhị phân thành phân độ ICDR hoặc chẩn đoán. Kiểm software/model hash không làm gate Iowa, độ chính xác lâm sàng, p95 dưới 5 ms hoặc nghiệm thu máy sạch/người nhận khác tự động đạt.
- Các ca FAILED trước sửa được giữ trong lịch sử; không viết lại thành COMPLETED và không sửa số liệu để che lỗi đã xảy ra.
- Ba ca thành công sau sửa dùng phạm vi bệnh nhân TEST mới, không phải ghi lại kết quả cho ca FAILED cũ. Dedupe hiện tìm cả ảnh FAILED theo patient/modality/eye/hash (`PostgresUploadRepository.FindExistingAnalysisAsync`), nên gửi lại cùng ảnh/phạm vi trả DUPLICATE thay vì tạo lượt reprocess. Đã kiểm retry tự động tối đa ba attempt và replay không trùng; chưa triển khai một thao tác reprocess có audit/credit riêng cho ca đã terminal FAILED.

## Hồ sơ kiểm chứng local

Thư mục: `.review-evidence/runtime-upgrade-20261206/` (Git-ignored).

Receipt có thể đọc theo từng bước: `backup.json`, `rollback.json`, `repair-deployment.json`, `profile-check.json`, `boundary-check.json`, `failure-check.json`, `positive-check.json`, `web-final-smoke.json`, `result-browser.json`, `chat-final-browser.json`, `chat-outage-recovery.json`, `fcm-final-browser.json`. Log regression gồm `cnn-install-red.log`, `cnn-install-green.log`, `profile-http-green.log`, `profile-final-checks.log`.

Không gửi các tệp `*.private.*`, private compose, auth, khóa DPAPI, source credential hay backup chứa dữ liệu cho thành viên/đưa lên Git. CA tạm và quyền SYSTEM_ADMIN fixture phải được đối soát dọn sau khi kết thúc kiểm thử.

## Dọn phiên kiểm thử

- Đã gỡ SYSTEM_ADMIN tạm khỏi đúng account/UID SYNTHETIC đã tạo; cùng Firebase session cũ gọi admin bị 403 (`fixture-cleanup.json`).
- Đã hủy đăng ký thiết bị FCM của phiên Edge cuối qua API, HTTP 204; đóng browser TEST (`fcm-final-browser.json`).
- Lệnh xóa CA `550DA5C9F62369E6265FB307325A35C69638AFD8` đã bắt đầu, Windows đang chờ xác nhận. Chỉ được đổi mục này thành đã gỡ khi có `trust-cleanup.json` trạng thái PASS và kiểm store Root không còn đúng thumbprint. Không xóa chứng chỉ khác.
- Runtime cuối đủ 13 container, không restart/OOM, không còn ảnh ở trạng thái đang xử lý; chín image đúng source và bốn hạ tầng giữ nguyên ID (`final-runtime.json`).
- Sau khi gỡ CA tạm, runtime vẫn bật TLS. Muốn mở HTTPS local ở phiên demo sau cần cấu hình trust/certificate hợp lệ; không dùng bỏ qua xác minh TLS.
