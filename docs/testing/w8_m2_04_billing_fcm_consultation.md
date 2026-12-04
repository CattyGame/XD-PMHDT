# W8-M2-04 — Thuyết minh Billing, FCM và Consultation Chat

**Jira:** [SCRUM-421](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-421)  
**Owner:** M2; đối soát Billing với M1, quyền hiện hành với M6.  
**Ngày biên soạn:** 02/12/2026 (UTC+7).  
**Source review:** `develop@5ce676a0aa2943373fe9a45f3c6d4266cc75ca0f`, tree `465ff9b7c905e88cb7443c6d0926c9d9daebfaa9`.

## 1. Mục đích và phạm vi

Chương này mô tả cách ba phần Billing, Notification/FCM và Consultation Chat phối hợp trong AURA, dựa trên contract, implementation và báo cáo kiểm thử hiện có. Phạm vi triển khai là Billing Sandbox (`TEST`), notification/push nội dung tối thiểu và chat tư vấn có lưu bền vững. Đây là thuyết minh phần mềm môn học, không phải xác nhận cổng thanh toán production, FCM đã tới thiết bị, hay nghiệm thu lâm sàng.

Các ranh giới chính:

| Thành phần | Sở hữu | Giao tiếp và trách nhiệm |
|---|---|---|
| Billing API | Catalog/price version, order, wallet, reservation, ledger, settlement inbox | PostgreSQL là nguồn sự thật. Kiểm tra quyền hiện hành qua Profile; nhận settlement event và quyết định từ Analysis qua API/event đã định nghĩa. |
| Notification API | Inbox, device registration, delivery job, FCM dispatch, conversation/message/read cursor/chat outbox | Lưu bền vững trong PostgreSQL Notification; phục vụ REST và SignalR; không đọc/ghi trực tiếp DB của service khác. |
| Profile API | Clinic membership, patient/doctor relationship và assignment | Trả quyết định quyền hiện hành; header do client gửi không tự cấp quyền. |
| RabbitMQ / SignalR / FCM | Kênh truyền thông | Chuyển event hoặc thông báo; không phải nguồn sự thật cho ledger, message history hay quyền truy cập. |

## 2. Billing: nạp Sandbox và quyết toán phân tích

### 2.1 Order nạp credit trong Sandbox

Order lưu snapshot giá/credits/environment lúc tạo để thay đổi catalog không làm đổi đơn cũ. Callback `SUCCESS` chỉ hoàn tất order và cập nhật wallet/ledger sau khi amount, currency và trạng thái đơn khớp. `PENDING` giữ order ở trạng thái chờ và không cộng credit. Trạng thái không được hỗ trợ như `UNKNOWN` bị từ chối, order không đổi. Callback lặp với order đã hoàn tất trả receipt cũ và không cộng credit lần nữa.

Đây là luồng Sandbox/TEST; không gọi nó là giao dịch cổng thanh toán production. “Refund” trong order/payment phải được phân biệt với “release” reservation ở luồng phân tích bên dưới.

### 2.2 Reservation và settlement cho analysis

```mermaid
sequenceDiagram
    participant A as Analysis API
    participant B as Billing API
    participant DB as Billing PostgreSQL
    participant Q as RabbitMQ / durable inbox
    participant R as Analysis settlement resolver

    A->>B: Reserve (tenant, analysis, generation, key)
    B->>DB: Transaction: lock wallet + reserve + ledger
    DB-->>B: RESERVED receipt
    B-->>A: Reservation receipt
    A-->>Q: Terminal analysis event (outbox)
    Q->>B: Deliver / replay event
    B->>DB: Persist/deduplicate inbox event
    B->>R: Resolve terminal result and reservation binding
    R-->>B: CAPTURE, RELEASE, NOT_TERMINAL, or hold
    B->>DB: Atomic reservation + ledger + inbox decision
```

- Reserve trừ phần credit khả dụng và ghi reservation/ledger trong cùng giao dịch PostgreSQL. Idempotency key cùng payload trả kết quả cũ; cùng key khác payload là conflict.
- Analysis `COMPLETED` với result hợp lệ mới cho phép `CAPTURE`. Lỗi retryable hoặc trạng thái chưa terminal giữ reservation `RESERVED`; lỗi terminal/`LOW_QUALITY` đã được resolver xác nhận mới `RELEASE` và trả credit.
- Billing ghi settlement event vào durable inbox trước khi ACK broker. Worker claim bằng lease, hỏi resolver về đúng tenant/analysis/reservation/generation, rồi cập nhật reservation, ledger và quyết định inbox nguyên tử. Replay không được tạo settlement lần hai.
- Không suy ra refund/release chỉ từ timeout hoặc mất kết nối. Resolver lỗi, kết quả `NOT_TERMINAL`, mismatch identity/generation hoặc outcome chưa rõ được giữ lại để retry/reconcile, fail closed. Không tự xem `UNKNOWN` là `FAILED`.
- `RELEASE` hoàn lại credit của reservation đang `RESERVED`; refund cho reservation đã capture là thao tác riêng, có kiểm soát/quyền và audit. Không gộp hai thao tác thành một trạng thái.

### 2.3 Bằng chứng Billing

Báo cáo M1 ngày 27/11 ghi nhận trên fixture riêng: M1 regression `48 passed / 0 failed / 0 skipped`; Billing PostgreSQL suite `31 / 0 / 0`; 8 response Billing/Notification khớp schema với negative control; frontend 563 test và 15 Playwright HTTP-mock scenarios. Báo cáo ghi rõ không gọi payment provider thật. Báo cáo repair Sprint 6 ngày 29/11 ghi các suite khác: Billing `32/32`, Analysis `504/504`, Worker `37/37`, M1 PostgreSQL/RabbitMQ/Azurite `53/53`. Đây là các bộ chạy/đợt báo cáo riêng; không cộng các số này thành một lần chạy duy nhất.

## 3. Notification và FCM

Các event có recipient hợp lệ được lưu thành inbox item và delivery job; worker xử lý retry có giới hạn, xác thực device/account và quyền hiện hành. Với `CONSULTATION_MESSAGE`, Notification lấy `conversationId` từ metadata phía server, kiểm tra participant, tenant và quyền đọc; sau đó kiểm tra lại ngay trước lời gọi FCM. Thu hồi quyền hoặc lỗi xác minh không được biến thành lần gửi push được cho phép.

Push chỉ mang tiêu đề/nội dung chung và đường dẫn tư vấn; không đưa tên bệnh nhân, chẩn đoán, ảnh võng mạc, risk score hay nội dung chat vào payload. Mở deep link vẫn cần đăng nhập và kiểm tra quyền hiện hành tại API.

**FCM accepted không đồng nghĩa thiết bị đã nhận hoặc người dùng đã xem.** Bằng chứng hiện có dùng FCM adapter/provider fixture hoặc transport spy; không có xác nhận thiết bị FCM production nhận push. Vì vậy không báo cáo delivery rate tới thiết bị từ số provider accepted.

## 4. Consultation Chat: lưu bền vững trước khi phát realtime

```mermaid
sequenceDiagram
    participant C as Client
    participant N as Notification API / SignalR
    participant P as Profile authority
    participant DB as Notification PostgreSQL
    participant W as Outbox worker / FCM

    C->>N: SendMessage(conversationId, clientMessageId, text)
    N->>P: Check current participant/assignment
    P-->>N: Allow / deny
    N->>DB: Transaction: persist message + notification outbox
    DB-->>N: Durable message ID + timestamp
    N-->>C: ACK and authorized MessagePersisted broadcast
    W->>DB: Poll and claim durable notification outbox item
    W->>P: Recheck recipient access
    P-->>W: Current decision
    W->>DB: Persist inbox item and FCM delivery job
```

- Notification sở hữu conversation, message, read cursor và chat notification outbox. REST và SignalR gọi chung quy tắc service/repository; SignalR chỉ là transport, không thay lịch sử PostgreSQL.
- Kiểm tra participant và quyền hiện hành áp dụng khi tạo/join/đọc/gửi/đánh dấu đã đọc và trước khi gửi protected payload. Khi quyền bị thu hồi, lần đọc/gửi/push tiếp theo bị chặn; socket được đóng theo luồng revoke.
- Gửi message ghi message và outbox trong giao dịch PostgreSQL trước khi ACK/broadcast. Nếu mất ACK, retry cùng `(conversation, sender, clientMessageId, payload)` trả lại message đã lưu; reuse ID với payload khác trả `409`. Đây là idempotent business effect, không phải bảo đảm transport exactly-once.
- Quy tắc hiện hành giới hạn text 1–4000 ký tự, tối đa 16 KiB UTF-8, 30 tin/phút/account; lịch sử phân trang/cursor để reconnect. Nội dung hiển thị phải được encode; không lưu access token hoặc nội dung chat trong browser storage.

## 5. Đối soát và giới hạn bằng chứng

| Nguồn | Kết quả được báo cáo | Giới hạn phải giữ |
|---|---|---|
| [M1 Sprint 6 completion 27/11](m1_sprint6_completion_20261127.md) | Billing 31/31 và M1 48/48 trên fixture DB/broker/blob riêng; response schema; frontend và HTTP-mock checks | Payment provider/FCM production không được gọi; browser HTTP mock không phải deployed full-stack. |
| [W6-M6-04 cross-service verification](w6_m6_04_verification_report.md) | Notification inbox 27/27; consultation PostgreSQL/HTTP/SignalR checks; revoke assignment/membership/account lần lượt 428/846/836 ms; chat dedup, generic push, quyền và redaction | FCM là fake/provider boundary; Playwright dùng mock API; FCM accepted khác actual device receipt. Số đo gắn với baseline/nhánh trong báo cáo đó. |
| [Sprint 6 repair handoff 29/11](sprint6_completion_20261129.md) | Repair report ghi M1 53/53, Billing 32/32, Analysis 504/504, Worker 37/37; consultation socket closure 666/817/790 ms | Đây là bộ suite và đợt kiểm khác với báo cáo M1/M6 nêu trên; không chứng minh cùng image/candidate với source review hiện tại. |
| Source review ngày 02/12 | `develop@5ce676a0aa2943373fe9a45f3c6d4266cc75ca0f` và tree nêu đầu tài liệu | Trong lượt làm SCRUM-421 này không chạy lại test, không deploy, không gửi FCM/payment thật. Chưa tạo candidate manifest chung để gắn toàn bộ test, image, migration và config vào một SHA. |

Trạng thái Jira lúc đối chiếu: SCRUM-421 `In Progress`; SCRUM-383 `In Progress` dù M1 đã ghi comment bàn giao/merge; SCRUM-391 và SCRUM-403 `In Review`. Các comment và báo cáo owner là bằng chứng phạm vi riêng, không tự đổi trạng thái Jira hoặc chứng minh mọi release gate đã qua.

## 6. Truy vết yêu cầu và phần chưa khẳng định

| Jira/requirement | Phần được thuyết minh | Đầu mối evidence |
|---|---|---|
| SCRUM-383 / FR-11, FR-12, FR-27, FR-28, FR-34, FR-35, FR-39 | Catalog/version, Sandbox order, ledger/usage, ownership, template | M1 report; `contracts/billing-openapi.yaml`; Billing source/tests |
| SCRUM-391 / FR-10, FR-20, NFR-5, NFR-12, NFR-18 | Durable chat, authorization/revoke, reconnect, rate limit, FCM boundary | W6-M6-04 report; `contracts/consultation-hub-v1.schema.json`; Consultation source/checks |
| SCRUM-403 / FR-7, FR-15, FR-16, FR-26, NFR-5, NFR-23 | Replay, version binding và cách không suy luận settlement từ timeout/UNKNOWN | Sprint 6 repair report; Billing settlement source/tests; Analysis report snapshot source/tests |
| SCRUM-421 / FR-9, FR-10, FR-11, FR-12, FR-20, NFR-17, NFR-18 | Tổng hợp ranh giới Billing/Notification/Chat và giải thích bằng chứng | Tài liệu này cùng các nguồn bảng trên |

Tài liệu này không tuyên bố thanh toán production, FCM device receipt, clinical accuracy, hoặc toàn bộ hệ thống đã đạt release gate. Kết quả cần retest hoặc candidate-bound phải được báo cáo riêng khi có common candidate và phép chạy tương ứng.

## 7. Tài liệu và implementation tham chiếu

- Jira: [SCRUM-421](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-421), [SCRUM-383](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-383), [SCRUM-391](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-391), [SCRUM-403](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-403).
- Contracts: [`billing-openapi.yaml`](../../contracts/billing-openapi.yaml), [`consultation-hub-v1.schema.json`](../../contracts/consultation-hub-v1.schema.json), [`SPRINT6_INTERFACE_CONTRACTS_V1.md`](../../contracts/SPRINT6_INTERFACE_CONTRACTS_V1.md) (historical planning contract; implementation proof is in source/tests).
- Billing: `src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs`, `CreditSettlementService.cs`, `StaleReservationReconciliationService.cs`, `src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs`, `SettlementInboxRepository.cs`, `OrderRepository.cs`.
- Notification/Chat: `src/services/AURA.Notification.Api/ConsultationService.cs`, `ConsultationRepository.cs`, `ConsultationHub.cs`, `ConsultationOutbox.cs`, `ConsultationDeliveryAuthorization.cs`, `NotificationDeliveryWorker.cs`.
- Checks: `src/services/AURA.Billing.Api.Tests/`, `tests/AURA.M1.RegressionTests/`, `tests/AURA.Notification.ConsultationChecks/`.
