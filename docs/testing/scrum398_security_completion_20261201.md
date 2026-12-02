# SCRUM-398 — bản vá và bằng chứng bảo mật ngày 01/12/2026

Nhánh: `fix/m1-scrum398-completion`. Nền: `develop@ecda195`.

**Phạm vi:** security candidate TEST được kiểm tại máy hiện tại. Chưa merge, chưa cập nhật Jira, chưa chạy GitHub Actions từ remote và chưa áp dụng profile mới lên deployment dùng chung. Các kiểm tra local của bản vá đã đạt; sẵn sàng review/remote CI. Không tự chuyển Jira Done trước bước bàn giao của nhóm.

## Kết quả kiểm tra

| Hạng mục | Kết quả và phạm vi |
|---|---|
| Mã hóa | C/D đều XTS-AES128, 100%, Protection On; JSON quản trị lúc 13:29:19 UTC ngày 01/12. Theo sửa đổi NFR-9 được người dùng chấp thuận. |
| Storage | 33 mount của target TEST; 6 named volumes dùng local driver, không có driver options. Docker VHDX trên D, bind mounts trên C. Không chứng nhận remote storage/backup phục hồi. |
| Source/dependencies/images | Trivy + NuGet: **13 image, 0 blocker High/Critical/secret, 0 ngoại lệ**. npm audit 0 advisory; NuGet 22 project, 0 advisory. |
| TLS thực tế | **12/12 endpoint** TLS1.2/1.3, CA sai/hostname sai bị từ chối, TLS1.1 không bắt tay được. Gồm 8 endpoint của TEST hiện có và 4 fixture riêng được vá. Đây là handshake acceptance, không phải nghiệm thu cả ứng dụng. |
| Frangi thật + RS256 | FUNDUS200 trước denial controls; thiếu token401, sai scope403, OCT422, ảnh quá kém422. Có metrics và RISK_UNAVAILABLE; không đánh rủi ro thấp thay kết quả thiếu. |
| TLS clients | Rabbit2/2, Notification DB2/2; giữ VerifyFull và xác minh hostname/CA khi bật profile TLS. |
| Quyền truy cập | ServiceAuth70/70, ProfileAuthorization36/36, MultiTenant52/52 bằng fixtures; không gọi tài khoản người dùng thật. |
| Worker | **43/43, 0 skip**; database riêng chạy 47 migration, kết nối VerifyFull TLS. |
| Web | 566 pass, 5 skip; lint/build exit0. Các skip của web được giữ nguyên, không gọi là test đã chạy. |
| Build .NET | Solution build cuối exit0, 0 error. |
| AI regression | **281 pass, 4 skip tùy chọn** do thiếu INSPIRE/HRF và artifact A trong test fixture. Git thật, source copy có thể ghi và runtime state cô lập. Không chứng nhận accuracy từ các skip này. |

## Đã sửa

- Đồng bộ SRS/RTM v0.2 với [NFR-9 XTS-AES128/256](../requirements/nfr9_xts128_amendment_20261130.md), bổ sung collector quản trị chỉ đọc và controls cho cipher/protection/conversion/query failure.
- Thay AI mock đã bị loại bỏ trong CI và W7M604 bằng shared Frangi/RS256 smoke helper; dùng UUID và mask/overlay đúng contract. Private key được sinh riêng, chỉ public key đi vào container, target token chỉ được là loopback và cấm redirect.
- Vá lockfile web, Azure Storage SDK của Worker, Python dependencies và runtime images. Scan trước sửa ghi nhận 6 High OpenSSL trên PostgreSQL/RabbitMQ/web; bộ 13 image sau sửa không còn blocker. Báo cáo trước sửa giữ nguyên.
- Bổ sung TLS thực cho các Rabbit clients và cấu hình database Notification; khôi phục ba tệp cấu hình TLS. Bind thiếu phải fail, không tạo thư mục rỗng thay tệp.
- Ghim 13 image trong `compose.security.yaml`; workflow quét source/dependencies/image ID chính xác, scanner lỗi không được coi PASS. Explicit Bash shell giữ pipefail khi dùng tee; source copy không bảo lưu UID của runner để Git trong container kiểm thử không bị dubious ownership. Đã tái hiện lỗi và kiểm cách sửa trong container không có mạng.
- Bộ kiểm thử image tách khỏi serving image; bỏ runtime state tồn dư, cung cấp Git thật và source copy có thể ghi để giải nén fixture CHASE. Không thêm Git/test dependencies vào image phục vụ.

## Bằng chứng và nguồn gốc

[Summary JSON](evidence/scrum398_20261201_summary.json) lưu image IDs, SHA-256 của bằng chứng và scope từng gate. Scan snapshot `1c696041606b85af3c7b11bcc37dd663d7310cf5` là bản export nội bộ từ working tree trên nền ecda195; không phải commit đã merge.

Raw evidence nằm tại `.review-evidence/scrum398/`; JSON quản trị tại `.review-evidence/SCRUM398_AT_REST_ADMIN_20261201.json`. Gói ZIP bằng chứng được tạo theo allowlist, không gồm private keys, rendered config, source export/.git, model weights hoặc dữ liệu bệnh nhân. Các lần thử setup/test thất bại được giữ riêng, không chuyển trạng thái thành PASS.

ResNet34 A và RRWNet serving không thay đổi; checkpoint A vẫn `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`. Pillow13 đã có trong image đang phục vụ. Đây không phải đánh giá lại accuracy/AVR/Iowa hoặc thay model.

## Bàn giao

Đã dọn riêng các container/network/anonymous volume thuộc kiểm thử SCRUM-398. Không restart deployment dùng chung, không đổi BitLocker và không xóa dữ liệu dự án. [Hướng dẫn áp dụng và rollback](../../infra/security/README.md) yêu cầu profile TEST/TLS riêng, đối chiếu đủ image IDs và giữ snapshot dữ liệu trước khi rollout.

Scan source sau cập nhật tài liệu được lưu riêng trong `source-security-final.json` của gói bằng chứng; metadata báo cáo được xuất sau phép đo. Remote CI, merge/deployment và chuyển Jira là các bước bàn giao tiếp theo; không được suy ra chúng đã thực hiện từ kết quả local.
