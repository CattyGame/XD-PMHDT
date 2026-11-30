# M1 Sprint 7 — đối soát tích hợp ngày 29/11/2026

**Cập nhật 30/11:** [candidate security mới](m1_sprint7_security_remediation_20261130.md) đạt quét source/dependency và 13 image, 0 blocker/exception; 661 native test và TLS/data compatibility đạt. Mapping C/D đã có; encryption hiện NOT_TESTED chờ JSON quản trị, Jira thiếu scope ghi. Bảng 29/11 bên dưới bảo lưu kết quả image lịch sử; không dùng nó để bỏ qua hoặc suy PASS cho image khác.

**Kết luận hiện tại: chưa nghiệm thu toàn bộ Sprint 7.** Nhánh `fix/m1-sprint7-integration`, [draft PR 123](https://github.com/CattyGame/XD-PMHDT/pull/123), chưa merge `develop`, chưa chuyển Jira Done. Không hạ tiêu chí để đổi kết quả FAIL thành PASS.

## Phạm vi và phiên bản

- Nền Sprint 6: `develop@c50988b1795310c1d00aedb01155fc199b53bc15`.
- Image ứng dụng đã chạy: source `37de098473861db1d0822d0ea6131f944c2a63d9`, tree `cdf1671c5bac15d67448838f6bf405316bd7ab7e`. Image ID cụ thể nằm trong `frozen-images.json` của gói bằng chứng.
- Harness batch tại `e8e6af282531a0a6babd3cd6bd6e92289040046d`. Các sửa sau mốc image chỉ thuộc harness, test, CI và tài liệu; kiểm tra diff `src/` và `infra/` trước khi dùng bằng chứng cho HEAD mới.
- Fixture riêng `aura-m1-s7-integration-20261129`, nhãn `aura.fixture=m1-sprint7-integration`; dữ liệu và volumes Sprint 6 được giữ nguyên. Credentials, token và private key ở ngoài Git, không nằm trong gói bàn giao.
- WSL giới hạn 7 GiB; Docker báo khoảng 6,77 GiB khả dụng. AI dùng 8 guest vCPU, các service còn lại guest vCPU 8–11. Không suy guest affinity thành thông tin P/E-core vật lý.
- Model, cấu hình và 100 input native được giữ nguyên. Không promote RRWNet V4/APTOS trong công việc M1 này; không tạo số đo hoặc xác nhận chuyên gia giả.

## Đối chiếu task

| Task | Bằng chứng đã có | Phần còn thiếu/chưa đạt |
|---|---|---|
| SCRUM-398 | Source/dependency và 9 image ứng dụng không có blocker/exception; 13 endpoint TLS, kiểm CA/hostname/protocol và kết nối PostgreSQL/Redis thật | AES-256 chưa đạt. Quét bổ sung 4 image hạ tầng có 143 cảnh báo High/Critical chưa xử lý/đánh giá ngoại lệ; không công bố security toàn stack PASS |
| SCRUM-399 | Restore fresh và populated; 70 bảng, 15 blob, 12 tham chiếu, 1 PDF; đối soát snapshot/ledger/outbox/inbox và các negative control | Đủ bằng chứng kỹ thuật trong phạm vi fixture; còn bước review/merge của nhóm. Không có WAL/PITR cho các ghi sau snapshot |
| SCRUM-400 | Tổng pool tối đa 100/136 cho 1/4 worker, cộng 16 connection dự phòng nhỏ hơn 160; cả hai lượt tải không OOM/restart, RAM quan sát dưới 80%; admission/lease/retry có test | Resolver p95 warm chưa dưới 5 ms. AI p95 warm bốn worker 22,37 s, vượt 20 s; tải đọc và lỗi cần xem từng lượt, không suy PASS từ health |
| SCRUM-401 | Hai chế độ đều đủ 100 terminal, không lệch credit; cache tái dựng từ PostgreSQL; fault Redis/Rabbit/PG; replay canonical không tăng ledger/inbox | Phụ thuộc SCRUM-400 còn chưa đạt. FCM failure/recovery là provider test double với persistence thật, chưa phải diễn tập mất kết nối FCM tới thiết bị thật. Không suy uptime năm từ cửa sổ quan sát |

## Các lỗi tích hợp đã sửa

1. Giữ đầy đủ thứ tự 46 migration: publisher role của Sprint 7, admin decision notification của Sprint 6, hardening cuối cùng.
2. Khôi phục scope `profile:notify` cho Notification authority; service JWT được tái sử dụng có giới hạn, quyền tài khoản/tài nguyên vẫn hỏi authority hiện hành.
3. Giữ model cache một phần tử, kiểm integrity trước mỗi inference và sao chép metadata DR cho từng response; không cache prediction.
4. Giữ readiness/config fail closed của Sprint 6 khi thêm một inference slot FIFO và tối đa ba waiter. Worker tôn trọng backpressure, timeout tổng và lease.
5. Tính RAM toàn bộ service có cấu hình, bao gồm web; sửa fixture publisher role tránh mất mật khẩu sau khi mở connection.
6. Bổ sung TLS cho web/proxy API/SignalR; vá Nginx/Alpine trong image web, bỏ các module không dùng đang ghim phiên bản cũ. Private key web chỉ đọc bởi UID 101 theo quyền tối thiểu.
7. Harness fault/reader dùng HTTPS, kiểm nhãn fixture rõ ràng, Redis password qua environment. Upload chỉ retry hữu hạn theo hợp đồng 409/429 hoặc 503 `ERR_NETWORK` có `retryable=true`, giữ nguyên idempotency key.
8. Harness HTTP tái sử dụng SSL context đã kiểm CA/hostname thay vì nạp lại trust store trên mỗi request. Nếu thay nội dung file CA, khởi động lại harness. Cấu hình đường dẫn CA thay đổi sẽ tạo context mới. Không chấp nhận redirect mang bearer.
9. Reader giữ nguyên các request lỗi và ghi mã lỗi/retryable theo allowlist, không xuất thông báo chứa thông tin riêng tư và không tự retry để che lỗi.

## Ba lượt 100 ảnh native

Mỗi lượt có **55 MEASURED, 25 UNAVAILABLE, 20 QUALITY_FAILURE, 0 PIPELINE_FAILURE**; 100 reservation, 80 capture, 20 release, wallet 120 → 40, không có chênh lệch tài chính. `UNAVAILABLE` giữ `null + reason`, không đổi thành AVR 0/nguy cơ thấp.

| Chế độ | Thời gian quan sát | AI processing p95, 80 kết quả | Resolver p95 gộp 9.000 mẫu | HTTP không thành công được giữ lại |
|---|---:|---:|---:|---|
| 1 worker, Windows model bind | 2.224,42 s | 27.289,83 ms — FAIL | 5,7044 ms — FAIL | 16 × 409 |
| 1 worker, Linux model volume | 1.587,56 s từ lúc resume | 18.525,29 ms — đạt mục tiêu riêng này | 8,4355 ms — FAIL | 0 trong cửa sổ resume; admission lỗi trước đó được lưu riêng |
| 4 worker, cùng Linux model volume | 1.624,70 s | 22.366,66 ms — FAIL | 8,6166 ms — FAIL | 12 × 409, 2 × 503 |

Lượt Linux một worker đã gián đoạn ở admission: 97 item staged, 3 declared, chưa finalize. Sau sửa bounded retry, tiếp tục **cùng batch**, không cấp lại credit hay thay ảnh. Không dùng hai thời gian quan sát Linux để tuyên bố hệ số tăng tốc end-to-end.

Hai cửa sổ Linux dùng cùng AI container/process, readiness smoke thành công trước inference, cùng model/input bytes/caps. AI processing time lấy từ kết quả đã lưu, **không gồm** FIFO, queue, mạng và storage. Không loại mẫu chậm theo thứ tự manifest. Cold native sau đó là phép đo riêng, sau khi hai cửa sổ đã kết thúc.

Resolver chạy cố định 3 lượt × 3.000 mẫu sau 500 warm-up/lượt, cold ghi riêng. Không chọn riêng lượt tốt nhất để nghiệm thu. Chẩn đoán idle: full HTTP p95 6,9352 ms; Profile logic 3,3681 ms; Identity HTTP 3,3490 ms; Profile SQL 2,0585 ms. Các percentile này không cộng trực tiếp và không chứng minh riêng CPU/RAM là nguyên nhân duy nhất. Không dùng cache quyền dương để vượt gate.

PostgreSQL xác nhận cả ba lượt có đúng 100 job, mỗi ảnh một job, attempt tối đa 1, không retry job. Với bốn worker, dispatch→terminal p95 84.955,06 ms; admission→terminal p95 1.326.419,56 ms. Đây là thời gian tổng hợp có wait/network/processing/storage, không phải số đo pure queue.

## Khả năng phục hồi và tài nguyên

- 16 container sau hai cửa sổ không OOM, không restart, cgroup không ghi nhận OOM/kill. Sau khi lưu bằng chứng này mới chủ động restart AI để đo cold.
- Một request native `IM000001.JPG` đầu tiên sau restart, chỉ gọi `/health`, không gọi `/ready`: HTTP 72.718,00 ms, processing 72.554,96 ms, `is_mock=false`. Đây là process cold; không flush cache filesystem/host và không phải end-to-end có lưu DB/thanh toán.
- Redis outage: đọc bền vững HTTP 200, phục hồi khoảng 10,094 s; Rabbit outage: 200, khoảng 7,12 s; PostgreSQL outage: 503, khoảng 10,884 s. `FLUSHDB` trong fixture dựng lại hai cache key từ PostgreSQL. Phạm vi là đọc batch terminal khi dependency lỗi, không thay cho mọi kịch bản worker đang chạy.
- Phát lại **một event completion canonical đã commit, ba bản sao** qua Rabbit management HTTPS. Cả Billing và Notification nhận/ACK thêm ba lần; tập ID ledger/inbox và số settlement giữ nguyên. Không suy thành chứng minh exactly-once cho mọi event.
- Restore fresh **20,586 s**, populated **24,407 s**, nhỏ hơn 720 s. Wrong key/tamper/wrong DB/wrong storage bị chặn. Snapshot bảo vệ mất 0 ghi; một ghi ACK sau snapshot cố ý không phục hồi được, được lưu rõ trong RPO. Backup AES-256 + HMAC không chứng minh mã hóa volume.

## Bảo mật mở rộng: image hạ tầng

| Image đã chạy trong fixture | High/Critical phát hiện | Ghi chú |
|---|---:|---|
| Azurite | 80 | Alpine và dependency Node; bao gồm cảnh báo Critical |
| PostgreSQL | 55 | Alpine và Go stdlib trong binary `gosu`; bao gồm cảnh báo Critical |
| RabbitMQ | 3 | Alpine |
| Redis | 5 | Alpine |

Tổng cộng **143 occurrence (135 High, 8 Critical), 106 ID khác nhau**. Đây là kết quả scanner theo exact image ID, chưa phải chứng minh mọi CVE khai thác được trong profile này. Chưa có exception về exploitability được người có thẩm quyền chấp nhận. Giữ FAIL đến khi nâng/vá image, đánh giá đường khai thác, quét lại và diễn tập tương thích; không tự bỏ cảnh báo để nghiệm thu. Không thay âm thầm image đã được benchmark bằng tag mới.

## AES-256 và giới hạn bàn giao — lịch sử 29/11

**Sửa đổi 30/11/2026:** người dùng chuyển yêu cầu sang XTS-AES 128; chấp nhận XTS-AES 256 đã có. [Tiêu chí và lệnh thu hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) thay thế yêu cầu nâng Windows/đổi cipher bên dưới. Output C/D cũ phù hợp cipher mới tại lúc thu; cần evidence quản trị và mapping storage trên target để nghiệm thu. Không sửa 143 cảnh báo scan hoặc số đo hiệu năng thành PASS.

Người dùng giữ nguyên AES-256 theo SRS, chưa có Windows Pro và đã yêu cầu tạm giữ gate chưa đạt. Chứng cứ operator trước đó là C/D `XTS-AES 128`, Protection On; collector không có quyền admin trả `NOT_TESTED`. Chưa nâng Windows, mua license, giải mã hay đổi cipher. Xem [hướng dẫn operator](../development/m1_sprint7_aes256_operator_handoff.md).

Các suite đã thực thi trong phiên tích hợp: build solution 0 lỗi; 33 AI, 60 M1, 54 Worker, 515 Analysis, 32 Billing test không skip; Profile 21 HTTP + 47 DB checks, Notification 27 persistence checks. CI năm workflow xanh ở `e8e6af2`; các thay đổi harness cuối phải kiểm tra CI theo HEAD mới trong gói bằng chứng, không kế thừa trạng thái xanh của SHA cũ.

Lượt reader đầu dùng 20 luồng, một principal đã xác thực, 2.000 request trên 2.005 account/10.303 analysis metadata, không lỗi nhưng có chi phí nạp TLS trust store theo request. Lượt sau tái sử dụng trust context: p95 **773,47 ms**, 1/2.000 request trả 503 nên **FAIL**. Sau bổ sung chẩn đoán mã lỗi, một lượt độc lập cùng quy mô đạt 0/2.000 lỗi, p95 **639,64 ms**, RAM cao nhất **63,75%**; cleanup khôi phục cấu hình, xóa clone và giữ nguyên population nguồn. Đây là một lượt PASS, không chứng minh lỗi 503 trước đó đã được sửa hay tính ổn định tuyệt đối. Kết quả và cleanup lưu trong `reader-capacity-live.json`; hai bản trước giữ nguyên trong gói bằng chứng.

Hai sửa harness cuối được kiểm theo RED→GREEN; 42 control test hiện tại qua đủ sáu suite. Phần ứng dụng và image không đổi nên không gán chúng một image SHA build mới. Self-review do chính tác giả thực hiện theo yêu cầu không subagent; chưa có review độc lập và chưa có xác nhận thiết bị FCM thật trong phạm vi lần bàn giao này.

Đây là hệ thống nghiên cứu phục vụ môn học, không xác nhận lâm sàng. Các giới hạn AES-256, image hạ tầng, resolver, AI bốn worker và failure/recovery chưa bao phủ đầy đủ vẫn phải được nhìn thấy trước khi nhóm quyết định merge/nghiệm thu.
