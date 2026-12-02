# SCRUM-398 — security candidate TEST

`compose.security.yaml` ghim **13 image** của security candidate TEST; bộ ngày 01/12 được cập nhật ở lần đối soát ngày 02/12. Dùng overlay này **cuối** danh sách cấu hình TEST/TLS đã render và kiểm tra. Nó chỉ chọn image; credentials, TLS, volumes, model weights và port phải đến từ profile riêng đã xác minh. Không chứng nhận default Compose hoặc deployment đang chạy đã được cập nhật.

Sau khi tích hợp M6/PR #132, các ID này vẫn là snapshot artifact trước merge. Xem [bàn giao develop](../../docs/development/M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md): dựng lại các service đổi source và cập nhật lock/manifest sau scan trước rollout; không dùng lock cũ làm bằng chứng cho source tích hợp.

## Dựng lại và quét

```powershell
docker build --no-cache --provenance=false -f infra/security/images/postgres.Dockerfile -t aura-security-postgres:candidate .
docker build --no-cache --provenance=false -f infra/security/images/redis.Dockerfile -t aura-security-redis:candidate .
docker build --no-cache --provenance=false -f infra/security/images/rabbitmq.Dockerfile -t aura-security-rabbitmq:candidate .
docker build --no-cache --provenance=false -f infra/security/images/azurite.Dockerfile -t aura-security-azurite:candidate .
```

Base của bốn derivative được ghim digest. PostgreSQL thay gosu bằng su-exec tương thích entrypoint; các derivative lấy bản vá Alpine hiện hành. Azurite giữ nguyên ứng dụng/entrypoint, cập nhật OpenSSL sau khi remote scan ngày 02/12 phát hiện CVE-2026-107494 và CVE-2026-124709 trong libcrypto3/libssl3 3.5.9-r0 (bản vá 3.5.10-r0). Web bỏ module nginx không dùng và cập nhật nginx/packages. AI giữ Python 3.12 trên Ubuntu LTS và dependency được vá; Worker chạy non-root trên .NET 10 với RollForward Major hiện có. Không đổi ResNet34 A, RRWNet hoặc model weights.

Build mới có thể cho image ID khác. Lấy `docker image inspect --format '{{.Id}}'`, chạy `scripts/release/security_gate.py` trên source sạch và đúng image ID, rồi cập nhật profile/evidence. **Không dùng kết quả scan cũ cho image mới.** Không dùng `--build` khi muốn chạy đúng bộ image đã ghim; phải build/load và đối chiếu ID trước. `pull_policy: never` ngăn thay artifact bằng tag remote ngoài ý muốn.

Workflow `.github/workflows/m1-sprint7-security.yml` quét source, NuGet, Python/web locks và đủ 13 image, lỗi scanner/test làm job thất bại. Regression AI có Git trong container kiểm thử riêng, bỏ state tồn dư và dùng Frangi thật/RS256. Git và test dependencies không được thêm vào serving image.

## TLS và storage

`scripts/dev/transport_tls.py` nhận config đã render cùng PKI nằm ngoài repo, tạo profile mới bằng exclusive create. Nó không tự cấp PKI hoặc chứng minh handshake. Bind config/cert thiếu phải báo lỗi; không cho Docker tạo thư mục rỗng thay tệp. Giữ TLS1.2/1.3, VerifyFull database, kiểm CA/hostname khi gọi service và chỉ bật AMQPS/Redis TLS theo profile.

[Quyết định NFR-9](../../docs/requirements/nfr9_xts128_amendment_20261130.md) yêu cầu volume thực tế XTS-AES128/256, 100%, Protection On. Thu JSON quản trị và mapping storage riêng; scan sạch không thay bằng chứng này. [Báo cáo ngày 01/12](../../docs/testing/scrum398_security_completion_20261201.md) ghi rõ source, images và phạm vi kiểm thử.

## Áp dụng và rollback

Chỉ sử dụng TEST volumes thuộc quyền kiểm thử hoặc bản sao có backup. Validate profile riêng cùng overlay bằng `docker compose ... config --quiet`; không in resolved config chứa secrets. Không tự chuyển sang profile này trên deployment dùng chung.

Giữ image IDs, config và snapshot dữ liệu trước thay đổi. RabbitMQ có thể nâng định dạng dữ liệu: không hạ image trên volume đã nâng cấp; rollback cả image/config/snapshot tương ứng và đối soát giao dịch sau snapshot. Không có `down -v`, image prune hoặc volume prune trong quy trình này.
