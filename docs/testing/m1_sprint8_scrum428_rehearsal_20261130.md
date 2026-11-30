# SCRUM-428 — đối soát smoke TEST ngày 30/11/2026

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

**Kết quả smoke thật: PASS, 64,984 giây. Chưa là nghiệm thu release/SCRUM-428 Done.** [Runbook](m1_sprint8_smoke_runbook.md), [driver](../../scripts/dev/smoke_candidate.py), [guard tests](../../scripts/release/test_smoke_candidate.py).

## Identity và phạm vi thực thi

- Candidate app SHA `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`. Candidate ZIP SHA-256 `7b219feca41d38ef15fa873389f9dfba3c0f0e3cc300879c18377993be3f5975`.
- Driver đã chạy có SHA-256 `fd08d3749ce139b21f6f022e3c417bd03e208b0b80f2b93ec2bb3f91e54c8070`. Bytes source cuối được so trực tiếp với hash trong report; không sửa thuật toán sau phép đo.
- Private effective Compose SHA-256 `142e38846f4ce4e9e7d58e04dbbf1be6a434161ea1701746f571c66b201b1d1e`; image/source labels của đủ13service và mounted model bytes khớp manifest trước/sau.
- Fixture riêng `aura-m1-s8-install-20261130-r3`, volumes đã cài bởi SCRUM-427, được khởi động lại trên host hiện có. Một Worker, TEST credit, Firebase thật, không bật mock; không phải lượt cài máy sạch.
- Sample mới là RGB native AVRDB `IM000004`,1504×1000, SHA-256 `f7b7a07bc93238d0f3c4cb540b355fd93e2b0d440771171b5e3c58bdeea825a8`. Không chỉnh pixel, không đưa A/V mask chuẩn vào inference. Gói bằng chứng không phân phối lại ảnh/weights/credentials.

## Các kiểm tra đã chạy

| Kiểm tra | Quan sát thực tế |
|---|---|
| Positive trước negative | Saved native sample COMPLETED, non-mock, model/config/threshold + AVR descriptor/DR checkpoint hashes đúng |
| Protected PDF và result | PDF thật bắt đầu `%PDF-`; result và chính URL PDF không có header Authorization đều401; web `/login` trảHTML200 |
| Ảnh lỗi | Per-item REJECTED, code `ERR_UNSUPPORTED_MEDIA_TYPE`; counts image/result/reservation/ledger và số dư trước/sau không đổi |
| Worker outage | Dừng đúng Worker; upload/finalize native sample qua Gateway vẫn nhận durable work, quan sát QUEUED khi Worker chưa chạy |
| Recovery | Worker được start lại trong finally; job qua broker/AI/private Blob/PG và hoàn tất COMPLETED, non-mock, PDF đọc được |
| Tài chính + notification | Đúng1reservationCAPTURED,1RESERVE amount=-1,1CAPTURE amount=0,0RELEASE,1analysis result và1notification inbox cho analysis mới |
| Replay finalize | Cùng idempotency key trả lại analysis ID, không thêm image/result/reservation/ledger hoặc thay số dư |
| Post-run audit | Actual13images và config hash không đổi; anonymous original Blob403; DB2images/2results/8annotation refs,2captured reservations,0active jobs,0push devices,0LIVE wallets |
| Park fixture | Dừng đủ13container có đúng ownership, giữ volumes/evidence sau khi xác nhận0job active |

Cả hai sample trong lượt này đều có AVR available; nhánh unavailable/null được kiểm bằng unit guards và evidence rollback trước, **không phải ca unavailable mới chạy ở smoke này**. Risk nghiên cứu giữ unavailable/null, không tự thành LOW. Không sửa medical labels hoặc model.

## Lượt lỗi công cụ được giữ lại

- Prepare đầu: helper tìm nhầm vị trí `firebase-web-config.json`; dừng trước Docker up. Dùng đúng cấu hình có sẵn, không đổi credentials hoặc tạo tài khoản.
- Execute R1,14,578giây: smoke so nhầm AVR descriptor hash với weights hash, dừng ở positive trước khi dừng Worker/admit ảnh mới. Source `avr_model.py` xác nhận output định danh descriptor. Sửa đối chiếu và thêm regression RED→GREEN.
- Execute R2,15,141giây: helper chỉ chờ lỗi HTTP cho ảnh hỏng, nhưng endpoint trả successful response với per-item REJECTED theo contract. Giữ trạng thái lỗi công cụ, sửa validation theo receipt và thêm regression RED→GREEN; không sửa API để khớp giả định sai của test.
- Execute R3 là lượt PASS nêu trên. Không ghi đè JSON R1/R2, không sửa các báo cáo lỗi thành PASS.

## Kiểm thử, RTM và phần chưa nghiệm thu

10unit/guard tests của smoke +42release controls hiện có: **52/52PASS** trên local. Unit fixtures không chứng minh Docker thật; JSON thực thi và post-audit riêng ở `.superpowers/m1-sprint8/smoke-live/`. Full CI phải gắn commit được đẩy; log/TRX và URL workflow được lưu trong gói bàn giao, không lấy CI của commit trước làm bằng chứng mới.

TC-W8-M1-04 kiểm đường nghiệp vụ FUNDUS qua Gateway/Identity/Profile/Analysis/Billing/Notification/Worker/AI cùng PG/broker/Redis/private Blob. Redis là cache có thể dựng lại; thời gian64,984s là toàn bộ smoke, không là SLA inference20s, p95 resolver5ms hoặc phép đo bốn Worker. Không thử toàn bộ quyền clinic/revoke, Chat, payment callback, external FCM hoặc browser Google callback ở lượt này.

Các prerequisite **SCRUM-427** (máy sạch/người nhận khác) và **SCRUM-418** (backend release review) còn mở tại lúc đọc Jira30/11; task chưa tự Done. Candidate `releaseReady=false`. AES-256/performance/security Sprint7 và **SCRUM-373** độc lập chưa được đóng. [RTM](../requirements/requirements_traceability_matrix_v0.1.md), [release notes](../releases/m1_sprint8_research_candidate_20261130.md) và [SAD](../design/sad_v1.0.md) giữ các giới hạn này. Tác giả tự review theo yêu cầu, không có reviewer độc lập; chưa merge develop.
