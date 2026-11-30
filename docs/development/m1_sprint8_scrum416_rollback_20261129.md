# SCRUM-416 — diễn tập rollback TEST ngày 29/11/2026

**Sửa đổi yêu cầu 30/11/2026:** [NFR-9 hiện hành](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, hoàn tất 100%, Protection On. Các nhận xét AES-256 chưa đạt trong báo cáo/lượt đo trước sửa đổi là lịch sử; không yêu cầu nâng Windows/đổi cipher nữa. Vẫn cần evidence quản trị và mapping storage; TLS, security, hiệu năng và các prerequisite khác giữ nguyên.

Kết quả thực thi: **PASS, 32,671 giây < 300 giây**. Đây là bằng chứng thay/restart image trên fixture riêng, chưa phải nghiệm thu toàn bộ release hoặc SCRUM-416.

## Artifact và phạm vi

- Nhánh triển khai: `feat/m1-sprint8`, draft PR [124](https://github.com/CattyGame/XD-PMHDT/pull/124); chưa merge `develop`.
- Bộ current: SHA `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`.
- Bộ target: SHA `e002bd258b0caa717171f60d1899649006e60c48`, tree `afe684b9389e19ffa444432a0a194528193c1c4b`.
- Chín image current được build từ source checkout, xác minh immutable ID và OCI source labels; target dùng chín image đã build trước đó. Bốn image hạ tầng giữ nguyên.
- Source `src`, `infra`, `contracts` giữa hai SHA giống nhau. Phép đo chứng minh đường triển khai lại image cũ và tính nguyên vẹn dữ liệu; **chưa chứng minh rollback giữa hai phiên bản có thay đổi hành vi nghiệp vụ hoặc migration**.
- AI dùng dependency base cache đã ghi ID/recipe hash; 64 file source trong image khớp checkout, 29 constraint package đã cài khớp phiên bản và `pip check` đạt. `requirements.lock` là constraints, không yêu cầu cài mọi package test/tooling trong đó. Đây không phải chứng nhận rebuild dependency từ đầu hoặc miễn kiểm tra CVE.
- Hai candidate đóng gói bytes model/config thực, cùng 45 migration theo thứ tự và contract; `releaseReady=false` vì chưa đủ bằng chứng nghiệm thu còn lại.

## Cách thực hiện và kết quả

1. Dừng fixture Sprint 7 sau khi xác nhận job active = 0; giữ nguyên volumes. Clone năm volumes Sprint 6 đang dừng bằng mount nguồn read-only vào fixture `aura-m1-s8-rollback-20261129`.
2. Kiểm fixture mới có 13 service đúng ownership/image ID. DB có 3 ảnh, 2 kết quả, 8 annotation refs, 1 PDF snapshot; không có job active hoặc thiết bị push. Chỉ bản clone được xử lý transport registration để tránh FCM ngoài phạm vi.
3. Đọc kết quả native có xác thực Firebase trước khi đo. Sửa lỗi công cụ import helper token không tồn tại; dùng đúng `AURA_TEST_FIREBASE_TOKEN` của harness hiện có, bổ sung regression test RED → GREEN.
4. Chạy CLI `rollback_candidate.py --execute` thật, không thay transport bằng mock. Đo từ preflight, stop chín ứng dụng, deploy target `--no-build --pull never --no-deps`, kiểm actual image/readiness, đọc kết quả có xác thực và so fingerprint dữ liệu.
5. Kết quả: `status=PASS`, `elapsedSeconds=32.671000000002095`, `protectedRowsUnchanged=true`; schema fingerprint trước/sau đều `eb480529a6378eb3f714bca720e6de15`.
6. Sau rollback xác minh lại cả 13 actual image ID. Hai kết quả native `COMPLETED`, `isMock=false` vẫn đọc được: một có AVR, một giữ AVR `null`; truy cập thiếu xác thực bị từ chối HTTP 401.

Tám bảng được so canonical row fingerprint trước/sau:

- `billing.credit_ledger_entries`, `billing.credit_reservations`, `billing.settlement_inbox`.
- `notification.inbox_items`.
- `analysis.images`, `analysis.analysis_results`, `analysis.annotation_refs`, `analysis.report_snapshots`.

Fingerprint không thay thế full backup/restore hoặc hash toàn bộ binary assets. Mount/volume không bị công cụ đổi/xóa; không khẳng định mọi file nội bộ của dịch vụ không phát sinh ghi khi khởi động. Không chạy inference ảnh mới hoặc benchmark tải trong lượt rollback này.

## Bằng chứng và trạng thái tiếp theo

Evidence gốc nằm trong `.superpowers/m1-sprint8/live/`: `execution-identity.json`, `rollback-actual.json`, `positive-before.json`, `positive-after.json`, `live-preflight.json`, `setup.json`, hai candidate ZIP và build logs. Gói bàn giao R2 có whitelist evidence và manifest SHA-256; không chứa resolved Compose, token, private key hoặc service account. Gói R1 được giữ nguyên lịch sử.

Local controls: 20 package/rollback tests + 13 entry-gate tests đạt. Test transport fixture chỉ là unit evidence; phép đo live ở trên dùng Docker và Firebase thật.

SCRUM-416 vẫn chưa đủ điều kiện Done: SCRUM-415 còn To Do, SCRUM-404/407/410 còn In Review tại lần đối chiếu 29/11; các gate AES-256, hiệu năng và security Sprint 7 chưa được nghiệm thu. Không tự đóng gate, promote model hoặc chuyển Jira Done. Tiếp theo có thể triển khai SCRUM-427 bàn giao trên môi trường sạch, giữ các phụ thuộc nghiệm thu này hiển thị rõ.
