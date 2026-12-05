# SCRUM-422 — kịch bản demo Sandbox / Chat / FCM

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

**TC-W8-M1-05 · M1 phối hợp M5/M6 · ngày30/11/2026.** Dùng UI/API hiện có; không thêm đăng nhập mock hoặc giả trạng thái hoàn thành. [Receipt template](m1_sprint8_demo_receipts.template.json) và [bằng chứng đã chạy/phần còn thiếu](m1_sprint8_scrum422_rehearsal_20261130.md).

## 1. Chuẩn bị trước buổi diễn

- Khóa app SHA/tree,13image identities, contracts/migrations, model/config và private profile hash theo [release runbook](../development/m1_sprint8_release_runbook.md). Không trộn hai branch/profile hoặc đổi model giữa buổi. Các mốc hạn nộp Jira ban đầu đã qua; ngày tài liệu không thay đổi chúng.
- Chỉ dùng fixture TEST và ảnh/dữ liệu phần mềm được phép; banner/checkout phải ghi TEST/Sandbox. Không gọi simulator với đơn LIVE hoặc sửa số dư DB để làm như thanh toán thành công.
- **Phiên A:** patient/account liên kết đúng patient trong clinic. **Phiên B:** global DOCTOR + membership DOCTOR ACTIVE + assignment còn hiệu lực cho analysis của cùng clinic. Hai accountId phải khác; không chỉ mở hai tab của cùng một tài khoản.
- Dùng hai browser profiles hoặc normal/incognito tách storage; kiểm lại tên/role/context ở mỗi cửa sổ. Mỗi phiên tự đăng nhập dự án; credentials, session token và service account chuyển private, không ghi vào slide/README/receipt JSON/HAR.
- Người có quyền clinic admin chuẩn bị thao tác thu hồi/phục hồi assignment qua API/UI hiện có. Admin clinic không tự có quyền bác sĩ; không nâng patient/doctor thành admin để vượt negative test. Có thể dùng một operator admin ngoài hai phiên trình chiếu.
- Analysis dùng cho Chat phải có clinic binding và eligible-doctor response thật. Kiểm `GET /api/v1/analyses/{analysisId}/consultation-doctors?clinicContextId={clinicId}` trước; không tự gõ doctor GUID ngoài danh sách backend.
- Mỗi phiên mở `/notifications` → bật thông báo, cấp quyền browser/OS trên secure context (HTTPS hoặc localhost), Service Worker/VAPID/Firebase đúng project. Ghi `deviceId` dạng UUID nếu cần đối soát; **không export FCM registration token**.
- Tạo mã buổi `DEMO-422-<thời điểm>`; nội dung chat chỉ là chuỗi TEST chung, không tên bệnh nhân, chẩn đoán hoặc dữ liệu y tế. Chụp UI có chọn lọc; không chụp Network/Authorization/local storage chứa token.

## 2. Phân biệt profile push để tránh hướng dẫn sai

**Candidate Nginx/build web:** `import.meta.env.DEV=false`, nên không có nút “Gửi push kiểm thử”. Dùng sự kiện nghiệp vụ Chat/notification thật và đối chiếu conversationId/clientMessageId/messageId/inboxId. Không tự bật mock hoặc đổi sang dev frontend rồi tuyên bố đó là cùng bản build.

**Diagnostic Development riêng:** panel ở `/notifications` chỉ hoạt động khi frontend DEV, mock tắt, secure context, Firebase session hợp lệ. Backend còn cần Development và `Notification:EnableTestPush=true`. Endpoint là `POST /api/v1/notifications/devices/{deviceId}/test-push`, giới hạn3lượt/phút/account. Nếu404, kiểm đúng profile, không mở endpoint này trên production để demo. Ghi config/source hash riêng cho lượt diagnostic; không trộn làm bằng chứng candidate Nginx.

Panel diagnostic trả `testId`32hex, có “Gửi push kiểm thử” và “Gửi sau 5 giây”. Dòng **“FCM đã chấp nhận gửi” chỉ là provider acceptance**. Phải có receipt foreground hoặc notification hệ điều hành/background và thao tác click riêng. Chưa quan sát thì để PENDING, không suy từ HTTP200/FCM message ID thành đã nhận.

## 3. Kịch bản diễn lại (khoảng10–15phút, không là SLA)

### A. Sandbox success, replay và failure

1. Phiên A vào `/billing/packages`, chọn đúng wallet/account/clinic đã được cấp quyền. Ghi packageId, priceVersionId, giá/tiền tệ và credit từ catalog; ghi số dư trước.
2. Tạo đơn, ghi orderId. UI đi `/billing/pay/{orderId}`; kiểm snapshot giá/credits và environment TEST trước khi bấm “Thanh toán thành công (Sandbox)”.
3. Chỉ coi thành công sau phản hồi backend và trang `/billing/success/{orderId}` đọc order COMPLETED. Mở `/billing/orders/{orderId}` và `/billing/history`, đọc lại số dư. SQL/owner evidence phải có đúng1ledger CREDIT cho order, delta bằng creditsSnapshot; không chỉ nhìn animation/toast.
4. Đối soát replay có kiểm soát bằng **cùng create idempotency key/body hoặc cùng order Sandbox**, không tạo order mới để gọi đó là replay. Backend đọc lại vẫn một order/một CREDIT; số dư không tăng lần hai. Sandbox simulator có thể tạo transactionId của request mới khi gọi lại; **orderId và durable ledger**, không phải sự bằng nhau của mọi transactionId trả về, là căn cứ chống trùng.
5. Tạo **đơn TEST mới** rồi chọn “Mô phỏng thất bại”. Backend CANCELLED, CREDIT count0 cho order đó, số dư không đổi. Nếu request timeout/UNKNOWN, dùng “Đọc lại trạng thái từ backend (GET)”; không tự gọi lại payment hoặc cộng credit bằng frontend.
6. Phiên B hoặc account ngoài owner thử mở order A: phải deny theo current authority, không nhìn được chi tiết/số dư của A. Chỉ thực hiện với receipt TEST của chính buổi diễn.

### B. Chat hai chiều, read và reconnect

1. A mở analysis/clinic được phép, chọn doctor từ eligible list; tạo conversation bằng UI. Ghi conversationId và analysisId vào receipt. B mở `/consultations` rồi đúng cuộc trò chuyện đó; đường trực tiếp là `/consultations/{conversationId}`.
2. A gửi `DEMO-422-...: tin kiểm thử A`; B chỉ xác nhận đã nhận khi tin có trong history sau persist và có messageId/clientMessageId, không chỉ local optimistic state.
3. B trả lời cùng mã buổi; A đọc. Ghi hai messageId, sender/receiver accountId và trạng thái read. “Đánh dấu đã đọc” phải phản ánh cursor/Đã đọc, không dựa mỗi badge.
4. Tắt mạng một phiên bằng công cụ browser, giữ bản nháp RAM; bật lại và dùng “Đồng bộ lịch sử”. Với lost-ack, retry đúng ý định/clientMessageId hiện có; không gõ lại thành tin mới rồi yêu cầu backend dedup. Một intent phải xuất hiện đúng1lần trong REST history/DB.
5. Đổi account/clinic hoặc logout: draft/history của phiên trước phải được dọn, không rò sang người khác. Nội dung kiểu HTML phải hiển thị text, không chạy mã.

### C. Thu hồi quyền sau positive control

1. Sau khi A/B đã thực sự gửi/đọc được, operator admin thu hồi assignment hoặc membership theo đúng quyền. Ghi thời điểm transaction revoke commit; không dùng deny trước positive để gọi là đã chứng minh revoke.
2. Giữ token/socket cũ ở B. Request read/send mới phải403/current-authority deny; UI nhận AccessRevoked hoặc lỗi tương ứng, dọn history/composer/draft và ngừng stream. Không có message mới persist/broadcast cho actor đã revoke.
3. Nếu đo mục tiêu đóng socket≤5s, phải ghi hai timestamp và elapsed thật; không suy ra từ test mock. Bytes/tin đã nhận trước revoke không thể bị thu hồi vật lý.
4. Khôi phục assignment bằng operator đúng quyền khi cần diễn lại, ghi receipt/audit riêng. Không xóa message/history hoặc rewrite quyền để che lượt lỗi.

### D. Push foreground, background và click qua auth

1. B đang ở foreground, A gửi tin TEST đã persist. Ghi event/conversation/message/inbox correlation và receipt client nhận được. Lock-screen/notification chỉ có nội dung chung như “Có thông báo mới/Đăng nhập để xem chi tiết”, không có text chat/tên/chẩn đoán.
2. Chuyển B sang tab khác hoặc để app background rồi gửi **tin TEST mới**, ghi correlation mới. Phải quan sát notification trên thiết bị; provider accepted/outbox COMPLETED không thay cho quan sát này.
3. Click notification: chỉ mở same-origin `/consultations/{conversationId}` có authentication. Logout rồi click thử: đi qua login, sau login kiểm lại quyền resource. Wrong account/revoked account không được nhận protected content.
4. Với diagnostic dev panel, đối chiếu đúng `testId` gửi và receipt foreground; background/click ghi artifact riêng. Không dùng screenshot từ Sprint5 hoặc device khác/SHA khác làm lượt live hiện tại.
5. Sau diễn, logout/unregister device theo flow hiện có; xác nhận không còn đăng ký TEST vô tình nhận push về sau. Không xóa device của người khác hoặc reset browser profile cá nhân.

## 4. Bảng receipt và điều kiện ký nhận

Dùng [JSON template](m1_sprint8_demo_receipts.template.json): source/image/config identity, accountA/B, execution kind, order/conversation/message/inbox/testId, artifact hash và người thực hiện. Null nghĩa chưa ghi nhận; không điền ID minh họa vào cột “đã quan sát”. `operatorReplayConfirmed` chỉ đổi sau khi người diễn lại kiểm tra chính buổi đó.

| Case | Bằng chứng bắt buộc | Không đủ để PASS |
|---|---|---|
| Sandbox success/replay/failure | Order snapshot/readback + delta/ledger count, same order replay; failure order riêng | Frontend toast, trực tiếp sửa wallet hoặc chỉ callback HTTP200 |
| Chat hai phiên | Hai account/context hợp lệ, hai chiều persisted message IDs, read cursor | Hai tab cùng user, fake hub/fixture issuer được gọi là Google thật |
| Reconnect/revoke | Stable intent dedup, REST/DB + UI sau current revoke, timestamp nếu đo closure | Replay do tạo tin mới, mock-only hoặc quay video cũ |
| Foreground/background | Client/device receipt khớp source/correlation; generic payload | FCM accepted hoặc FCM spy |
| Click/auth | Same-origin protected path, logged-out và wrong/revoked account deny | Mở URL trực tiếp khi đã login rồi gọi là click từ OS |

Giữ artifact private có dữ liệu nhạy cảm; public bundle chỉ index/hash/status/receipt IDs đã rà soát. Không đưa token, FCM registration token, service account, payment secret hoặc HAR chưa redact vào ZIP.

## 5. Phương án dự phòng trung thực

- **Mất FCM/internet/browser support:** trình bày receipt backend và inbox/hub đang hoạt động; ghi rõ real-device delivery/click chưa xác minh. Không đổi `received=true` từ provider accepted.
- **Video dự phòng:** trước khi phát hiển thị “BẢN GHI DỰ PHÒNG — ngày/SHA/profile”; ghi hash video và nguồn artifact. Không nói video là lượt đang live. Chưa có video thì để null, không dùng clip khác phiên bản không khai báo.
- **Service lỗi:** dừng phần ghi dữ liệu, đọc lại trạng thái authoritative và đối soát request/order/intent đã cấp. Không bật mock, nạp kết quả hoàn thành giả, release credit chỉ vì timeout hoặc sửa DB để demo chạy qua.
- **Chưa có hai tài khoản/thiết bị:** bàn giao runbook/fixture và giữ PENDING_OPERATOR_REPLAY. Controlled fixtures và API live có giá trị riêng nhưng không thay tiêu chí “thành viên khác diễn lại”.

## 6. Source và giới hạn nghiệm thu

- UI routes: [ApplicationRoutes](../../src/web/aura-web/src/routes/ApplicationRoutes.tsx), [PaymentPage](../../src/web/aura-web/src/pages/billing/PaymentPage.tsx), [ConsultationsPage](../../src/web/aura-web/src/pages/consultations/ConsultationsPage.tsx).
- Stable intents/revoke: [useConsultationThread](../../src/web/aura-web/src/hooks/useConsultationThread.ts), [consultation endpoints](../../src/services/AURA.Notification.Api/ConsultationEndpoints.cs).
- Generic payload/template: [PushTemplates](../../src/services/AURA.Notification.Api/PushTemplates.cs); dev probe: [NotificationTestPushEndpoints](../../src/services/AURA.Notification.Api/NotificationTestPushEndpoints.cs), [NotificationPushTestPanel](../../src/web/aura-web/src/components/NotificationPushTestPanel.tsx).
- [Cross-service socket/FCM checks](../../tests/AURA.Notification.ConsultationChecks/CrossServiceSocketAndFcmChecks.cs) dùng PostgreSQL/socket thật nhưng **Identity/Analysis authority fixtures và CapturingFcmClient spy**. Đây không là Google login/FCM delivery thật; không đổi tên loại bằng chứng.
- [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md) FR-9/10/11/20 và [đối soát hiện hành](../development/m1_sprint8_local_completion_20261204_r2.md). Chỉ ghi receipt từ đúng candidate đã pin (04/12: 7ba86b1, A384/AI1.4/52 migration entries); không dùng video/screenshot của candidate HRF224 để chốt bản mới. Prerequisite383/394/411, máy sạch427 và gate release vẫn cần nghiệm thu. XTS-AES128 theo amendment; performance hoãn đo lại, SCRUM-373 mở. Sandbox không là thanh toán production/clinical acceptance.
