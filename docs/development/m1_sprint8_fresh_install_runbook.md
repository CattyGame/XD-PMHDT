# SCRUM-427 — cài TEST trên máy nhận

Phạm vi FUNDUS nghiên cứu, Sandbox/TEST, AVR thiếu giữ `null` và lý do. Không tự nghiệm thu SCRUM-373 hoặc các gate release còn mở. Một Docker project mới không chứng minh máy/VM sạch hoặc người khác đã chạy.

## 1. Vật liệu và điều kiện máy nhận

M1 giao candidate ZIP + SHA-256, image inventory/lock, archive image Linux/amd64, driver/source commit và một ảnh native mẫu có hash/nguồn/giấy phép. Không đưa dataset Iowa vào gói. Qua **kênh riêng**, owner cấp Compose JSON đúng profile, secrets, issuer/service-client keys, public verification key, Firebase service account và phiên Firebase của người thử. Không đưa các file private vào ZIP công khai hoặc Git.

Secrets JSON cần: `IDENTITY_DB_PASSWORD`, `PROFILE_DB_PASSWORD`, `ANALYSIS_DB_PASSWORD`, `BILLING_DB_PASSWORD`, `NOTIFICATION_DB_PASSWORD`, `ANALYSIS_PUBLISHER_DB_PASSWORD`, `RABBITMQ_PASSWORD`; phải khớp credentials trong Compose. Broker operator credentials lấy từ environment RabbitMQ của profile.

Host cần Python 3.11+, Git, Docker Linux với **containerd image store** và Compose v2 hỗ trợ `--wait`; không cần cài .NET/Node/PyTorch trên host. Bố trí RAM/disk theo profile và image archive; ghi phần cứng thật trong biên bản. Chỉ dùng artifact đúng registry/giấy phép, không đổi sang checkpoint Kaggle mới.

Máy nguồn trả `driver-type=io.containerd.snapshotter.v1` từ `docker info --format '{{json .DriverStatus}}'`. Archive khóa OCI index digests; classic image store có thể biểu diễn image ID khác sau load và sẽ bị preflight từ chối. Dùng môi trường tương thích; không bỏ guard hoặc tự sửa manifest để vượt lỗi này.

## 2. Download/transfer đo riêng

Ghi thời gian clone, chuyển candidate/model/images, dung lượng và cache trước khi nhận. Các bước này không nằm trong `setupSeconds` của installer. Load archive từ disk cũng không phải download mạng.

```powershell
$env:GIT_LFS_SKIP_SMUDGE = '1'
git clone --branch feat/m1-sprint8 --single-branch https://github.com/CattyGame/XD-PMHDT.git
Set-Location XD-PMHDT
git checkout --detach <driver-SHA-trong-handoff>
Remove-Item Env:\GIT_LFS_SKIP_SMUDGE
Get-FileHash -Algorithm SHA256 -LiteralPath '<candidate.zip>'
Get-FileHash -Algorithm SHA256 -LiteralPath '<images.tar>'
Measure-Command { docker image load --input '<images.tar>' }
```

Không shallow clone chỉ một commit: installer đọc topology/storage initializer bằng `git show` tại SHA trong candidate. Máy đã có 13 image phải ghi cache hit; `downloadSeconds=null/NOT_OBSERVED` không có nghĩa tải mất 0 giây.

Để lấy model từ candidate, chạy Python trong `scripts/release` của driver đã kiểm tra; thay hai đường dẫn. Thư mục đích phải mới. Đoạn này kiểm hash và không thực thi pickle:

```python
from pathlib import Path
import hashlib, zipfile
import release_candidate as rc
archive = Path('/absolute/path/candidate.zip')
destination = Path('/absolute/path/new-model-directory')
candidate = rc.verify(archive)
assert {r['name'] for r in candidate['modelArtifacts']} == {'dr-resnet34', 'rrwnet', 'optic-disc', 'avr-descriptor'}
destination.mkdir(exist_ok=False)
with zipfile.ZipFile(archive) as z:
    for row in candidate['modelArtifacts']:
        folder = destination / ('dr-resnet34-hrf-v1' if row['name'] == 'dr-resnet34' else 'avr-rrwnet-rite')
        folder.mkdir(exist_ok=True)
        data = z.read(row['bundlePath'])
        assert hashlib.sha256(data).hexdigest() == row['sha256']
        with (folder / Path(row['path']).name).open('xb') as f:
            f.write(data)
```

Nhận license/source card từ M4; giải nén không cấp thêm quyền phân phối. Bind thư mục AVR vào `/run/aura-avr` và file DR vào `/run/aura-dr/model.pt`, read-only, đúng profile.

## 3. Profile private cho tài nguyên mới

M1 chuẩn bị Compose JSON cho project `aura-m1-s8-install-*`, đúng 9 ứng dụng + 4 hạ tầng. `name` khớp project; mọi volume/network name có prefix `<project>_`, không external/driver mount tới dữ liệu khác. Không clone/restore volume nguồn. Mỗi service có label `aura.fixture=<project>`; cổng chỉ publish loopback. Bind credentials/model/config read-only và tồn tại trên máy nhận; thay đường dẫn ổ D/user của máy nguồn. Không mount Docker socket hoặc cấp privileged/host network.

Profile hỗ trợ là **Development/Azurite trên loopback**: `Storage__PublicBlobEndpoint=http://127.0.0.1:10000/devstoreaccount1`, publish `127.0.0.1:10000:10000`. Backend cố ý từ chối cổng emulator khác. Gateway có cổng riêng và `Analysis__Report__PublicApiBaseUrl` khớp cổng đó. HTTP loopback không thay nghiệm thu HTTPS/trust-store/SCRUM-426 hoặc gate TLS.

Billing `Billing__Environment=TEST`; AI khai báo `AURA_AI_ENGINE=frangi`, `AURA_ALLOW_MOCK=false` và đúng cấu hình integrated/model đã đóng băng. Runtime SQL chỉ tới `postgres/aura_dev` trong fixture, dùng các role riêng. Không dùng `Start-AuraDemo.ps1` legacy để nghiệm thu: script đó phụ thuộc container/process host có sẵn.

## 4. Preflight và execute

Lưu profile/secrets/session ngoài Git. Không in resolved Compose hoặc đặt token trực tiếp trong argv:

```powershell
$project = 'aura-m1-s8-install-receiver01'
$env:AURA_TEST_FIREBASE_TOKEN = (Get-Content -Raw -LiteralPath '<private/session.json>' | ConvertFrom-Json).idToken
python scripts/release/install_candidate.py `
  --candidate '<candidate.zip>' --compose '<private/compose.json>' `
  --secrets '<private/secrets.json>' --project $project --confirm-project $project `
  --project-directory '<absolute-repo-root>' --output '<new-preflight-report.json>'
```

Candidate chưa release-ready bị từ chối mặc định. Chỉ thêm `--draft-rehearsal` khi diễn tập gói draft đã thống nhất; cờ này không miễn image/model/config/credentials và không đổi `releaseReady`.

Sau preflight đạt, chạy lại cùng lệnh với **output khác** và nối thêm `--execute --sample-image '<native-sample.JPG>' --sample-sha256 '<SHA-256-thật>'`. Kết thúc thì `Remove-Item Env:\AURA_TEST_FIREBASE_TOKEN`.

Installer kiểm tài nguyên mới/actual image IDs, áp migration đúng thứ tự/hash, đặt password role qua stdin, tạo broker users/topology và ba Blob container private. Sau đó kiểm AI readiness, Firebase→Identity→Profile, cấp **2 credit fixture TEST (không phải thanh toán)**, gửi ảnh native qua Gateway/Worker/AI, đọc PDF có xác thực rồi kiểm probe thiếu token trả401.

`setupSeconds` gồm preflight tới hết sample và phải <900 giây. Report ghi candidate SHA/hash, private config hash, actual13 image IDs và cache. Không suy diễn benchmark inference hoặc clinical acceptance từ lượt sample.

## 5. Lỗi, dừng và nghiệm thu

Đọc `stage`, `errorType` và `reason` an toàn trong report; không gửi raw subprocess/HTTP logs có thông tin private lên Jira. Thiếu credential/model/image thì bổ sung đúng vật liệu; không bật mock hoặc tự pull/build bản khác.

Giữ report cũ và volume sau lỗi; dùng **project/volume mới** cho lượt được gọi là cài mới. Không `down -v`. Muốn dừng, kiểm ownership/job active rồi `docker compose ... stop`; giữ source, volume và evidence.

Người nhận gửi report, driver/candidate SHA, archive hash, phần cứng/Docker, thời gian download/transfer/load riêng, cache, tên người thực hiện và định danh máy/VM mới. Không gửi token/secrets/private keys. SCRUM-427 chỉ nghiệm thu máy sạch/người khác sau lượt đó có bằng chứng và các phụ thuộc được nhóm chốt; local empty-volume PASS không đủ để tự chuyển Jira Done.
