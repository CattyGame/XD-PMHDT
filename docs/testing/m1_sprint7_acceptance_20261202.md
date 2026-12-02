# M1 Sprint 7 — nghiệm thu bổ sung ngày 02/12/2026

Nhánh `fix/m1-sprint7-acceptance`, baseline `ecb86062bbfff39009d7304a788757eb4363f3dd`. Các phép thử chạy trong project Docker riêng `aura-s7-acceptance-20261202`, dữ liệu ghi vào bản sao. Bộ AURA dùng chung được tạm dừng theo sự đồng ý của người dùng, sau đó **đã khởi động lại đúng 13 container**, giữ nguyên container ID, image và mounts. 16 container của fixture đã dừng; không xóa volumes hoặc đổi model đang phục vụ. Báo cáo này không tự chuyển Jira sang Done.

**Kết luận:** xử lý batch, đối soát tài chính, restore snapshot và các diễn tập lỗi đã có bằng chứng đạt trong phạm vi TEST. **SCRUM-400 chưa đạt gate resolver p95 <5 ms; không công bố toàn bộ Sprint 7 Done.**

## SCRUM-398 — bảo mật

- Yêu cầu lưu trữ đã được người dùng đổi thành **XTS-AES 128**. Bằng chứng quản trị ngày 01/12 ghi cả C/D mã hóa 100%, Protection On. Docker VHDX thực tế ở `D:\DockerDesktopData\DockerDesktopWSL\disk\docker_data.vhdx`; bind mounts trên C cũng thuộc ổ được mã hóa. Đây là bằng chứng có ngày thu thập, không phải kết quả đọc mới bằng quyền quản trị ngày 02/12.
- Security workflow remote trên baseline phát hiện năm finding của `websocket-driver` 0.7.5 (một Critical, bốn High). Đã nâng override và lockfile lên **0.8.1** theo [advisory của upstream](https://github.com/faye/websocket-driver-node/security/advisories/GHSA-7487-9gcw-9w8w). Không thêm dependency mới.
- Lượt Trivy local đầu tiên kiểm snapshot nguồn và 13 image ID theo DB cache lúc đó: PASS. **Kết quả này đã được kiểm lại và thay thế cho quyết định release** khi remote CI phát hiện bốn finding High OpenSSL ở Azurite; DB mới còn phát hiện tám finding trên bốn image local web/PostgreSQL/RabbitMQ/Redis. Không dùng cache cũ hoặc miễn trừ để chốt PASS.
- AURA CI `46790756005` attempt 2 và ADR005 `46790755569` attempt 2 trên baseline đều thành công. Đây chưa phải CI cho commit bản sửa mới.
- Web regression Linux: **566 pass, 5 optional skip**. Lượt Windows trong lúc thiếu tài nguyên có lỗi; giữ log gốc, isolated result-page rerun 11/11 pass. Không tăng timeout hay nới assertion để biến lỗi thành pass.
- Client benchmark dùng chính `AddAnalysisServiceClients`: từ chối redirect và giữ timeout của production. **26 test** service token/redirect/scope pass, không skip.
- Live authority trên bản sao DB: account bị khóa lập tức bị từ chối; sau khôi phục được cho phép. Luồng public giữ **cùng Firebase JWT**: 200 → khóa account → **403 `ERR_ACCOUNT_DISABLED`** → khôi phục → 200. Không cache quyết định cho phép để đạt số đo.

`npm audit` bị automatic approval review từ chối vì gửi dependency tree đến registry; không chạy vòng qua chặn. Kiểm tra thay thế dùng Trivy local. Phải đối chiếu remote CI cho đúng commit trước khi merge; [Actions của nhánh sửa](https://github.com/CattyGame/XD-PMHDT/actions?query=branch%3Afix%2Fm1-sprint7-acceptance) giữ kết quả riêng với các run baseline ở trên.

### Cập nhật OpenSSL và bộ candidate sau kiểm tra remote

Remote run `46827678824` trên `e65dbc0` tìm thấy CVE-2026-107494/CVE-2026-124709 trong libcrypto3/libssl3 của Azurite; AURA CI `46827670058` và ADR005 `46827674506` trên cùng commit đều thành công. Giữ nguyên run security FAIL và artifact gốc, không rerun cùng image để chọn lần xanh.

- Thêm derivative Azurite theo mẫu PostgreSQL/Redis/RabbitMQ: base ghim digest, `apk upgrade --no-cache`; libcrypto3/libssl3 lên **3.5.10-r0**. CI dựng derivative này thay cho quét trực tiếp base chưa vá.
- Dựng lại PostgreSQL/Redis/RabbitMQ bằng các recipe hiện có. Web chỉ nâng lớp OS của đúng serving image cũ, giữ nguyên bundle đã build/Firebase config; user 101, entrypoint, cmd và env không đổi. Source Dockerfile web vốn đã có bước nâng package; binding của lượt vá runtime local được lưu riêng.
- Quét lại **đủ 13 image ID candidate** bằng cache Trivy mới riêng: **PASS, 0 blocker, 0 exception**. Bản gate dùng nguyên scanner/evaluation/policy, chỉ đổi tên cache volume của fixture; source/adapted SHA và đúng một thay đổi được ghi trong `fresh-scanner-binding.json`.
- Azurite mới: ba object private × 65.536 bytes được restore/export bằng production CLI qua TLS và khớp SHA-256; unsigned access403; sai CA/hostname/endpoint và tamper đều bị từ chối.
- PostgreSQL mới: TLS1.3 và ba test production notification worker trên `VerifyFull` pass, 0 skip. Redis TLS PING pass. RabbitMQ AMQPS handshake TLS1.3 và HTTPS management publish/get/ACK trên queue UUID riêng pass. Web bundle hash trước–sau trùng, HTML200; không thay điều này cho kiểm thử Google login/FCM receipt thật.
- `compose.security.yaml` ghim bộ 13 image hiện hành, gồm bốn application image đã đổi từ baseline 01/12 và năm image OS vừa vá. Render overlay hợp lệ; năm control test policy security pass.

Hai lần kiểm thử harness chưa đạt được giữ lại: assertion version dùng `apk info -v` không còn phù hợp APK3; lần tạo queue classic không durable trả HTTP400. Đã sửa cách đọc metadata sang `apk list --installed`, dùng queue durable riêng và cleanup rõ ràng; các tiêu chí TLS, nội dung file và ACK không bị nới.

**Phạm vi:** hai cửa sổ 100 ảnh/RTO bên dưới chạy **trước** lượt vá OS cuối; sau vá có các regression mục tiêu nói trên, chưa lặp lại hai cửa sổ performance. Bộ AURA dùng chung đã phục hồi vẫn giữ image cũ, **chưa rollout candidate đã vá**; không coi scan candidate sạch là shared deployment đã sạch.

## SCRUM-399 — phục hồi snapshot

Restore vào target riêng mới và target đã có dữ liệu: **PASS**.

| Bằng chứng | Kết quả |
| --- | --- |
| Migration/schema | 48 migration, so fingerprints của các bảng được bảo vệ |
| Tệp private | 1.274 referenced/archived/restored objects, gồm originals, annotations, reports; một PDF |
| Tham chiếu thiếu | 0 |
| RTO đầu cuối, target mới | 289,7558209 giây |
| RTO đầu cuối, target đã có dữ liệu | 232,7148604 giây |
| Gate RTO | Cả hai dưới 720 giây |
| Negative controls | Từ chối sai key, archive bị sửa, sai target storage/DB |
| Bản ghi trong snapshot bị mất | 0 |
| Probe đã ACK sau snapshot bị mất | 1, đúng giới hạn của phục hồi snapshot |

Archive mã hóa 356.232.280 bytes; SHA-256 `7aba425376a9a6854c15f152b93c8519fffde6559438ef032f1bafd490226ef6`. Không suy ra RPO=0 cho ghi sau backup hoặc có WAL/PITR khi chưa kiểm thử.

Cleanup ban đầu từ chối vì nhãn lịch sử của temp target khác nhãn guard. Đã đối chiếu chính xác ID/name/creation log rồi chỉ xóa temp target, anonymous volume, network và staging thuộc lượt thử này. Bản sao nguồn và dữ liệu dùng chung không bị xóa. `restore-cleanup.json` lưu cả lần từ chối và cleanup được xác minh.

Giới hạn vận hành: snapshot cũ không chứa yêu cầu xóa/thu hồi phát sinh sau backup. Trước khi kích hoạt một bản restore thật phải cách ly và đối soát privacy/revocation phát sinh sau snapshot. Chưa có kiểm chứng journal độc lập cho việc này; không coi restore fixture là chứng nhận privacy recovery production.

## SCRUM-400 — tải đọc, resolver và RAM

- Bản sao capacity có **2.007 account, 10.307 analysis metadata**. Dữ liệu bổ sung là metadata synthetic REJECTED, không tạo kết quả AI giả.
- **20 reader đồng thời**, 2.000 request đo sau warm-up, không lỗi; p95 **1.399,3235 ms**. Các reader dùng một authenticated principal; không trình bày thành 20 tài khoản khác nhau hoặc 10.000 ảnh đã suy luận thật.
- Resolver idle đầu tiên: ba lượt 500 warm-up + 3.000 mẫu, p95 gộp **5,2407 ms — FAIL**. Cold ghi riêng. Lượt này chưa có prewarm server 60 giây.
- Resolver khi diagnostic batch hoạt động: p95 từng lượt **7,9638 / 7,3348 / 7,3321 ms — FAIL**. Giữ nguyên toàn bộ mẫu, không chọn lượt nhanh nhất.
- Thử riêng `Max Auto Prepare=32` thay cho 16, `Auto Prepare Min Usages=5`; chỉ cache kế hoạch SQL, không cache quyết định quyền. Sau ít nhất 60 giây prewarm, p95 gộp 9.000 mẫu idle **4,2207 ms — PASS**. Protocol warm-up khác lượt idle cũ nên chưa kết luận nhân quả từ việc tăng giới hạn. Cần gate lúc AI hoạt động.
- Giữ giới hạn pool, TLS, kiểm quyền hiện hành và ngân sách container; không đổi cấu hình bộ AURA dùng chung. [Npgsql mô tả prepared statements](https://www.npgsql.org/doc/prepare.html).

Resolver trong batch mới một worker: **9.000 mẫu, p95 gộp 6,5139 ms — FAIL**; từng lượt 4,4597 / 6,7400 / 7,3293 ms, cold 866,1481 / 399,2037 / 475,6638 ms. Không lấy riêng lượt đầu đạt để chốt gate.

Hai batch **PASS xử lý/tài chính**, giữ cùng AI container/PID/start time xuyên hai cửa sổ:

| Phép đo | Một worker | Bốn worker |
| --- | --- | --- |
| Thời gian admission đến đối soát | 1.294,359 giây | 1.205,500 giây |
| Completed / quality failure / duplicate / pipeline failure | 80 / 20 / 0 / 0 | 80 / 20 / 0 / 0 |
| Reservation đã đối soát / sai lệch | 100 / 0 | 100 / 0 |
| Stored AI processing p95 trên 80 kết quả hoàn thành | 13.273,95 ms | 13.216,34 ms |
| Stored AI processing p99 | 84.024,10 ms | 33.963,84 ms |
| Đỉnh Docker memory quan sát lớn nhất trong các container | 70,22% cap | 73,02% cap |
| Resolver: tổng mẫu / p95 | 9.000 / **6,5139 ms — FAIL** | 9.000 / **5,8304 ms — FAIL** |

Integrated `/ready` được xác nhận trên cùng AI process trước mỗi workload. Không loại ảnh chậm hoặc đoán process-cold từ thứ tự manifest. Duration AI không gồm queue/network và không bao gồm 20 ca chất lượng thất bại không có duration kết quả. Không OOM hoặc restart trong các fixture. Bốn worker không làm số slot inference thực tế tăng từ 1; không suy ra hệ số tăng tốc 3,5× từ số replica.

Resolver bốn worker p95 từng lượt **5,9422 / 5,7237 / 5,8890 ms**; cold ghi riêng trong evidence. **Thử prepared statements chưa đủ để đạt SLO dưới tải; không promote config thử vào bộ dùng chung.** Muốn chốt gate phải tối ưu/đo lại trên môi trường triển khai đáp ứng SLO hoặc có quyết định sửa tiêu chí được ghi nhận riêng. Không tự đổi ngưỡng hoặc cache quyền hiện hành.

API end-to-end của lượt một có 419 lần gọi, gồm **29 HTTP 409 được retry theo hợp đồng upload**, không có 5xx trong tập mẫu này. `apiErrorRate` thô là 6,9212% vì bao gồm các 409 này; không sửa thành 0 hoặc suy ra uptime dài hạn từ lượt thử. P95 public API là 2.078 ms, khác với phép đo resolver nội bộ dưới 5 ms.

## SCRUM-401 — phục hồi khi có công việc đang xử lý

- Attempt 1 bị HTTP 502 trước admission do private fixture công bố SAS endpoint Azurite sai port. Application giữ đúng allowlist port 10000; không nới bảo vệ nguồn. Xác minh không có reservation mới rồi sửa port của fixture. Giữ lần thất bại.
- Attempt 2 có 100 file native khác bytes nhưng tái dùng principal cũ nên có hai ảnh trùng hợp lệ. Đã đánh dấu thành lượt diagnostic trước khi gây fault; không dùng làm bằng chứng 100 inference mới hoặc performance ổn định.
- Kết quả diagnostic: **79 COMPLETED, 19 quality failure, 2 DUPLICATE**, 0 active, không pipeline failure. Đối soát reservation/ledger/wallet pass, ảnh trùng không bị tính phí mới.
- Ngắt Redis, RabbitMQ và PostgreSQL lần lượt khi còn **51 / 50 / 49** công việc active. Redis/broker cho phép đọc durable fallback; DB mất kết nối trả **503 fail closed**. Phục hồi lần lượt **9,500 / 10,796 / 8,969 giây**. Xóa cache riêng rồi đọc PostgreSQL dựng lại hai batch cache key.
- Worker crash/restart trong lúc batch hoạt động, sau đó hội tụ terminal và tài chính pass.
- Replay canonical completion event ba lần: hai consumer đều nhận/ACK đủ ba lần, ledger/inbox/settlement không tăng trùng. Đây là bằng chứng cho event đã kiểm, không tuyên bố exactly-once cho mọi lỗi.
- Redis drill chỉ kết nối loopback port từ immutable ID của container đã kiểm nhãn sở hữu. CA và hostname được xác minh bằng cùng kết nối TLS trước AUTH; hostname chứng chỉ không được dùng để đổi đích của FLUSHDB. Live PING pass, hostname sai bị từ chối; unit controls giữ kiểm tra fixture và batch phải đang active.

Hai UID TEST mới đã tạo, mỗi UID có 0 analysis trước lượt đo và 120 synthetic TEST credits. Cùng 100 file native được đo một và bốn worker, không fault/build/scan hoặc đổi CPU/model trong cửa sổ đo. **Cả hai lượt** có 80 COMPLETED, 20 LOW_QUALITY, 0 DUPLICATE, 0 PIPELINE_FAILURE; đủ 100 reservation hội tụ, `financialDiscrepancies=[]`; **55 MEASURED, 25 UNAVAILABLE, 20 QUALITY_FAILURE**. Kết quả thiếu AVR giữ `null`, lý do thiếu và không suy diễn thành nguy cơ thấp. Không lấy diagnostic 98 job mới thay cho gate 100 ảnh mới.

Sau hai cửa sổ tải, **ba integration test FCM failure** dùng PostgreSQL thật và production delivery worker với transport giả lập có kiểm soát: provider outage/process restart, chỉ retry device thất bại, hết retry vào dead letter đều PASS, 0 skip. Không gửi thông báo thật hoặc tuyên bố có cloud receipt. **Chín harness control test** PASS, gồm bảy kiểm tra fault drill/Redis và hai kiểm tra reader; phản hồi Redis lỗi/cụt/quá dài không được ghi thành thành công hoặc lộ chi tiết nhạy cảm.

## Bằng chứng và trạng thái bàn giao

Raw evidence nằm trong `.review-evidence/s7-acceptance-20261202/` (gitignored). Thư mục này chứa cả private token/config; **không nén toàn bộ để bàn giao hoặc commit**. Các file công khai được đối soát riêng: `security-all-patched-fresh-db.json`, `images-patched-final.json`, `fresh-scanner-binding.json`, `azurite-patched-regression.json`, `infra-patched-regression.json`, `ci-patch-status.json`, `recovery-full-azure.json`, `restore-cleanup.json`, `reader-capacity.json`, `native-comparison-final.json`, `resolver-active-{one,four}-summary.json`, `inflight-dependency-recovery.json`, `worker-crash-recovery.json`, `canonical-replay-current.json`, `public-revocation-current.json`, `notification-failure-summary.json`, `shared-runtime-restored.json` và `owned-runtime-final.json`. `security-current.json` là lần cache cũ, được giữ làm lịch sử.

Chưa merge bản sửa mới, chưa chuyển Jira Done. FCM receipt thật, uptime dài hạn và privacy journal sau snapshot chưa được xác minh trong lượt này. Các gate chưa đạt phải giữ nguyên trạng thái, không thay số đo hoặc suy diễn AVR thiếu thành 0/nguy cơ thấp.
