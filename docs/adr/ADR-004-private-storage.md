# ADR-004 — Private storage và quyền truy cập service

- Dự án: AURA / SP26SE025.

- Ngày cập nhật: 2026-10-23.

- Owner: M1.

- Task: SCRUM-300, SCRUM-301.

- Trạng thái: Chấp nhận lựa chọn Azure Blob/Azurite cho Sprint 2.

- Service identity JWT: đã có issuer và consumer trong mã nguồn. Luồng local dùng registry/key được cấu hình đã có bằng chứng runtime; các nhánh lỗi cấu hình và phạm vi chưa kiểm thử vẫn cần nghiệm thu riêng.

## Phạm vi lịch sử và phần được thay thế

Nội dung và kết quả local bên dưới ghi lại baseline Sprint 2 ngày 23/10/2026, không mô tả toàn bộ candidate Sprint 8. [ADR-005 D2](ADR-005-shared-design-decisions-d1-d6.md#d2--identity-clinic-context-role-và-resource-authorization) thay đường browser đọc PHI bằng SAS trực tiếp: browser dùng authenticated bytes proxy kiểm quyền hiện hành; SAS chỉ dùng nội bộ. Các lựa chọn private Blob và tách DB roles vẫn giữ.

Tên external volume, thời hạn SAS và các fallback identity/key được nêu bên dưới thuộc lịch sử, không là hướng dẫn bật fallback trong cấu hình hiện tại. Profile bàn giao dùng tài nguyên owned/pinned theo [SAD](../design/sad_v1.0.md) và [runbook cài TEST](../development/m1_sprint8_fresh_install_runbook.md); cấm suy ra đã nghiệm thu production từ các kết quả Sprint 2.

## Bối cảnh

Ảnh võng mạc và kết quả phân tích cần được lưu riêng tư.

Backend phải kiểm quyền tài nguyên trước khi cấp quyền đọc.

Các service cần tài khoản PostgreSQL riêng và cấu hình thống nhất

giữa Windows host và Docker.

## Quyết định storage

- Dùng Azure Blob Storage SDK trong backend.

- Local dùng Azurite 3.33.0.

- Ba container private: aura-originals, aura-annotations, aura-reports.

- Dữ liệu Azurite nằm trong external volume aura_azurite_data.

- Không bật anonymous public access.

- Object key do backend sinh, không chứa tên/email bệnh nhân

  hoặc tên file do client cung cấp.

- Public API dùng fileId; object key chỉ dùng nội bộ.

- Signed URL tất yếu chứa đường dẫn blob nhưng không được sử dụng

  như định danh public ổn định hoặc ghi vào log.

## Endpoint và URL đọc

- SDK chạy trên Windows:

  http://127.0.0.1:10000/devstoreaccount1.

- SDK chạy trong Docker:

  http://azurite:10000/devstoreaccount1.

- URL trả cho trình duyệt local dùng 127.0.0.1.

- Read SAS giới hạn đúng một blob, chỉ đọc, hết hạn sau 120 giây.

- Kiểm quyền hiện hành trước mỗi lần cấp SAS.

- Endpoint cấp URL trả Cache-Control: no-store.

- Không log SAS.

- URL đã cấp có thể tiếp tục dùng đến khi hết hạn.

M2 sở hữu adapter IPrivateFileStorage, metadata và tích hợp

quyền Patient/Billing/upload. Cấu hình storage không tự tạo

chức năng upload hoặc chứng minh adapter đã được sử dụng.

## Quyết định database

- PostgreSQL 17, database local aura_dev.

- Schema riêng: identity, profile, analysis, billing, notification.

- Giữ billing_poc phục vụ PoC cho đến khi có migration chuyển đổi.

- Runtime role tương ứng aura_<service>_app.

- Migration role tương ứng aura_<service>_migrator.

- Runtime không có quyền quản trị, tạo schema hoặc sở hữu bảng.

- Không truy vấn hoặc tạo FK xuyên schema giữa các service.

- Các bảng Analysis append-only chỉ cấp SELECT/INSERT cho runtime.

- Tài khoản aura_dev chỉ dùng bootstrap/migration/quản trị local.

- API không tạo schema/bảng hoặc seed khi khởi động.

## Credentials và mã hóa local

- Firebase service account nằm ngoài repository.

- Gateway và Notification Docker nhận file qua bind mount read-only.

- Khóa mã hóa FCM hiện có được giữ nguyên cùng encryption_key_id.

- Script nạp môi trường không ghi mật khẩu hoặc khóa vào Git.

- Không đưa backend secret vào VITE_*.

Azurite HTTP local không chứng minh TLS hoặc encryption at rest

của Azure cloud. Local chỉ sử dụng dữ liệu thử nghiệm.

Staging cần HTTPS, encryption at rest, tắt public access và

managed identity/RBAC riêng trước khi nghiệm thu.

## Service identity và trạng thái tích hợp

Theo contract Sprint 2:

- JWT RS256 do Identity phát, issuer aura-identity-local.

- TTL 5 phút, audience theo service đích.

- Client secret lưu dạng hash và xác thực trước issuance.

- Scope/audience được giới hạn theo allowlist.

- Private signing key chỉ Identity giữ.

- Consumer dùng public key hoặc JWKS tin cậy.

- Không public route /internal/v1 qua Gateway.

M1 cung cấp client identities, secret/key/config và ma trận quyền.
M6 đã hiện thực issuance/validation/context/provisioning. Profile dùng client
riêng `profile-api` để gọi Identity/context với scope `identity:context`.

Tại baseline `87af21d` đã có bằng chứng người dùng chạy local cho các luồng:

- Firebase qua Gateway đến Identity/bootstrap, Identity/me và Profile/me.
- Profile PATCH với If-Match, tăng version một lần và từ chối ETag cũ.
- Từ chối thiếu/sai bearer và forged identity headers qua Gateway/Profile.
- Billing gọi Profile để kiểm quyền trước reserve; reserve/replay/concurrency
  và replay sau restart giữ nguyên dữ liệu đã được kiểm tra.

Các kết quả này chỉ áp dụng cho cấu hình và ca đã chạy. Chưa suy rộng sang
token Firebase hết hạn/thu hồi thật, mọi quyền Clinic/assignment hoặc toàn bộ
capture/release/reconciliation. Xem [kế hoạch sửa Sprint 2](../integration/sprint2_closeout_plan.md).

Mã Identity hiện còn fallback sinh key và dùng secret Development khi thiếu
cấu hình; consumer Profile còn tìm một số đường dẫn key dự phòng. Đây là các
điểm M6 phải sửa và kiểm tra cấu hình lỗi; không được dựa vào fallback để cấp
quyền hoặc thay thế bộ credentials đang dùng.

## Kết quả kiểm chứng local

- Private containers, anonymous denial, read-only SAS,

  expired SAS và cleanup: PASS.

- Runtime database role và isolation schema: PASS.

- Bootstrap database mới và migration lặp: PASS.

- Quyền Analysis append-only trên database tạm: PASS.

- Billing đọc PostgreSQL bằng aura_billing_app: PASS.

- Notification Docker dùng aura_notification_app: PASS.

- Firebase thật qua Gateway Docker tới Notification Docker: PASS.

## Hệ quả

- Có cấu hình local tái sử dụng, giữ dữ liệu hiện có.

- Chấp nhận phụ thuộc Azure Blob SDK tại adapter.

- Cần xử lý compensation/reconciliation giữa Billing,

  storage và transaction Analysis.

- Cloud deployment và các nhánh service JWT chưa kiểm thử có các bước nghiệm thu riêng.
