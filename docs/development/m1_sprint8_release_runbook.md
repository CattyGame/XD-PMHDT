# M1 Sprint 8 — SCRUM-416: candidate và rollback ứng dụng

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

Phạm vi môn học: **TEST, FUNDUS, thanh toán Sandbox, AVR thiếu giữ null + reason**. SCRUM-373 tiếp tục mở. Bản thử ngày04/12 `7ba86b1` trên draft `fix/m1-sprint8-completion` tích hợp `origin/develop@c7af78b`; [trạng thái hiện hành](m1_sprint8_local_completion_20261204_r2.md) xác định A384/AI1.4 và52 migration entries. Các kết quả HRF224 ngày29–30/11 giữ nguyên phạm vi lịch sử.

## 1. Trạng thái triển khai và điều kiện nghiệm thu

`create_candidate_manifest.py` đã có inventory source, migration theo thứ tự initializer, contract, lockfile, cấu hình, model và TRX. `release_candidate.py` đóng các file tham chiếu thành ZIP có chỉ mục SHA-256, kèm override **chỉ chứa image ID** của 9 ứng dụng và 4 thành phần hạ tầng. Không đóng gói Compose đã resolve, environment, Firebase token, private key hoặc volume.

Một gói **draft** có thể dùng để đọc/kiểm tra khi thiếu image, model, test hoặc acceptance. `releaseReady=false` được tính lại từ dữ liệu trong gói; không được sửa cờ để đổi kết quả. `verify --require-release` trả mã 1 nếu còn blocker, mã 2 nếu gói sai cấu trúc/checksum; mã 0 chỉ khi đủ điều kiện cấu trúc. Hash chỉ chứng minh tính toàn vẹn, không xác nhận danh tính người lập bằng chứng hoặc thay phê duyệt của nhóm.

Phê duyệt release yêu cầu:

- Source SHA/tree sạch; 9 image ứng dụng có OCI revision/tree đúng candidate, 4 image hạ tầng có ID cố định.
- Required checks không thiếu/fail/skip; bốn suite DB cần TRX có counter thật. Model là bytes thật, không phải LFS pointer.
- Báo cáo JSON có `status=PASS`, `candidateSha` và `candidateTree` đúng candidate cho từng gate: `security`, `at-rest`, `tls`, `capacity`, `resilience`, `rtm`, `backend-regression`, `ai-handoff`, `browser-regression`, `rollback`.
- Defect log khai báo rõ, không còn P0/P1 mở. Gate không có bằng chứng hoặc thuộc source khác vẫn bị chặn. Unit fixture PASS không phải bằng chứng release.

Nguồn bàn giao Sprint7 mới: [M1 develop handoff02/12](M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md). Cipher XTS-AES128 đã được chấp nhận và có bằng chứng C/D01/12; không yêu cầu nâng Windows/AES256. Hiệu năng được hoãn đo lại theo quyết định chủ dự án, giữ ngưỡng và known limitation. Candidate mới vẫn cần image/security/TLS/evidence đúng identity; không dùng số đo/image lock cũ để ký acceptance mới hoặc tự chuyển Jira Done.

## 2. Chuẩn bị manifest

Source sửa 06/12 có **54 migration entries**. Manifest mới khóa registry `docs/benchmarks/w8_current_serving_registry_v1.1.json` cùng 5 artifact ngoài Git: ResNet34 A, RRWNet, LU-Net OD, runtime descriptor và giấy phép weights RRWNet. Thiếu hoặc sai hash bất kỳ artifact nào sẽ chặn release, kể cả khi fixture dùng một model tùy ý đã PASS. Không tái sử dụng manifest 52 entries làm bằng chứng cho source mới.

Tạo trên checkout sạch, dùng output ngoài Git; đọc trợ giúp để thêm `--check`, `--evidence`, `--trx`, `--model-artifact` thật. Không truyền `PASS` chỉ để điền đủ bảng.

```powershell
python scripts/release/create_candidate_manifest.py --mode TEST `
  --output "$env:USERPROFILE/.aura/release/candidate.json" `
  --evidence-run-id '<CI/run identity thực tế>'
```

Với bản đã build, truyền `--image COMPONENT=REFERENCE` cho từng ứng dụng. Image phải được build từ source đã ghi nhận, có labels `org.opencontainers.image.revision` và `org.aura.source-tree` tương ứng; không dùng retag để giả chứng cứ clean build. `docker inspect` chuyển reference thành image ID, không lấy mutable tag làm identity. Khóa đủ các thành phần optional có trong profile thực tế trước khi mở rộng inventory.

Cache của `RUN apk upgrade` có thể giữ gói cũ dù kho đã có bản vá. Khi scan phát hiện gói đã có bản sửa, rebuild image bị ảnh hưởng không dùng cache, scan lại đúng image ID và xuất candidate mới; không đổi hash của ZIP cũ hoặc thêm ngoại lệ để bỏ qua. Lượt02/12 đã áp dụng cho OpenSSL của web. Trên máy RAM thấp, chạy scan/build xong trước smoke/rollback để tránh gây tải ngoài phạm vi diễn tập.

CLI đóng gói tối thiểu:

```powershell
python scripts/release/release_candidate.py package `
  --manifest "$env:USERPROFILE/.aura/release/candidate.json" `
  --infrastructure postgres=sha256:<ID-thật> `
  --infrastructure redis=sha256:<ID-thật> `
  --infrastructure rabbitmq=sha256:<ID-thật> `
  --infrastructure azurite=sha256:<ID-thật> `
  --output "$env:USERPROFILE/.aura/release/candidate-draft.zip"

python scripts/release/release_candidate.py verify `
  "$env:USERPROFILE/.aura/release/candidate-draft.zip" --require-release
```

Gói tối đa 1 GiB, không chứa Docker image tar. Chuyển image bằng registry digest hoặc `docker image save/load` riêng; sau load phải đối chiếu chính image ID đã ghi trong gói. Fresh-machine transfer/cài đặt thuộc SCRUM-427, không được coi đã đạt chỉ vì ZIP đọc được trên máy hiện tại.

## 3. Bằng chứng acceptance

`--acceptance PATH.json` là đối tượng `schemaVersion=AURA_RELEASE_ACCEPTANCE_V1`, `mode=TEST`, `candidateSha`, `candidateTree`, `defects` và `checks`. `checks` ánh xạ tên gate ở mục 1 tới file-record của báo cáo thật: `path`, `exists`, `bytes`, `sha256`, `lfsPointerOnly` từ `create_candidate_manifest.file_record`. Mỗi file báo cáo phải có `status`, `candidateSha`, `candidateTree` khớp. Không sửa source SHA của kết quả cũ để gán cho bản mới.

Việc thêm artifact vào ZIP không tạo ra một lần test mới. Các owner phải cung cấp report từ candidate đã chạy và reviewer kiểm nội dung/giao thức của từng report. Công cụ không tự biến số đo nghiên cứu thành chứng nhận lâm sàng.

## 4. Lập kế hoạch rollback trước khi thực thi

```powershell
python scripts/release/rollback_candidate.py `
  --current '<current-candidate.zip>' --target '<previous-candidate.zip>'
```

Lệnh mặc định chỉ đọc hai gói và in plan, không đổi container. Plan yêu cầu migration có cùng thứ tự/checksum, initializer/contract/model/config giống nhau; bốn image hạ tầng giữ nguyên. Có ít nhất một image ứng dụng thay đổi. Khác schema hoặc artifact thì dừng để review, kể cả khi người vận hành cho rằng migration chỉ bổ sung cột. Không có đường tự downgrade SQL.

Hai gói draft có thể dùng để diễn tập **fixture riêng**, nhưng không biến thành release được phê duyệt. Không dùng cùng một image trước/sau rồi ghi đó là một lần rollback.

## 5. Thực thi trên fixture riêng có xác nhận target

Fixture phải có project tên `aura-m1-s8-*`; mọi container thuộc đúng project và nhãn `aura.fixture` đã khai báo. Chỉ dùng 13 service trong inventory. Compose private được resolve ngoài Git, credentials không đưa vào argv. Admission phải được ngưng và job đang chạy phải hoàn tất/đối soát trước khi chạy lệnh; không tự sửa job hoặc credit để vượt guard.

```powershell
$env:AURA_TEST_FIREBASE_TOKEN = (Get-Content -Raw -LiteralPath '<firebase-session.json riêng ngoài Git>' | ConvertFrom-Json).idToken
$env:SSL_CERT_FILE = '<CA bundle thật của fixture nếu dùng HTTPS>'
python scripts/release/rollback_candidate.py `
  --current '<current-candidate.zip>' --target '<previous-candidate.zip>' `
  --project aura-m1-s8-rollback-test --confirm-project aura-m1-s8-rollback-test `
  --fixture-label '<giá trị aura.fixture đúng của fixture>' `
  --compose '<Compose private đã resolve>' --project-directory '<repo root>' `
  --url https://127.0.0.1:<Gateway-port-thật> `
  --analysis-id '<ID kết quả native COMPLETED đã được cấp quyền>' `
  --output '<file evidence mới ngoài Git>' --execute
Remove-Item Env:\AURA_TEST_FIREBASE_TOKEN
```

Nếu kết quả thuộc phòng khám, thêm `--clinic-context-id`. Probe chỉ đi tới Gateway loopback/port của fixture, từ chối redirect, giữ CA/hostname verification. Kết quả phải khớp analysis ID, COMPLETED, `isMock=false`; không tạo một response giả để làm probe PASS.

Trước khi stop, công cụ kiểm actual current image ID, target image có sẵn và labels đúng source; job active = 0. Sau khi stop 9 ứng dụng, đối soát lại dữ liệu; up target với `--no-build --pull never --no-deps`, đợi readiness, kiểm lại actual image, đọc kết quả có xác thực rồi so fingerprint canonical rows/schema. Không đổi 4 service hạ tầng, không down/restore/xóa volume. Thời gian toàn lượt phải <300 giây.

Fingerprint bao gồm columns trong các schema nghiệp vụ và tám bảng canonical được liệt kê trong evidence; không chứng minh mọi bảng/asset binary đều đã restore. Image override không sửa mount/volume; không hash toàn bộ private Blob trong phép đo này. Phục hồi DB/assets đầy đủ vẫn theo quy trình backup/restore riêng.

Nếu lỗi sau khi bắt đầu đổi ứng dụng, thử đưa lại image set current với thời hạn riêng và ghi rõ kết quả. Không tự phục hồi dữ liệu cũ, không tự đánh dấu thành công. Restore image thất bại hoặc dữ liệu/schema đổi cần operator kiểm tra; đọc evidence thay vì chạy lặp để che lượt FAIL.

## 6. Kiểm thử và phạm vi bằng chứng

```powershell
python -m unittest discover -s scripts/release -p "test_*candidate.py"
python -m unittest discover -s scripts/release -p test_sprint7_entry_gate.py
```

CI `Release candidate controls` chạy trên Windows/Linux, gồm gói draft thực tế và kiểm strict phải chặn khi thiếu bằng chứng. Unit tests dùng file/image/transport fixture được ghi rõ; không chứng minh rollback stack thật <5 phút, fresh-machine <15 phút, hoặc các điều kiện security/performance còn mở. Chỉ sau rehearsal thực tế với dữ liệu đã đối soát mới ghi phạm vi kết quả và thời gian thật vào bàn giao SCRUM-416.
