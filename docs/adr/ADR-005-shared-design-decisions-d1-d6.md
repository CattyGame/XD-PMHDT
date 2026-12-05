# ADR-005 — Chuẩn thiết kế dùng chung D1–D6 cho AURA

- Dự án: AURA / SP26SE025.
- Ngày: 2026-11-03.
- Trạng thái: **Chốt làm chuẩn triển khai theo yêu cầu của người dùng trong phiên làm việc này.** Đây là quyết định thiết kế, chưa phải chứng nhận code đã tuân thủ, release đã đạt hoặc mọi thành viên đã ký nghiệm thu.
- Điều phối: M1. Owner từng quyết định được ghi bên dưới.
- Áp dụng: khắc phục Sprint4–5 và các tính năng Sprint6–8 sử dụng cùng boundaries.
- Căn cứ: SRS, ADR-004, resource-authorization contract, Billing–Analysis contract và báo cáo review03/11/2026.
- Thay thế: các lựa chọn còn để mở trong mục2/11 của `tasks/plan.md` của workspace lịch sử ngày 03/11 (không phải artifact bàn giao hiện tại). Điều chỉnh ADR-004 ở đường cấp quyền tải PHI để đáp ứng thu hồi quyền; các quyết định private storage/DB roles của ADR-004 vẫn giữ.


## Ghi chú đưa vào version control ngày 30/11/2026

Bản này khôi phục quyết định thiết kế đã có từ tài liệu local cùng tên; SHA-256 bytes gốc: `206fd1636282c81fd1f76cfcf78944cea1ffb9ca7c4c598f8f9390c6064f8adc`. Chỉ bổ sung provenance, ghi rõ thời điểm bối cảnh và bỏ liên kết tuyệt đối tới workspace cá nhân. Nội dung quyết định D1–D6 được giữ nguyên; việc đưa vào Git không tạo thêm chữ ký nghiệm thu.

Các SHA/trạng thái lỗi tại bối cảnh 03/11 là lịch sử, không phải nhận định mới về source hiện tại. Đối chiếu implementation và giới hạn ngày 30/11 tại [SAD](../design/sad_v1.0.md), [checklist SCRUM-417](../testing/w8_m1_architecture_acceptance.md) và [release notes](../releases/m1_sprint8_research_candidate_20261130.md). Không coi mọi quyết định dưới đây đã được chứng nhận chỉ vì tài liệu tồn tại.

## Bối cảnh và phạm vi thiếu tại ngày 03/11/2026

**Dự án không thiếu toàn bộ D1–D6.** PostgreSQL, private blobs, service JWT, reservation, immutable AI/review và resource resolver đã có nền tảng. Thiếu là chuẩn liên service đầy đủ, một số lựa chọn còn mâu thuẫn và enforcement/test chưa thống nhất. Ví dụ: contract đã cấm release chỉ do timeout nhưng implementation stale-release chưa tuân thủ; Profile có resolver nhưng Campaign lại tin tenant GUID client gửi.

Tài liệu này chọn một hướng cho nhóm thực hiện, không hợp thức hóa lỗi hoặc xóa AC/SRS. Khi code/contract cũ trái quyết định này, owner phải cập nhật contract có version và regression trước khi chuyển client; không âm thầm thay wire API hay sửa migrations đã áp dụng. Tuyên bố tiến độ trong README không được coi cao hơn contract và evidence.

## D1 — Baseline tích hợp tái lập được

**Áp dụng hiện hành ngày02/12/2026:** baseline tích hợp `5ce676a`, M1 Sprint8 trên `fix/m1-sprint8-completion`. Các SHA review03/11 bên dưới là nguồn gốc quyết định, không là release candidate hiện tại. [SRS v0.2](../requirements/srs_v0.2.md), [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md) và [release notes hiện hành](../releases/m1_sprint8_research_candidate_20261202.md) xác định scope; candidate manifest khóa identity build, 50 migrations và evidence thực tế.

**Owner: M1; phối hợp tất cả thành viên.**

### Quyết định

1. Nhánh đích tích hợp là `develop`. Mốc tham chiếu review được pin là `6e00e3e2c75a94a2fcde59a838984824ca04b4de`; đây **không phải release được nghiệm thu**. Nếu develop đã có commit mới, lấy candidate mới theo quy trình dưới đây, giữ trace về mốc review và không reset mất fix mới.
2. Công việc M1 trên `fd16175a0bb8213eae21a14f90567feec6106d27` và M4 PR74/head `9f43de56bdd53060a546cc9c0c75b7e624aae9ba` là nguồn thay đổi cần đối chiếu/review, không tự coi tất cả đã merge. Không bỏ công việc M1 chỉ vì chưa có trên develop; không merge/cherry-pick cả PR để chữa riêng lỗi compile.
3. Mỗi candidate có một manifest trong `docs/releases/`, tên gắn commit/run, chứa: full Git SHA, image digest từng component, migrations/checksums/order, OpenAPI/event/job versions, model/threshold/config hashes, dependency lock/runtime, TEST/LIVE mode và evidence run IDs. Manifest không chứa secret values. Đây là artifact sẽ tạo khi đóng candidate, chưa có nghĩa artifact đã tồn tại.
4. Clean build, migrations trên DB mới và upgrade fixture, focused tests và integration bắt buộc phải chạy đúng candidate. Build fail hoặc required integration skipped thì candidate chưa đủ điều kiện phát hành.
5. Mỗi PR sửa một invariant/lát cắt có regression; thay schema theo migration mới, giữ audit/history. Owner review phần cross-service trước merge. Có thể tạo PR lớn hơn khi thực sự cùng một lát cắt, nhưng không gom42task chỉ để có một lượt merge.

### Lý do và nghiệm thu

Không thể ký nghiệm thu bằng cách ghép kết quả tests từ nhiều branch/config khác nhau. D1 đạt ở mức vận hành khi người khác dựng được đúng candidate từ manifest và tái lập required checks; không tự bịa SHA/digest của một release chưa build.

## D2 — Identity, clinic context, role và resource authorization

**Owner: M6; M1/M2/M5 tích hợp.**

### Quyết định danh tính

- Request người dùng: xác minh Firebase ID token đúng issuer/audience/expiry, resolve Firebase subject→account authoritative và kiểm account ACTIVE. Không dùng patientId làm accountId.
- Request nội bộ: service JWT đúng issuer/audience/identity/scopes trong registry; service identity không thay thế danh tính/requester delegation cho hành động người dùng.
- Headers `X-Actor-ID`, `X-Account-ID`, `X-Clinic-ID` hoặc `X-Clinic-Context-Id` do client gửi không cấp quyền. Clinic selector có thể nhận từ client nhưng phải được resolve/authorize trên server. Gateway loại header identity giả; service không có đường bypass khi gọi trực tiếp trong topology hỗ trợ.
- `clinicId` khác `tenantId`: Profile ánh xạ authoritative. Không so hoặc dùng lẫn chỉ vì đều là UUID. Query Campaign GUID không phải tenant credential.

### Role canonical

| Namespace | Giá trị canonical | Ý nghĩa |
|---|---|---|
| Global/Identity | `PATIENT`, `DOCTOR`, `SYSTEM_ADMIN` | Quyền/capability cấp tài khoản, do Identity quản lý |
| Clinic membership | `CLINIC_ADMIN`, `DOCTOR`, `STAFF` | Vai trò có phạm vi đúng một clinic, do Profile quản lý |

`SuperAdmin` chỉ là tên hiển thị cho `SYSTEM_ADMIN`, không tạo role wire mới. `ClinicManager`, `ClinicDoctor`, `ClinicStaff` nếu còn phải được normalize tại adapter tương thích; contract mới trả canonical values. `DOCTOR` xuất hiện ở hai namespace nhưng không được hiểu là cùng một grant.

Để review chuyên môn trong clinic cần đồng thời: global DOCTOR đã được xác nhận, clinic ACTIVE, membership DOCTOR ACTIVE và assignment ACTIVE đúng patient/analysis. Mời vào clinic không tự nâng global role; người mới PATIENT phải qua bước phê duyệt capability Doctor do SYSTEM_ADMIN quản lý trước khi review. UI phải thể hiện trạng thái chờ, không cấp quyền ngầm. Một người kiêm admin và bác sĩ chỉ review khi có đủ doctor capability/membership/assignment, không nhờ quyền admin.

### Ma trận mặc định

| Actor/context | Quyền được cấp |
|---|---|
| Patient cá nhân | Tạo/xem ảnh, kết quả và wallet của chính mình; không tự Doctor review |
| CLINIC_ADMIN ACTIVE | Quản lý clinic members, registry, campaigns và clinic billing; xem dữ liệu clinic theo nhiệm vụ quản trị được audit; không tự có quyền ký review |
| Doctor clinic | Tạo ca theo quyền clinic; chỉ đọc PHI/kết quả và review trong assignment có hiệu lực; assignment theo ca không mở toàn lịch sử patient |
| STAFF ACTIVE | Đăng ký/cập nhật thông tin hành chính và upload theo nhiệm vụ; không đọc medical_history, private result/ảnh/report hay ký review chỉ nhờ role STAFF |
| SYSTEM_ADMIN | Quản trị tài khoản/clinic/cấu hình; không mặc định đọc mọi PHI. Truy cập dữ liệu y tế cần grant/policy được audit riêng, không wildcard bypass |

List/count/search/export/download áp dụng cùng policy như direct GET; filter/pagination trên phạm vi được phép. Không trả toàn registry rồi giấu ở frontend. Campaign operation kiểm cả membership/role/resource ownership.

### Lifecycle và lỗi

- Clinic invite chọn **explicit acceptance** bởi account có verified email khớp lời mời; invitation token một lần, lưu hash, hết hạn sau72giờ, revoke được. Existing auto-activate theo email phải chuyển theo migration/compatibility có audit, không tự revoke memberships lịch sử hợp lệ.
- Membership/assignment revoke chặn **request mới sau khi transaction revoke commit**, kể cả token cũ. Authorization nhạy cảm không dùng positive cache có thể stale; khi resolver lỗi/timeout thì fail closed, trả503 phù hợp dependency thay vì giả định được phép. Không thể thu hồi bytes người dùng đã tải trước đó.
- Clinic SUSPENDED: cấm upload/create/review/campaign mutation/mua gói mới; read lịch sử chỉ còn cho actor có quyền read trước đó và assignment/membership còn hợp lệ. Không có quy tắc “suspended thì bất kỳ ai cũng được đọc”. Callback hợp lệ cho giao dịch đã tạo và reconciliation vẫn được xử lý server-side, không tạo grant mới.
- Missing/invalid authentication→401; thiếu quyền operation/context đã biết→403; resource lookup ngoài phạm vi→404 để không tiết lộ tồn tại; version/state conflict→409. Internal resolver có thể trả200/allowed=false theo contract, consumer phải chuyển thành deny, không hiểu200 là được phép.
- Browser đọc PHI ảnh/report qua authenticated endpoint/proxy kiểm quyền hiện hành; server có thể dùng SAS nội bộ. Không cấp SAS trực tiếp có hiệu lực sau revoke rồi tuyên bố thu hồi tức thời. Đây là thay đổi đường tải so với ADR-004; hợp đồng signed-URL15phút cũ phải được cập nhật rõ. Tác vụ export có thể sống15phút nhưng tải bytes vẫn phải authenticate/authorize.

### Nghiệm thu

Positive control hợp lệ trước negative; cross-tenant, same-tenant wrong assignment, forged header, case-only assignment, revoke với token cũ, suspended và direct-service boundary đều phải test qua HTTP/DB thật. Test dựng DTO không đủ.

## D3 — Persistence, trạng thái, lease và sự kiện canonical

**Owner: M2; M1/M4/M6 phối hợp boundaries.**

### Quyết định

1. PostgreSQL là nguồn sự thật của **trạng thái nghiệp vụ, quyền, ledger, idempotency và outbox** trong domain sở hữu. Ảnh/mask/PDF bytes vẫn lưu private Azure Blob/Azurite theo ADR-004; DB lưu metadata/hash/reference. Không đưa toàn bộ binary vào DB chỉ vì cụm từ source of truth.
2. Identity/Profile/Analysis/Billing/Notification sở hữu schema riêng; không query/write/FK xuyên schema service làm đường mặc định. Worker thuộc pipeline Analysis dùng persistence contract do M2 quản lý, không tự tạo bảng jobs/analyses/outbox legacy khác migration canonical.
3. Redis chỉ cache có thể xóa/rebuild từ durable state. Redis down không làm mất result, settlement hoặc batch-completed nghĩa vụ. Quorum broker/durable queue hỗ trợ vận chuyển nhưng không thay transaction nghiệp vụ DB.
4. Giữ hai chiều trạng thái riêng. Processing enum theo migration canonical: `PENDING, QUEUED, PROCESSING, COMPLETED, FAILED, RETRY_READY, LOW_QUALITY, REJECTED, DUPLICATE`. Review enum: `NOT_REQUIRED, PENDING, IN_REVIEW, REVIEWED, CORRECTION_REQUIRED`. Không ghi `REVIEWED` vào processing_status.
5. Public batch dùng `PARTIAL_FAILED`, không thêm alias `PARTIAL_COMPLETED` như trạng thái chuẩn mới. Tên counters theo OpenAPI canonical đã version; không tạo tên/schema song song chỉ vì Jira cũ dùng total_items. Cần cập nhật contract nếu upload lifecycle mới chưa được biểu diễn.
6. Mọi item terminal effect chỉ được áp dụng một lần theo operation identity; derived counts/event dựa DB. Result+job terminal+counter effect+outbox được commit trong transaction phù hợp; batch completion có unique operation/event identity, không phụ thuộc Redis báo ảnh cuối.
7. Worker atomic claim bằng owner/expiry/generation; renew/terminal writes kiểm fencing token. Worker cũ sau takeover không ghi đè result/outbox. ACK sau durable commit; crash trước/sau commit không lặp ledger effect.
8. Events versioned có eventId, đúng tenant/resource IDs, generation/attempt khi cần, correlation và recipient/requester đúng loại. Idempotent consumer có durable inbox/processed-operation. At-least-once delivery, không hứa network exactly-once.
9. Không thay wire event hoặc tự thêm scope để nối tạm. Owner cập nhật schema/version và producer-consumer tests trước rollout; expired token/missing scopes không được bypass.

### Nghiệm thu

Redis flush/down đúng item cuối vẫn có terminal event;2Worker cùng tranh job chỉ một terminal effect; stale worker bị fence; replay/out-of-order events không làm sai counts/ledger; API đọc đúng result/annotation Worker ghi.

## D4 — Credit, settlement và reconciliation

**Owner: M1; M2 cung cấp authoritative outcome.**

### State machine được chốt

```text
Chưa nhận xử lý
       |
       | validation + authorization + reserve thành công
       v
    RESERVED
       |\
       | \ terminal thất bại / low quality không có valid result
       |  v
       | RELEASED
       |
       | terminal COMPLETED + valid result
       v
    CAPTURED ---- nghĩa vụ hoàn tiền riêng, được cấp phép ----> refund record

Timeout / retryable / outcome UNKNOWN:
giữ nghĩa vụ hiện tại + reconciliation; không tự release/capture theo tuổi.
```

**Không phải Reserve→Capture→Release.** CAPTURED và RELEASED là hai terminal states loại trừ của reservation. Sau capture, hoàn tiền là refund/ledger operation riêng, reservation vẫn giữ lịch sử đã capture.

### Quy tắc cụ thể

1. Một ảnh FUNDUS mới hợp lệ và được nhận xử lý tính1credit nguyên. DUPLICATE reuse canonical result không tạo reservation/job mới cho cùng nghĩa vụ. TEST/mock tuyệt đối không capture LIVE.
2. Reserve trước durable acceptance cho xử lý; HTTP upload staged chưa có nghĩa AI accepted. Insufficient credit không được enqueue ảnh đó. Reserve thành công nhưng acceptance không rõ phải reconcile bằng IDs, không tự tạo key mới.
3. Capture khi Analysis xác nhận COMPLETED và valid result; warning có valid result vẫn là capture. Terminal failure/LOW_QUALITY không có valid result mới release. Retryable failure còn RESERVED.
4. Reconciliation bắt đầu sau15phút không có tiến triển hoặc ngay khi phát hiện unknown commit.15phút là lịch kiểm, không hạn auto-refund. Backoff/cap/alert cho pending lâu; chỉ terminal evidence mới quyết định settlement. Worker không có Billing capture scope trực tiếp; Billing-owned consumer/domain settlement xử lý qua event/contract đúng quyền.
5. **Chọn full-refund một lần trên mỗi captured reservation cho release hiện tại. Không triển khai partial monetary refund trong một reservation.** “Batch partial refund” nghĩa chọn một số ảnh trong batch để full-refund/release từng ảnh, không chia nhỏ credit một ảnh.
6. Full-refund cần operation authoritative theo capture/reservation; actor được phép, amount đúng captured units, lý do/audit và evidence. Refund thủ công chỉ SYSTEM_ADMIN qua API audited; refund tự động chỉ trusted reconciliation policy với evidence đã định nghĩa. Client reason/key không tự tạo nghĩa vụ.
7. DB enforce tối đa một successful full-refund theo capture; transaction lock capture/reservation+wallet theo thứ tự ổn định, ghi refund record/ledger/balance cùng nhau. Không cấm mọi ADJUSTMENT hợp lệ khác bằng một index quá rộng.
8. Idempotency key có fingerprint actor/tenant/resource/type/units. Cùng key cùng payload trả kết quả cũ; cùng key khác payload409; key khác cùng nghĩa vụ không thêm credit effect. Replay/đảo event/timeout sau commit đều giữ invariant.
9. Historical ledger không DELETE/rewrite. Khoản nghi sai được quarantine/đối soát và correction entry có SYSTEM_ADMIN phê duyệt, audit rõ; không tự thu hồi tiền lịch sử chỉ từ script sửa code.
10. Callback payment chỉ SUCCESS chữ ký/order/amount/currency hợp lệ mới top-up. FAILED/PENDING/unknown không top-up. Callback đảo thứ tự không làm hạ order đã settle; provider truth được lưu và đối soát.

### Nghiệm thu

FAILED không tăng ví; SUCCESS replay một top-up; refund keyA/keyB/concurrent một effect; job>30phút còn chạy không release;100ảnh95success5terminalfail→95capture5release nếu tất cả100đã accepted/reserved; available/held/captured/refunded đối chiếu đúng ledger.5file bị reject trước acceptance không thuộc ví dụ100reservation này.

## D5 — Batch admission, upload và resume

**Owner: M2 contract/backend; M5 client; M1 limits/storage; M6 patient policy.**

### Quyết định

1. Clinic batch hỗ trợ nhiều patient trong **cùng một clinic/tenant**; personal batch chỉ patient của account. Mỗi item có patientId, modality, eyeSide, itemId và checksum; server kiểm quyền từng patient. Không dùng một patientId cấp request để gán ngầm toàn bộ campaign.
2. Tối đa100ảnh/batch, mỗi ảnh≤10MiB và pixel/decode limits hiện hành. Client mặc định4request upload đồng thời, tối đa6 khi cấu hình cho phép. Mỗi request gửi **một ảnh**, có giới hạn body khoảng12MiB gồm overhead, luôn dưới Gateway100MB. Không cần byte-chunk một file10MiB chỉ để có tên chunked upload; byte-chunk có thể bổ sung sau bằng contract riêng.
3. Giao thức logic bắt buộc: create batch→declare/validate items→upload từng item→finalize→GET inventory/progress. M2 công bố endpoints và schemas có version trước khi M5 code; tên endpoint mới phải nằm trong OpenAPI, không tự đoán route rồi nối client.
4. Mỗi batch/item có server ID và idempotency/fingerprint ổn định theo tenant+batch+item+bytes+metadata. Retry cùng item không tạo batch mới; cùng key khác bytes/metadata409. Client không tự sửa eyeSide sau acceptance mà vẫn reuse key như cùng request.
5. Chọn **partial admission theo item**. File malformed/unauthorized/oversized bị rejected trước processing, không reserve/charge. Valid upload ban đầu ở staging; finalize kiểm lại auth/metadata, reserve từng item và journal+enqueue durable item được nhận. Insufficient credit/rejected item có lỗi riêng, không lén charge rồi bỏ job. Kết quả finalize trả accepted/rejected rõ và idempotent.
6. Reserve là external boundary: khi timeout/DB commit không rõ, reconciler hoàn tất acceptance hoặc xác nhận abort rồi release. Không giả định transaction DB Analysis bao trùm Billing/blob. Không tự release chỉ vì client bỏ trang.
7. Phân biệt upload progress và analysis progress. Upload100/100 không phải analysis completed. Denominator xử lý là accepted items, đồng thời trả total declared/admission rejected riêng để người dùng không nhầm95/100 với100/100.
8. Resume dựa server inventory; sau F5 nếu thiếu File bytes, người dùng chọn lại file và verify checksum. Không hứa khôi phục bytes từ URL hoặc lưu PHI plaintext trong LocalStorage. Draft/staged items hết hạn sau24giờ nếu chưa accepted; server cleanup có audit và phải reconcile mọi reservation liên quan trước xóa.
9. Mỗi accepted item tuân D3/D4. Một batch chứa100ảnh không được tách thành100batch độc lập để né giới hạn.
10.202 là đã durable accept phần xử lý được trả trong response, không là đo hoàn tất upload1GB/AI. SLA admission đo sau khi server có đủ bytes/metadata tới durable acceptance; upload wall time và processing end-to-end đo riêng. Giữ số target trong AC đã được chuẩn hóa, không claim<1,5s nếu chưa đo đúng boundary.

### Nghiệm thu

100ảnh×2MiB không tạo body>100MB;4uploads concurrent không vượt cap; mất mạng sau accept dùng key cũ/status lookup; một file hỏng không hủy95file hợp lệ theo policy mới; multi-patient không vượt tenant/assignment; F5 không nhân charge. Backend/API/client tests phải dùng cùng protocol.

## D6 — Report snapshot, AI transparency và phép đo

**Owner: M2 report; M4 AI; M5 UI; M6 quyền; M1 artifact/runtime.**

### Report được chốt

1. Một report snapshot bind analysis/image ID, resultId/resultVersion, model artifact/version, preprocessing/config/threshold version, reviewId/reviewVersion nếu có và hash/reference assets đúng phiên bản. Rendered report có reportId và snapshot digest; regenerate snapshot mới không thay report lịch sử ngầm.
2. Doctor review luôn trỏ đúng AI result được review. Nếu có AIv2 nhưng chỉ reviewv1: reportv1 dùng reviewv1; reportv2 ghi chưa review. Không ghép latest independently, không chuyển note sang v2 tự động.
3. In riêng AI risk và Doctor corrected risk/decision/reason/time; correction không bị hiểu là chưa review chỉ vì IsApproved=false. Missing/ABSTAIN→Not available kèm reason, không điền0/LOW_RISK cho đẹp.
4. PDF/CSV/ZIP đều theo snapshot và cùng policy D2. ZIP nằm trong scope batch export: job async, manifest từng report/version, TTL24giờ cho artifact; download vẫn kiểm quyền tại thời điểm tải, không public archive chứa PHI. Đây là phần cần M2 bổ sung API, không chỉ nút frontend.

### AI được chốt

**Serving ngày02/12/2026:** ResNet34 APTOS A/FOV384 + RRWNet RITE + LU-Net v2; AI API1.4.0, lịch sử1.3 đọc tương thích. HRF224/mock không còn đường suy luận; LogisticRegression/heuristic và các review cũ bên dưới chỉ là lịch sử. Gradient attribution384 là giải thích nghiên cứu, không phải mask chuyên gia. Giữ `SCRUM-373=OPEN`, OCT DEFERRED, `risk_available=false` và AVR `null+reason`. Không promote RRWNet V4/SSL qua task đóng gói. Xem [model A-only](../ai/resnet34_a_only.md).

1. **Không tự cắt AC CNN/Grad-CAM hiện hành của SCRUM-372.** Baseline LogisticRegression/heuristic hiện có tiếp tục được ghi đúng tên và dùng cho nghiên cứu/so sánh, nhưng không thay acceptance CNN/Grad-CAM. M4 triển khai đường CNN+Grad-CAM đúng AC, hoặc muốn đổi phạm vi phải có ADR superseding được người dùng chấp nhận; agent không được tự sửa nhãn để đóng task.
2. Grad-CAM phải là attribution dựa model/target gradient thực; heuristic morphology/color heatmap phải ghi HEURISTIC_RETINAL_SALIENCY. Không dùng alias tên hàm để đổi bản chất thuật toán. Kiểm sanity theo model/target.
3. AVR chọn protocol CRAE/CRVE từ sáu arterioles và sáu venules lớn nhất đủ điều kiện trong vùng đo theo phương pháp tham chiếu. Tách mạch độc lập, loại crossings/bifurcations không hợp lệ, đo caliber đúng scale; không dùng sáu percentile của toàn pixel mask như sáu vessel.
4. Không đủ mạch/OD/classification/quality thì unavailable/ABSTAIN; không clamp ratio hoặc phát risk thay thế. Inference chỉ từ ảnh, không dùng GT masks. Golden vectors và case nhiều/ít mạch phải kiểm riêng selection và formula.
5. Numerical reference AVR độc lập có expert case mapping; số do cùng algorithm chạy trên GT masks là surrogate, không phải ground truth AVR. Dataset có provenance/license/hash/split; case chưa xác minh không nhập vào cohort được gọi expert benchmark. Không suy99ca đều chính thức từ tên archive.
6. Patient-level split trước augmentation; training/normalization/hyperparameter chỉ dùng train/validation; test khóa trước đánh giá. Giữ ngưỡng AUC≥0,88 của task372 trong đúng protocol/cohort, không gọi cohort6ảnh là xác nhận tổng quát.
7. Mọi pipeline có input quality gate trước risk; ảnh đen/mờ/sai modality không được trả confident LOW_RISK. Total latency gồm toàn công đoạn bắt buộc, peakRAM đo native/container đúng cách; ghi warm/cold/hardware/threads/sample size và coverage/abstention.
8. **Không tự đặt ngưỡng clinical AVR/Dice để tuyên bố an toàn.** Numeric quality thresholds còn thiếu trong SRS phải được M4 cùng reviewer chuyên môn lập thành protocol trước mở test set; khi chưa có reference/protocol/đạt ngưỡng thì output chỉ research/unavailable, không release clinical-risk claim. Đây là điều kiện bằng chứng còn phải hoàn thành, không là lựa chọn kiến trúc để agent tự đoán.
9. Release phase hiện tại ưu tiên FUNDUS nhưng không xóa FR2/OCT. OCT unsupported trả lỗi rõ; hoàn thiện toàn SRS vẫn bị chặn ở yêu cầu OCT cho tới khi triển khai hoặc có scope change được chấp nhận riêng. Nghiên cứu feasibility không được đánh dấu OCT inference hoàn tất.

Nguồn protocol: [Heitmar/Kalitzeos2015](https://link.springer.com/article/10.1186/s12886-015-0174-0), [University of Iowa INSPIRE](https://eye.medicine.uiowa.edu/inspire-datasets), đã được dẫn trong review. Tài liệu này không chứng nhận chất lượng lâm sàng của code hiện tại.

### Nghiệm thu

AIv1/reviewv1 và AIv2 không review không bị ghép; PDF thể hiện correctedHIGH khác AILOW; expired/revoked access chặn tải mới; synthetic một artery+một vein không được coi đủ protocol sáu mạch; reference độc lập; timer bao topology; container peak có evidence; algorithm name khớp implementation.

## Các lựa chọn bị loại và hệ quả

| Lựa chọn bị loại | Vì sao | Hệ quả của quyết định đã chọn |
|---|---|---|
| Một bộ tests xanh bất kỳ làm release baseline | Trộn branch/runtime không tái lập | M1 phải đóng manifest và rerun đúng candidate |
| Clinic GUID/header là quyền | IDOR/spoofing, clinicId khác tenantId | M6 resolver/capabilities và negative HTTP tests bắt buộc |
| Redis quyết định completion/credit | Cache outage mất nghĩa vụ | M2 durable outbox/state và dedup |
| Timeout→Release, Capture→Release | Chưa biết outcome; làm sai ledger | M1 reconciliation+refund record riêng |
| Multipart100ảnh | Vượt100MB và không retry từng item | M2 protocol mới, M5 queue/resume, cần update contract |
| Latest AI+latest review, heuristic gọi Grad-CAM | Sai provenance/AC và claim khoa học | M2 snapshot, M4 đúng phương pháp hoặc scope change explicit |

Những thay đổi trên có chi phí migration/compatibility/API/UI/tests; không phải chỉnh một dòng config. Đặc biệt multi-patient partial admission, explicit invite, PHI proxy, ZIP và CNN attribution là yêu cầu triển khai/đối chiếu contract, không được báo đã có chỉ vì ADR đã chốt.

## Handoff bắt buộc và thứ tự

| Owner | Bàn giao | Người dùng |
|---|---|---|
| M1 | Candidate manifest, financial state/refund contract, environment/metrics/recovery evidence | Cả nhóm; M2 terminal settlement |
| M6 | Identity+clinic+assignment policy/DTO, invite/Doctor capability flow và auth fixtures | M1 Billing; M2 Analysis/Campaign; M5 UI |
| M2 | Canonical Worker/job/event, batch item/finalize/progress APIs, report/ZIP snapshots | M1 pipeline/finance; M4 AI; M5 clients; M6 Campaign |
| M4 | Runtime model/contract/config hashes, quality/ABSTAIN, methods/protocol/reference | M2 persistence/report; M5 display; M1 benchmark/runtime |
| M5 | Authenticated clinic/payment/doctor/batch journey, queue/resume/browser evidence | Cả nhóm nghiệm thu E2E |

Thứ tự: baseline/preflight→identity và tài chính regressions→Worker/contract→một ảnh thật→batch/UI→scale/outage/recovery→RC. Mỗi nhóm có thể làm phần độc lập song song, nhưng chỉ tích hợp khi contract producer/consumer tương thích.

## Định nghĩa hoàn tất D1–D6

- **Đã chốt thiết kế:** tài liệu này chọn rõ phương án để nhóm lập PR.
- **Đã triển khai:** code/migrations/contracts theo phương án, có regression.
- **Đã nghiệm thu:** evidence đúng candidate và AC; positive control, negative control và failure recovery đạt; phần chưa có dữ liệu/môi trường ghi BLOCKED.

Không đồng nhất ba trạng thái này. Không cần chờ cả42task xong mới sửa một lỗi chắc chắn, nhưng không được đóng task phụ thuộc khi contract hoặc evidence còn thiếu.

Thay đổi quyết định sau này phải thêm ADR mới nêu supersedes phần nào, lý do, migration/compatibility và tests; giữ hồ sơ cũ. Nếu quyết định cắt SRS/đổi AC chuyên môn thì phải được người dùng/người có quyền chấp nhận, không để agent tự phê duyệt.
