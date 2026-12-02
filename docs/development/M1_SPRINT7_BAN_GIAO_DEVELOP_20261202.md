# M1 Sprint 7 — bàn giao tích hợp develop ngày 02/12/2026

## Quyết định bàn giao

Theo yêu cầu của chủ dự án: tích hợp mã nguồn M1 vào `develop` để các thành viên tiếp tục Sprint 7; **hoãn đo lại hiệu năng đến giai đoạn hoàn thiện dự án**. Giữ nguyên mục tiêu resolver warm p95 `<5 ms` trong tiêu chí hiện hành và ghi nhận sai lệch là hạn chế đã biết. Bàn giao source không tự đổi SRS, chuyển Jira Done hoặc xác nhận các gate chưa kiểm.

Các đầu vào tích hợp:

- M1: `e65dbc0` và `27bd8d4`, nhánh `fix/m1-sprint7-acceptance`.
- Develop đã bao gồm M6/PR #132: `1291489bf10542dd86a53a9d755ac425fe311184`.
- Đã hợp nhất develop này vào nhánh M1, giữ toàn bộ thay đổi privacy, tombstone, migration và giao diện của M6. Kết quả kiểm thử của cây tích hợp xem [CI của nhánh bàn giao](https://github.com/CattyGame/XD-PMHDT/actions?query=branch%3Afix%2Fm1-sprint7-acceptance); khi tiếp tục triển khai, đối chiếu đúng SHA trên `develop`.

## Nội dung M1 đã bàn giao

- Vá `websocket-driver` lên 0.8.1 qua npm override/lockfile.
- Thêm recipe Azurite cập nhật package Alpine/OpenSSL; security CI dựng và quét derivative thay cho base có finding. Các recipe PostgreSQL/Redis/RabbitMQ và bước nâng package web vẫn được giữ.
- Fault drill hỗ trợ TLS được xác minh CA/hostname, chỉ tác động container có đúng nhãn sở hữu và Redis publish qua loopback; thêm `--require-active` để ngăn lấy batch đã kết thúc làm bằng chứng phục hồi trong tải.
- Benchmark resolver đã đưa vào `tools/AURA.M1.ResolverBench`, dùng production DI, từ chối redirect, giữ cold và đủ mẫu đo; không cache quyết định cấp quyền.
- Runbook phân biệt quyết định XTS-AES128/256 hiện hành với lịch sử yêu cầu AES-256; giữ nguyên mã hóa backup.

[Báo cáo kiểm định M1](../testing/m1_sprint7_acceptance_20261202.md) ghi đầy đủ phạm vi, lần FAIL, cách khắc phục và hạn chế. Các số sau thuộc snapshot M1 trước các thay đổi M6 mới và trước lượt vá OS cuối, **không phải phép đo lại trên cây tích hợp cuối**:

| Bằng chứng đã có | Phạm vi/kết quả |
| --- | --- |
| Hai lượt 100 ảnh native, một/bốn worker | Mỗi lượt 80 hoàn thành, 20 lỗi chất lượng, 0 trùng, 0 lỗi hạ tầng; 100 reservation đối soát, không sai lệch |
| AVR thiếu | 55 có số đo, 25 không đo được, 20 lỗi chất lượng; không đổi `null` thành 0 hoặc nguy cơ thấp |
| AI processing p95 | 13,27 / 13,22 giây trên các kết quả hoàn thành; queue/network ghi riêng |
| Resolver warm p95, 9.000 mẫu/chế độ | **6,5139 / 5,8304 ms**, chưa đạt `<5 ms`; hoãn đo lại theo quyết định bàn giao |
| Đỉnh RAM Docker quan sát | 70,22% / 73,02% cap; không OOM/restart |
| Restore snapshot | 1.274 private objects, một PDF; RTO 289,76 / 232,71 giây; không cam kết RPO0 cho ghi sau snapshot |
| Fault/replay | Redis/broker/DB outage, worker crash/restart, cache rebuild và replay ba lần có đối soát |

Sau vá OS có quét DB Trivy mới trên đúng 13 image candidate, 0 blocker/exception, và regression mục tiêu cho TLS/storage/worker/web. Bundle web/Firebase trước–sau vá runtime khớp byte. Các dữ liệu này được bảo lưu; việc tích hợp thêm source M6 cần kiểm thử và dựng artifact theo source mới.

## Lấy mã để tiếp tục Sprint 7

Nếu đang ở `develop` và working tree đã sạch:

```powershell
git fetch origin
git pull --ff-only origin develop
```

Nếu đang làm trên nhánh riêng, commit phần đang làm rồi tích hợp baseline:

```powershell
git fetch origin
git merge origin/develop
```

Tạo tính năng mới dùng `feat/...`; sửa lỗi dùng `fix/...`. Không force push hoặc reset phần việc chưa bàn giao của thành viên khác.

## Database và artifact sau pull

Initializer của cây tích hợp có **50 migration**, thêm `025_privacy_durable_lease_and_progress.sql` và `analysis/015_analysis_privacy_hardening.sql`. Lấy danh sách theo đúng thứ tự bằng:

```powershell
pwsh -NoProfile -File scripts/dev/Initialize-AuraDevDatabase.ps1 -PlanOnly
```

Kiểm fresh và chạy lại idempotent trên database TEST/bản sao trước khi cập nhật môi trường dùng chung. Giữ snapshot DB/assets và kế hoạch rollback; không xóa volumes để xử lý migration lỗi.

**Image lock cần chú ý:** `compose.security.yaml` là bộ image đã kiểm của snapshot M1 trước merge M6. Source mới đã đổi Analysis, Billing, Identity, Notification, Profile và web. Dựng lại các service bị ảnh hưởng, quét đúng image ID bằng DB vulnerability mới, rồi cập nhật image lock/candidate manifest trước rollout. Không dùng image ID cũ để kết luận đang chạy source mới.

Thông tin credentials, PKI, model weights, volumes và ports lấy từ profile riêng đã xác minh. `docker compose ... config --quiet` chỉ kiểm cấu hình, không thay kiểm thử TLS/data. Bản vá source không tự cập nhật bộ AURA đang chạy.

Restore cần phối hợp M1/M6 với [Reconcile-PrivacyTombstones.ps1](../../scripts/backup/Reconcile-PrivacyTombstones.ps1): export journal ngoài snapshot và apply vào bản restore trước khi mở traffic. Công cụ này vừa có thay đổi trên develop; kết quả RTO cũ chưa chứng minh quy trình privacy mới đã được kiểm trên candidate cuối.

## Trách nhiệm tiếp tục của các thành viên

Bảng này là checklist phối hợp sau khi pull, không thay kết quả audit/Jira của từng thành viên.

| Thành viên / task | Nội dung cần đối chiếu khi tiếp tục |
| --- | --- |
| **M2 — SCRUM-402/403/404** | Đo query/API/UI đúng ranh giới; kiểm pagination và quyền; phối hợp migration privacy ở Analysis/Billing; đối soát idempotency, report version, replay và credit trên database/broker TEST thật. Gắn bằng chứng vào đúng SHA mới. |
| **M4 — SCRUM-405/406/407** | Giữ đúng model/profile đang được lựa chọn; benchmark integrated pipeline với source/artifact mới khi quay lại đo. Giữ trạng thái chưa đo được, chất lượng ảnh và phạm vi nghiên cứu; model candidate chỉ thay serving sau đánh giá riêng. |
| **M5 — SCRUM-408/409/410** | Dùng lockfile mới; kiểm lại privacy UI và modal vừa tích hợp từ M6, các trạng thái thiếu AVR/lỗi/phân quyền, keyboard/responsive và ma trận browser. Đo thời gian giao diện riêng với resolver/AI. |
| **M6 — SCRUM-411…415** | Kiểm privacy lease/progress/tombstone và owner response trên DB thật; kiểm revoke bằng token hiện có, restore journal và thông báo. Đồng bộ RTM với bằng chứng mới; phối hợp M1 khi quay lại đo resolver. |
| **M1 — SCRUM-398…401** | Giữ recipe/security profile, mapping storage XTS-AES128/256 và runbook; phối hợp rebuild/scan/release artifact, restore và đo lại capacity/resilience trên candidate cuối. Giữ giới hạn resolver trong backlog kỹ thuật. |

## Hạn chế và lần xác minh tiếp theo

- Resolver chưa được chứng minh đạt `<5 ms` dưới tải; chưa đo lại sau vá OS hoặc sau merge M6. Việc hoãn đo không biến kết quả cũ thành PASS.
- Tải lớn hơn, uptime dài hạn và receipt FCM thật chưa được chứng minh bởi các fixture này. Integration test transport có kiểm soát phải giữ nhãn đúng phạm vi.
- Bộ AURA dùng chung đã được khởi động lại nguyên trạng 13 container; image candidate đã vá chưa được rollout. Trước deployment phải đối chiếu schema/source/image/PKI/model cùng một candidate.
- Không commit hoặc nén cả `.review-evidence`: thư mục này có private token/config. Bàn giao báo cáo và evidence đã chọn/lọc riêng.

Khi quay lại hoàn thiện dự án: chốt candidate source/image và hardware → chạy migration fresh/idempotent → kiểm TLS/quyền/restore-privacy → đo resolver cold riêng, warm đủ mẫu cùng tải AI → chạy lại batch/credit/replay và cập nhật báo cáo theo đúng kết quả.
