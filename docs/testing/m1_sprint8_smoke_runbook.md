# SCRUM-428 — smoke nghiệp vụ trên candidate TEST

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

Phạm vi: đúng candidate đã cài thành công bằng SCRUM-427, một Worker và fixture TEST sở hữu riêng. Smoke không chứng nhận máy sạch, kiểm thử tải, thanh toán LIVE, giao nhận FCM ngoài môi trường hoặc độ chính xác lâm sàng. Prerequisite SCRUM-427 và SCRUM-418 phải được nhóm nghiệm thu riêng trước khi đóng task.

## Điều kiện và vật liệu

**Bản thử 04/12:** [trạng thái hiện hành](../development/m1_sprint8_local_completion_20261204_r2.md), runtime 7ba86b1/52 migration entries, AI1.4/ResNet34 A384 + RITE/LU-Net; smoke kiểm result checkpoint/descriptor hashes và geometry `FUNDUS_FOV_PAD_384_V1`. Driver giữ HTTPS theo Gateway của profile private, dùng CA trust mặc định, không hạ xuống HTTP khi TLS lỗi. Rehearsal30/11 không được đổi SHA thành kết quả chạy mới.

- Driver/source commit, candidate ZIP/hash, installer report `status=PASS` và private effective Compose có hash khớp report. Dùng đúng bộ model/config đã pin, không thay checkpoint Kaggle.
- Đủ13container thuộc project `aura-m1-s8-install-*`, image/source labels/health đúng manifest. Token Firebase thực còn hạn đặt trong `AURA_TEST_FIREBASE_TOKEN`, không đưa vào CLI arguments, Git hoặc evidence công khai.
- Không job active, không đăng ký thiết bị push ngoài môi trường. Fixture không dùng để demo đồng thời; smoke ghi thêm dữ liệu TEST và dừng/khởi động lại đúng Worker của fixture.
- Có một kết quả native non-mock đã hoàn tất từ installer để positive control trước negative; thêm một ảnh RGB native **chưa có trong DB fixture**, SHA-256/nguồn/giấy phép rõ ràng, tối đa10MiB. Không dùng mask chuẩn làm input hoặc sửa ảnh chỉ để né dedup.
- Account thử có tối thiểu1credit TEST. Không tự sửa wallet hoặc xóa lịch sử để chạy lại; nếu cần cấp fixture credit, operator dùng quy trình grant TEST có ledger/audit và ghi rõ không phải thanh toán.
- Chỉ khởi động fixture đã xác minh ownership; không chạy Compose mặc định hoặc dùng volumes của `develop`. Giữ nguyên private profile/secrets ở ngoài repo.

## Chạy driver

```powershell
python scripts/dev/smoke_candidate.py `
  --candidate '<candidate.zip>' `
  --install-report '<installer-PASS.json>' `
  --compose '<private-effective-compose.json>' `
  --project '<aura-m1-s8-install-project>' `
  --confirm-project '<cùng-project>' `
  --project-directory '<repo-absolute-path>' `
  --sample-image '<native-image.jpg>' `
  --sample-sha256 '<64-hex>' `
  --output '<new-smoke-evidence.json>' `
  --draft-rehearsal --execute
```

`--draft-rehearsal` cho phép thử candidate chưa đủ release gates, không đổi `releaseReady`. File evidence phải mới; không ghi đè lượt lỗi. CLI không tự cài lại/restore DB, đổi config hoặc promote model. Chỉ dùng origin Gateway loopback của fixture; private download từ origin khác hoặc redirect không được nhận bearer.

## Các bước và điều kiện PASS

1. Kiểm manifest/archive, installed/config hash, actual13image IDs, source labels, mounted model bytes, TEST/no mock và trạng thái quiescent/no push devices. Thiếu token hoặc sai profile bị từ chối trước khi dừng Worker.
2. Đọc kết quả native có quyền; kiểm COMPLETED/non-mock/model/config/threshold và research model hashes. AVR `model_sha256` định danh descriptor runtime.json; weights RRWNet/LUNetV2 được pin riêng trong descriptor/manifest, không so nhầm descriptor với weights. Risk nghiên cứu unavailable giữ `null`; AVR unavailable giữ `null` + reason, không thành0/LOW. Tạo/đọc PDF thật, anonymous result và chính URL PDF đều401; web `/login` có HTML.
3. Khai báo/upload bytes JPEG hỏng: nhận per-item `REJECTED` + error code trong successful HTTP response (theo ItemUploadService), hoặc lỗi HTTP400/415/422; xác nhận counts image/result/reservation/ledger/số dư không đổi. Có thể có một upload-batch declaration để giữ lịch sử lỗi; không coi metadata đó là accepted image.
4. Dừng đúng Worker, upload/finalize ảnh native mới qua Gateway; quan sát PENDING/QUEUED khi Worker chưa chạy. Worker được start lại trong `finally` cả khi thao tác admission lỗi; cleanup có timeout riêng, không bị hủy chỉ vì smoke hết thời gian.
5. Chờ Worker/AI hoàn tất non-mock, kiểm PDF; PostgreSQL phải có đúng1result,1reservationCAPTURED,1RESERVE(-1),1CAPTURE(0),0RELEASE và1notification inbox của analysis mới. Đây là đường qua private Blob, PG, RabbitMQ, AI và các service, không chỉ `/health`.
6. Replay cùng finalize idempotency key: giữ analysis ID và counts tài chính/kết quả, không tạo tác dụng lần hai. Cuối lượt actual image/health vẫn khớp và không còn job active.

Report chỉ ghi identity/hash/status/counts và lỗi loại cố định; không export response bodies, SQL có credentials, resolved Compose, service account, ID/refresh token hoặc private key. `workerRestarted=true` là lệnh start đã thành công; PASS còn yêu cầu final container health. Nếu cleanup thất bại, giữ FAIL và operator kiểm đúng Worker trước khi tiếp tục.

## Khi lỗi hoặc chạy lại

- Đọc `stage`, `errorType` và `reason` cố định nếu có. Giữ report cũ cùng hash driver; không sửa FAIL thành PASS.
- Kiểm Worker đã chạy lại, đọc inventory/job/settlement trước khi thử lại. Không xóa accepted image/job/reservation/inbox hoặc release thủ công chỉ vì client timeout.
- Ảnh đã accepted không dùng lại làm sample “mới”; chọn ảnh native khác hoặc chuẩn bị fixture mới qua installer. Không thêm noise/đổi màu để vượt dedup.
- Dừng container sau khi xác nhận không job active để trả RAM, giữ volumes và evidence. Không `down -v`.

## Kiểm thử và nghiệm thu

```powershell
python -m unittest discover -s scripts/release -p test_smoke_candidate.py
python -m unittest discover -s scripts/release -p "test_*.py"
```

Tests guard dùng software fixtures, không thay lượt Docker/HTTP/Firebase thật. CI Release candidate controls chạy Windows/Linux; ADR005 PostgreSQL workflow chạy required .NET suites với fixture thật và chặn skipped TRX. Báo cáo thực thi phải gắn driver SHA/hash, candidate app SHA/tree, config/model hashes và workflow đúng commit.

Truy vết TC-W8-M1-04: upload/read (FR-1/FR-2 FUNDUS), protected assets/report, credit settlement và inbox là scope smoke. Chat, Sandbox callback hoặc FCM click hai phiên thuộc [SCRUM-422](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-422); xem [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md) và [release notes mới](../releases/m1_sprint8_research_candidate_20261202.md), không đổi toàn bộ FR/NFR sang PASS. Smoke không đóng SCRUM-373; XTS-AES128 theo amendment, performance giữ hoãn đo lại, security/TLS gắn đúng candidate.
