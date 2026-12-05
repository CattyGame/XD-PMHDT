# AURA — rà soát toàn dự án Sprint1–8

**Ngày kiểm tra:**05/12/2026, Asia/Saigon. **Source:**`develop@eb9a146811de4e12258a645a554b169dbc3e3209`. **Kết luận:** dự án đã có nền tảng và nhiều luồng nghiệp vụ chạy thật, nhưng **chưa hoàn thiện toàn bộ yêu cầu đề tài gốc và chưa đủ điều kiện chốt release cuối**. Nghiên cứu V2 là phạm vi có thể bàn giao sau sửa lỗi và nghiệm thu; không phải chứng nhận hệ thống sàng lọc lâm sàng.

[Ma trận177task](TASK_MATRIX.md) · [Đối chiếu39FR/23NFR](REQUIREMENTS_MATRIX.md) · [Dữ liệu audit](audit.json)

## Phạm vi và cách kết luận

Đã đọc proposal được gửi, lấy đủ hai trang Jira hiện có, đối chiếu source/service/callers/contracts/config/tests và các báo cáo nghiệm thu trong repo. Đã chạy lại bộ test lớn và tạo fixture PostgreSQL riêng để tái hiện lỗi. Không sửa mã sản phẩm, không chuyển Jira, không triển khai hoặc xóa dữ liệu bộ AURA dùng chung.

Đây là audit diện rộng theo luồng/rủi ro, không phải chứng nhận đã chạy lại từng AC của177task hoặc đọc từng dòng mọi file. Các task Done lịch sử giữ trạng thái nguồn; không lấy Done làm bằng chứng head hiện tại đúng. Không có `.codegraph/`, nên dùng tìm kiếm/truy vết nguồn trực tiếp.

Đề tài gốc có39FR/23NFR. Scope đã được chủ dự án chấp nhận: FUNDUS nghiên cứu V2, Sandbox TEST, kết quả thiếu giữ `null + reason`; `binary DR != ICDR`, Grad-CAM không là mask tổn thương. User đã đổi yêu cầu at-rest từ AES256 sang **XTS-AES128**. Các phần OCT/production payment được ghi deferred, không tự biến thành đã hoàn thành. Không khôi phục yêu cầu AES256 trái quyết định mới.

## Toàn cảnh Jira

| Sprint | Tổng task | Done trên Jira | Chưa Done trên Jira | Kết luận audit |
|---|---:|---:|---:|---|
| 1 | 42 | 42 | 0 | Done lịch sử; vẫn chịu regression hiện tại, chưa tái nghiệm thu riêng mọi AC. |
| 2 | 18 | 18 | 0 | Done lịch sử; vẫn chịu regression hiện tại, chưa tái nghiệm thu riêng mọi AC. |
| 3 | 21 | 21 | 0 | Done lịch sử; vẫn chịu regression hiện tại, chưa tái nghiệm thu riêng mọi AC. |
| 4 | 24 | 24 | 0 | Done lịch sử; vẫn chịu regression hiện tại, chưa tái nghiệm thu riêng mọi AC. |
| 5 | 18 | 18 | 0 | Done lịch sử; vẫn chịu regression hiện tại, chưa tái nghiệm thu riêng mọi AC. |
| 6 | 18 | 1 | 17 | Có triển khai; còn lỗi chức năng/đồng bộ tích hợp. |
| 7 | 18 | 0 | 18 | Có bằng chứng TEST, còn defect và gate hiệu năng/release. |
| 8 | 18 | 0 | 18 | Có tooling/tài liệu/local evidence; chưa final candidate/người nhận sạch. |

**Tổng:**191issue =177Task +14Epic;124Task Done,53Task chưa Done. S6:1Done/7InProgress/10InReview; S7:4InProgress/14InReview; S8:8ToDo/10InReview. Không diễn giải53task là53task chưa viết code.

**SCRUM-373 lệch trạng thái:** Jira đang Done, nhưng description và gate khoa học vẫn nói In Review/OPEN_NOT_PASSED. Pipeline được xây dựng không đồng nghĩa bias Iowa/AVR đạt. Cần owner đối soát scope/trạng thái; audit không tự sửa Jira.

## Các phần đã có giá trị sử dụng

- Firebase login/account linking; Profile, clinic lifecycle, membership, patient/doctor assignment và kiểm quyền tenant/resource có triển khai thực.
- Upload đơn/nhóm, outbox/RabbitMQ/Worker, private files, quality/error states, settlement/refund và versioned doctor review có code và test thực.
- PDF/CSV, campaign, analytics, feedback, privacy export/erase có nền tảng; các finding bên dưới là phần còn sai trong một số nhánh.
- Billing Sandbox TEST, inbox/FCM và REST/SignalR Chat có. Local04/12 đã kiểm Chat thật hai chiều/reconnect/revoke/regrant và FCM foreground/background/click Windows; không yêu cầu làm lại các phần này từ đầu.
- ResNet34 A là DR serving profile hiện hành; RRWNet RITE và LU-Net/OD/AVR hỗ trợ mạch. Artifact/binary/license đã strict-verify thật05/12; đây không phải bằng chứng lâm sàng.
- M5 đã có PowerPoint292.195bytes, video TEST46,6giây/6.214.017bytes, screenshots và runbook. Video ghi rõ dùng phản hồi tổng hợp; chưa thay live acceptance.

## Các lỗi và lỗ hổng gate cần xử lý

P1 ở đây nghĩa chặn nghiệm thu do quyền, kết quả cuối sai hoặc CI không qua; không mặc nhiên là CVSS hoặc khẳng định đã khai thác dữ liệu thật. P2-QA/GATE/DOC được ghi riêng để không trộn thiếu bằng chứng với lỗi runtime.

### AUD-01 — P1 — Campaign export không kiểm lại đủ bệnh nhân

**Owner:**M2 + M6. **Task liên quan:**SCRUM-385, SCRUM-386, SCRUM-403, SCRUM-412, SCRUM-418.

Nguồn: [src/services/AURA.Analysis.Api/Exports/PostgresExportRepository.cs:34](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/services/AURA.Analysis.Api/Exports/PostgresExportRepository.cs#L34).

**Sai ở đâu / ảnh hưởng:** Batch nhóm có hai bệnh nhân; report chứa cả hai nhưng snapshot patient_scope chỉ chứa bệnh nhân của batch cha. ExportService kiểm quyền tải lại theo danh sách thiếu này.

**Bằng chứng:** PostgreSQL thật + repository thật: reportPatients=2, snapshotPatients=1, secondPatientRechecked=false. Chưa thực hiện truy xuất dữ liệu người thật sau revoke.

**Hướng sửa và phép kiểm bắt buộc:** Lấy phạm vi từ đúng tập image → analysis_request đã dùng để kết xuất; kiểm lại toàn bộ tại tạo/tải report. Thêm ca multi-patient, revoke riêng bệnh nhân thứ hai, stale snapshot và cross-tenant.

### AUD-02 — P1 — Mất Profile tạm thời bị ghi thành REJECTED vĩnh viễn

**Owner:**M2. **Task liên quan:**SCRUM-324, SCRUM-345, SCRUM-367, SCRUM-401, SCRUM-403, SCRUM-404, SCRUM-418.

Nguồn: [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:315](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L315).

**Sai ở đâu / ảnh hưởng:** Recheck trước commit bỏ qua IsTransientError: Profile outage bị coi là thu hồi quyền, commit REJECTED và ACK. ProfileResolveClient cũng gom timeout TaskCanceledException vào lỗi không transient.

**Bằng chứng:** JobProcessor thật với external doubles: quyền đầu tiên Allowed; recheck thứ hai transient; kết quả REJECTED/AckFailure. Không cần làm gián đoạn dịch vụ chung để tái hiện.

**Hướng sửa và phép kiểm bắt buộc:** Phân biệt timeout phụ thuộc với caller cancellation và denial thật. Với transient, defer/requeue có giới hạn và lease an toàn; không ghi kết quả cuối hoặc quyết toán sai. Kiểm retry phục hồi, revoke thật và replay.

### AUD-03 — P1 — Đọc alert lỗi khi kết quả chưa có doctor review

**Owner:**M2. **Task liên quan:**SCRUM-385, SCRUM-386, SCRUM-418.

Nguồn: [src/services/AURA.Analysis.Api/Alerts/PostgresAlertRepository.cs:18](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/services/AURA.Analysis.Api/Alerts/PostgresAlertRepository.cs#L18).

**Sai ở đâu / ảnh hưởng:** LEFT JOIN không có review làm has_current_review là SQL NULL, trong khi reader.GetBoolean(10) không kiểm null. Một kết quả hoàn tất nhưng chưa review có thể làm hỏng cả lần tải alert.

**Bằng chứng:** PostgreSQL thật + repository thật: InvalidCastException, Column 'has_current_review' is null.

**Hướng sửa và phép kiểm bắt buộc:** COALESCE biểu thức so sánh về false và kiểm fixture DB với không review, review cũ, review hiện hành. Không dùng fake bool để thay test LEFT JOIN.

### AUD-04 — P2 — Doctor Workspace chỉ lấy trang đầu

**Owner:**M5 + M2. **Task liên quan:**SCRUM-354, SCRUM-357, SCRUM-389, SCRUM-402, SCRUM-410.

Nguồn: [src/web/aura-web/src/api/doctorReview.ts:177](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/web/aura-web/src/api/doctorReview.ts#L177).

**Sai ở đâu / ảnh hưởng:** API backend mặc định limit=20 và có cursor. Client trả riêng items, bỏ nextCursor; DoctorWorkspacePage gọi một lần. Các ca sau trang đầu không có đường tải tiếp trong màn hình này.

**Bằng chứng:** Đã truy vết API caller → client parser → endpoint; chưa chạy trình duyệt với clinic 201 ca trong lượt audit này.

**Hướng sửa và phép kiểm bắt buộc:** Giữ kiểu {items,nextCursor}; truyền cursor, thêm tải tiếp và xử lý đổi clinic/abort/dedup. Kiểm 21+ ca, cursor sai quyền và đổi phiên; lọc phải có phạm vi rõ.

### AUD-05 — P2 — Research export mất dữ liệu campaign tùy thứ tự UUID

**Owner:**M2. **Task liên quan:**SCRUM-369, SCRUM-385, SCRUM-386, SCRUM-418.

Nguồn: [src/services/AURA.Analysis.Api/Exports/PostgresExportRepository.cs:54](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/services/AURA.Analysis.Api/Exports/PostgresExportRepository.cs#L54).

**Sai ở đâu / ảnh hưởng:** LATERAL chọn batch cha hoặc batch con bằng ORDER BY candidate.id LIMIT 1. UUID không biểu diễn ưu tiên batch cha; có thể chọn con không có campaign_id.

**Bằng chứng:** DB fixture có child UUID trước parent: không lọc campaign trả hai dòng; lọc đúng campaign đã liên kết trả 0.

**Hướng sửa và phép kiểm bắt buộc:** Dùng liên kết campaign canonical hoặc ưu tiên parent tường minh; test cha/con ở cả hai thứ tự UUID, patient scope và kết quả không mất dòng.

### AUD-06 — P2 — Alert hiển thị nhưng không cập nhật được sau vị trí 500

**Owner:**M2. **Task liên quan:**SCRUM-385, SCRUM-386, SCRUM-402, SCRUM-418.

Nguồn: [src/services/AURA.Analysis.Api/Alerts/AlertService.cs:79](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/services/AURA.Analysis.Api/Alerts/AlertService.cs#L79).

**Sai ở đâu / ảnh hưởng:** List xét đến 2.000 candidates nhưng ChangeState chỉ tìm lại trong 500 candidates mới nhất. Alert từ candidate thứ 501 trở đi có thể nhìn thấy nhưng ACK trả 404.

**Bằng chứng:** Đối chiếu trực tiếp hai giới hạn và nhánh current is null; chưa tạo 501 bản ghi để replay HTTP trong lượt này.

**Hướng sửa và phép kiểm bắt buộc:** Đọc chính xác source/result version của alert được yêu cầu sau kiểm quyền hiện hành; không dùng top-500 làm phép xác thực tồn tại. Thêm regression item 501 và stale review.

### AUD-07 — P2 — Hot config giữ lock và chặn event loop khi smoke

**Owner:**M4. **Task liên quan:**SCRUM-392, SCRUM-406, SCRUM-423.

Nguồn: [src/ai-core/app/services/runtime_registry.py:487](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/ai-core/app/services/runtime_registry.py#L487).

**Sai ở đâu / ảnh hưởng:** Update/rollback chạy smoke đồng bộ trong RLock; async handler gọi trực tiếp. Reader khác chờ lock và event loop không được nhường trong phần smoke.

**Bằng chứng:** Thực thi registry và handler hiện hành với smoke double 250 ms: reader bị chặn; heartbeat gap 250,7 ms. Đây là probe đồng bộ hóa, không phải benchmark inference production.

**Hướng sửa và phép kiểm bắt buộc:** Load/validate/smoke ngoài event loop và ngoài lock đọc; commit atomically sau so sánh expected version lần nữa. Kiểm update đồng thời, rollback thất bại và old snapshot vẫn đọc được.

### AUD-08 — P2 — Monitoring chưa chạy đúng cùng secure profile

**Owner:**M1. **Task liên quan:**SCRUM-338, SCRUM-340, SCRUM-382, SCRUM-398, SCRUM-400.

Nguồn: [infra/monitoring/alertmanager/alertmanager.yml:14](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/infra/monitoring/alertmanager/alertmanager.yml#L14).

**Sai ở đâu / ảnh hưởng:** Webhook http://localhost:5000 trỏ vào chính container Alertmanager; chưa thấy receiver tương ứng. PostgreSQL exporter sslmode=disable xung đột pg_hba_tls.conf từ chối hostnossl.

**Bằng chứng:** Đã đối chiếu Compose/Alertmanager/pg_hba; không gọi đây là lỗi sức khỏe của 13 container đang chạy vì monitoring không nằm trong bộ đó.

**Hướng sửa và phép kiểm bắt buộc:** Cấu hình receiver thật có auth; exporter dùng TLS đúng CA/hostname. Khởi động secure monitoring trong fixture, gây FIRING và ghi nhận receiver đã nhận, không chỉ kiểm YAML.

### AUD-09 — P2 — Demo replay lỗi PowerShell 7 ở nhánh HTTP từ chối

**Owner:**M6. **Task liên quan:**SCRUM-411, SCRUM-432, SCRUM-433.

Nguồn: [scripts/dev/Invoke-W8M603DemoReplay.ps1:70](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/scripts/dev/Invoke-W8M603DemoReplay.ps1#L70).

**Sai ở đâu / ảnh hưởng:** Catch gọi GetResponseStream trên HttpResponseMessage của PowerShell 7. Khi server trả 403 đúng mong đợi, harness chết trước khi xác nhận negative control.

**Bằng chứng:** HttpResponseException/HttpResponseMessage native 403 double, không mạng: method GetResponseStream không tồn tại.

**Hướng sửa và phép kiểm bắt buộc:** Dùng cơ chế đọc status/body phù hợp PS7, hoặc tách rõ nhánh PS5.1. Kiểm 200/401/403/404/503 và lỗi kết nối; không coi mọi exception là denial đạt.

### AUD-10 — P1 — CI hiện tại đỏ vì số migration cố định đã cũ

**Owner:**M1 + M2. **Task liên quan:**SCRUM-48, SCRUM-319, SCRUM-397, SCRUM-416, SCRUM-418, SCRUM-433.

Nguồn: [tests/AURA.DevEnvironment.Checks/Run-Checks.ps1:120](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/tests/AURA.DevEnvironment.Checks/Run-Checks.ps1#L120).

**Sai ở đâu / ảnh hưởng:** Canonical initializer hiện có 54 migration; assertion vẫn yêu cầu 52. Đây là chỗ kiểm phụ thuộc bị bỏ sót sau lần merge hai migration mới.

**Bằng chứng:** Run-Checks.ps1 local FAIL tại đúng assertion; AURA CI 47511586714 cùng SHA FAIL bước Check development configuration scripts. Build riêng và ADR005 acceptance vẫn PASS.

**Hướng sửa và phép kiểm bắt buộc:** Cập nhật assertion theo bộ canonical và kiểm invariant thứ tự/migration bắt buộc; không bỏ hai migration mới để khớp 52. Chạy lại DevEnvironment, fresh/upgrade và CI toàn bộ đúng SHA.

### AUD-11 — P2-QA — Frontend toàn bộ có một test không ổn định

**Owner:**M5 + M6. **Task liên quan:**SCRUM-377, SCRUM-408, SCRUM-410, SCRUM-411.

Nguồn: [src/web/aura-web/src/pages/ClinicPatientPage.test.tsx:352](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/src/web/aura-web/src/pages/ClinicPatientPage.test.tsx#L352).

**Sai ở đâu / ảnh hưởng:** Full suite không tìm thấy ô họ tên sau mở form đăng ký bệnh nhân. Chạy riêng file lại đạt. Chưa đủ bằng chứng kết luận nguyên nhân là race trong component hay môi trường/test isolation.

**Bằng chứng:** Full: 575 pass / 1 fail / 5 skip (581); isolated ClinicPatientPage: 5/5 pass. React CI cùng SHA pass; giữ cả hai kết quả, không xóa lần fail.

**Hướng sửa và phép kiểm bắt buộc:** Tái hiện clinic discovery chậm/đổi quyền và kiểm reset modal. Ổn định theo điều kiện UI thật, tránh tăng timeout mù; chạy lại full suite sau khi có nguyên nhân và regression.

### AUD-12 — P2-GATE — Release inventory chưa bắt buộc registry serving hiện hành

**Owner:**M1 + M4. **Task liên quan:**SCRUM-416, SCRUM-423, SCRUM-427, SCRUM-433.

Nguồn: [scripts/release/release_candidate.py:71](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/scripts/release/release_candidate.py#L71).

**Sai ở đâu / ảnh hưởng:** Verifier generic chỉ yêu cầu danh sách modelArtifacts có bytes/hash; không tự bắt buộc đủ ID/binary/license của registry M4 hiện hành. Chưa thấy sự ràng buộc này được bảo đảm chỉ bằng readiness generic.

**Bằng chứng:** Fixture unit có một artifact tên unit-model cùng evidence giả lập đủ định dạng được releaseReady=true. Không chứng minh model đó load được vào AI hoặc có đường tấn công serving.

**Hướng sửa và phép kiểm bắt buộc:** Compose strict verifier M4 vào release gate đúng profile/registry version; kiểm thiếu license, thiếu binary, profile cũ và digest lệch. Giữ verifier generic nếu còn caller khác, đặt ràng buộc ở policy AURA.

### AUD-13 — P2-DOC — Báo cáo nghiệm thu còn mô tả profile AI lịch sử

**Owner:**M4 + M6. **Task liên quan:**SCRUM-388, SCRUM-405, SCRUM-415, SCRUM-423, SCRUM-424, SCRUM-425, SCRUM-431, SCRUM-433.

Nguồn: [docs/testing/w8_m4_rtm_and_acceptance_verification.md:14](https://github.com/CattyGame/XD-PMHDT/blob/eb9a146811de4e12258a645a554b169dbc3e3209/docs/testing/w8_m4_rtm_and_acceptance_verification.md#L14).

**Sai ở đâu / ảnh hưởng:** Tài liệu còn mô tả Grad-CAM crop224/metric cũ trong khi registry serving hiện hành là ResNet34 A/FOV pad384. Một số RTM/evidence index vẫn gắn candidate cũ.

**Bằng chứng:** Đối chiếu báo cáo với registry hiện hành và strict artifact verification ngày 05/12; không gọi lịch sử receipt đúng ngày cũ là sai.

**Hướng sửa và phép kiểm bắt buộc:** Thêm bản đối soát hiện hành gắn đúng SHA/registry/cohort, đánh dấu rõ tài liệu lịch sử và cập nhật index/RTM. Không thay hash hoặc sửa receipt cũ thành kết quả mới.

## Kết quả kiểm thử và giới hạn của bằng chứng

| Bộ kiểm | Kết quả | Ý nghĩa / giới hạn |
|---|---|---|
| Analysis API | 531 PASS / 0 FAIL / 0 SKIP | Local current audit, actual isolated PostgreSQL |
| Billing API | 34 PASS / 0 FAIL / 0 SKIP | Local current audit, isolated test database |
| Worker | 59 PASS / 0 FAIL / 1 SKIP | Local current audit; optional Azurite protocol test skipped |
| Frontend full | 575 PASS / 1 FAIL / 5 SKIP | Local full Vitest; one clinic registration failure |
| Frontend isolated ClinicPatient | 5 PASS / 0 FAIL / 0 SKIP | Diagnostic rerun, not replacement for failed full suite |
| Python release scripts | 69 PASS / 0 FAIL / 0 SKIP | Unit fixtures, not release acceptance |
| Python development scripts | 48 PASS / 0 FAIL / 0 SKIP | Unit fixtures/doubles, not live credentials mutation |
| AI preflight | 317 PASS / 0 FAIL / 4 SKIP | Earlier05/12 same merged source; optional datasets/artifact skips; reused without rerunning |
| Build solution |0error/28warning | Preflight cùng source ngày05/12; không đồng nghĩa deployment hoàn tất. |
|54migration | Áp dụng trên PostgreSQL fixture mới đạt | Assertion DevEnvironment52 vẫn FAIL; phải sửa kiểm tra phụ thuộc. |
| Contract ADR005 | CI cùng SHA PASS | Hai lần local không chạy được do thiếu jsonschema/openapi_spec_validator; không ghi local PASS. |
| Lint web | CI cùng SHA PASS; local có warning React | Không dùng lint thay kiểm accessibility thủ công. |
| Reproduction |4backend + PS7 + AI concurrency probes xác nhận hành vi nêu trên | DB synthetic/owned, worker external doubles, AI smoke double; không gọi là lâm sàng hoặc load production. |

Không cộng isolated rerun vào số pass full suite hoặc xóa lần fail. Worker skip là optional Azurite protocol do thiếu connection; AI skip là dataset/artifact tùy chọn. Không dùng các test bị skip để ký required integration gate.

**CI hiện hành:** [AURA CI47511586714](https://github.com/CattyGame/XD-PMHDT/actions/runs/47511586714) **FAIL** ở DevEnvironment, còn build/React/Python riêng đạt. [ADR005 PostgreSQL acceptance47511586704](https://github.com/CattyGame/XD-PMHDT/actions/runs/47511586704) PASS. Một pipeline xanh không thay pipeline khác đỏ. Các CI synthetic browser journeys không phải Firebase/full-stack live acceptance.

Bằng chứng mẫu: [backend probes](evidence/backend-probes.json), [AI/release probes](evidence/ai-release-reproductions.json), [PS7 probe](evidence/demo-harness-probe.json). Full logs ở `.review-evidence/project-wide-audit-20261205`; audit.json lưu counters và scope. Một số test preflight cùng source được dùng lại, không tuyên bố đã chạy mới tất cả.

## Khoảng cách với đề tài gốc

Ma trận62yêu cầu ghi từng dòng. Các phần thiếu chức năng đáng chú ý là email self-registration, clinic self-registration web, lịch sử cá nhân web, tự cập nhật đủ hồ sơ y tế, tìm ID/tên toàn danh sách, và vòng feedback/retraining hoàn chỉnh. Có backend hoặc màn clinic tương tự không tự làm những hành trình này hoàn tất.

AI hiện tại cung cấp binary DR, mask A/V/vessel, OD và phép đo nghiên cứu khi đủ điều kiện. Chưa có bằng chứng mô hình nguy cơ tim mạch/đột quỵ/tăng huyết áp được kiểm định như mục tiêu rộng của đề tài. Không tự dựng số đo hoặc đánh giá bác sĩ để lấp khoảng này. Chấp nhận sai số làm hạn chế không đồng nghĩa scientific gate đạt.

Những điều kiện chất lượng còn mở: AI p95<20s đầy đủ workload; UI/dashboard<3s; resolver warm<5ms khi tải (bằng chứng6,5139/5,8304ms đang vượt); uptime99%/soak; scheduler backup daily; người nhận dựng máy sạch. Bộ100ảnh và20reader TEST đã có bằng chứng lịch sử nhưng không chứng minh mọi điều kiện trên. User đã cho hoãn đo lại hiệu năng; ghi KNOWN_LIMITATION, không đổi ngưỡng hoặc ký PASS.

Phần mềm privacy/audit/TLS đã có controls và test, nhưng không phải chứng nhận HIPAA/pháp luật hay giấy phép sử dụng lâm sàng. DICOM/FHIR được hoãn theo V2; wording đề tài “khi phù hợp” không tự buộc hỗ trợ mọi chuẩn.

## Tổng quan theo thành viên và thứ tự xử lý

| Owner | Task: Done / chưa Done | Việc cần làm | Thứ tự |
|---|---|---|---|
| M1 | 27/13 (tổng40) | Sửa CI AUD-10 ngay; secure monitoring AUD-08; bind strict registry; candidate/images/receipts; xác minh scheduler; clean-machine handoff. | Song song M2, sau đó chốt release |
| M2 | 24/10 (tổng34) | Ưu tiên quyền campaign export AUD-01, transient Worker AUD-02, alertNULL AUD-03; tiếp AUD-05/06; bổ sung real-PG regressions. | Đầu tiên cho nhánh nghiệp vụ/quyền |
| M3 | 16/0 (tổng16) | 16task lịch sử S1–4; không có S6–8 mới trong export. M1/M2/M6 đối soát Billing/Notification/SRS kế thừa, không giao việc mới cho owner đã rời phân công. | Đối soát lịch sử theo owner hiện hành |
| M4 | 22/9 (tổng31) | Sửa hot-config AUD-07; đồng bộ current card/registry/report AUD-13; giữ science/clinical limitations; phối hợp strict handoff AUD-12. | Song song, trước final registry lock |
| M5 | 22/9 (tổng31) | Nối cursor worklist AUD-04; điều tra full-suite AUD-11; hoàn thiện hành trình còn thiếu; kiểm origin/deploy và accessibility; slide/video đã có. | Sau chốt API scope, có thể sửa cursor song song |
| M6 | 13/12 (tổng25) | Bổ sung multi-patient/revoke acceptance với M2; sửa PS7 AUD-09; cập nhật62-IDRTM/index; full4role cùng SHA và người nhận khác. | Tham gia từ đầu về quyền, nghiệm thu cuối |

**M2 và M6 phải phối hợp trước:** M2 bảo đảm tập dữ liệu report/patient_scope chính xác; M6 kiểm authority/revoke trên từng patient thực nằm trong report. Kiểm quyền clinic chung hoặc chỉ patient đầu không đủ. Sau đó M5 nối UI theo contract đã chốt. M1 sửa CI song song, không cần đợi toàn nhóm.

## Điều kiện để gọi dự án hoàn thiện trong phạm vi môn học

1. Sửa các P1 và P2 runtime nêu trên, thêm regression đúng nhánh từng lỗi; không chỉ đổi trạng thái Jira.
2. Chốt rõ FR nào sẽ làm đủ, FR nào được giảm phạm vi/hoãn với người có thẩm quyền nghiệm thu đề tài. Quyết định của chủ dự án không tự là xác nhận giảng viên đã chấp thuận mọi sai khác.
3. Build một candidate chung: source SHA/tree,54migration, image digests, official model/config/threshold/license và test receipts phải ràng buộc đúng bản. CI hiện tại phải xanh.
4. Diễn lại bốn vai trò dương/âm, upload→AI→review→report→billing/inbox; Chat/FCM/revoke/regrant; campaign nhiều bệnh nhân; restore/privacy trên candidate đó.
5. Người nhận khác dựng trên máy/VM sạch và chốt bàn giao; đồng thời giữ các hạn chế hiệu năng/khoa học được chấp nhận ở trạng thái thật. Không backdate nghiệm thu trước29/11 khi kiểm ngày05/12.

**Tình trạng local đang chạy:**13container của `aura-resnet34-a` running;4healthcheck healthy,9không khai báo healthcheck (không phải9unhealthy). Source labels có155e933/37de098/678dc860 và infrastructure không có revision. Đây chưa là rollout đồng bộ của `eb9a146`. Mã đã merge develop không làm các container tự cập nhật. [Inventory đã lọc](evidence/runtime-inventory.json).

## Bảo toàn kết quả đã sửa và phần chưa kiểm

Các sửa M2 hold/recovery provenance, M4 artifact/default registry và M6 DB/Redis/privacy restore vừa merge vẫn được ghi nhận; không đánh dấu lỗi cũ đã sửa là còn mở. Audit phát hiện thêm các nhánh khác. [Biên bản sửa ngày05/12](../m2_m4_m6_completion_20261205.md) và [local Chat/FCM R2](../../development/m1_sprint8_local_completion_20261204_r2.md) giữ đúng SHA/phạm vi lịch sử.

Không kiểm lại lâm sàng/529ảnhAPTOS/Iowa hoặc train model trong audit; không có24hsoak, ngàn user đồng thời, camera vendor thật, fresh machine/người nhận độc lập, phép đọc BitLocker quản trị mới hay rollout full-stack hiện hành. Vì vậy không có cơ sở ký toàn dự án100% hoặc release production.

**Kết luận sử dụng:** có thể tiếp tục demo nghiên cứu/môn học với các luồng đã xác minh và mô tả giới hạn rõ. Để bàn giao bản hoàn chỉnh, cần sửa defect và chốt candidate/acceptance ở trên; thiếu sót hiện tại không chỉ do máy local yếu hoặc chỉ do một thành viên.

Artifact audit là đọc/đối chiếu; Jira và mã sản phẩm không bị đổi. Thông tin đăng nhập/recovery key/model bytes/dữ liệu bệnh nhân không nằm trong gói báo cáo.
