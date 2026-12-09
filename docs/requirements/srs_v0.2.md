# AURA — SRS v0.2, baseline môn học trước Sprint 6

> Đối chiếu hiện hành09/12: [62 yêu cầu và bằng chứng](current_status_20261209.md). Các trạng thái PLANNED/PARTIAL theo baseline16/11 bên dưới là lịch sử, không phải verdict của develop hiện tại. Yêu cầu không bị tự xóa để tạo PASS.

Ngày 16/11/2026. Chủ dự án yêu cầu chốt sáu vấn đề chuẩn bị Sprint 6 và hạn hoàn tất trước 29/11. Bản này thay snapshot triển khai cũ; giữ nguyên62 ID yêu cầu gốc để truy vết. Không phải chứng nhận mọi yêu cầu đã đạt.

## Quyết định chung bắt buộc

- Baseline source: `develop@c299af38cc3289c7934960542a8a303e032199db`, tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`. Đã có M1/M2/M4/M5/M6; PR100 và PR101 đã merge. Không lấy checkout D: đang có nhiều chỉnh sửa làm baseline sạch. Ghi chú cập nhật hậu kiểm (`develop@ecb8606` + `feature/W7-M6-05-rtm-verification`): AI ResNet34 sử dụng profile `A384` hiện hành (`HRF224` chỉ còn trong bằng chứng lịch sử trước rollout M4) và NFR-9 áp dụng sửa đổi `XTS-AES 128` tối thiểu (`nfr9_xts128_amendment_20261130.md`).
- Bản bàn giao môn học: FUNDUS JPEG/PNG, phân tích nghiên cứu V2, doctor review, clinic/campaign/batch, report, Sandbox credit, notification; hoàn thiện Admin/Analytics/Alert/Chat theo backlog này. Mục tiêu là phần mềm có luồng đúng, không phải chứng nhận y khoa.
- Giữ FR2 gốc để truy vết; phần OCT inference **DEFERRED** trong bản này, input OCT phải bị từ chối rõ. DICOM/FHIR, thanh toán production, grading ICDR nhiều mức, clinical calibration và tối ưu ONNX/FP16/INT8 bắt buộc cũng ngoài release bắt buộc. Không tự ghi các phần này PASS.
- AI: binary DR không tự thành ICDR; Frangi/ResNet/Grad-CAM/AVR ghi đúng phương pháp và geometry. AVR/CRAE/CRVE không khả dụng phải `null` cùng reason; không đổi thành 0, LOW hoặc pending vô hạn. Không dùng GT/reference trong predict, không sinh duyệt bác sĩ giả. Gate Iowa/SCRUM-373 đã đạt PASS_RESEARCH_WITH_LIMITATIONS trên35/40 theo chấp nhận07/12; không phải clinical validation.
- Identity global roles: PATIENT/DOCTOR/SYSTEM_ADMIN. Clinic roles: CLINIC_ADMIN/DOCTOR/STAFF. Header/clinic selector không cấp quyền. SYSTEM_ADMIN không wildcard PHI; doctor phải có assignment hiện hành. Revoke chặn lần đọc/gửi/push mới sau commit, kể cả socket đã mở; lỗi authority phải fail closed.
- PostgreSQL là nguồn sự thật; Redis xóa và dựng lại được. Persist/outbox trước ACK/broadcast, bounded retry, dedup và payload binding. Timeout/UNKNOWN đưa vào reconciliation, không tự release; capture/release/refund theo outcome có authority, không double credit.
- Push dùng nội dung chung; cấm patient_name, chẩn đoán, ảnh hoặc nội dung chat. Chi tiết lấy lại qua API có xác thực. Ảnh/report tải bằng endpoint kiểm quyền hiện hành; TTL không thay authorization.
- Audit có owner, append-only và ingestion qua event/API có scope; không service nào ghi DB service khác. Nghiên cứu/export/privacy phải có policy, scope, retention và test cụ thể; không tự tuyên bố HIPAA/GDPR compliant.
- Mọi kết quả/report gắn analysis/result/model/config/review version; ảnh gốc và mask đo giữ native geometry/hash. Chỉ derivative hiển thị được tối ưu lossy khi có mapping rõ.
- Trạng thái RTM: VERIFIED/PARTIAL/PLANNED/FAIL/NOT_TESTED/DEFERRED. Test ID mới trong kế hoạch là test phải viết, không phải bằng chứng đã chạy. Không ép 100% PASS hoặc đóng Jira theo số lượng test.
- Branch công việc mới dùng `fix/` theo yêu cầu chủ dự án; PR nhỏ theo lát cắt/invariant. Tài liệu sinh ra và bộ kickoff này giữ local/ZIP; không đẩy Markdown, dataset, model, annotation lâm sàng hoặc credential lên GitHub khi chưa có chỉ đạo mới.

## Lịch cố định để hoàn tất trước 29/11/2026

| Sprint | Thời gian Asia/Saigon | Mục tiêu / cổng ra |
|---|---|---|
| 6 | 16–20/11; freeze 20/11 18:00 | Hoàn thiện các tính năng trong scope, contract và smoke trên một SHA |
| 7 | 21–25/11; gate 25/11 18:00 | Hồi quy, quyền, NFR, phục hồi, RTM và đóng defect |
| 8 | 26–28/11; RC 28/11 12:00; bàn giao 18:00 | Release manifest, fresh machine/rollback, báo cáo và dry-run |

Hạn cứng: trước 29/11 00:00 UTC+7. Giữ sáu giờ cuối 28/11 làm buffer, không dùng để thêm tính năng. Ước lượng 241 giờ công là dự toán điều phối từ agent, không phải capacity đã được từng thành viên cam kết. M6 QA điều phối việc kiểm tra; owner mỗi service tự thực hiện regression thuộc phần mình.

## Yêu cầu chức năng và phạm vi release

| ID | Yêu cầu gốc | Phạm vi/hiện trạng bản môn học |
|---|---|---|
| FR-1 | Cho phép đăng ký và đăng nhập bằng email, Google hoặc phương thức social authentication được lựa chọn. | PARTIAL: Google login/session đã có evidence M6; kiểm đầy đủ email/expiry ở bản cuối. |
| FR-2 | Cho phép gửi một hoặc nhiều ảnh võng mạc Fundus/OCT để phân tích theo modality được hỗ trợ. | PARTIAL: Fundus/batch đã tích hợp; OCT inference DEFERRED, input không hỗ trợ bị từ chối. |
| FR-3 | Cho phép xem kết quả AI và mức nguy cơ khi có kết quả hợp lệ; phân biệt kết quả AI với đánh giá của bác sĩ. | PARTIAL về toàn yêu cầu: có DR A, số đo mạch, systemic V1 và gợi ý CAD V2; công bố lý do chưa có mức nguy cơ theo từng nhánh. Các model chính chưa kiểm định mức nguy cơ lâm sàng; không chuyển tín hiệu/điểm nguồn/dữ liệu cũ thành mức thấp–trung bình–cao. Xem contracts/clinical-decision-support-v1.md, mục FR-3. |
| FR-4 | Cho phép xem ảnh chú thích thể hiện khu vực mạch cần xem xét và các yếu tố giải thích được hỗ trợ. | PARTIAL: Protected annotation/layers đã có; hoàn thiện Doctor UI/version mapping. |
| FR-5 | Cung cấp khuyến nghị hoặc cảnh báo sức khỏe theo chính sách nội dung và kết quả hợp lệ. | IMPLEMENTED trong phạm vi gợi ý nghiên cứu: API/web/PDF dùng quy tắc theo kết quả; đã nghiệm thu Docker 08/12/2026. Không phải khuyến nghị điều trị hoặc chứng nhận nguy cơ lâm sàng. |
| FR-6 | Cho phép xem lịch sử phân tích cá nhân và các báo cáo trước đó được phép truy cập. | PARTIAL: Có lookup/history nền; xác nhận mọi vai trò và pagination cuối. |
| FR-7 | Cho phép tải hoặc xuất báo cáo dưới dạng PDF/CSV theo quyền truy cập. | PARTIAL: PDF/CSV/ZIP có bằng chứng baseline; bổ sung campaign và regression. |
| FR-8 | Cho phép quản lý và cập nhật các trường hồ sơ cá nhân, thông tin y tế được phép. | PARTIAL: Profile API có nền; hoàn thiện UI/validation/lifecycle. |
| FR-9 | Thông báo khi kết quả AI sẵn sàng; nội dung thông báo phải tuân thủ chính sách bảo vệ dữ liệu. | PARTIAL: Đã có FCM receipt thật M5; kiểm event/click/revoke ở candidate cuối. |
| FR-10 | Cho phép trao đổi với bác sĩ được phân công qua chức năng nhắn tin trong ứng dụng. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-11 | Cho phép mua hoặc gia hạn gói dịch vụ phân tích. | PARTIAL: Sandbox và order/credit đã tích hợp; catalog authority/renew thủ công cần chốt. |
| FR-12 | Cho phép xem lịch sử thanh toán và credit còn lại. | PARTIAL: Có order detail và wallet; lịch sử/usage cần bổ sung. |
| FR-13 | Cho phép Doctor đăng nhập và quản lý hồ sơ bệnh nhân được phân công trong phạm vi được phép. | PARTIAL: M6 authority/assignment/history đã tích hợp; hồi quy bản cuối. |
| FR-14 | Cho phép Doctor xem kết quả AI và annotation của bệnh nhân được phép truy cập. | PARTIAL: Doctor private content đã sửa; bổ sung layer/trend. |
| FR-15 | Cho phép Doctor xác nhận hoặc chỉnh sửa nhận định qua doctor review; không ghi đè AI result gốc. | PARTIAL: Review/revision/409 có bằng chứng; kiểm snapshot nhiều version. |
| FR-16 | Cho phép Doctor thêm ghi chú y tế, chẩn đoán hoặc khuyến nghị theo quyền được cấp. | PARTIAL: Review persistence có nền; final UI/audit còn trong backlog. |
| FR-17 | Cho phép Doctor xem lịch sử, các phân tích trước và dữ liệu xu hướng của bệnh nhân được phép truy cập. | PARTIAL: History đã có; trend theo model/config cần bổ sung. |
| FR-18 | Cho phép tìm kiếm/lọc bệnh nhân theo ID, tên hoặc mức nguy cơ hợp lệ trong phạm vi được phân công. | PARTIAL: Worklist/filter đã có; kiểm phạm vi truy vấn ở final suite. |
| FR-19 | Cho phép Doctor gửi phản hồi để hỗ trợ cải thiện AI và quy trình retraining. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-20 | Cho phép Doctor trao đổi tư vấn với Patient qua chat trong phạm vi quan hệ được phép. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-21 | Cho phép Doctor xem tổng hợp hoạt động hoặc thống kê phân tích theo quyền. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-22 | Cho phép đăng ký Clinic và thực hiện quy trình xác minh tổ chức. | PARTIAL: Clinic lifecycle backend có nền; hoàn thiện Admin UI. |
| FR-23 | Cho phép Clinic quản lý các tài khoản Doctor/Patient và quan hệ thành viên trong phạm vi tổ chức theo quyền. | PARTIAL: Membership/invitation/registry đã sửa; hồi quy revoke. |
| FR-24 | Cho phép Clinic gửi nhiều ảnh theo batch và theo dõi trạng thái từng ảnh. | PARTIAL: 100-image upload/resume có tests; cần đo workload thật cùng AI capacity. |
| FR-25 | Cho phép Clinic theo dõi báo cáo phân tích bệnh nhân và dữ liệu nguy cơ tổng hợp được phép. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-26 | Cho phép tạo báo cáo cho các chiến dịch sàng lọc của Clinic. | PARTIAL: Có batch report; campaign report cần AC riêng. |
| FR-27 | Cho phép theo dõi số ảnh đã phân tích và mức sử dụng gói dịch vụ. | PARTIAL: Có wallet/ledger; usage dashboard cần bổ sung. |
| FR-28 | Cho phép Clinic mua hoặc gia hạn gói dịch vụ cấp tổ chức. | PARTIAL: Clinic Sandbox đã có; public catalog/version cần thống nhất. |
| FR-29 | Cho phép Clinic nhận cảnh báo bệnh nhân có nguy cơ cao hoặc xu hướng bất thường khi có dữ liệu và quy tắc hợp lệ. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-30 | Cho phép xuất thống kê tổng hợp phục vụ nghiên cứu hoặc quản lý theo quyền và chính sách bảo vệ dữ liệu. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-31 | Cho phép Admin quản lý tài khoản User, Doctor và Clinic, gồm bật, tắt và chỉnh sửa theo quyền. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-32 | Cho phép Admin định nghĩa hoặc cập nhật vai trò và quyền truy cập theo chính sách. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-33 | Cho phép quản lý tham số AI, threshold và chính sách retraining có version và audit. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-34 | Cho phép quản lý package, giá và mô hình tính phí. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-35 | Cung cấp dashboard tổng hợp sử dụng, doanh thu và hiệu năng AI trong phạm vi dữ liệu được phép. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-36 | Cung cấp thống kê số ảnh, phân bố nguy cơ và tỷ lệ lỗi với định nghĩa phép đo rõ ràng. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-37 | Cho phép quản lý audit log, privacy settings và các quy trình liên quan đến bảo vệ dữ liệu. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |
| FR-38 | Cho phép Admin phê duyệt hoặc tạm ngừng đăng ký Clinic theo quy trình. | PARTIAL: Có PATCH clinic status; hoàn thiện UI và audit. |
| FR-39 | Cho phép quản lý mẫu thông báo và chính sách giao tiếp. | PLANNED: Đầu ra và AC được giao trong backlog; chưa ghi nhận nghiệm thu đầy đủ. |

## Yêu cầu phi chức năng và phép nghiệm thu đã chốt

| ID | Yêu cầu gốc | Phép đo/giới hạn áp dụng |
|---|---|---|
| NFR-1 | Phân tích AI một ảnh hoàn thành trong 10–20 giây tùy kích thước ảnh và tải model. Cần chốt ranh giới phép đo trong test plan. | p95 AI HTTP sau warm-up <20s trên profile/hardware/resolution/threads được pin; cold, queue time, quality rejects, 429 và từng stage/profile ghi riêng. Không thay mục tiêu bằng số benchmark subset. |
| NFR-2 | Hỗ trợ tối thiểu 100 ảnh trong một batch bằng queue hoặc xử lý song song. | Tiếp nhận và hội tụ100ảnh qua admission/chunk 4–6 request đồng thời, không một multipart khổng lồ. Đối soát terminal outcomes, replay và financial effects. |
| NFR-3 | Dashboard và truy xuất kết quả tải trong dưới 3 giây ở điều kiện mạng bình thường được định nghĩa. | p95 dashboard/result <3s với10.000analysis,2.000account và20 concurrent readers, mạng/hardware/cache pin rõ; query/API/UI đo riêng. |
| NFR-4 | Uptime tối thiểu 99%, không tính thời gian bảo trì có lịch; cần xác định cửa sổ đo. | Target≥99% trên cửa sổ soak được ghi trước (tối thiểu24h trong đợt test). Không gọi một phép smoke là uptime tháng/năm; thời gian bảo trì ghi riêng. |
| NFR-5 | AI lỗi phải trả thông tin rõ ràng và bảo toàn ảnh đã được hệ thống tiếp nhận bền vững. | Failure/recovery giữ ảnh đã ACK bền vững; kết quả null/LOW_QUALITY/error rõ; không mất nghĩa vụ hoặc tạo kết luận LOW giả. |
| NFR-6 | Backup tự động ít nhất một lần mỗi ngày; cần kiểm chứng khả năng phục hồi. | Backup tối thiểu hằng ngày và restore DB+assets. RTO target<12phút; RPO đo theo snapshot/ack được bảo vệ, không cam kết0 cho mọi ghi sau daily backup. |
| NFR-7 | Kiến trúc cho phép horizontal scaling các AI microservice. | Đo1/4worker cùng topology/AI slot/replica và resource budget; không đòi3.5x mặc định; backpressure và429 được ghi rõ. |
| NFR-8 | Hỗ trợ nhiều Clinic và hàng nghìn User mà không suy giảm ngoài ngưỡng được thống nhất trong test plan. | Load dataset2.000account/ít nhất5clinic/10.000analysis,20 concurrent readers; ghi các percentile/error/RAM/pool. Không suy quy mô từ số user seed. |
| NFR-9 | Dữ liệu bệnh nhân được mã hóa khi lưu và truyền, với XTS-AES 128 tối thiểu (chấp nhận XTS-AES 256), mã hóa 100%, Protection On và TLS 1.2 trở lên; theo [sửa đổi 30/11/2026](nfr9_xts128_amendment_20261130.md). | TLS1.2+ ở biên bàn giao; at-rest XTS-AES128/256 theo profile lưu trữ có evidence và key lifecycle. Encrypted backup không thay bằng chứng volume/storage encryption. |
| NFR-10 | Áp dụng thực hành bảo vệ dữ liệu y tế HIPAA-like và yêu cầu pháp luật địa phương phù hợp. Không tự tuyên bố chứng nhận tuân thủ. | Thực hành bảo vệ dữ liệu và threat/retention policy trong phạm vi môn học; không tuyên bố chứng nhận HIPAA/GDPR. |
| NFR-11 | Dữ liệu nhạy cảm phải được ẩn danh trước khi sử dụng cho retraining. | Export/retraining có quyền, schema tối thiểu, metadata scrub/pseudonym policy và chống tái nhập raw PHI; kiểm artifact thật. |
| NFR-12 | Kiểm soát truy cập theo RBAC cho Admin, Clinic, Doctor và User; kết hợp tenant và quyền trên tài nguyên. | RBAC+clinic membership+assignment+resource binding; positive/negative và revoke sau commit; admin không wildcardPHI; authority lỗi fail closed. |
| NFR-13 | Web accessible và responsive trên desktop, tablet và mobile theo tiêu chí được chốt. | Keyboard/focus/labels/contrast/error/zoom và desktop/tablet/mobile matrix; Lighthouse chỉ chỉ báo hỗ trợ, có kiểm thủ công. |
| NFR-14 | Clinician upload ảnh và xem kết quả với tối đa 3 click theo hành trình và điểm đầu/cuối được xác định. | Hành trình clinician đã login/chọnpatient: chọnfile→gửi→xemkếtquả ≤3click trong app; không tính hộp chọnfileOS; không giấu bước bắt buộc để làm đẹp số. |
| NFR-15 | Annotation và giải thích nguy cơ rõ ràng, có khả năng diễn giải lâm sàng; cần người review phù hợp. | Giải thích đúng thuật toán/crop/units/provenance; không nhận heatmap là nhãn tổn thương; scientific validation giữ riêng. |
| NFR-16 | Model, threshold và config có thể cập nhật không downtime theo cơ chế triển khai được thiết kế. | Verified manifest/config và versioned rollout/atomic switch hoặc blue-green, in-flight pinning/rollback; giữ availability trong scope, không ép online arbitrary weights reload. |
| NFR-17 | Codebase modular, gồm AI Core, Web, các module nghiệp vụ và database layer. | Mô đun/ownership rõ; source/UML/pattern theo implementation thật; clean build/fresh machine/candidate manifest. |
| NFR-18 | Logging, audit và error tracking được tập trung, có truy vết và kiểm soát dữ liệu nhạy cảm. | Audit/log/error tracking có correlation/owner/durable ingestion và redaction; không token/PHI trong log/push/metrics labels. |
| NFR-19 | Hỗ trợ tích hợp camera Fundus thông dụng qua cloud upload theo giao thức được lựa chọn. | NiFi/camera principal và registry binding; offline/restart/replay đối soát receipt/metadata có phạm vi, không gọi đồng bộ toàn bệnh án. |
| NFR-20 | Export có PDF, CSV và định dạng y tế chuẩn khi khả thi, với phạm vi được thống nhất. | PDF/CSV có binding snapshot, CSV injection và protected content; DICOM/FHIR DEFERRED cho bản này, không xóa yêu cầu gốc. |
| NFR-21 | AI Engine giao tiếp bằng RESTful API theo contract. | REST contracts versioned/validated; AI Core nội bộ RS256 service scope, public entry qua Gateway; shared hub contract cho Chat. |
| NFR-22 | AI output có yếu tố giải thích như heatmap, annotated vessels hoặc highlighted abnormalities phù hợp thuật toán. | Frangi/A-V overlay hoặc Grad-CAM đúng crop/transform và thực chất thuật toán; không tạo CNN/Grad-CAM giả. |
| NFR-23 | Mỗi báo cáo/kết quả truy vết được AI version và threshold/config đã sử dụng. | Pin AI result/model/config/threshold/hash và review revision cho DB/report/export; không trộn phiên bản hoặc inference dùngGT. |

## Entry gate, Definition of Done và quản lý thay đổi

**Bắt đầu Sprint 6:** dùng baseline chung; có 18 issue thật, owner/contract/dependency và AC; SRS/RTM/scope thống nhất; run unit/contract baseline khi nhận việc. Entry gate không đồng nghĩa các tính năng Sprint 6 đã có code.

**Task Done:** source + callers/fixtures/config/contracts đầy đủ; regression có assertion; PR review và CI cần thiết không skip; positive/negative/recovery đúng phạm vi; evidence gắn SHA/cấu hình; owner QA ghi trạng thái thật. Task đo kiểm có thể hoàn thành khi cung cấp phép đo và phân tích đúng, nhưng không tự đóng scientific gate đang FAIL.

**Freeze 20/11:** Admin/Analytics/Alert/Chat trong scope phải tích hợp hoặc có defect/blocker rõ trước khi vào hồi quy. Không tự cắt một yêu cầu bắt buộc để ghi toàn bộ PASS. Phần stretch đã nêu ngoài scope không được chiếm thời gian sửa P0/P1.

**Gate 25/11:** E2E bốn vai trò, measured/unavailable/LOW_QUALITY, 409/revoke/offline/replay/UNKNOWN, report snapshot và tài chính có bằng chứng; security/NFR/restore/a11y có phép đo; RTM đủ 62 ID. Không còn P0/P1 trong phạm vi phát hành.

**Bàn giao 28/11:** manifest pin SHA/image digests/migrations/contracts/model/config; fresh machine và rollback thật; source/runbook/evidence truy cập được; giới hạn khoa học/production và deferred được thể hiện đúng. Không ký nghiệm thu nếu còn blocker an toàn. Không tự chuyển Jira cũ Done hoặc đóng Sprint 4–5.

## Contract và bằng chứng

- Bộ tài liệu khởi động `AURA_SPRINT6_READY_2026-11-16.zip` (gồm `SPRINT6_BASELINE_2026-11-16.json`, `SPRINT6_INTERFACE_CONTRACTS_V1.md`, `M5_M6_MERGED_DEVELOP_2026-11-16.md`) được lưu ngoài Git theo quy tắc bản quyền/bảo mật ở trên; endpoint mới trong OpenAPI giữ trạng thái `PLANNED` cho tới khi owner implement, version canonical contract và có test chứng minh.
- Traceability trong Git: [`requirements_traceability_matrix_v0.2.md`](requirements_traceability_matrix_v0.2.md) (`W7-M6-05` / `SCRUM-415`).
- Kế hoạch/issue tham chiếu lịch sử: [`KE_HOACH_CHI_TIET_SPRINT_5_6_7.md`](../development/KE_HOACH_CHI_TIET_SPRINT_5_6_7.md).
- Báo cáo kiểm định & Evidence Index thống nhất: [`w7_m6_05_rtm_verification_report.md`](../testing/w7_m6_05_rtm_verification_report.md), [`w8_m6_01_coursework_report_and_evidence_index.md`](../testing/w8_m6_01_coursework_report_and_evidence_index.md).
