# SCRUM-398 — storage và sửa bảo mật, 30/11/2026

**Kết luận:** candidate hạ tầng mới đã đạt quét bảo mật, tương thích dữ liệu và TLS trong fixture TEST riêng. Mapping storage xác định được C/D; **mã hóa thực tế hiện vẫn NOT_TESTED** do chưa có JSON thu bằng quyền Administrator. Jira vẫn `In Progress`, connector từ chối scope ghi. Chưa merge `develop`, chưa chốt toàn bộ SCRUM-398 hoặc Sprint 7.

## Phiên bản và phạm vi

- Nhánh `fix/m1-sprint7-integration`, [draft PR123](https://github.com/CattyGame/XD-PMHDT/pull/123).
- Source quét sạch: `8c5703e3da3ec2433dd73a5b9c96dc99cb6b9c4c`, working tree `[]`. Các commit tài liệu tiếp theo không thay image đã đo.
- Chín image ứng dụng giữ source `37de098473861db1d0822d0ea6131f944c2a63d9`; diff `src/` và `contracts/` từ source này đến candidate quét rỗng. Không rebuild ứng dụng, thay model, tạo số đo hoặc duyệt bác sĩ giả.
- Fixture `aura-m1-s7-security-20261130`: 13 container, volume sao chép từ fixture Sprint7 đã dừng; nguồn chỉ mount read-only khi copy. Dữ liệu gốc và image cũ được giữ để rollback.
- Suite tích hợp dùng fixture loopback riêng `aura-s7-security-tests-20261130` với cùng bốn image ID; TLS thực kiểm riêng trên runtime clone. Không đánh đồng fixture plaintext loopback với profile nghiệm thu TLS.
- Sau kiểm thử đã dừng 16 container thuộc hai fixture này và dọn probe queue; giữ toàn bộ volumes và dữ liệu nguồn. Không chạy prune hoặc sửa mã hóa host.

## Xử lý finding

| Service | Finding lịch sử 29/11 | Image chính thức vừa tải trước vá | Candidate đã kiểm |
|---|---:|---:|---|
| PostgreSQL | 55 | 33 | PostgreSQL 17.12; cập nhật Alpine, thay `gosu` chứa Go stdlib có CVE bằng `su-exec`; 0 blocker |
| Redis | 5 | 2 | Redis 7.4.12; cập nhật thư viện Alpine; 0 blocker |
| RabbitMQ | 3 | 0 | Official 4.4.1, kiểm dữ liệu/topology từ 4.3.6; 0 blocker |
| Azurite | 80 | 32 trên 3.37.0 | Official 3.38.0, digest cố định; 0 blocker |

143 finding cũ là kết quả của image/bộ DB scanner tại lần đo 29/11, không bị sửa/xóa. Lần tải trung gian có 67 finding, chứng minh chỉ pull tag mới chưa đủ. Candidate cuối không dùng severity override, `ignore-unfixed`, hoặc ngoại lệ CVE. Image lịch sử vẫn có thể chứa các lỗi đó; chỉ profile mới được chứng nhận trong phạm vi dưới đây.

### Quét cuối

- Trivy cố định `aquasec/trivy@sha256:8f6bb947dbc528902e11f2f5be52f7b519f6a39d5d148f41166f2040499768fb`.
- DB vulnerability cập nhật `2026-11-30T07:04:32Z`, tải `2026-11-30T12:20:16Z`.
- Thực chạy `12:42:18Z–12:43:16Z`: source/lockfiles + Python constraints + NuGet audit 22 project + **13 image chính xác**; 16 report. **PASS, 0 blocker, 0 exception**. Blocker gồm mọi secret finding và CVE High/Critical theo gate hiện có; không tuyên bố không tồn tại mọi CVE.
- Quét từ clone sạch đúng commit, không đưa cache build, tài sản fixture hoặc credentials host vào source candidate. Lượt quét workspace ban đầu bị hủy vì đi vào cache/artifact sinh cục bộ; giữ log hủy, không coi lượt đó PASS.
- CI tại chính `8c5703e`: [Security, gồm bốn job hạ tầng](https://github.com/CattyGame/XD-PMHDT/actions/runs/46420616447), [AURA CI](https://github.com/CattyGame/XD-PMHDT/actions/runs/46420616225), [ADR005 PostgreSQL](https://github.com/CattyGame/XD-PMHDT/actions/runs/46420616334), [Repository](https://github.com/CattyGame/XD-PMHDT/actions/runs/46420616323), [handoff contracts](https://github.com/CattyGame/XD-PMHDT/actions/runs/46420616358): cả 5 success.

## Tương thích và bảo toàn

| Kiểm tra thực | Kết quả |
|---|---|
| PostgreSQL dữ liệu cũ trên image mới | Tất cả bản ghi cũ của **69 bảng** còn nguyên; 68 bảng khớp hoàn toàn. Chỉ thêm 208 audit `UPLOAD_STAGE_CLEANUP / ALLOWED` từ janitor dọn staging hết hạn |
| Blob qua Azure SDK, CA tin cậy và ACL private | Đọc **1.466 object**, đủ **1.266 tham chiếu** DB đến ảnh gốc/annotation/PDF; 0 thiếu; lưu hash và kích thước, không đóng gói payload/private credentials |
| RabbitMQ | Topology cũ đủ; publish persistent → restart → consume đúng payload; xóa probe riêng |
| Redis | Auth + CA/TLS thật; SET/GET, TTL và Lua đọc đúng; xóa probe |
| TLS runtime | 13 endpoint đạt TLS 1.2/1.3, từ chối CA sai/hostname sai/TLS 1.1; PostgreSQL và Redis native clients dùng trust thật; plaintext PostgreSQL bị từ chối |
| Native integration | **661/661 PASS**, 0 skipped/notExecuted: M1 60, Analysis 515, Billing 32, Worker 54 |
| Compose profile | Bốn ID đúng report, `pull_policy: never`; không xuất resolved config chứa secrets |

Lượt DB R1 yêu cầu equality tuyệt đối đã FAIL vì audit append; giữ bản FAIL, sau đó R2 kiểm từng row hash để xác nhận không mất/sửa row cũ và chỉ cho phép append đã giải thích. Không đơn giản loại bảng audit khỏi kiểm tra.

Harness native đầu tiên có 2/60 lỗi do đưa connection HTTP của bộ test cũ vào runtime Azurite TLS-only. Đã chuyển sang fixture loopback riêng đúng hợp đồng test và chạy lại toàn bộ; không hạ TLS runtime hoặc bỏ test. Bootstrap RabbitMQ từng in password tạm của fixture khi broker chưa sẵn sàng; password đó đã được đổi, log cục bộ che lại, không dùng/chỉnh credential dự án. Chờ `check_running` thay vì chỉ `ping`, và đọc lại cổng động sau restart.

## Storage thực tế

- Docker setting `CustomWslDistroDir = D:\DockerDesktopData\DockerDesktopWSL`.
- VHDX đang tồn tại tại `D:\DockerDesktopData\DockerDesktopWSL\disk\docker_data.vhdx`; WSL quan sát `/dev/sdd → /mnt/docker-desktop-disk` kiểu ext4. Named volumes, writable layers và log container nằm qua chuỗi này trên **D:**.
- Inspect đủ **13 container / 33 mount** của candidate mới. Bind mounts chứng thư, service-auth, Firebase credential và cấu hình nằm trên **C:**. Private environment, backup staging và đường dẫn backup mặc định cũng thuộc C; archive image ở D.
- `STORAGE_PATH_TO_VOLUME.csv` và `storage-mapping-final.json` ghi từng source/destination/drive, không có nội dung khóa. **Mapping PASS; encryption NOT_TESTED.** Chưa có file `AURA_M1_AT_REST_EVIDENCE_ADMIN_20261130.json` tại lúc lập báo cáo.
- [Yêu cầu mới](../requirements/nfr9_xts128_amendment_20261130.md): method 6/7, conversion hoàn tất, 100%, Protection On trên C/D. Output operator cũ phù hợp cipher mới nhưng không thay bằng chứng mới. Không đổi Windows/cipher/firmware để tạo PASS.
- Chưa chứng nhận lịch backup, storage remote, máy người nhận hoặc triển khai production. Nếu thay Docker data path/bind mounts phải thu mapping/evidence lại.

## Bàn giao và bước còn lại

1. [Hướng dẫn và profile](../../infra/security/README.md), `compose.security.yaml`, hai Dockerfile; CI quét lại từng image mới. Không dùng Compose dev mặc định rồi suy profile này đã áp dụng.
2. Archive `D:\AURA_SECURITY_ARTIFACTS_20261130\AURA_INFRA_SECURITY_20261130.tar`: **323.492.864 bytes**, SHA-256 `5299f4ae376b0aa1af2557440ee40a0bb7ab6d55004aefce4272e8dfdd5137c1`. Xác minh đủ bốn identity và 51 blob hash của OCI archive; chưa phải recipient load trên máy sạch.
3. Bằng chứng chi tiết trong gói audit: full scan, NuGet, image identities, TRX, TLS, DB row preservation, Blob inventory summary, broker/cache, mapping CSV và hash manifest. Không kèm resolved Compose, JWT, password, certificate private key, recovery key hoặc raw ảnh/patient payload.
4. Operator chạy collector Administrator trên C/D và gửi JSON; đối chiếu thời điểm, mã thuật toán, conversion/protection và toàn bộ drive đã mapping. Thiếu file/quyền vẫn NOT_TESTED.
5. Atlassian trả `UNAUTHORIZED / missing write:jira:agent-interface` khi cập nhật mô tả. Cần xác thực/cấp lại quyền ghi hoặc dán biên bản vào Jira; chưa tự ghi thành công hoặc chuyển Done.

Các gate resolver/AI performance SCRUM-400, clinical/scientific SCRUM-373, máy sạch và review/merge vẫn độc lập. Gói Sprint8 cũ không tự nhận image mới vì đã có kết quả tốt trên candidate Sprint7 này. Rollback RabbitMQ phải dùng trọn bộ image/snapshot cũ, không downgrade trên volume đã nâng cấp.
