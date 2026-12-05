# M1 Sprint 8 — bằng chứng runtime ngày 02/12/2026

Kết quả: **PASS trong phạm vi diễn tập TEST trên host hiện tại**. Candidate vẫn là **DRAFT, releaseReady=false**. Không xác nhận máy/VM sạch, người nhận khác hoặc demo FCM trên thiết bị từ các phép thử này.

## Identity đã kiểm

- Source: `ce69ef7f2e91ac5192ee10f72d1c34ccd47c545e`, tree `c095c3d9e44b6450bb17b1cb1536294d13e34af5`, clean detached clone.
- Candidate R2 SHA-256: `d3a6fb6efb3e0150c53b55ecf51b09754c96b72c504952b5adb1417260b3250c`.
- 13 image bất biến: 9 ứng dụng, 4 hạ tầng; 50 migration entries theo initializer; 4 model artifacts đúng hash trong [release notes](../releases/m1_sprint8_research_candidate_20261202.md).
- Fixture `aura-m1-s8-install-20261202-r2`: volume/network mới, không clone dữ liệu nguồn, Billing TEST, mock AI tắt, ResNet34 A384, AI API1.4.0. CA được tin cậy cho HTTPS, không tắt kiểm certificate.
- [SUMMARY và hash bằng chứng](evidence/m1_sprint8_20261202/SUMMARY.json) khóa source, candidate và các báo cáo. Không dùng source SHA của commit tài liệu sau đó để đổi identity image đã thử.

## Kết quả thực thi

| Phép kiểm | Kết quả và phạm vi | Bằng chứng |
|---|---|---|
| Release controls | 69 tests PASS; kiểm package, ownership, version/model, TLS, rollback và entry/report guards | [Log](evidence/m1_sprint8_20261202/release-controls.log) |
| CI | 6 workflow cho PR head `ce69ef7` thành công; đây là CI của PR, không thay các gate runtime/operator | [Run IDs và URLs](evidence/m1_sprint8_20261202/ci-status.json) |
| Security scan | PASS, 0 blocking, 0 exception, 15 reports: source, Python constraints và 13 image. NuGet audit cục bộ không chạy trong lượt này | [Tóm tắt và raw report hash](evidence/m1_sprint8_20261202/security-summary.json) |
| Cài đặt | PASS **191,250 s**; 50 migrations, readiness, Firebase→Identity→Profile, ảnh native qua Worker/AI thật, PDF có xác thực, anonymous401 | [Installer](evidence/m1_sprint8_20261202/install.json) |
| Business smoke | PASS **60,406 s**; model binding A384, protected result/PDF, web deep link, ảnh lỗi không tạo tác động tài chính, Worker outage/recovery và finalize replay | [Smoke](evidence/m1_sprint8_20261202/smoke.json) |
| Sandbox | PASS API: thành công tăng đúng1 credit với1 ledger; replay không cộng thêm; thất bại CANCELLED không tạo credit ledger | [Sandbox](evidence/m1_sprint8_20261202/sandbox.json) |
| Application rollback | PASS **33,938 s**, dưới300 s; 8 bảng được bảo vệ và fingerprint schema giữ nguyên; authenticated result vẫn non-mock | [Rollback](evidence/m1_sprint8_20261202/rollback.json) |
| Khôi phục bộ dùng chung | 13/13 container cũ đã chạy lại, cùng container IDs/image IDs/mounts; không xóa volume | [Restore receipt](evidence/m1_sprint8_20261202/shared-restored.json) |

Smoke ghi đúng1 reservation,1 CAPTURED,1 RESERVE,1 CAPTURE,0 RELEASE,1 result và1 inbox cho ảnh phục hồi. Khi Worker dừng, ảnh quan sát được ở `QUEUED`; sau khởi động lại xử lý xong. Bản replay không nhân đôi tác động.

`setupSeconds` dùng image có sẵn trên host; không gồm tải/chuyển/load archive. Hai ảnh native trong lượt này có AVR tính được. Unit controls đã kiểm null/reason và chống diễn giải thiếu AVR thành nguy cơ thấp; không gọi hai ảnh này là bằng chứng live cho ca AVR unavailable hoặc chứng nhận lâm sàng.

## Giới hạn của rollback

Đích là source `5ce676a0aa2943373fe9a45f3c6d4266cc75ca0f`, build và đóng gói riêng; giữ cùng model/config/contracts/migrations và cùng4 image hạ tầng. `git diff` giữa hai source trong `src`, `infra`, `contracts` rỗng. Các application image IDs thực sự thay đổi và đã xác minh tại runtime.

Vì mã ứng dụng giống nhau, đây là bằng chứng đổi image/restart/giữ dữ liệu, **chưa chứng minh tương thích giữa hai phiên bản nghiệp vụ khác nhau**. Không down migration, không restore DB hoặc xóa volume. `currentImagesRestored=false` trong lượt PASS nghĩa là fixture đã ở đích rollback thành công; không phải lỗi khôi phục bộ dùng chung, bộ đó có receipt riêng.

## Lượt đầu và cách khắc phục

Lượt R1 được giữ nguyên tại `.review-evidence/m1-sprint8-completion-20261202/`, không đổi FAIL thành PASS:

- Scan phát hiện CVE-2026-107494 HIGH tại `libssl3`/`libcrypto3` 3.5.9-r2 của web. Docker đã tái dùng cache của bước `apk upgrade`. Rebuild web không cache, kho Alpine cung cấp3.5.10-r0; scan lại candidate R2 đạt0 finding chặn, không thêm ngoại lệ.
- Smoke R1 FAIL sau104,438 s với `HTTPError` khi recovery; mã HTTP không được lưu nên không khẳng định cụ thể502/503. Log cùng thời điểm có DB/lease timeout trong lúc scan chạy đồng thời. Ảnh phục hồi sau đó hoàn tất. R2 dùng project/volume mới và chạy scan trước, runtime sau; không chạy scan/build nặng cùng smoke. Không tăng timeout hay nới guard để lấy PASS.

Các con số R1 và historical29–30/11 không được gán sang R2.

## Còn cần để nghiệm thu năm task

| Task | Đã có | Chưa được xác nhận |
|---|---|---|
| SCRUM-416 | Candidate/model/image/migration khóa đúng; scan và rollback TEST có bằng chứng mới | Required release acceptance/TRX chưa được gom đủ vào candidate; capacity/performance remeasurement được chủ dự án hoãn. Giữ DRAFT |
| SCRUM-417 | SAD/ADR/runbooks/release notes cập nhật và liên kết bằng chứng hiện hành | Review/chốt tài liệu bởi nhóm và prerequisite416 |
| SCRUM-427 | Installer mới chạy thành công trên volume trống; image archive/candidate/hash đã chuẩn bị | Máy/VM sạch, người nhận khác; download/transfer/load đo riêng và receipt diễn lại |
| SCRUM-428 | Business smoke tự động trên candidate R2 đã PASS | Nghiệm thu toàn bộ phạm vi task và prerequisite416; không dùng smoke thay benchmark/kiểm trình duyệt đầy đủ |
| SCRUM-422 | Sandbox API success/replay/failure và hướng dẫn hai phiên | Hai account/browser thật, chat/reconnect/revoke và device FCM foreground/background/click. Web build của fixture này chưa có VAPID key |

Jira không được tự chuyển Done. SCRUM-373 tiếp tục OPEN; không có clinical approval mới. XTS-AES128 amendment giữ nguyên; lượt này không đo lại resolver<5ms hoặc AI<20s.

## Gói người nhận

Thư mục cục bộ `.review-evidence/m1-sprint8-completion-20261202/r2/handoff/` chứa `candidate.zip`, `compatible-target.zip`, `images.tar`, notices và checksum manifest. Archive chứa22 image identities (13 current +9 application target, chia sẻ4 infrastructure). Không kèm private Compose/env/token/keys hoặc toàn bộ raw evidence.

Theo [fresh-install runbook](../development/m1_sprint8_fresh_install_runbook.md) để nhận vật liệu private riêng, trust CA, load đúng containerd image store và thử trên project/volume mới. Ghi rõ cold import chưa kiểm trên máy khác; người nhận không được sửa image IDs hoặc bỏ guard để vượt mismatch. [Demo runbook](m1_sprint8_demo_runbook.md) và receipt template chỉ điền theo quan sát thật.
