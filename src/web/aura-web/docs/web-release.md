# Triển khai Web Release AURA

SCRUM-426 · TC-W8-M5-01 · NFR-3, NFR-9, NFR-13, NFR-21

## Build và cấu hình

Chạy `npm ci` khi dựng máy mới rồi chạy `npm run build` trong `src/web/aura-web`. Với môi trường khác, dùng `npm run build -- --mode staging`. Lệnh này dùng cùng mode cho SPA và Firebase Service Worker. Thư mục đầu ra là `dist`. Build release mở khóa API thật qua cùng origin và bỏ nhánh mock do Vite đánh giá `DEV=false`.

Chỉ cung cấp cấu hình Firebase **Web** trong `VITE_FIREBASE_*`. Các giá trị này xuất hiện trong bundle theo thiết kế của Firebase. Giữ Firebase Admin service account, credentials người dùng và secret backend trong runtime riêng. Giữ `VITE_API_BASE_URL` trống với production profile để các lời gọi đi cùng origin.

## Nginx và HTTPS

Thêm `compose.web-release.yaml` sau các file Compose của backend đã được nghiệm thu. Profile khởi tạo `aura-web`, gắn chứng chỉ web và dùng gateway cổng 8080 qua mạng Docker riêng. Khai báo môi trường:

- `AURA_WEB_TLS_DIRECTORY` trỏ đến thư mục ngoài repository có `fullchain.pem` và `privkey.pem` dành cho hostname public. UID 101 của Nginx cần quyền đọc. Ngừng hoặc reload Nginx theo quy trình của hạ tầng sau khi thay chứng chỉ.
- `PUBLIC_WEB_BASE_URL` là HTTPS origin của website, gồm port nếu dùng port ngoài 443. Analysis và Notification dùng origin này khi sinh URL.
- Bind mặc định là `127.0.0.1:443`. Với máy triển khai trực tiếp, cấu hình địa chỉ listen được phép bằng `AURA_WEB_BIND_ADDRESS` và `AURA_WEB_HTTPS_PORT`.
- Thêm hostname website vào Firebase Authentication › Authorized domains. Cho phép callback `https://<auth-domain>/__/auth/handler` trên OAuth client mà Firebase dùng. Popup Google sử dụng auth domain cấu hình trong Firebase Web; SPA dùng `same-origin-allow-popups`. Kiểm tra popup/callback trên chính origin rollout.

Chạy `docker compose ... config --quiet` với toàn bộ profile đã chọn và kiểm tra image/manifest của candidate trước khi rollout. Giữ gateway API trên mạng tin cậy. Nếu bắt buộc TLS liên dịch vụ, dùng cấu hình PKI của nhóm hạ tầng và kiểm CA/hostname phía upstream. `compose.web-release.yaml` tự kết thúc TLS ở Nginx và dùng HTTP tới gateway nội bộ.

HTML và Service Worker nhận `no-store`. Nginx chỉ cấp `public, immutable` cho asset Vite có hash. `/api/` và `/hubs/` đi gateway với `no-store`, kể cả lỗi. Nginx giữ header ủy quyền, đẩy WebSocket Upgrade và tắt buffering cho hub. Đường dẫn tài nguyên tĩnh bị thiếu trả 404. Điều hướng và refresh route SPA dùng lại `index.html`.

Worker có MIME JavaScript, scope `/firebase-messaging-scope/` và không cài cache ứng dụng. URL tải báo cáo vẫn yêu cầu backend kiểm quyền trên từng request; Nginx áp dụng cache policy mà không sửa bytes ảnh, mask, báo cáo hoặc hash.

## Nghiệm thu ở origin triển khai

1. Mở trang chủ và refresh một deep link đã được cấp quyền. Đăng nhập Google bằng tài khoản TEST đã provision, xác nhận popup trả về đúng tài khoản và deep link.
2. Tạo và tải PDF từ một ca tổng hợp được cấp quyền. Thử lại URL với tài khoản không được phép, sau khi thu hồi quyền và sau đăng xuất. Kiểm status, MIME và `Cache-Control` bằng Network.
3. Mở một hội thoại TEST bằng hai phiên hợp lệ, xác nhận WebSocket 101 và tin nhắn ở cả hai phía. Thử refresh, ngắt mạng rồi nối lại và kiểm thu hồi quyền.
4. Kiểm tra cấu hình worker và Cache Storage, đối chiếu SHA của dist, config và image với manifest. Ghi rõ TEST, BLOCKED hoặc NOT RUN nếu một bước thiếu điều kiện.

Sử dụng [Evidence Sprint 8](../../../../docs/testing/sprint8-m5/) để đối chiếu phạm vi thử nghiệm.
