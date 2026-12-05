# Bản sửa toàn dự án AURA — đối soát 05–06/12/2026

**Kết luận:** đã sửa các lỗi AUD-01–13 và bổ sung các luồng phần mềm còn thiếu trong phạm vi FUNDUS nghiên cứu V2 / Sandbox TEST. Đây là kết quả kiểm chứng source và fixture local; **chưa phải release được triển khai hay nghiệm thu toàn bộ yêu cầu ban đầu**.

Nhánh: `fix/project-completion-20261205`. Base: `eb9a146811de4e12258a645a554b169dbc3e3209`. Phạm vi đối chiếu: [audit Sprint 1–8](../project-wide-audit-20261205/README.md), [task matrix](../project-wide-audit-20261205/TASK_MATRIX.md), [requirements matrix](../project-wide-audit-20261205/REQUIREMENTS_MATRIX.md). Không sửa trạng thái Jira hoặc biến số task chưa Done thành số task chưa viết code.

## 1. Kết quả sửa theo finding

| Finding | Đã sửa ở đâu và hành vi cuối | Kiểm chứng |
|---|---|---|
| AUD-01 — M2/M6 | ExportRepository lấy patient scope từ ảnh/request thực; ExportService kiểm đủ quyền khi tạo, tải, replay và sau render; snapshot campaign cũ thiếu scope version yêu cầu tạo lại | Repository PostgreSQL thật, multi-patient/revoke/cross-tenant/stale snapshot |
| AUD-02 — M2 | Worker trả Requeue khi recheck authority lỗi tạm thời; không commit REJECTED/settle sai. Profile client phân biệt timeout với caller cancellation, 408/429/5xx với denial thật | Red trước sửa, 8 kiểm tra tập trung xanh; Worker 68/68 |
| AUD-03 — M2/M6 | COALESCE review nullable trong alert join; lấy đúng patient từ analysis request | PostgreSQL thật: chưa có review vẫn đọc alert được, cách ly tenant |
| AUD-04 — M5 | Worklist giữ nextCursor, tải thêm/tải đủ để lọc, dedup và phát hiện vòng cursor; abort/xóa dữ liệu khi đổi scope | API/page tests và browser fixtures cập nhật đúng contract |
| AUD-05 — M2 | Campaign chọn research case có thứ tự ưu tiên batch cha rõ ràng, không ngẫu nhiên theo UUID | Export repository/service tests |
| AUD-06 — M2/M6 | Acknowledge alert truy vấn đúng source analysis/version, không tìm trong 500 dòng đầu | Trên 500 candidate, stale version và thu hồi quyền |
| AUD-07 — M4 | Verify/smoke ngoài registry lock; commit kiểm lại version/idempotency. Endpoint offload khỏi event loop; worker giữ CNN slot đến khi xong dù HTTP bị hủy | 17 regression concurrency; AI suite 334 pass |
| AUD-08 — M1 | Alertmanager dùng receiver HTTPS/bearer/CA file; exporter verify-full, user/password file riêng; bỏ Grafana admin/admin | Parser thật, receipt HTTPS TLS1.3, unauthorized401, pg_up1 qua TLS, sai hostname bị chặn |
| AUD-09 — M1/M6 | Demo replay hỗ trợ HttpResponseMessage PowerShell7 và WebResponse cũ; đọc lỗi an toàn dưới StrictMode | 7 kiểm tra: 200/401/403/404/503, unexpected status, network failure |
| AUD-10 — M1 | DevEnvironment check khớp 54 migration entries và bắt buộc thứ tự 017→018 | 69 checks local PASS; fresh canonical initializer đã chạy trên PG fixture |
| AUD-11 — M5/M6 | ClinicPatient reset scope bằng layout effect để không đóng modal mới mở trong cùng lượt discovery | Full frontend và browser journeys PASS |
| AUD-12 — M1/M4 | Candidate/entry gate kiểm registry hiện hành cùng 5 artifact bytes/hash thật, gồm license; đóng gói registry và xác minh lại bytes trong ZIP | 73 release tests, có red cho arbitrary model và malformed registry; không nới gate |
| AUD-13 — M4 | Tài liệu serving hiện hành thống nhất ResNet34 A384; giữ rõ dữ liệu/số đo 224 cũ là lịch sử | Metadata/current registry và acceptance verifier; không sửa receipt lịch sử |

Legacy campaign snapshot bị từ chối theo chủ ý để không tái dùng patient scope thiếu; tạo report mới theo quyền hiện hành. CNN smoke không khóa registry hoặc event loop, nhưng vẫn chiếm inference slot của mô hình tích hợp trong thời gian smoke; không tuyên bố mọi inference đều không bị ảnh hưởng.

## 2. Các luồng bổ sung

- Tự đăng ký Email qua Firebase rồi bootstrap Identity/Profile; dùng cùng kiểm tra backend readiness hiện có, không tự cấp quyền cao.
- Trang đăng ký phòng khám `/clinics/register`, trả receipt PENDING để chờ admin; chống double submit và thay phiên.
- Lịch sử phân tích cá nhân `/analyses/history` dùng `/api/v1/analyses/me/history`, phân trang và giới hạn tài khoản hiện hành.
- Hồ sơ y tế tự khai: ngày sinh/giới tính/tiền sử, ETag và transaction; `null` biểu thị chưa biết. Không ghi vào bệnh án phòng khám khác. Privacy export có dữ liệu tương ứng; edit/erase được khóa cùng thứ tự để không khôi phục PHI.
- Tìm ID bệnh nhân/ca trong worklist; liên kết sang danh bạ bệnh nhân để tìm theo tên bằng API đã có.
- Bộ đăng ký backup Windows hằng ngày dùng runner mã hóa hiện có, secrets DPAPI current-user, không có password trong command line; kiểm retention trước đăng ký, WhatIf và chống chạy chồng.

[Hướng dẫn cấu hình, rollout và kiểm luồng](../../development/project_completion_operations_20261206.md). Chưa tạo task backup vận hành hoặc receiver thật cho nhóm vì chưa có settings/đích riêng của operator.

## 3. Kết quả kiểm thử

Các log gốc nằm trong `.review-evidence/project-completion-20261205/`, không đóng private fixture/credentials vào Git. [Receipt công khai](verification.json) ghi số đếm, phạm vi và hash log; [manifest](FILE_MANIFEST.json) khóa các file báo cáo này. Không cộng các suite có kiểm tra chồng lặp thành số AC được nghiệm thu.

| Kiểm tra | Kết quả cuối | Giới hạn |
|---|---|---|
| .NET solution Release | 0 errors, 0 warnings trong lượt build cuối | Không build/publish lại toàn bộ image |
| Analysis API | 539 pass, 1 skip | Skip workload p95 SCRUM-402 tùy chọn; không suy diễn đạt SLO |
| Worker | 68 pass, 0 skip | PostgreSQL + Azurite riêng |
| Billing | 34 pass, 0 skip | 100 request đồng thời qua pool20; kiểm đúng đắn, không là benchmark latency |
| Profile | HTTP21/21, PG security47/47, 5-clinic70/70, W8 roles51/51, W7 DB14/14, pending clinic6/6, self medical33/33 | Identity authority là test double được ghi rõ; DB/HTTP thật |
| M1 regression | 60 pass, 1 skip | Chưa tái tạo Rabbit transport fixture ở lượt này; không gọi required-release suite PASS không skip |
| Frontend Vitest | 591 pass, 5 skip | 5 test tùy chọn cần artifact thật; không phải đo độ chính xác AI |
| Browser M5/M6 | 19 pass | API/Firebase synthetic fixtures, không phải đăng nhập/FCM thật mới |
| Browser W8 M6 | 4 pass | Đa vai trò/multi-tenant với API fixture |
| Browser W7 bốn vai trò | 4 pass | Synthetic fixtures, đủ patient/doctor/clinic admin/system admin |
| AI pytest | 334 pass, 4 skip, 9 warnings | Thiếu Iowa/HRF/artifact tùy chọn; không tái chứng nhận khoa học |
| Release Python | 73 pass | Unit fixtures không là final release candidate |
| Dev Python | 52 pass | Tooling/config checks |
| DevEnvironment | 69 checks pass | 54 initializer entries |
| OpenAPI / ADR005 | 9 contract pass | Schema validation, không thay runtime acceptance |
| PS7 replay / backup scheduler / monitoring settings | 7 replay checks, scheduler checks và 4 monitoring tests pass | Không cài lịch OS thật; monitoring runtime fixture có receipt riêng |
| Web build/lint | Build pass; lint không lỗi chặn | Còn React compiler/lint warnings; không gọi sạch warning |

Red/green có giữ riêng: Worker transient, Profile y tế/legacy/concurrency, release arbitrary/malformed model, PS7/StrictMode, scheduler retention và browser fixture thiếu nextCursor. Lượt Billing đầu thiếu alias env nên skip, lượt sau vượt max_connections của fixture; lượt cuối DB test riêng/pool20 đạt đủ34. Profile quan sát activity dùng pooling như runtime thay vì fixture Pooling=false. Các lượt lỗi cấu hình fixture không được gán thành lỗi sản phẩm hay xóa dấu vết.

## 4. Phần chưa chốt

1. **Deploy/release:** 13 container `aura-resnet34-a` đang chạy bản trước; không bị đổi/stop trong lượt này. Source mới chưa build đủ image, chưa có candidate release-ready hoặc remote CI mới. Cần rollout theo [release runbook](../../development/m1_sprint8_release_runbook.md), không trộn receipt/image SHA cũ.
2. **Vận hành thật:** bật Email/Password ở Firebase nếu chưa bật; cấu hình receiver HTTPS/monitor user và lịch backup/restore bằng settings operator. Fixture PASS không tự xác nhận các cấu hình ngoài repo này.
3. **Nghiệm thu:** còn máy/VM sạch và người nhận khác (SCRUM-427), gate release/performance đúng phiên bản. Mức warm resolver 6,51/5,83ms được chủ dự án hoãn đo lại; không sửa ngưỡng5ms hoặc ghi PASS.
4. **Khoa học:** không train/thay trọng số ở đợt sửa. ResNet34 A, RRWNet RITE, OD/AVR giữ serving profile hiện hành; sai số/thiếu AVR giữ hạn chế, `null + reason`. Iowa/clinical validation không đủ bằng chứng vẫn mở; không giả lập thành ground truth.
5. **Đề tài gốc:** OCT, thanh toán production và tích hợp DICOM/FHIR ngoài phạm vi đã hoãn; không tuyên bố hoàn thiện các phần đó. Không chuyển hàng loạt Jira Done từ các kết quả regression này.

## 5. Review và vệ sinh môi trường

Đã rà lại caller/contract/fixture, scope quyền, rollback, đồng thời edit/erase và hành vi fail-closed. Ba phần source được chia xử lý ban đầu; review cuối do cùng agent thực hiện vì reviewer riêng không còn khả dụng, không gọi đây là independent review. Các fixture chỉ chứa dữ liệu tổng hợp; cleanup phải kiểm đúng label trước xóa. Receipt ghi kết quả cleanup riêng và trạng thái runtime dùng chung.
