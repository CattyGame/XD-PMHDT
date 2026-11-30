# SCRUM-422 — Sandbox receipts và chuẩn bị demo ngày30/11/2026

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

**Sandbox API/ledger: PASS. Hai phiên UI, thiết bị FCM và người khác diễn lại: chưa xác nhận. Không tự chuyển SCRUM-422 Done.** [Runbook](m1_sprint8_demo_runbook.md), [receipt template](m1_sprint8_demo_receipts.template.json).

## Baseline / loại bằng chứng

- App SHA `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`; candidate ZIP SHA-256 `7b219feca41d38ef15fa873389f9dfba3c0f0e3cc300879c18377993be3f5975`.
- Dùng lại fixture sở hữu riêng `aura-m1-s8-install-20261130-r3`, đủ13image IDs/source labels khớp bộ đã cài; private profile SHA-256 `142e38846f4ce4e9e7d58e04dbbf1be6a434161ea1701746f571c66b201b1d1e` không đổi. TEST billing, Firebase thật, không mock.
- Harness Sandbox đã thực thi SHA-256 `fbc27b28d921c8a20f4921dd90525f9caf13399d4bd78fa25a3b356c4c6db188`. Chỉ đọc token/config từ private workspace; gọi API qua Gateway, không direct UPDATE wallet/ledger. Code nguồn harness và report được đưa vào gói evidence đã rà soát, không đưa credentials.
- Đây là `LIVE_API_WITH_REAL_FIREBASE_TEST_SANDBOX`, **không phải** hai phiên UI người dùng hoặc thanh toán nhà cung cấp LIVE. Không tạo/reset tài khoản Firebase trong công việc này.

## Sandbox đã chạy thực tế

| Case | Receipt và kết quả |
|---|---|
| Catalog → create | Package1, priceVersion `c71cbb24-d580-40a7-aec3-72f5af7d6795`, snapshot20.000VND/1credit khớp catalog tại lượt thử; cùng create key/body giữ một order |
| Success | Order `e94bf75c-8493-4480-a9c9-7b580d85303c`, TEST/COMPLETED; transaction response `SANDBOX-TX-1796038211877-9737`; số dư0→1, đúng1ledger CREDIT |
| Replay | Cùng order; backend `replayed=true`, số dư vẫn1, CREDIT count vẫn1; transaction response mới `SANDBOX-TX-1796038215381-1267` không bị dùng làm bằng chứng cộng lần hai |
| Failure | Order TEST riêng `b9649b9a-457e-447a-8e4c-f528cfa4ecfb`, CANCELLED; transaction `SANDBOX-TX-1796038218959-9830`, CREDIT count0, số dư không đổi |
| Post-audit | Đúng1completed TEST order/1cancelled TEST order vừa thử; success delta1,0active jobs/0push devices/0LIVE wallets; actual images/profile/harness bytes không đổi |
| Park fixture | Dừng13container thuộc fixture sau khi kiểm quiescent; giữ volumes, order/ledger/history/evidence |

Các giá trị giá/credits ở đây là snapshot lần thử, không thay catalog hiện hành của một lần demo sau. Một transactionId mới do simulator sinh khi gọi replay không tự là giao dịch đã topup mới; đối soát order và ledger là căn cứ.

## UI và socket/FCM checks

- Chạy8file Vitest hiện có về PaymentPage/PaymentSuccessPage/ConsultationsPage, NotificationPushTestPanel, FCM hook/toast/settings và device session: **58/58PASS**. Đây là frontend tests với fixtures, không là receipt thiết bị hoặc người dùng khác diễn lại.
- [CrossServiceSocketAndFcmChecks](../../tests/AURA.Notification.ConsultationChecks/CrossServiceSocketAndFcmChecks.cs) kiểm PostgreSQL/socket, message persist/dedup/read, revoke và payload generic qua **CapturingFcmClient spy**, với Identity/Analysis authority fixtures. Full CI đúng commit và log artifact được lưu trong gói bàn giao; không đổi tên spy thành gửi FCM thật.
- Profile Nginx candidate không có panel DEV test-push. [Runbook](m1_sprint8_demo_runbook.md) tách rõ sự kiện Chat thật trên candidate và profile diagnostic Development riêng. Provider accepted, inbox chưa đọc, foreground receipt, background OS notification và click/auth là các quan sát khác nhau.

## Việc còn cần người diễn lại / thiết bị thật

1. Hai tài khoản patient/doctor hợp lệ và analysis clinic được phân công, hai browser sessions tách storage; gửi/đọc/reconnect và revoke theo [runbook](m1_sprint8_demo_runbook.md).
2. Quan sát foreground/background FCM trên client, đối chiếu correlation; click notification qua auth và wrong/revoked-account denial. Không dùng screenshot/video Sprint5 để chốt source hiện tại.
3. Thành viên khác ghi operator, SHA/profile, receipt IDs và artifact hashes; chỉ sau lượt đó mới đổi các cờ pending trong template. Chưa có video dự phòng cho source này thì giữ artifact null; được dùng backend/inbox làm phương án dự phòng có nhãn rõ.

Tại lần đọc Jira30/11: SCRUM-383 In Progress, SCRUM-394 In Progress, SCRUM-411 In Review; còn phụ thuộc nghiệm thu. Các gate máy sạch427, security/performance/AES-256 và khoa học373 không được miễn. Tác giả tự review theo yêu cầu; chưa có review độc lập, không merge develop, không có clinical/production acceptance.
