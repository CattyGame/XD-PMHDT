# Đối chiếu đề tài gốc —39FR và23NFR

Ngày05/12/2026. Đây là đánh giá audit hiện hành, không ghi đè SRS/RTM hoặc xác nhận pháp lý/lâm sàng. IMPLEMENTED nghĩa có triển khai và test thành phần; ACCEPTANCE PENDING nghĩa chưa đủ bằng chứng nghiệm thu bản cuối. PARTIAL có thể là thiếu chức năng, bug hoặc thiếu phép kiểm; cột giải thích phân biệt từng trường hợp.

Nguồn: văn bản đề tài người dùng cung cấp; `docs/requirements/srs_v0.2.md`, RTM v0.2, nguồn ứng dụng và bộ bằng chứng README. Scope V2 đã chốt là FUNDUS + nghiên cứu + Sandbox TEST. XTS-AES128 là sửa đổi do người dùng xác nhận; OCT/production payment và chuẩn ảnh ngoài V2 phải được mô tả là deferred.

## Functional requirements

| ID | Yêu cầu đề tài | Đánh giá | Hiện trạng / thiếu gì | Owner | Nguồn đối chiếu |
|---|---|---|---|---|---|
| FR-1 | Đăng ký/đăng nhập email, Google | PARTIAL | Login Google/email có; chưa thấy luồng self-signup email Firebase trong web. | M5/M6 | `LoginPage.tsx; firebase/auth.ts` |
| FR-2 | Upload ảnh đơn/bulk Fundus và OCT | PARTIAL / OCT DEFERRED | FUNDUS JPEG/PNG có batch; OCT từ chối tường minh, ngoài V2. | M2/M4/M5 | `Upload; ai schemas; ClinicUploadPage` |
| FR-3 | AI chẩn đoán và nguy cơ | PARTIAL RESEARCH | ResNet34 A binary DR và RRWNet/OD/AVR nghiên cứu có; chưa là ICDR hoặc mô hình nguy cơ tim mạch/đột quỵ/tăng huyết áp được kiểm định. | M4 | `current serving registry; schemas/analysis.py` |
| FR-4 | Ảnh chú thích và giải thích | PARTIAL | Mask/overlay/Grad-CAM thật có; không phải nhãn tổn thương bác sĩ, Grad-CAM theo profile A384; AUD-13. | M4/M5 | `dr_cnn_service.py; InteractiveImageViewer` |
| FR-5 | Khuyến nghị/cảnh báo sức khỏe tự động | PARTIAL | Có alert theo nguồn/review; chưa có bộ khuyến nghị nguy cơ hệ thống được kiểm định, alert còn AUD-03/06. | M2/M4 | `Alerts; AlertSourceRules` |
| FR-6 | Lịch sử phân tích cá nhân | PARTIAL | Có API lịch sử và clinic patient history; chưa thấy web cá nhân nối vào /analyses/history; nhập batch ID không thay danh sách lịch sử cá nhân. | M2/M5 | `AnalysisEndpoints; ApplicationRoutes; PatientHistoryPage` |
| FR-7 | Xuất PDF/CSV | PARTIAL | PDF thật đã có, snapshot/version binding; export campaign nhiều bệnh nhân còn AUD-01/05. | M2/M5/M6 | `Reports; Exports` |
| FR-8 | Hồ sơ và thông tin y tế cá nhân | PARTIAL | Self-profile sửa tên/phone; medicalHistory có ở hồ sơ clinic, chưa là self-service cá nhân đầy đủ. | M6/M5 | `ProfilePage; api/profile; ClinicPatientPage` |
| FR-9 | Thông báo khi có kết quả | IMPLEMENTED / ACCEPTANCE PENDING | Inbox/FCM có; foreground/background/click thật đã kiểm local04/12, chưa current full-candidate replay. | M1/M2/M6 | `Notification; receipt M1 R2` |
| FR-10 | Patient chat bác sĩ | IMPLEMENTED / ACCEPTANCE PENDING | REST/SignalR, read/replay/reconnect/revoke có local thật; cần current candidate độc lập. | M2/M5/M6 | `Consultation; M1 R2 receipt` |
| FR-11 | Mua/gia hạn gói | PARTIAL SANDBOX | Có Sandbox TEST; thanh toán production deferred. | M1/M2/M5 | `Billing` |
| FR-12 | Lịch sử thanh toán/credit | IMPLEMENTED / ACCEPTANCE PENDING | Wallet/ledger/history/usage có; Billing34/34 pass fixture, cần hành trình runtime hiện hành. | M1/M2/M5 | `Billing; billing pages` |
| FR-13 | Doctor quản lý bệnh nhân được phân công | PARTIAL | Authority có; danh sách workspace bị giới hạn trang đầu AUD-04. | M6/M5 | `Profile; DoctorWorkspacePage` |
| FR-14 | Doctor xem AI/annotation | IMPLEMENTED / ACCEPTANCE PENDING | Có lớp ảnh và kiểm quyền; cần full integration current candidate. | M4/M5/M6 | `DoctorWorkspace; file access` |
| FR-15 | Doctor xác nhận/chỉnh sửa AI | IMPLEMENTED / ACCEPTANCE PENDING | Versioned review không ghi đè AI gốc, conflict tests có; cần final concurrent browser replay. | M2/M5 | `DoctorReviewService; DoctorReviewForm` |
| FR-16 | Doctor ghi chú/chẩn đoán/khuyến nghị | IMPLEMENTED / ACCEPTANCE PENDING | Review notes có kiểm quyền/version; chưa nghiệm thu mọi revision live. | M2/M5 | `DoctorReviewService` |
| FR-17 | Doctor xem lịch sử/xu hướng | PARTIAL | History/trend nullable có; phải đọc đúng model/config theo thời gian, thiếu full live acceptance. | M2/M5 | `Analytics; doctor views` |
| FR-18 | Tìm/lọc ID, tên, nguy cơ | PARTIAL | Workspace có lọc status/risk/date trên items; chưa đủ tìm name/ID toàn bộ nguồn và mất cursor AUD-04. | M2/M5/M6 | `DoctorWorkspacePage; doctorReview API` |
| FR-19 | Feedback hỗ trợ cải thiện AI | PARTIAL | Feedback API/UI/export có; chưa chứng minh trọn vòng feedback → curated dataset → retrain → nghiệm thu. | M2/M4/M5 | `Feedback; research export` |
| FR-20 | Doctor chat Patient | IMPLEMENTED / ACCEPTANCE PENDING | Luồng chat thật đã kiểm cục bộ; chưa ký cùng candidate mới. | M2/M5/M6 | `Consultation` |
| FR-21 | Doctor thống kê hoạt động | PARTIAL | Analytics API/portal có; cần xác minh assignment scope và số liệu live. | M2/M5 | `Analytics; portal` |
| FR-22 | Đăng ký/xác minh Clinic | PARTIAL | Backend tạo clinic và admin approval có; chưa thấy form/client clinic self-registration web. | M6/M5 | `Profile clinic endpoints; ApplicationRoutes` |
| FR-23 | Clinic quản lý bác sĩ/bệnh nhân | PARTIAL | Membership/patient/assignment có; UI suite có AUD-11; cần final replay. | M6 | `ClinicManagement; Profile` |
| FR-24 | Clinic upload bulk | IMPLEMENTED / ACCEPTANCE PENDING | Upload nhóm/quyền/manifest có; test thành phần không thay performance100ảnh thật. | M2/M5/M6 | `ItemUploadService; ClinicUploadPage` |
| FR-25 | Clinic báo cáo/tổng hợp nguy cơ | PARTIAL | Campaign/analytics có; AUD-01/03/05 và risk nguồn AI chưa validated. | M2/M5/M6 | `Campaign; Analytics; Exports` |
| FR-26 | Báo cáo chiến dịch | PARTIAL | Có campaign reports; patient_scope và campaign research query chưa đúng AUD-01/05. | M2/M6 | `CampaignRepository; ExportRepository` |
| FR-27 | Clinic xem mức sử dụng | IMPLEMENTED / ACCEPTANCE PENDING | Entitlement/usage UI/API có; cần đối soát ledger trên candidate cuối. | M1/M2/M5 | `Billing; portal` |
| FR-28 | Clinic mua gói | PARTIAL SANDBOX | Clinic entitlement/purchase có trong TEST; không là production payment. | M1/M2/M5 | `Billing` |
| FR-29 | Alert nguy cơ cao/xu hướng bất thường | PARTIAL | Doctor corrected HIGH có thể phát sinh alert; không được suy unavailable thành LOW; AUD-03/06. | M2/M4/M5 | `AlertModels; AlertService` |
| FR-30 | Export thống kê/nghiên cứu | PARTIAL | Có export có quyền/purpose; AUD-01/05 phải sửa, cần kiểm de-identification theo policy. | M2/M6 | `Exports; privacy` |
| FR-31 | Admin quản lý tài khoản | IMPLEMENTED / ACCEPTANCE PENDING | List/status/roles có và fail-closed; cần same-candidate positive/negative. | M6/M5 | `Identity Admin; AdminManagementPage` |
| FR-32 | Admin phân quyền | IMPLEMENTED / ACCEPTANCE PENDING | Roles/tenant/resource authorities có; export nội dung nhiều bệnh nhân còn AUD-01. | M6 | `Profile; Identity` |
| FR-33 | Admin AI thresholds/retraining policy | PARTIAL | Versioned config/rollback có AUD-07; chưa vòng retraining policy end-to-end. | M4/M1 | `runtime_registry; config endpoints` |
| FR-34 | Admin gói/giá/billing | IMPLEMENTED / ACCEPTANCE PENDING | Catalog version và history có; nghiệm thu trong Sandbox, không sản xuất. | M1/M2/M5 | `Billing; catalog` |
| FR-35 | Dashboard toàn hệ thống | PARTIAL | Portal có; cần thống nhất usage/revenue/AI performance theo nguồn và current artifact. | M2/M4/M5 | `Analytics; portal` |
| FR-36 | Thống kê/giám sát hệ thống | PARTIAL | Metrics/Grafana có, monitoring secure còn AUD-08; chưa alert delivery verified. | M1/M2 | `infra/monitoring` |
| FR-37 | Audit/privacy/compliance | PARTIAL | Audit/retention/erase/export có test và restore cleanup; chưa chứng nhận pháp lý, AUD-01 cần sửa. | M1/M6 | `Common.Audit; Privacy` |
| FR-38 | Admin duyệt/ngừng Clinic | IMPLEMENTED / ACCEPTANCE PENDING | Lifecycle và chặn quyền có code/tests; current PS7 demo harness AUD-09. | M6/M5 | `Profile lifecycle; admin UI` |
| FR-39 | Admin template/chính sách thông báo | PARTIAL | Versioned template an toàn có; cần chứng minh thay đổi→delivery/revoke trên candidate cuối. | M1/M2/M5 | `Notification templates` |

## Non-functional requirements

| ID | Yêu cầu đề tài | Đánh giá | Hiện trạng / thiếu gì | Owner |
|---|---|---|---|---|
| NFR-1 | AI10–20giây | NOT MET / NOT FULLY VERIFIED | Chưa có p95<20s cho official full workload. Native smoke lịch sử124s không phải benchmark; không suy SLO từ health. | M4/M1 |
| NFR-2 | Batch >=100ảnh | PARTIAL | Có admission/queue/settlement100ảnh TEST; capacity và outage precommit AUD-02 chưa đạt đủ. | M1/M2 |
| NFR-3 | Dashboard/result<3giây | PARTIAL | Có LCP local/read benchmark; chưa toàn journey/network/workload đại diện. | M5/M2 |
| NFR-4 | Uptime>=99% | NOT TESTED | Không có quan sát dài hạn/soak đủ để xác nhận uptime SLA. | M1 |
| NFR-5 | Graceful AI error, giữ originals | PARTIAL | Có quality gate/error/retry/private originals; Profile transient trước commit AUD-02 còn sai. | M2/M4 |
| NFR-6 | Backup tự động hằng ngày | PARTIAL | Có backup/restore thật và mã hóa archive; chưa tìm thấy scheduler installation trong repo hoặc bằng chứng chạy theo lịch trên máy. | M1 |
| NFR-7 | AI horizontal scaling | PARTIAL | Có worker scaling và admission; CPU/RAM/SLO cần benchmark, không coi T4 Kaggle là cấu hình serving. | M1/M4 |
| NFR-8 | Nhiều clinic/hàng nghìn user | PARTIAL | Có synthetic metadata/20reader evidence; chưa ngàn user đồng thời và AI workload thực. | M1/M2/M6 |
| NFR-9 | TLS1.2+ và at-rest encryption | AMENDED / PARTIAL CURRENT RELEASE | User đổi AES256→XTS-AES128; có C/D100% Protection On và Docker location evidence. Không yêu cầu mã hóa lại; cần gắn TLS/security scan đúng final image, AUD-08. | M1 |
| NFR-10 | HIPAA-like/local privacy compliance | NOT CERTIFIED | Có controls phần mềm; chưa đánh giá/chứng nhận compliance hoặc quy trình vận hành y tế production. | M1/M6 |
| NFR-11 | Ẩn danh trước training | PARTIAL | Dataset/manifest/license/provenance có; cần consent/de-identification theo nguồn và kiểm gần trùng/độc lập bệnh nhân. | M4/M6 |
| NFR-12 | RBAC4vai trò | PARTIAL | Authority và negative tests có; campaign export bỏ thiếu patient scope AUD-01; current integrated replay còn thiếu. | M6/M2 |
| NFR-13 | Responsive/accessibility | PARTIAL | Có screenshots/keyboard/mock E2E; chưa manual assistive-tech current full journey. | M5 |
| NFR-14 | Doctor upload→result <=3click | PARTIAL | Có kịch bản/instrumentation; chưa chứng minh đầy đủ upload→xử lý→review cho current candidate. | M5 |
| NFR-15 | Giải thích có ý nghĩa lâm sàng | PARTIAL RESEARCH | Grad-CAM/mask có giới hạn; không là clinical diagnosis; Iowa/AVR chưa scientific PASS. | M4 |
| NFR-16 | Update model/config không downtime | PARTIAL | Có version/rollback, nhưng smoke giữ lock/chặn async handler AUD-07. | M4/M1 |
| NFR-17 | Kiến trúc module/dễ bảo trì | IMPLEMENTED / REVIEW PENDING | Microservices/common contracts và OOP có; cần UML khớp final changes, không chỉ đếm class. | M1/M2/M6 |
| NFR-18 | Log/audit tập trung | PARTIAL | Shared audit/redaction có; secure monitoring sink chưa đúng AUD-08; cần full cross-service audit trail. | M1/M6 |
| NFR-19 | Tích hợp camera thông dụng qua upload | PARTIAL | NiFi/camera simulator và delegated upload có; chưa thiết bị vendor thật độc lập. | M1/M4 |
| NFR-20 | PDF/CSV và chuẩn y tế khi phù hợp | PARTIAL / FORMATS DEFERRED | PDF A4/CSV có; DICOM/FHIR deferred theo V2, không tự coi mọi định dạng y tế là bắt buộc trong wording where possible. | M2/M4 |
| NFR-21 | REST AI engine | IMPLEMENTED / ACCEPTANCE PENDING | Contract/auth/output validation có; AI/Worker tests pass, final deployment binding còn thiếu. | M2/M4 |
| NFR-22 | Explainable heatmap/vessel output | PARTIAL RESEARCH | Output thật có, binaryDR/GradCAM không tương đương segmentation tổn thương; cần scope phù hợp bài bảo vệ. | M4/M5 |
| NFR-23 | Truy vết model/config/threshold/report | PARTIAL | Có hashes/version/review snapshot; AUD-12/13 và current runtime mixed revisions cần đối soát. | M1/M2/M4/M6 |

Không tính phần trăm hoàn thiện từ số dòng này: một FR có nhiều nhánh và mức rủi ro khác nhau. Không có bằng chứng đầy đủ để kết luận đề tài gốc đã100% hoàn thành.
