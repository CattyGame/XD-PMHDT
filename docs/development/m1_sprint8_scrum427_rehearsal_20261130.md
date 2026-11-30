# SCRUM-427 — đối soát cài mới ngày 30/11/2026

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

**Kết quả phần cài tự động trên host hiện tại: PASS, 136,547 giây <900 giây. Máy/VM sạch và người nhận khác: chưa kiểm chứng. SCRUM-427 chưa đủ điều kiện Done.**

## Bản được thử và môi trường

- Nhánh `feat/m1-sprint8`, draft PR124; không merge `develop` hoặc đưa nhánh Sprint7 đang tạm dừng vào bản thử.
- Candidate ứng dụng `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`, ZIP SHA-256 `7b219feca41d38ef15fa873389f9dfba3c0f0e3cc300879c18377993be3f5975`.
- 13 image Linux/amd64 đã có trong containerd image store. Profile TEST/Development, một worker, model/artifact/config đã đóng băng. Không dùng checkpoint Kaggle mới.
- Project R3 `aura-m1-s8-install-20261130-r3` dùng năm volume mới; không clone/restore dữ liệu cũ. Source model/credential binds read-only ở ngoài Git.
- `downloadSeconds=null`, `downloadTimingStatus=NOT_OBSERVED`: chưa đo download/transfer trên máy nhận. Không được diễn giải là tải 0 giây hoặc đã đạt tổng thời gian cold download + setup.

## Đã chạy thực tế

1. Xác minh archive, source/image labels, model hash, credentials/profile, tên tài nguyên mới, loopback, TEST billing và không bật mock.
2. Tạo PostgreSQL/Redis/RabbitMQ/Azurite mới; áp 45 migration theo thứ tự/hash trong candidate; cấu hình role runtime và broker topology.
3. Tạo và kiểm private ACL cho ba Blob container. Khởi động chín ứng dụng, kiểm AI readiness phiên bản1.3.0.
4. Firebase thật → Identity → Profile; cấp 2 credit fixture TEST, ghi rõ không phải một thanh toán. Gửi ảnh RGB native có SHA-256 `5b5ffe48da0e1c907e2dadceddc36c8ec077ecf80b69ff1a836a4d210e0a5b2a` qua Gateway/Worker/AI.
5. Kết quả `COMPLETED`, `isMock=false`, có AVR. Snapshot PDF đọc được có xác thực; truy cập result không token trả401.
6. Đối soát độc lập sau cài: actual13 image IDs khớp; DB có 1 ảnh, 1 kết quả, 4 annotation refs, 0 job active, 0 thiết bị push. PDF có quyền trả200 và chính URL đó không token trả401; web deep-link `/login` trả200.
7. Dừng 13 container thuộc fixture sau khi hết job để trả RAM; giữ nguyên volumes/evidence. Không thử Google browser callback hoặc FCM ngoài môi trường.

Evidence gốc: `.superpowers/m1-sprint8/install-r3/execute.json`, `post-install-audit.json`, `driver-identity.json`, `source-normalization.json`, `parked.json`. Driver đã thực thi có raw SHA `3a6c0bea483454373b277e68490781a3a0d2fcc63c1788ce51f65c85865e7287`; bản source canonical LF có SHA `fc2de92179ee5b6b9d236592d3c08d9cf67b821bf2a431731539f710c3d7ee92`. Khác biệt chỉ CRLF→LF, AST được đối chiếu giống nhau; không thay thuật toán sau phép đo.

## Lượt lỗi được giữ lại

- R1,22,328 giây: `UnicodeEncodeError` khi đưa SQL Unicode qua subprocess Windows. Sửa explicit UTF-8; có regression RED→GREEN và R3 áp đủ45 migration.
- R2,74,031 giây: dùng public port10001 cho Azurite làm backend từ chối config. Giữ guard backend, sửa profile về10000 và thêm preflight test chặn cổng sai trước mutation. Report/volume R1,R2 giữ nguyên; không biến retry trên DB đã có thành một lượt cài mới.

## Gói offline và phần còn lại

`D:/AURA_HANDOFF/SCRUM427_2026-11-30` chứa candidate, image archive và vật liệu kiểm thử; profile/secrets/keys/session phải chuyển qua kênh private riêng. Archive image `AURA_IMAGES_1f559e8_linux-amd64.tar`: 1.227.672.064 bytes, SHA-256 `78af97e3da72be5926139f2a88f74da476d87660bcd0ff03958e9e8cc61fb4fc`; kiểm đủ13 OCI index identities và161 blob hashes. Chưa chạy image load trên host/VM mới; classic image store không được coi tự động tương thích với identity của containerd.

Local controls:29 package/rollback/install tests +13 entry-gate tests. Unit fixtures không là bằng chứng máy sạch hoặc độ chính xác lâm sàng. Tác giả tự review theo yêu cầu, không có reviewer độc lập.

Để nghiệm thu SCRUM-427 cần người nhận chạy [runbook](m1_sprint8_fresh_install_runbook.md) trên máy/VM sạch và trả evidence phần cứng, cache/download/load/setup, source/artifact hash, health/readiness/sample/protected PDF. Tại lần đọc Jira30/11: SCRUM-416 To Do, SCRUM-423 In Review, SCRUM-426 To Do. Hai gói candidate vẫn `releaseReady=false`; các gate Sprint7/clinical không được miễn hoặc tự đóng.
