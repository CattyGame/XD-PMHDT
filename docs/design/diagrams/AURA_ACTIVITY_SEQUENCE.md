# AURA — Bộ sơ đồ Activity và Sequence

**Ngày:** 2026-12-07 · **Baseline:** `b37d390d4bc87b0de088f32598f3ddce04007a91` · **36 luồng / 72 hình**.

Bản ghép để đọc và đưa vào báo cáo. Mỗi hình có tên, bảng thông điệp đầy đủ và truy vết source. Xem [danh mục](README.md), [phủ yêu cầu](COVERAGE.md) và [kết quả kiểm](VERIFICATION.md).

# 00. Toàn hệ thống: từ ảnh đến báo cáo

**Nhóm:** Tổng thể · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-8, FR-9, FR-10, FR-11, FR-12, FR-13, FR-14, FR-15, FR-16, FR-17, FR-18, FR-19, FR-20, FR-21, FR-22, FR-23, FR-24, FR-25, FR-26, FR-27, FR-28, FR-29, FR-30, FR-31, FR-32, FR-33, FR-34, FR-35, FR-36, FR-37, FR-38, FR-39

## Activity

![Activity — Toàn hệ thống: từ ảnh đến báo cáo](svg/00-system-overview-activity.svg)

[Mở HTML](html/00-system-overview-activity.html) · [PlantUML](plantuml/00-system-overview-activity.puml)

## Sequence

![Sequence — Toàn hệ thống: từ ảnh đến báo cáo](svg/00-system-overview-sequence.svg)

[Mở HTML](html/00-system-overview-sequence.html) · [PlantUML](plantuml/00-system-overview-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Đủ quyền và credit?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Gateway / API + Outbox | Firebase ID token; Identity bootstrap và Profile |
| Trước điều kiện | Người dùng / Web → Gateway / API + Outbox | Manifest/item/finalize; clinicContextId và Idempotency-Key |
| CÓ | Gateway / API + Outbox → Dữ liệu riêng tư | Blob riêng tư, journal, reservation, job và outbox |
| CÓ | Gateway / API + Outbox → RabbitMQ | Publisher confirm; analysis.job.run |
| CÓ | RabbitMQ → Worker + AI Core | Giao at-least-once |
| CÓ | Worker + AI Core → Dữ liệu riêng tư | Fenced transaction: result, annotation và outbox |
| CÓ | Gateway / API + Outbox → RabbitMQ | Outbox Publisher phát analysis.completed/failed đã được Worker ghi trong DB; Billing/Notification xử lý riêng |
| CÓ | Người dùng / Web → Gateway / API + Outbox | Đọc lại quyền hiện hành và snapshot trước khi stream |
| KHÔNG | Gateway / API + Outbox → Người dùng / Web | 401/403/402/400 hoặc lỗi dependency; không ACK ảnh chưa bền vững |

## Ràng buộc và ngoại lệ

- Đây là sơ đồ tổng quan có nhóm lifeline; các hình tiếp theo tách dịch vụ và giao dịch. Không phải một transaction xuyên mọi microservice.
- Billing và Notification tiêu thụ terminal event độc lập; trả kết quả không chờ người nhận FCM.
- Phạm vi demo FUNDUS, thanh toán Sandbox và AI nghiên cứu. Sơ đồ không chứng nhận độ chính xác lâm sàng.
- Bản hiện hành có CDS DR tại Analysis API sau kết quả AI; bác sĩ xác nhận/chỉnh sửa bằng revision riêng. Không suy nguy cơ bệnh hệ thống từ NO_DR hoặc AVR thiếu.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:62](../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L62)
- [src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs:17](../../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs#L17)
- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:63](../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L63)
- [README.md:38](../../../README.md#L38)

---

# 01. Đăng ký, đăng nhập và cấp phiên backend

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-13

## Activity

![Activity — Đăng ký, đăng nhập và cấp phiên backend](svg/01-auth-bootstrap-activity.svg)

[Mở HTML](html/01-auth-bootstrap-activity.html) · [PlantUML](plantuml/01-auth-bootstrap-activity.puml)

## Sequence

![Sequence — Đăng ký, đăng nhập và cấp phiên backend](svg/01-auth-bootstrap-sequence.svg)

[Mở HTML](html/01-auth-bootstrap-sequence.html) · [PlantUML](plantuml/01-auth-bootstrap-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Profile đã READY?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Firebase Auth | Email/password, đăng ký email hoặc Google popup |
| Trước điều kiện | Firebase Auth → Người dùng / Web | Firebase ID token |
| Trước điều kiện | Người dùng / Web → Identity / Gateway | POST /api/v1/identity/bootstrap |
| Trước điều kiện | Identity / Gateway → Profile API | POST /internal/v1/profile/provision; service JWT |
| CÓ | Profile API → Identity / Gateway | Provision idempotent; PERSONAL tenant/patient |
| CÓ | Identity / Gateway → Người dùng / Web | ACTIVE account và provisioning READY |
| CÓ | Người dùng / Web → Profile API | GET /api/v1/profiles/me |
| CÓ | Profile API → Người dùng / Web | Context hợp lệ; session ready |
| KHÔNG | Profile API → Identity / Gateway | Provision lỗi hoặc dependency chưa sẵn sàng |
| KHÔNG | Identity / Gateway → Người dùng / Web | HTTP 200 có provisioning PENDING; Web chưa vào app |

## Ràng buộc và ngoại lệ

- Gateway và Identity xác minh Firebase token, bao gồm thu hồi token; UID không phải internal accountId.
- Bootstrap mới mặc định PATIENT. Profile chưa READY không được xem là đăng nhập backend thành công.
- Bootstrap không tự kích hoạt membership INVITED.

## Truy vết mã nguồn

- [src/web/aura-web/src/api/backendContext.ts:60](../../../src/web/aura-web/src/api/backendContext.ts#L60)
- [src/services/AURA.Identity.Api/Program.cs:121](../../../src/services/AURA.Identity.Api/Program.cs#L121)
- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:16](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L16)

---

# 02. Khôi phục phiên, retry và đăng xuất

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-9, FR-37

## Activity

![Activity — Khôi phục phiên, retry và đăng xuất](svg/02-session-logout-activity.svg)

[Mở HTML](html/02-session-logout-activity.html) · [PlantUML](plantuml/02-session-logout-activity.puml)

## Sequence

![Sequence — Khôi phục phiên, retry và đăng xuất](svg/02-session-logout-sequence.svg)

[Mở HTML](html/02-session-logout-sequence.html) · [PlantUML](plantuml/02-session-logout-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Sign-out thành công?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Firebase Auth → Session Store | onAuthStateChanged; context không lưu dài hạn |
| Trước điều kiện | Session Store → Người dùng / Web | Chỉ công bố sau backend validation |
| Trước điều kiện | Người dùng / Web → Session Store | Hủy generation/AbortController hiện tại |
| Trước điều kiện | Session Store → Notification API | Best-effort unregister; xóa FCM token cục bộ |
| Trước điều kiện | Session Store → Firebase Auth | Firebase signOut; không có endpoint logout backend |
| CÓ | Firebase Auth → Session Store | Danh tính Firebase đã kết thúc |
| CÓ | Session Store → Người dùng / Web | Xóa previews/context; protected route trở về login |
| KHÔNG | Session Store → Người dùng / Web | ERR_SIGN_OUT_FAILED; session error, cho người dùng thử lại |

## Ràng buộc và ngoại lệ

- Shared Session Store cleanup là best effort; một số component cũ có trình tự riêng. Sơ đồ mô tả store dùng chung hiện hành.
- Kết quả nạp context cũ bị loại bằng generation/UID check; không đưa context tài khoản trước sang tài khoản mới.

## Truy vết mã nguồn

- [src/web/aura-web/src/auth/backendSessionStore.ts:15](../../../src/web/aura-web/src/auth/backendSessionStore.ts#L15)
- [src/web/aura-web/src/auth/backendSessionStore.ts:127](../../../src/web/aura-web/src/auth/backendSessionStore.ts#L127)

---

# 03. Xem và cập nhật hồ sơ cá nhân

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-8

## Activity

![Activity — Xem và cập nhật hồ sơ cá nhân](svg/03-profile-update-activity.svg)

[Mở HTML](html/03-profile-update-activity.html) · [PlantUML](plantuml/03-profile-update-activity.puml)

## Sequence

![Sequence — Xem và cập nhật hồ sơ cá nhân](svg/03-profile-update-sequence.svg)

[Mở HTML](html/03-profile-update-sequence.html) · [PlantUML](plantuml/03-profile-update-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Version còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Profile API | GET /api/v1/profiles/me |
| Trước điều kiện | Profile API → Identity API | Current active account context |
| Trước điều kiện | Profile API → Người dùng / Web | Profile + ETag profileVersion |
| Trước điều kiện | Người dùng / Web → Profile API | PATCH /api/v1/profiles/me; If-Match |
| CÓ | Profile API → Profile DB | Conditional update theo account và expected version |
| CÓ | Profile DB → Profile API | Commit cập nhật hồ sơ PERSONAL |
| CÓ | Profile API → Người dùng / Web | 200 + ETag mới |
| KHÔNG | Profile API → Người dùng / Web | 409; không ghi đè chỉnh sửa đồng thời |

## Ràng buộc và ngoại lệ

- Validate displayName, phone, DOB, gender và độ dài medicalHistory; payload sai trả 400.
- PERSONAL patientId trong profiles/me khác CLINIC_MANAGED patientId do phòng khám tạo.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:75](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L75)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:195](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L195)

---

# 04. Đăng ký và xét duyệt phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-22, FR-38

## Activity

![Activity — Đăng ký và xét duyệt phòng khám](svg/04-clinic-registration-activity.svg)

[Mở HTML](html/04-clinic-registration-activity.html) · [PlantUML](plantuml/04-clinic-registration-activity.puml)

## Sequence

![Sequence — Đăng ký và xét duyệt phòng khám](svg/04-clinic-registration-sequence.svg)

[Mở HTML](html/04-clinic-registration-sequence.html) · [PlantUML](plantuml/04-clinic-registration-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Admin có quyền?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người đăng ký / Web → Profile API | POST /api/v1/clinics |
| Trước điều kiện | Profile API → Profile DB | CLINIC tenant; creator membership CLINIC_ADMIN ACTIVE |
| Trước điều kiện | Profile API → Người đăng ký / Web | 201; clinic còn PENDING |
| Trước điều kiện | System Admin → Profile API | PATCH /api/v1/admin/clinics/{clinicId}/status |
| CÓ | Profile API → Profile DB | Khóa hàng; reason và optional expectedVersion |
| CÓ | Profile DB → Profile API | Trạng thái mới + version |
| CÓ | Profile API → System Admin | 200; decision inbox được xử lý độc lập |
| KHÔNG | Profile API → System Admin | 403; không có SYSTEM_ADMIN hiện hành |

## Ràng buộc và ngoại lệ

- Source cho phép PENDING/ACTIVE/SUSPENDED/REJECTED; chưa áp một đồ thị chuyển trạng thái chặt hơn.
- Tạo clinic không thay global role của người đăng ký. Admin-decision đi vào inbox qua polling, không phải FCM trực tiếp.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:308](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L308)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:454](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L454)
- [src/services/AURA.Notification.Api/AdminDecisionNotificationWorker.cs:9](../../../src/services/AURA.Notification.Api/AdminDecisionNotificationWorker.cs#L9)

---

# 05. Mời và chấp nhận thành viên phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-23

## Activity

![Activity — Mời và chấp nhận thành viên phòng khám](svg/05-clinic-invitation-activity.svg)

[Mở HTML](html/05-clinic-invitation-activity.html) · [PlantUML](plantuml/05-clinic-invitation-activity.puml)

## Sequence

![Sequence — Mời và chấp nhận thành viên phòng khám](svg/05-clinic-invitation-sequence.svg)

[Mở HTML](html/05-clinic-invitation-sequence.html) · [PlantUML](plantuml/05-clinic-invitation-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Token/email hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin / Web → Profile API | POST /api/v1/clinics/{clinicId}/memberships/invite |
| Trước điều kiện | Profile API → Profile DB | Hash token 32 bytes; hết hạn sau 72h |
| Trước điều kiện | Profile API → Clinic Admin / Web | 201; token bàn giao cho người nhận |
| Trước điều kiện | Người nhận / Web → Profile API | POST /api/v1/clinics/invitations/{membershipId}/accept |
| Trước điều kiện | Profile API → Profile DB | Verified email; đúng account/email; hash và expiry |
| CÓ | Profile API → Profile DB | Consume token + membership ACTIVE + audit |
| CÓ | Profile API → Người nhận / Web | 200 |
| KHÔNG | Profile API → Người nhận / Web | Email chưa verified/mismatch 403; expiry 410; token sai 400 |

## Ràng buộc và ngoại lệ

- Luồng này dùng explicit accept; bootstrap không tự accept.
- Route POST .../memberships bằng accountId là đường cấp ACTIVE trực tiếp khác. DELETE membership thu hồi ACTIVE và chặn xóa sole admin; không phải hủy token INVITED.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:460](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L460)
- [src/services/AURA.Profile.Api/ProfilePublicMembershipEndpoints.cs:25](../../../src/services/AURA.Profile.Api/ProfilePublicMembershipEndpoints.cs#L25)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1808](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1808)

---

# 06. Danh bạ và hồ sơ bệnh nhân phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-13, FR-18, FR-23

## Activity

![Activity — Danh bạ và hồ sơ bệnh nhân phòng khám](svg/06-patient-registry-activity.svg)

[Mở HTML](html/06-patient-registry-activity.html) · [PlantUML](plantuml/06-patient-registry-activity.puml)

## Sequence

![Sequence — Danh bạ và hồ sơ bệnh nhân phòng khám](svg/06-patient-registry-sequence.svg)

[Mở HTML](html/06-patient-registry-sequence.html) · [PlantUML](plantuml/06-patient-registry-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Được xem/sửa?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Nhân viên / Bác sĩ → Profile API | GET /api/v1/clinics/{clinicId}/patients |
| Trước điều kiện | Profile API → Identity API | Xác thực account ACTIVE |
| Trước điều kiện | Profile API → Profile DB | Clinic, membership và assignment hiện hành |
| CÓ | Profile API → Nhân viên / Bác sĩ | Chỉ bệnh nhân được phép; STAFF che medicalHistory |
| CÓ | Nhân viên / Bác sĩ → Profile API | POST collection hoặc PATCH .../{patientId} |
| CÓ | Profile API → Profile DB | Tạo patientId CLINIC_MANAGED; linked_account_id NULL |
| CÓ | Profile API → Nhân viên / Bác sĩ | 201 tạo / 200 cập nhật |
| KHÔNG | Profile API → Nhân viên / Bác sĩ | 403 hoặc 404; không trả dữ liệu ngoài phạm vi |

## Ràng buộc và ngoại lệ

- Bác sĩ chỉ đọc bệnh nhân được phân công; quản lý/sửa registry thuộc clinic admin hoặc staff theo policy. Clinic suspended chỉ cho đọc, không mutation.
- Chưa có endpoint production tự liên kết clinic patient với tài khoản cá nhân; không vẽ chức năng liên kết tự động.
- Danh bạ có limit/offset và nút trang trước/tiếp; đổi clinic hoặc tìm kiếm reset trang. Thu hồi quyền phải xóa cả danh sách và chi tiết đang mở.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfilePatientEndpoints.cs:12](../../../src/services/AURA.Profile.Api/ProfilePatientEndpoints.cs#L12)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1541](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1541)
- [src/services/AURA.Profile.Api/ProfileRepository.Security.cs:772](../../../src/services/AURA.Profile.Api/ProfileRepository.Security.cs#L772)

---

# 07. Phân công, thu hồi và chuyển bác sĩ

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-13, FR-18, FR-23

## Activity

![Activity — Phân công, thu hồi và chuyển bác sĩ](svg/07-doctor-assignment-activity.svg)

[Mở HTML](html/07-doctor-assignment-activity.html) · [PlantUML](plantuml/07-doctor-assignment-activity.puml)

## Sequence

![Sequence — Phân công, thu hồi và chuyển bác sĩ](svg/07-doctor-assignment-sequence.svg)

[Mở HTML](html/07-doctor-assignment-sequence.html) · [PlantUML](plantuml/07-doctor-assignment-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Binding hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin → Profile API | POST /api/v1/clinics/{clinicId}/assignments |
| Trước điều kiện | Profile API → Identity / Analysis | Identity: ACTIVE + DOCTOR; Analysis: optional analysis binding |
| Trước điều kiện | Profile API → Profile DB | Profile DB: active clinic, DOCTOR membership và patient đúng tenant |
| CÓ | Profile API → Profile DB | analysisId null = toàn patient; có ID = riêng case |
| CÓ | Profile API → Clinic Admin | 200 hoặc 409 nếu đã ACTIVE |
| CÓ | Clinic Admin → Profile API | DELETE .../assignments/{assignmentId} hoặc POST .../transfer |
| CÓ | Profile API → Profile DB | Thu hồi; transfer revoke + create trong transaction |
| KHÔNG | Profile API → Clinic Admin | Bác sĩ/patient/case không hợp lệ; không mở quyền |

## Ràng buộc và ngoại lệ

- Case-specific assignment không cấp longitudinal history toàn bệnh nhân.
- Batch assignment xử lý từng bệnh nhân, không all-or-nothing cho cả batch. Transfer riêng có transaction.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:691](../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L691)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1160](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1160)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1475](../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1475)

---

# 08. Quản lý chiến dịch và gắn batch

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-24, FR-25, FR-26

## Activity

![Activity — Quản lý chiến dịch và gắn batch](svg/08-campaign-activity.svg)

[Mở HTML](html/08-campaign-activity.html) · [PlantUML](plantuml/08-campaign-activity.puml)

## Sequence

![Sequence — Quản lý chiến dịch và gắn batch](svg/08-campaign-sequence.svg)

[Mở HTML](html/08-campaign-sequence.html) · [PlantUML](plantuml/08-campaign-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Có CAMPAIGN_MANAGE?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin / Web → Analysis API | POST /api/v1/campaigns?clinicContextId=... |
| Trước điều kiện | Analysis API → Profile API | CAMPAIGN_MANAGE; không SYSTEM_ADMIN bypass |
| CÓ | Analysis API → Analysis DB | Validate name/date/target; insert campaign |
| CÓ | Analysis API → Clinic Admin / Web | 201 |
| CÓ | Clinic Admin / Web → Analysis API | POST /api/v1/campaigns/{campaignId}/batches |
| CÓ | Analysis API → Analysis DB | Sau POST link: khóa campaign và batch; same tenant; CLOSED ->409, missing/cross-tenant ->404 |
| CÓ | Clinic Admin / Web → Analysis API | GET /api/v1/campaigns/{campaignId}/summary; status update qua PATCH |
| KHÔNG | Analysis API → Clinic Admin / Web | 403 không có CAMPAIGN_MANAGE; dependency 503 |

## Ràng buộc và ngoại lệ

- Các status PLANNED/IN_PROGRESS/COMPLETED/CLOSED được chấp nhận; source chưa áp transition graph chặt hơn.
- Xuất báo cáo campaign có snapshot riêng trong hình xuất dữ liệu; summary không thay doctor review.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/CampaignEndpoints.cs:13](../../../src/services/AURA.Analysis.Api/Http/CampaignEndpoints.cs#L13)
- [src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs:143](../../../src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs#L143)
- [src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs:182](../../../src/services/AURA.Analysis.Api/Campaign/CampaignRepository.cs#L182)

---

# 09. Tải nhiều ảnh: manifest, item và finalize

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Tải nhiều ảnh: manifest, item và finalize](svg/09-bulk-upload-activity.svg)

[Mở HTML](html/09-bulk-upload-activity.html) · [PlantUML](plantuml/09-bulk-upload-activity.puml)

## Sequence

![Sequence — Tải nhiều ảnh: manifest, item và finalize](svg/09-bulk-upload-sequence.svg)

[Mở HTML](html/09-bulk-upload-sequence.html) · [PlantUML](plantuml/09-bulk-upload-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Item sẵn sàng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Analysis API | POST /api/v1/analysis-upload-batches |
| Trước điều kiện | Analysis API → Profile / Billing | ANALYSIS_CREATE từng patient; finite staging quota |
| Trước điều kiện | Analysis API → DB + Private Blob | Lưu parent batch + DECLARED items |
| Trước điều kiện | Người dùng / Web → Analysis API | PUT .../{batchId}/items/{itemId}; key=itemId |
| CÓ | Analysis API → DB + Private Blob | Validate bytes/SHA; private staging blob |
| CÓ | Người dùng / Web → Analysis API | POST .../{batchId}/finalize |
| CÓ | Analysis API → Profile / Billing | Durable acceptance từng ảnh mới; duplicate không reserve |
| CÓ | Analysis API → DB + Private Blob | Journal + ảnh/job/outbox; parent admission hoàn tất |
| CÓ | Analysis API → Người dùng / Web | GET /api/v1/batches/{batchId} |
| KHÔNG | Analysis API → Người dùng / Web | DECLARED chưa đủ; UNKNOWN phải reconcile, không finalize giả |

## Ràng buộc và ngoại lệ

- Multipart legacy POST /analyses chỉ nhận 1 ảnh; multi-image dùng protocol này.
- Web tự thử serial một lượt khi còn lỗi contention 409 REQUEST_IN_PROGRESS; giữ nguyên key và skip STAGED.
- Cùng patient/modality/eye/SHA có thể thành DUPLICATE và không trừ credit mới.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:59](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L59)
- [src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs:50](../../../src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs#L50)
- [src/web/aura-web/src/api/itemUpload.ts:1](../../../src/web/aura-web/src/api/itemUpload.ts#L1)

---

# 10. Khôi phục tải ảnh và kết quả chưa rõ

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Khôi phục tải ảnh và kết quả chưa rõ](svg/10-upload-recovery-activity.svg)

[Mở HTML](html/10-upload-recovery-activity.html) · [PlantUML](plantuml/10-upload-recovery-activity.puml)

## Sequence

![Sequence — Khôi phục tải ảnh và kết quả chưa rõ](svg/10-upload-recovery-sequence.svg)

[Mở HTML](html/10-upload-recovery-sequence.html) · [PlantUML](plantuml/10-upload-recovery-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Đã rõ kết quả?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Web / Reconciler → Analysis API / Journal | GET /api/v1/analysis-upload-batches/{batchId} |
| Trước điều kiện | Analysis API / Journal → Web / Reconciler | DECLARED/STAGED/UNKNOWN/ACCEPTED/REJECTED |
| Trước điều kiện | Web / Reconciler → Analysis API / Journal | Lease và journal phase; cùng deterministic key |
| Trước điều kiện | Analysis API / Journal → Billing API | Replay reservation với key và generation gốc |
| Trước điều kiện | Billing API → Analysis API / Journal | Reservation đã được xác minh |
| CÓ | Analysis API / Journal → Billing API | Chỉ sau quyết định abort hợp lệ |
| CÓ | Analysis API / Journal → Private Blob | Xóa đúng attempt blob sau release chắc chắn |
| CÓ | Analysis API / Journal → Web / Reconciler | Giữ accepted receipt hoặc aborted outcome |
| KHÔNG | Analysis API / Journal → Web / Reconciler | Dependency chưa rõ; không release/delete chỉ do timeout |

## Ràng buộc và ngoại lệ

- Recovery không tự tiếp nhận upload đã quá tuổi; acceptance cần caller authority hiện hành và bytes gốc.
- Timeout/lost COMMIT acknowledgment không phải bằng chứng đủ để hoàn credit hay xóa originals.
- Replay reserve trước decision để biết outcome; chỉ bù trừ khi journal và lease xác nhận đủ bằng chứng.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs:25](../../../src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs#L25)
- [src/services/AURA.Analysis.Api/Upload/UploadRecoveryReconciler.cs:3](../../../src/services/AURA.Analysis.Api/Upload/UploadRecoveryReconciler.cs#L3)
- [src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs:268](../../../src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs#L268)

---

# 11. Outbox và giao nhận công việc bền vững

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Outbox và giao nhận công việc bền vững](svg/11-outbox-activity.svg)

[Mở HTML](html/11-outbox-activity.html) · [PlantUML](plantuml/11-outbox-activity.puml)

## Sequence

![Sequence — Outbox và giao nhận công việc bền vững](svg/11-outbox-sequence.svg)

[Mở HTML](html/11-outbox-sequence.html) · [PlantUML](plantuml/11-outbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Broker xác nhận?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Outbox Publisher → PostgreSQL | FOR UPDATE SKIP LOCKED; claim_generation |
| Trước điều kiện | PostgreSQL → Outbox Publisher | Row và ownership còn hiệu lực |
| Trước điều kiện | Outbox Publisher → RabbitMQ | Persistent message; mandatory route |
| CÓ | RabbitMQ → Outbox Publisher | Ack và không returned |
| CÓ | Outbox Publisher → PostgreSQL | published_at chỉ với live generation |
| CÓ | RabbitMQ → Job Consumer | Có thể lặp cùng event ID |
| CÓ | Job Consumer → RabbitMQ | Sau xử lý/durable ingest phù hợp consumer |
| KHÔNG | Outbox Publisher → PostgreSQL | Nack/return/timeout; quá lượt NEEDS_ATTENTION |

## Ràng buộc và ngoại lệ

- At-least-once, không tuyên bố exactly-once. Crash sau publish trước DB acknowledgment có thể phát lại.
- Broker unavailable không tiêu hết retry cho row chưa đụng; consumer phải tự chống lặp.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs:5](../../../src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs#L5)
- [src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs:24](../../../src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs#L24)
- [src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs:94](../../../src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs#L94)

---

# 12. Worker: claim, gọi AI và commit kết quả

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-3, FR-4, FR-24

## Activity

![Activity — Worker: claim, gọi AI và commit kết quả](svg/12-worker-activity.svg)

[Mở HTML](html/12-worker-activity.html) · [PlantUML](plantuml/12-worker-activity.puml)

## Sequence

![Sequence — Worker: claim, gọi AI và commit kết quả](svg/12-worker-sequence.svg)

[Mở HTML](html/12-worker-sequence.html) · [PlantUML](plantuml/12-worker-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Lần kiểm quyền đầu cho phép?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Analysis Worker | analysis.job.run; tenant/analysis/attempt binding |
| Trước điều kiện | Analysis Worker → DB + Private Blob | Live lease + fencing token; terminal job không chạy lại |
| Trước điều kiện | Analysis Worker → Profile API | ANALYSIS_READ trước tải original |
| CÓ | Analysis Worker → DB + Private Blob | Private object đã được tiếp nhận |
| CÓ | Analysis Worker → AI Core | POST /api/v1/analyze; service JWT; patient_id=null |
| CÓ | AI Core → Analysis Worker | Validate version/hash/geometry/null; reject mock |
| CÓ | Analysis Worker → Profile API | ANALYSIS_READ ngay trước commit |
| CÓ | Analysis Worker → DB + Private Blob | Chỉ khi hai lần quyền đều cho phép và fence còn sống: result + outbox; denial lần hai -> REJECTED, transient -> retry |
| CÓ | Analysis Worker → RabbitMQ | Sau transaction; cache update best effort |
| KHÔNG | Analysis Worker → DB + Private Blob | Authoritative denial: terminal failure/outbox |
| KHÔNG | Analysis Worker → RabbitMQ | Không tiếp tục AI cho quyền đã bị thu hồi |

## Ràng buộc và ngoại lệ

- Fencing token ngăn worker cũ commit sau lease hết hạn; Profile được kiểm hai lần.
- Không có general-purpose analysis inbox trong luồng này; persisted job identity và terminal checks chống chạy lại.
- Mock output bị giữ để điều tra, không commit kết quả giả.
- Nhánh chính trong hình là lần kiểm quyền đầu. Lần kiểm thứ hai vẫn có thể từ chối hoặc dependency lỗi; COMMIT CÓ ĐK không được thực hiện khi đó.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:62](../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L62)
- [src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs:26](../../../src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs#L26)
- [src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs:59](../../../src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs#L59)

---

# 13. AI tích hợp đã bật: mạch, AVR và DR

**Nhóm:** AI · **Phạm vi source:** `IMPLEMENTED_CONFIGURED_PROFILE` · **SRS:** FR-3, FR-4, FR-5

## Activity

![Activity — AI tích hợp đã bật: mạch, AVR và DR](svg/13-ai-inference-activity.svg)

[Mở HTML](html/13-ai-inference-activity.html) · [PlantUML](plantuml/13-ai-inference-activity.puml)

## Sequence

![Sequence — AI tích hợp đã bật: mạch, AVR và DR](svg/13-ai-inference-sequence.svg)

[Mở HTML](html/13-ai-inference-sequence.html) · [PlantUML](plantuml/13-ai-inference-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Ảnh đủ chất lượng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis Worker → FastAPI / Runtime | POST /api/v1/analyze; admission + pinned config |
| Trước điều kiện | FastAPI / Runtime → FastAPI / Runtime | Decode RGB; chất lượng ảnh; đúng modality |
| CÓ | FastAPI / Runtime → Frangi + AVR | Frangi trước; RRWNet RITE + LU-Net nếu integrated enabled |
| CÓ | Frangi + AVR → FastAPI / Runtime | AVR đo được hoặc null + unavailable_reason |
| CÓ | FastAPI / Runtime → ResNet34 A | FOV pad384; verified A checkpoint |
| CÓ | ResNet34 A → FastAPI / Runtime | DR/NO_DR + xác suất nghiên cứu; Grad-CAM384 |
| CÓ | FastAPI / Runtime → Analysis Worker | Research payload; risk_available=false |
| KHÔNG | FastAPI / Runtime → Analysis Worker | HTTP 422; worker ghi LOW_QUALITY |

## Ràng buộc và ngoại lệ

- Toàn bộ hình này có tiền điều kiện AURA_INTEGRATED_RESEARCH_ENABLED=true. Nhánh plain Frangi của endpoint là cấu hình khác, không được đồng nhất với luồng này.
- Luồng đầy đủ cần AURA_INTEGRATED_RESEARCH_ENABLED=true, như cấu hình demo; plain Frangi không chạy toàn bộ nhánh.
- AVR không đủ sáu động mạch và sáu tĩnh mạch: measurement_available=false; AVR/CRAE/CRVE=null; vẫn chạy DR và có thể COMPLETED.
- NO_DR không đồng nghĩa mắt khỏe/nguy cơ thấp. Không phân độ ICDR 5 mức bằng ResNet34 A.
- AI Core trả bằng chứng DR/AVR; ClinicalDecisionSupport tại Analysis API mới dựng nhận định DR nghiên cứu theo hash/model/geometry. clinicalRiskAvailable=false; RET V2 chưa được promote.

## Truy vết mã nguồn

- [src/ai-core/app/main.py:530](../../../src/ai-core/app/main.py#L530)
- [src/ai-core/app/services/integrated_inference.py:23](../../../src/ai-core/app/services/integrated_inference.py#L23)
- [src/ai-core/app/services/avr_service.py:299](../../../src/ai-core/app/services/avr_service.py#L299)
- [src/ai-core/app/services/dr_aptos_service.py:13](../../../src/ai-core/app/services/dr_aptos_service.py#L13)

---

# 14. Lỗi AI, retry và trạng thái kết thúc

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-3, FR-24

## Activity

![Activity — Lỗi AI, retry và trạng thái kết thúc](svg/14-worker-retry-activity.svg)

[Mở HTML](html/14-worker-retry-activity.html) · [PlantUML](plantuml/14-worker-retry-activity.puml)

## Sequence

![Sequence — Lỗi AI, retry và trạng thái kết thúc](svg/14-worker-retry-sequence.svg)

[Mở HTML](html/14-worker-retry-sequence.html) · [PlantUML](plantuml/14-worker-retry-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Transient còn lượt?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis Worker → AI Core | HTTP deadline; 429 Retry-After trong cùng call |
| Trước điều kiện | AI Core → Analysis Worker | 422 hoặc timeout/network/503/5xx |
| CÓ | Analysis Worker → Analysis DB | Current attempt RETRY_READY; next QUEUED + delayed outbox |
| CÓ | Analysis Worker → RabbitMQ | ACK delivery hiện tại sau durable retry |
| CÓ | Analysis DB → RabbitMQ | Outbox publisher phát analysis.job.run trễ, không chặn ACK delivery hiện tại |
| KHÔNG | Analysis Worker → Analysis DB | 422 -> LOW_QUALITY; hết transient hoặc lỗi khác -> FAILED |
| KHÔNG | Analysis DB → RabbitMQ | Outbox analysis.failed để release/notification |

## Ràng buộc và ngoại lệ

- HTTP 429 không tự tạo inference attempt mới; client retry trong deadline hiện tại.
- Hiện worker map mọi AI 422 thành LOW_QUALITY, kể cả một số schema/mode error; đây là hành vi source cần biết.
- AVR_UNAVAILABLE là output hợp lệ, không đi vào nhánh retry này.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Services/AiHttpClient.cs:45](../../../src/services/Aura.Worker.Analysis/Services/AiHttpClient.cs#L45)
- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:205](../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L205)
- [src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs:127](../../../src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs#L127)

---

# 15. Xem kết quả, lịch sử và ảnh chú thích

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-3, FR-4, FR-6, FR-13, FR-14, FR-17, FR-18

## Activity

![Activity — Xem kết quả, lịch sử và ảnh chú thích](svg/15-history-results-activity.svg)

[Mở HTML](html/15-history-results-activity.html) · [PlantUML](plantuml/15-history-results-activity.puml)

## Sequence

![Sequence — Xem kết quả, lịch sử và ảnh chú thích](svg/15-history-results-sequence.svg)

[Mở HTML](html/15-history-results-sequence.html) · [PlantUML](plantuml/15-history-results-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Còn quyền trên case?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Patient / Doctor / Web → Analysis API | GET /api/v1/analyses/{analysisId} |
| Trước điều kiện | Analysis API → Profile API | Quyền hiện hành và owner/tenant binding |
| CÓ | Analysis API → DB + Private Blob | Result/review version và metadata |
| CÓ | Analysis API → Patient / Doctor / Web | Processing/review status; AVR null không thành 0 |
| CÓ | Patient / Doctor / Web → Analysis API | GET /api/v1/analyses/patients/{patientId}/history |
| CÓ | Patient / Doctor / Web → Analysis API | GET /analyses/{id}/files/{fileId}/access rồi /content |
| CÓ | Analysis API → Profile API | Kiểm lại quyền trước stream và audit |
| CÓ | Analysis API → Patient / Doctor / Web | Không trả SAS/public object key |
| KHÔNG | Analysis API → Patient / Doctor / Web | 403/404; không lộ bản ghi ngoài phạm vi |

## Ràng buộc và ngoại lệ

- History toàn patient cần patient-wide assignment; case-only assignment không cấp quyền lịch sử toàn bộ.
- Cursor beforeId + limit, đọc limit+1 để xác định trang tiếp; UI cần giữ model/config của từng kết quả.
- Artifact GRAD_CAM theo FOV384, không kéo geometry crop224 lịch sử thành full-native.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs:82](../../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs#L82)
- [src/services/AURA.Analysis.Api/Upload/PatientHistoryService.cs:18](../../../src/services/AURA.Analysis.Api/Upload/PatientHistoryService.cs#L18)
- [src/services/AURA.Analysis.Api/Upload/FileAccessService.cs:61](../../../src/services/AURA.Analysis.Api/Upload/FileAccessService.cs#L61)

---

# 16. Bác sĩ đánh giá kết quả với version binding

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-14, FR-15, FR-16

## Activity

![Activity — Bác sĩ đánh giá kết quả với version binding](svg/16-doctor-review-activity.svg)

[Mở HTML](html/16-doctor-review-activity.html) · [PlantUML](plantuml/16-doctor-review-activity.puml)

## Sequence

![Sequence — Bác sĩ đánh giá kết quả với version binding](svg/16-doctor-review-sequence.svg)

[Mở HTML](html/16-doctor-review-sequence.html) · [PlantUML](plantuml/16-doctor-review-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Các phiên bản còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Web → Analysis API | GET /api/v1/doctor/worklist; clinicContextId |
| Trước điều kiện | Analysis API → Profile API | DOCTOR role + current assignment |
| Trước điều kiện | Analysis API → Doctor / Web | Kết quả AI bất biến + nhận định DR có pin hash/model/geometry; clinicalRiskAvailable=false; score chưa hiệu chuẩn không là nguy cơ bệnh hệ thống |
| Trước điều kiện | Doctor / Web → Analysis API | POST /api/v1/doctor/analyses/{analysisId}/reviews; baseVersion + clinicalReview(aiResultVersion, cdsVersion, drFinding, conclusion, recommendation) |
| Trước điều kiện | Analysis API → Profile API | Sau POST review: resolve lại DOCTOR_REVIEW, không tái dùng worklist grant |
| Trước điều kiện | Analysis API → Analysis DB | COMPLETED + latest result; khóa baseVersion, aiResultVersion và cdsVersion; mismatch trả409 |
| CÓ | Analysis API → Analysis DB | Immutable review gắn AI result; image review_status REVIEWED |
| CÓ | Analysis API → Doctor / Web | Kết quả review không ghi đè AI result |
| KHÔNG | Analysis API → Doctor / Web | 409 ERR_CONCURRENT_REVIEW; không last-write-wins |

## Ràng buộc và ngoại lệ

- Approve và correction đều ghi image.review_status=REVIEWED; PDF/report projection mới diễn giải correction thành CORRECTION_REQUIRED.
- Nhánh DR nghiên cứu nhận clinicalReview; correction cần reason. correctedRiskLevel chỉ dùng khi thực sự có clinical risk. Bác sĩ có thể bổ sung ICDR; AI không tự phân độ hoặc sinh nhãn bác sĩ.
- Repository review không phát analysis.reviewed outbox event; sơ đồ không thêm event này.
- Worklist tìm tên qua Profile trong phạm vi phân công trước phân trang; cursor gắn doctor/clinic/hash query. Backend recheck từng ca và không dùng consent worklist cũ để lưu review.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs:56](../../../src/services/AURA.Analysis.Api/Upload/DoctorReviewService.cs#L56)
- [src/services/AURA.Analysis.Api/Upload/PostgresDoctorReviewRepository.cs:81](../../../src/services/AURA.Analysis.Api/Upload/PostgresDoctorReviewRepository.cs#L81)
- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:95](../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L95)
- [src/services/AURA.Analysis.Api/Upload/ClinicalDecisionSupport.cs:26](../../../src/services/AURA.Analysis.Api/Upload/ClinicalDecisionSupport.cs#L26)

---

# 17. Tạo PDF/CSV/ZIP và tải snapshot bảo vệ

**Nhóm:** Kết quả · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-7, FR-26

## Activity

![Activity — Tạo PDF/CSV/ZIP và tải snapshot bảo vệ](svg/17-report-snapshot-activity.svg)

[Mở HTML](html/17-report-snapshot-activity.html) · [PlantUML](plantuml/17-report-snapshot-activity.puml)

## Sequence

![Sequence — Tạo PDF/CSV/ZIP và tải snapshot bảo vệ](svg/17-report-snapshot-sequence.svg)

[Mở HTML](html/17-report-snapshot-sequence.html) · [PlantUML](plantuml/17-report-snapshot-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Nguồn/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Analysis API | POST /api/v1/analyses/{analysisId}/reports hoặc /batches/{id}/reports |
| Trước điều kiện | Analysis API → Profile API | Analysis/batch authority hiện hành |
| Trước điều kiện | Analysis API → DB + Private Blob | Result/review versions; original/overlay SHA |
| CÓ | Analysis API → DB + Private Blob | Render PDF/CSV/ZIP; private bytes + metadata expiry 15 phút |
| CÓ | Analysis API → Người dùng / Web | Protected API URL; không public SAS |
| CÓ | Người dùng / Web → Analysis API | GET /api/v1/reports/{reportId}/content |
| CÓ | Analysis API → Profile API | Requester/clinic/expiry và authority hiện hành |
| CÓ | Analysis API → Người dùng / Web | Audit thành công rồi stream bytes |
| KHÔNG | Analysis API → Người dùng / Web | Nguồn đã đổi/chưa terminal/không có result; nêu lỗi |

## Ràng buộc và ngoại lệ

- Report expiry không làm mất AI result gốc; người có quyền có thể tạo snapshot mới.
- Lost DB acknowledgment không được xóa blob có thể đã được tham chiếu.
- DICOM/FHIR chưa triển khai; không gắn nhãn PDF/CSV là định dạng y tế chuẩn đó.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:63](../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L63)
- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:240](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L240)

---

# 18. Chọn gói dịch vụ và tạo đơn hàng

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-11, FR-12, FR-28

## Activity

![Activity — Chọn gói dịch vụ và tạo đơn hàng](svg/18-purchase-order-activity.svg)

[Mở HTML](html/18-purchase-order-activity.html) · [PlantUML](plantuml/18-purchase-order-activity.puml)

## Sequence

![Sequence — Chọn gói dịch vụ và tạo đơn hàng](svg/18-purchase-order-sequence.svg)

[Mở HTML](html/18-purchase-order-sequence.html) · [PlantUML](plantuml/18-purchase-order-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Giá/key còn hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người mua / Web → Billing API | GET /api/v1/billing/packages |
| Trước điều kiện | Billing API → Người mua / Web | Active package + priceVersionId |
| Trước điều kiện | Người mua / Web → Billing API | POST /api/v1/billing/orders; UUID Idempotency-Key |
| Trước điều kiện | Billing API → Profile Authority | Resolve authoritative tenant/owner |
| Trước điều kiện | Billing API → Billing DB | Read active price version và idempotency fingerprint trước khi insert order |
| CÓ | Billing API → Billing DB | Price/name/credit/environment snapshot bất biến |
| CÓ | Billing API → Người mua / Web | New/replayed order; Web tới /billing/pay/{orderId} |
| KHÔNG | Billing API → Người mua / Web | ERR_PRICE_VERSION_CHANGED hoặc ERR_IDEMPOTENCY_CONFLICT |

## Ràng buộc và ngoại lệ

- Web giữ nguyên intent key nếu POST kết quả chưa rõ; không tự tạo key mới gây đơn trùng.
- Order lưu snapshot giá; admin đổi giá sau đó không sửa đơn đã tạo.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Services/OrderService.cs:39](../../../src/services/AURA.Billing.Api/Services/OrderService.cs#L39)
- [src/services/AURA.Billing.Api/Data/OrderRepository.cs:141](../../../src/services/AURA.Billing.Api/Data/OrderRepository.cs#L141)
- [src/web/aura-web/src/pages/billing/BillingPage.tsx:117](../../../src/web/aura-web/src/pages/billing/BillingPage.tsx#L117)

---

# 19. Thanh toán Sandbox và cộng credit một lần

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-11, FR-12, FR-28

## Activity

![Activity — Thanh toán Sandbox và cộng credit một lần](svg/19-sandbox-payment-activity.svg)

[Mở HTML](html/19-sandbox-payment-activity.html) · [PlantUML](plantuml/19-sandbox-payment-activity.puml)

## Sequence

![Sequence — Thanh toán Sandbox và cộng credit một lần](svg/19-sandbox-payment-sequence.svg)

[Mở HTML](html/19-sandbox-payment-sequence.html) · [PlantUML](plantuml/19-sandbox-payment-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** SUCCESS hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người mua / Web → Billing API | POST /api/v1/billing/sandbox/pay; TEST order |
| Trước điều kiện | Billing API → Billing API | Cùng callback processor như /billing/payments/callback |
| Trước điều kiện | Billing API → Redis Lock | Redis lock + DB row lock |
| CÓ | Billing API → Billing DB | Order COMPLETED + payment SUCCESS + CREDIT ledger + wallet |
| CÓ | Billing API → Payment Outbox | Payment obligation trong cùng commit |
| CÓ | Billing API → Người mua / Web | Replay đơn COMPLETED không cộng credit lần hai |
| KHÔNG | Billing API → Billing DB | PENDING giữ nguyên; FAILED/mismatch có thể CANCELLED |
| KHÔNG | Billing API → Người mua / Web | Sandbox trả HTTP 200 kèm domain outcome; callback trực tiếp trả 409 khi contention |

## Ràng buộc và ngoại lệ

- Đây là SANDBOX_MOCK trong môi trường TEST; không phải cổng ngân hàng LIVE.
- HMAC ký timestamp nhưng code hiện không kiểm freshness của timestamp; không mô tả anti-replay theo thời gian chưa có.
- Idempotent DB transition ngăn cộng credit hai lần cho order COMPLETED.
- Trước khi mô phỏng Sandbox: current account + BILLING_MANAGE + authoritative tenant matching được kiểm. HMAC không thay purchaser authorization.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Program.cs:434](../../../src/services/AURA.Billing.Api/Program.cs#L434)
- [src/services/AURA.Billing.Api/Services/OrderService.cs:89](../../../src/services/AURA.Billing.Api/Services/OrderService.cs#L89)
- [src/services/AURA.Billing.Api/Data/OrderRepository.cs:201](../../../src/services/AURA.Billing.Api/Data/OrderRepository.cs#L201)

---

# 20. Reserve, capture và release credit phân tích

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Reserve, capture và release credit phân tích](svg/20-credit-settlement-activity.svg)

[Mở HTML](html/20-credit-settlement-activity.html) · [PlantUML](plantuml/20-credit-settlement-activity.puml)

## Sequence

![Sequence — Reserve, capture và release credit phân tích](svg/20-credit-settlement-sequence.svg)

[Mở HTML](html/20-credit-settlement-sequence.html) · [PlantUML](plantuml/20-credit-settlement-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Có credit và đúng generation?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis API → Billing API | POST /internal/v1/billing/reservations; UUID key |
| Trước điều kiện | Billing API → Profile Authority | Authoritative ANALYSIS_CREATE, tenant và actor |
| CÓ | Billing API → Billing DB | Wallet -1; RESERVE ledger -1; generation hợp lệ |
| CÓ | Billing API → Analysis API | ReservationId + generation |
| CÓ | Analysis API → Billing API | Capture/release có bằng chứng authoritative outcome |
| CÓ | Billing API → Billing DB | CAPTURE ledger 0 hoặc RELEASE wallet +1 |
| CÓ | Billing API → Analysis API | Same key/payload replay an toàn |
| KHÔNG | Billing API → Analysis API | 402 thiếu credit; 409 generation/key/state conflict |

## Ràng buộc và ngoại lệ

- Reserve đã trừ credit; capture không trừ lần nữa. Release chỉ cộng lại reservation đang RESERVED.
- Terminal settlement thực tế qua inbox/Analysis resolver (hình tiếp theo); direct compensation chỉ dùng trong abort có bằng chứng.
- Các route capture/release trực tiếp kiểm service scope, key và binding. Luồng terminal event dùng inbox/resolver để lấy authoritative outcome; không tuyên bố mọi route trực tiếp tự gọi resolver.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:40](../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L40)
- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:657](../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L657)
- [src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs:163](../../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs#L163)

---

# 21. Inbox đối soát tài chính từ terminal event

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Inbox đối soát tài chính từ terminal event](svg/21-settlement-inbox-activity.svg)

[Mở HTML](html/21-settlement-inbox-activity.html) · [PlantUML](plantuml/21-settlement-inbox-activity.puml)

## Sequence

![Sequence — Inbox đối soát tài chính từ terminal event](svg/21-settlement-inbox-sequence.svg)

[Mở HTML](html/21-settlement-inbox-sequence.html) · [PlantUML](plantuml/21-settlement-inbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Outcome đủ bằng chứng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Billing Worker | analysis.completed/failed |
| Trước điều kiện | Billing Worker → Billing DB / Inbox | Unique consumer/event; hash payload |
| Trước điều kiện | Billing Worker → RabbitMQ | ACK sau ingest, chưa chờ settlement |
| Trước điều kiện | Billing Worker → Analysis Resolver | POST /internal/v1/analysis/settlements/resolve |
| CÓ | Analysis Resolver → Billing Worker | Bound tenant/analysis/reservation/generation; nonmock |
| CÓ | Billing Worker → Billing DB / Inbox | Capture/release + complete inbox cùng transaction |
| KHÔNG | Analysis Resolver → Billing Worker | Active/dependency/inconsistent outcome |
| KHÔNG | Billing Worker → Billing DB / Inbox | Backoff; age chỉ chọn candidate, không tự refund |

## Ràng buộc và ngoại lệ

- Event chỉ là trigger; quyết định tiền dựa resolver authoritative, không tin payload để debit/refund.
- NO_RESERVATION -> IGNORED; inconsistent/mock -> HOLD; đối soát stale cũng cần terminal evidence.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs:85](../../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs#L85)
- [src/services/AURA.Billing.Api/Data/SettlementInboxRepository.cs:288](../../../src/services/AURA.Billing.Api/Data/SettlementInboxRepository.cs#L288)
- [src/services/AURA.Billing.Api/Services/StaleReservationReconciliationService.cs:39](../../../src/services/AURA.Billing.Api/Services/StaleReservationReconciliationService.cs#L39)

---

# 22. Hoàn credit có bằng chứng và chống lặp

**Nhóm:** Thanh toán · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-12, FR-27

## Activity

![Activity — Hoàn credit có bằng chứng và chống lặp](svg/22-refund-activity.svg)

[Mở HTML](html/22-refund-activity.html) · [PlantUML](plantuml/22-refund-activity.puml)

## Sequence

![Sequence — Hoàn credit có bằng chứng và chống lặp](svg/22-refund-sequence.svg)

[Mở HTML](html/22-refund-sequence.html) · [PlantUML](plantuml/22-refund-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Refund được phép?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Admin / Analysis → Billing API | POST /api/v1/admin/billing/reservations/batch-refund hoặc internal |
| Trước điều kiện | Billing API → Analysis Resolver | Internal phải resolve exact terminal RELEASE; admin audit alternative |
| CÓ | Billing API → Billing DB | Sorted IDs; derived per-item idempotency key |
| CÓ | Billing API → Billing DB | RESERVED -> RELEASED; CAPTURED append ADJUSTMENT |
| CÓ | Billing API → Admin / Analysis | Per-item: RELEASED / REFUNDED / ALREADY_REFUNDED / ALREADY_RELEASED |
| KHÔNG | Billing API → Admin / Analysis | Internal preflight lỗi -> từ chối toàn batch trước mutation; per-item results sau preflight/repository/admin path |

## Ràng buộc và ngoại lệ

- Refund CAPTURED giữ reservation ở CAPTURED và thêm ADJUSTMENT; không đổi state thành RELEASED.
- Mỗi reservation refund full units; không phải hoàn tiền ngân hàng. Một REFUND adjustment ngăn refund lại bằng key mới.
- Internal preflight abort toàn request khi thiếu reservation/scope/evidence hoặc evidence mismatch; không tự bỏ qua item sai rồi vẫn refund các item còn lại ở giai đoạn này.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/Program.cs:724](../../../src/services/AURA.Billing.Api/Program.cs#L724)
- [src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs:285](../../../src/services/AURA.Billing.Api/Data/CreditReservationRepository.cs#L285)

---

# 23. Chat: gửi REST, nhận SignalR và chống lặp

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-10, FR-20

## Activity

![Activity — Chat: gửi REST, nhận SignalR và chống lặp](svg/23-consultation-chat-activity.svg)

[Mở HTML](html/23-consultation-chat-activity.html) · [PlantUML](plantuml/23-consultation-chat-activity.puml)

## Sequence

![Sequence — Chat: gửi REST, nhận SignalR và chống lặp](svg/23-consultation-chat-sequence.svg)

[Mở HTML](html/23-consultation-chat-sequence.html) · [PlantUML](plantuml/23-consultation-chat-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Còn quyền gửi?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Patient / Doctor Web → Notification REST / Hub | POST /api/v1/consultations; Idempotency-Key |
| Trước điều kiện | Notification REST / Hub → Profile Authority | CONSULTATION_CREATE/JOIN; exact patient/doctor/assignment |
| Trước điều kiện | Patient / Doctor Web → Notification REST / Hub | POST /api/v1/consultations/{id}/messages; clientMessageId |
| CÓ | Notification REST / Hub → Profile Authority | Kiểm current CONSULTATION_SEND |
| CÓ | Notification REST / Hub → Notification DB | Replay trước quota; message + outbox trong transaction |
| CÓ | Notification REST / Hub → Web người nhận | MessagePersisted sau reauthorize recipient |
| CÓ | Notification REST / Hub → Patient / Doctor Web | Replay cùng ID/text không tạo message mới |
| CÓ | Web người nhận → Notification REST / Hub | POST .../{id}/read; cursor chỉ tiến |
| KHÔNG | Notification REST / Hub → Patient / Doctor Web | REST từ chối; hub monitor rời nhóm/ngắt kết nối |

## Ràng buộc và ngoại lệ

- Frontend gửi/mark-read qua REST kể cả khi SignalR live; SignalR dùng Join và sự kiện.
- Reconnect rejoin rồi đọc lịch sử, merge messageId; giữ clientMessageId để xử lý lost acknowledgment.
- Monitor quyền/token khoảng 1s; khi revoke UI xóa dữ liệu/draft. Quyền không rõ bị fail closed.
- Consultation yêu cầu patient-account linkage đã tồn tại; không suy ra có luồng tự link clinic patient.
- Notification outbox được tạo cho mọi message mới, không chỉ khi người nhận offline.

## Truy vết mã nguồn

- [src/services/AURA.Notification.Api/ConsultationEndpoints.cs:10](../../../src/services/AURA.Notification.Api/ConsultationEndpoints.cs#L10)
- [src/services/AURA.Notification.Api/ConsultationService.cs:96](../../../src/services/AURA.Notification.Api/ConsultationService.cs#L96)
- [src/services/AURA.Notification.Api/ConsultationRepository.cs:181](../../../src/services/AURA.Notification.Api/ConsultationRepository.cs#L181)
- [src/web/aura-web/src/hooks/useConsultationThread.ts:224](../../../src/web/aura-web/src/hooks/useConsultationThread.ts#L224)

---

# 24. Từ sự kiện đến inbox và giao FCM

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-9, FR-29

## Activity

![Activity — Từ sự kiện đến inbox và giao FCM](svg/24-notification-events-activity.svg)

[Mở HTML](html/24-notification-events-activity.html) · [PlantUML](plantuml/24-notification-events-activity.puml)

## Sequence

![Sequence — Từ sự kiện đến inbox và giao FCM](svg/24-notification-events-sequence.svg)

[Mở HTML](html/24-notification-events-sequence.html) · [PlantUML](plantuml/24-notification-events-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Authority hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Notification Worker | analysis.completed/failed, batch.completed, billing.payment.success |
| Trước điều kiện | Notification Worker → Analysis / Billing | Notification-context resolver; không tin recipient trong payload |
| CÓ | Analysis / Billing → Notification Worker | Đúng tenant/state/IDs; active recipients |
| CÓ | Notification Worker → Notification DB | Unique account/event; transaction bền vững |
| CÓ | Notification Worker → RabbitMQ | Sau durable ingest |
| CÓ | Notification Worker → FCM Provider | Current device; template trung tính; lease token |
| CÓ | FCM Provider → Notification Worker | Success hoặc transient/terminal failure |
| KHÔNG | Notification Worker → RabbitMQ | Dependency/storage retry; malformed/denied dead-letter |

## Ràng buộc và ngoại lệ

- FCM accepted khác device receipt, browser display và application read receipt.
- Job lease chống stale completion; token unregistered được gỡ có điều kiện; transient backoff và dead-letter có giới hạn.
- Nội dung push trung tính, không đưa PHI vào title/body. Admin-decision polling chỉ lưu inbox, không mặc định FCM.

## Truy vết mã nguồn

- [src/services/AURA.Notification.Api/NotificationEventConsumer.cs:147](../../../src/services/AURA.Notification.Api/NotificationEventConsumer.cs#L147)
- [src/services/AURA.Notification.Api/NotificationInboxRepository.cs:62](../../../src/services/AURA.Notification.Api/NotificationInboxRepository.cs#L62)
- [src/services/AURA.Notification.Api/NotificationDeliveryWorker.cs:35](../../../src/services/AURA.Notification.Api/NotificationDeliveryWorker.cs#L35)

---

# 25. Bật push, nhận nền và mở thông báo an toàn

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-9, FR-39

## Activity

![Activity — Bật push, nhận nền và mở thông báo an toàn](svg/25-push-inbox-activity.svg)

[Mở HTML](html/25-push-inbox-activity.html) · [PlantUML](plantuml/25-push-inbox-activity.puml)

## Sequence

![Sequence — Bật push, nhận nền và mở thông báo an toàn](svg/25-push-inbox-sequence.svg)

[Mở HTML](html/25-push-inbox-sequence.html) · [PlantUML](plantuml/25-push-inbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Permission granted?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Browser / SW | Hành động người dùng gọi permission API |
| Trước điều kiện | Browser / SW → Người dùng / Web | granted/denied/default |
| CÓ | Browser / SW → FCM | Firebase token cho service worker |
| CÓ | Người dùng / Web → Notification API | POST /api/v1/notifications/devices; current account |
| CÓ | FCM → Browser / SW | Foreground toast; background SDK/SW display |
| CÓ | Browser / SW → Người dùng / Web | Allowlist same-origin target; ProtectedRoute yêu cầu login |
| CÓ | Người dùng / Web → Notification API | GET /api/v1/notifications/inbox; POST .../{id}/read |
| KHÔNG | Người dùng / Web → Người dùng / Web | Hiển thị lý do; không giả định có token |

## Ràng buộc và ngoại lệ

- Click không cấp quyền truy cập. API đích luôn kiểm current resource authority; hết phiên về login.
- Open link và mark-read là hai hành động khác; inbox read_at idempotent.
- Cài đặt hiện quản lý subscription/token thiết bị; chưa có API lưu tùy chọn mọi kênh thông báo.

## Truy vết mã nguồn

- [src/web/aura-web/src/components/NotificationSettings.tsx:209](../../../src/web/aura-web/src/components/NotificationSettings.tsx#L209)
- [src/web/aura-web/src/firebase/firebaseMessagingWorker.js:16](../../../src/web/aura-web/src/firebase/firebaseMessagingWorker.js#L16)
- [src/web/aura-web/src/firebase/notificationNavigation.ts:28](../../../src/web/aura-web/src/firebase/notificationNavigation.ts#L28)
- [src/services/AURA.Notification.Api/Program.cs:467](../../../src/services/AURA.Notification.Api/Program.cs#L467)

---

# 26. Dashboard, thống kê và xu hướng theo quyền

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-17, FR-21, FR-25, FR-27, FR-35, FR-36

## Activity

![Activity — Dashboard, thống kê và xu hướng theo quyền](svg/26-analytics-activity.svg)

[Mở HTML](html/26-analytics-activity.html) · [PlantUML](plantuml/26-analytics-activity.puml)

## Sequence

![Sequence — Dashboard, thống kê và xu hướng theo quyền](svg/26-analytics-sequence.svg)

[Mở HTML](html/26-analytics-sequence.html) · [PlantUML](plantuml/26-analytics-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Scope được cấp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Clinic / Admin → Analysis Analytics | Clinic/admin/doctor summary hoặc patient trends |
| Trước điều kiện | Analysis Analytics → Profile Authority | Resolve ANALYTICS authority; finite patient IDs |
| CÓ | Analysis Analytics → Analysis DB | Filter tenant/patient/window; missing AVR và quality riêng |
| CÓ | Analysis Analytics → Billing API | Owner summary theo quyền; chỉ scope phù hợp |
| CÓ | Analysis Analytics → Doctor / Clinic / Admin | Counts/coverage/trends + source versions |
| KHÔNG | Analysis Analytics → Doctor / Clinic / Admin | 403; thiếu authority/dependency 503, không global fallback |

## Ràng buộc và ngoại lệ

- Endpoints: /api/v1/analytics/clinics/{clinicId}/summary, /api/v1/admin/analytics/summary, /api/v1/doctors/me/summary và /api/v1/analyses/patients/{patientId}/trends.
- Xu hướng không trộn model/config thiếu provenance; AVR null không tính thành 0 hay LOW.
- Thống kê không chứng minh tỷ lệ chính xác hoặc SLA AI; scientific/latency gates giữ riêng.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalyticsEndpoints.cs:12](../../../src/services/AURA.Analysis.Api/Http/AnalyticsEndpoints.cs#L12)
- [src/services/AURA.Analysis.Api/Analytics/AnalyticsService.cs:1](../../../src/services/AURA.Analysis.Api/Analytics/AnalyticsService.cs#L1)
- [src/services/AURA.Analysis.Api/Analytics/AnalyticsAccessClient.cs:1](../../../src/services/AURA.Analysis.Api/Analytics/AnalyticsAccessClient.cs#L1)

---

# 27. Danh sách cảnh báo và xác nhận xử lý

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-5, FR-29

## Activity

![Activity — Danh sách cảnh báo và xác nhận xử lý](svg/27-alerts-activity.svg)

[Mở HTML](html/27-alerts-activity.html) · [PlantUML](plantuml/27-alerts-activity.puml)

## Sequence

![Sequence — Danh sách cảnh báo và xác nhận xử lý](svg/27-alerts-sequence.svg)

[Mở HTML](html/27-alerts-sequence.html) · [PlantUML](plantuml/27-alerts-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Cảnh báo trong scope?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic / Doctor Web → Analysis AlertService | GET /api/v1/clinics/{clinicId}/alerts |
| Trước điều kiện | Analysis AlertService → Profile Authority | Clinic/doctor current authorized scope |
| CÓ | Analysis AlertService → Alert Repository | Query bounded candidates và dữ liệu hợp lệ |
| CÓ | Analysis AlertService → Clinic / Doctor Web | Cursor; không suy missing AVR thành low risk |
| CÓ | Clinic / Doctor Web → Analysis AlertService | PATCH /api/v1/clinics/{clinicId}/alerts/{alertId} |
| CÓ | Analysis AlertService → Alert Repository | Kiểm quyền hiện hành; ACKNOWLEDGED/CLOSED |
| KHÔNG | Analysis AlertService → Clinic / Doctor Web | Không được cập nhật/read ngoài scope |

## Ràng buộc và ngoại lệ

- Cảnh báo dựa dữ liệu/quy tắc được phép và provenance; không hứa có nguy cơ lâm sàng khi integrated risk_available=false.
- Luồng list/ack không tự chứng minh một hệ thống cảnh báo sức khỏe đa bệnh đã được kiểm định.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AlertEndpoints.cs:11](../../../src/services/AURA.Analysis.Api/Http/AlertEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Alerts/AlertService.cs:1](../../../src/services/AURA.Analysis.Api/Alerts/AlertService.cs#L1)

---

# 28. Quản trị tài khoản, vai trò và doctor capability

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-31, FR-32

## Activity

![Activity — Quản trị tài khoản, vai trò và doctor capability](svg/28-admin-accounts-activity.svg)

[Mở HTML](html/28-admin-accounts-activity.html) · [PlantUML](plantuml/28-admin-accounts-activity.puml)

## Sequence

![Sequence — Quản trị tài khoản, vai trò và doctor capability](svg/28-admin-accounts-sequence.svg)

[Mở HTML](html/28-admin-accounts-sequence.html) · [PlantUML](plantuml/28-admin-accounts-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Guard/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Identity API | GET /api/v1/admin/accounts |
| Trước điều kiện | Identity API → Identity DB | Filter/cursor trong phạm vi admin |
| Trước điều kiện | Identity API → System Admin | Account status/roles/version |
| Trước điều kiện | System Admin → Identity API | PATCH .../status hoặc .../roles; expectedVersion + reason |
| Trước điều kiện | Identity API → Identity DB | Recheck actor; chặn self-disable/self-demote/last admin |
| CÓ | Identity API → Identity DB | Atomic version/role/status và lifecycle audit |
| CÓ | Identity API → System Admin | 200; doctor capability dùng PUT riêng |
| KHÔNG | Identity API → System Admin | 400 self/last-admin guard; actor auth 403; stale version 409; DOCTOR capability route riêng |

## Ràng buộc và ngoại lệ

- DOCTOR global capability dùng PUT /api/v1/admin/accounts/{accountId}/doctor-capability; không thêm qua general roles patch.
- Disable backend account không gọi Firebase disable API ở các handler này; downstream current authority chặn truy cập.

## Truy vết mã nguồn

- [src/services/AURA.Identity.Api/Program.cs:386](../../../src/services/AURA.Identity.Api/Program.cs#L386)
- [src/services/AURA.Identity.Api/IdentityRepository.cs:319](../../../src/services/AURA.Identity.Api/IdentityRepository.cs#L319)
- [src/services/AURA.Identity.Api/IdentityRepository.cs:541](../../../src/services/AURA.Identity.Api/IdentityRepository.cs#L541)

---

# 29. Cập nhật cấu hình AI có version và smoke

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-33

## Activity

![Activity — Cập nhật cấu hình AI có version và smoke](svg/29-admin-ai-config-activity.svg)

[Mở HTML](html/29-admin-ai-config-activity.html) · [PlantUML](plantuml/29-admin-ai-config-activity.puml)

## Sequence

![Sequence — Cập nhật cấu hình AI có version và smoke](svg/29-admin-ai-config-sequence.svg)

[Mở HTML](html/29-admin-ai-config-sequence.html) · [PlantUML](plantuml/29-admin-ai-config-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Candidate smoke đạt?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Analysis API / Journal | GET /api/v1/admin/ai/config |
| Trước điều kiện | System Admin → Analysis API / Journal | PUT /api/v1/admin/ai/config; expectedVersion,manifest,hash,reason |
| Trước điều kiện | Analysis API / Journal → DB / Runtime State | Lưu command intent/key trước call |
| Trước điều kiện | Analysis API / Journal → AI Runtime Registry | PUT /internal/v1/ai/config; ai:config service JWT |
| CÓ | AI Runtime Registry → DB / Runtime State | Đúng manifest/hash/version; pin in-flight snapshot |
| CÓ | AI Runtime Registry → Analysis API / Journal | Command receipt đối soát khi lost ACK |
| CÓ | Analysis API / Journal → DB / Runtime State | Reconcile journal và audit theo receipt |
| CÓ | Analysis API / Journal → System Admin | 200 |
| KHÔNG | AI Runtime Registry → Analysis API / Journal | Unknown manifest 404; stale 409; smoke fail 503 |
| KHÔNG | Analysis API / Journal → System Admin | Giữ active config; không nhận arbitrary weights |

## Ràng buộc và ngoại lệ

- Không có public Analysis admin rollback route được map; rollback nội bộ/service có nhưng không vẽ nút web chưa có.
- Thao tác thay config/artifact đã đăng ký không đồng nghĩa training tự động hoặc promote tùy ý Kaggle.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AiConfigService.cs:361](../../../src/services/AURA.Analysis.Api/Upload/AiConfigService.cs#L361)
- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:201](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L201)
- [src/ai-core/app/services/runtime_registry.py:475](../../../src/ai-core/app/services/runtime_registry.py#L475)

---

# 30. Quản trị gói dịch vụ và phiên bản giá

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-34, FR-35

## Activity

![Activity — Quản trị gói dịch vụ và phiên bản giá](svg/30-admin-catalog-activity.svg)

[Mở HTML](html/30-admin-catalog-activity.html) · [PlantUML](plantuml/30-admin-catalog-activity.puml)

## Sequence

![Sequence — Quản trị gói dịch vụ và phiên bản giá](svg/30-admin-catalog-sequence.svg)

[Mở HTML](html/30-admin-catalog-sequence.html) · [PlantUML](plantuml/30-admin-catalog-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Version/key khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Billing API | GET /api/v1/admin/billing/packages |
| Trước điều kiện | System Admin → Billing API | POST .../{id}/price-versions; UUID key + reason + version |
| Trước điều kiện | Billing API → Billing DB | Advisory lock; replay fingerprint và version |
| CÓ | Billing API → Billing DB | Retire prior ACTIVE; insert ACTIVE + publication + audit |
| CÓ | Billing API → System Admin | 201 mới / 200 replay |
| KHÔNG | Billing API → System Admin | 409; không thay đổi giá tùy tiện |

## Ràng buộc và ngoại lệ

- Retire package qua PATCH .../{id}/status, hiện nhận RETIRED. Existing order giữ immutable price snapshot.
- Admin finance summary là read-only tổng hợp; không suy ra đã có payout hoặc bank refund.

## Truy vết mã nguồn

- [src/services/AURA.Billing.Api/BillingCatalogEndpoints.cs:22](../../../src/services/AURA.Billing.Api/BillingCatalogEndpoints.cs#L22)
- [src/services/AURA.Billing.Api/Data/PackageRepository.cs:128](../../../src/services/AURA.Billing.Api/Data/PackageRepository.cs#L128)

---

# 31. Phản hồi bác sĩ gắn đúng kết quả AI

**Nhóm:** Nghiên cứu · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-19

## Activity

![Activity — Phản hồi bác sĩ gắn đúng kết quả AI](svg/31-doctor-feedback-activity.svg)

[Mở HTML](html/31-doctor-feedback-activity.html) · [PlantUML](plantuml/31-doctor-feedback-activity.puml)

## Sequence

![Sequence — Phản hồi bác sĩ gắn đúng kết quả AI](svg/31-doctor-feedback-sequence.svg)

[Mở HTML](html/31-doctor-feedback-sequence.html) · [PlantUML](plantuml/31-doctor-feedback-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Snapshot còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Web → Analysis API | POST /api/v1/analyses/{analysisId}/feedback |
| Trước điều kiện | Analysis API → Profile Authority | Role + assignment hiện hành |
| Trước điều kiện | Analysis API → Analysis DB | Result ID/model/review version khớp current result |
| CÓ | Analysis API → Analysis DB | Lưu kind/comment cùng provenance |
| CÓ | Analysis API → Doctor / Web | 201 receipt |
| KHÔNG | Analysis API → Doctor / Web | 409 ERR_CONFLICT; không gắn phản hồi vào model sai |

## Ràng buộc và ngoại lệ

- Kinds: SEGMENTATION, VESSEL_TYPE, CALIBER, QUALITY, OTHER.
- Thu feedback không chạy retraining và không tự chuyển đầu ra máy thành nhãn bác sĩ/ground truth.
- Research export chỉ có summary ẩn danh, chặn raw mask khi chưa có nguồn chấp thuận. Feedback/comment và review TEST/SYNTHETIC không là bộ nhãn train; cần curator duyệt quyền dùng, nhãn và split rồi mới train/evaluate/rollout.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/FeedbackEndpoints.cs:11](../../../src/services/AURA.Analysis.Api/Http/FeedbackEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Feedback/FeedbackService.cs:18](../../../src/services/AURA.Analysis.Api/Feedback/FeedbackService.cs#L18)
- [src/services/AURA.Analysis.Api/Feedback/PostgresFeedbackRepository.cs:8](../../../src/services/AURA.Analysis.Api/Feedback/PostgresFeedbackRepository.cs#L8)

---

# 32. Xuất campaign và thống kê nghiên cứu

**Nhóm:** Nghiên cứu · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-7, FR-26, FR-30

## Activity

![Activity — Xuất campaign và thống kê nghiên cứu](svg/32-research-export-activity.svg)

[Mở HTML](html/32-research-export-activity.html) · [PlantUML](plantuml/32-research-export-activity.puml)

## Sequence

![Sequence — Xuất campaign và thống kê nghiên cứu](svg/32-research-export-sequence.svg)

[Mở HTML](html/32-research-export-sequence.html) · [PlantUML](plantuml/32-research-export-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Scope/consent hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người được cấp quyền → Analysis Export API | POST /api/v1/research/exports hoặc /campaigns/{id}/reports |
| Trước điều kiện | Analysis Export API → Profile Authority | RESEARCH_EXPORT hoặc CAMPAIGN_MANAGE; purpose |
| CÓ | Analysis Export API → DB + Private Blob | Đúng tenant/patient/result/model/config/review |
| CÓ | Analysis Export API → DB + Private Blob | Pseudonymize; safe CSV/PDF; private bytes + audit |
| CÓ | Analysis Export API → Người được cấp quyền | Export được render trong request; receipt có thể COMPLETED |
| CÓ | Người được cấp quyền → Analysis Export API | GET /api/v1/reports/{reportId}/content |
| CÓ | Analysis Export API → Profile Authority | Current scope vẫn bao phủ mọi snapshot patient |
| CÓ | Analysis Export API → Người được cấp quyền | Private report trong hạn |
| KHÔNG | Analysis Export API → Người được cấp quyền | includeMasks=true bị cấm; scope đổi/conflict hoặc không có quyền |

## Ràng buộc và ngoại lệ

- Research export là thống kê tối thiểu, không phải ảnh/mask training dataset hay job retraining.
- Giới hạn <500 authorized patient IDs và <=10000 rows; scope lạ không được tự fallback all-tenant.
- FR-19/30 chỉ được mô tả đúng phần code hiện có; không sửa trạng thái nghiệm thu SRS lịch sử.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/ExportEndpoints.cs:11](../../../src/services/AURA.Analysis.Api/Http/ExportEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Exports/ExportService.cs:51](../../../src/services/AURA.Analysis.Api/Exports/ExportService.cs#L51)

---

# 33. Yêu cầu xuất hoặc xóa dữ liệu cá nhân

**Nhóm:** Quyền riêng tư · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-37

## Activity

![Activity — Yêu cầu xuất hoặc xóa dữ liệu cá nhân](svg/33-privacy-activity.svg)

[Mở HTML](html/33-privacy-activity.html) · [PlantUML](plantuml/33-privacy-activity.puml)

## Sequence

![Sequence — Yêu cầu xuất hoặc xóa dữ liệu cá nhân](svg/33-privacy-sequence.svg)

[Mở HTML](html/33-privacy-sequence.html) · [PlantUML](plantuml/33-privacy-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Yêu cầu hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Chủ tài khoản → Profile / Orchestrator | POST /api/v1/privacy/requests |
| CÓ | Profile / Orchestrator → Privacy Store | Persist own request + optional idempotency key |
| CÓ | Profile / Orchestrator → Privacy Store | Lease và progress theo owner |
| CÓ | Profile / Orchestrator → Các owner service | analysis/billing/notification export hoặc erase theo service scope |
| CÓ | Các owner service → Profile / Orchestrator | Đúng account/service; data hoặc retention reasons |
| CÓ | Profile / Orchestrator → Privacy Store | Persist từng owner; retry không làm lại phần đã hoàn tất |
| CÓ | Profile / Orchestrator → Chủ tài khoản | GET /api/v1/privacy/requests/{requestId} |
| KHÔNG | Profile / Orchestrator → Chủ tài khoản | Payload/identity không hợp lệ; không tạo thao tác sai |

## Ràng buộc và ngoại lệ

- ERASE có thể PARTIAL vì retention hoặc owner chưa hoàn tất; không hứa xóa mọi ledger/audit bắt buộc giữ.
- Export được kiểm quyền owner và không phải chứng nhận HIPAA/GDPR.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/Privacy/PrivacyEndpoints.cs:16](../../../src/services/AURA.Profile.Api/Privacy/PrivacyEndpoints.cs#L16)
- [src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs:15](../../../src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs#L15)

---

# 34. Audit và mẫu thông báo an toàn

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-37, FR-39

## Activity

![Activity — Audit và mẫu thông báo an toàn](svg/34-audit-templates-activity.svg)

[Mở HTML](html/34-audit-templates-activity.html) · [PlantUML](plantuml/34-audit-templates-activity.puml)

## Sequence

![Sequence — Audit và mẫu thông báo an toàn](svg/34-audit-templates-sequence.svg)

[Mở HTML](html/34-audit-templates-sequence.html) · [PlantUML](plantuml/34-audit-templates-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Nội dung/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Profile Audit API | GET /api/v1/admin/audit-events |
| Trước điều kiện | Profile Audit API → System Admin | Role/scope/filter/cursor có quyền |
| Trước điều kiện | System Admin → Notification API | GET /api/v1/admin/notification-templates |
| Trước điều kiện | System Admin → Notification API | PUT .../{templateId}; expectedVersion + reason |
| CÓ | Notification API → Owned DBs | Allowlisted neutral title/body; optimistic version + audit |
| CÓ | Notification API → System Admin | Template version mới; enabled chi phối push |
| KHÔNG | Notification API → System Admin | 400 unsafe content; 409 version conflict |

## Ràng buộc và ngoại lệ

- Audit read/content là quyền riêng; SYSTEM_ADMIN không có wildcard xem mọi ảnh PHI.
- Tắt template chặn push theo template nhưng không xóa inbox đã lưu. Không trộn audit log với dữ liệu chẩn đoán.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/AuditEndpoints.cs:54](../../../src/services/AURA.Profile.Api/AuditEndpoints.cs#L54)
- [src/services/AURA.Notification.Api/PushTemplates.cs:83](../../../src/services/AURA.Notification.Api/PushTemplates.cs#L83)
- [src/common/AURA.Common.Audit/AuditPublisher.cs:1](../../../src/common/AURA.Common.Audit/AuditPublisher.cs#L1)

---

# 35. Camera/NiFi: tiếp nhận ảnh bằng service principal

**Nhóm:** Tích hợp · **Phạm vi source:** `OPTIONAL_PROFILE` · **SRS:** FR-2, FR-24

## Activity

![Activity — Camera/NiFi: tiếp nhận ảnh bằng service principal](svg/35-camera-activity.svg)

[Mở HTML](html/35-camera-activity.html) · [PlantUML](plantuml/35-camera-activity.puml)

## Sequence

![Sequence — Camera/NiFi: tiếp nhận ảnh bằng service principal](svg/35-camera-sequence.svg)

[Mở HTML](html/35-camera-sequence.html) · [PlantUML](plantuml/35-camera-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Delegation hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Camera / NiFi → Gateway / Analysis | POST /api/v1/analyses/camera; x-device-id + service token |
| Trước điều kiện | Gateway / Analysis → Profile Delegation | POST /internal/v1/profile/camera-delegation/resolve |
| CÓ | Profile Delegation → Gateway / Analysis | Service principal/client/device/patient/tenant/clinic |
| CÓ | Gateway / Analysis → Journal + Private Blob | Cùng admission journal/reservation/blob/outbox |
| CÓ | Gateway / Analysis → Camera / NiFi | Key/correlation ổn định cho replay và receipt |
| KHÔNG | Gateway / Analysis → Camera / NiFi | Token/delegation/metadata sai; không nhận forged actor/tenant |

## Ràng buộc và ngoại lệ

- API camera có trong source; NiFi/reporting DB là profile tùy chọn, không thuộc 13 service đang demo.
- NiFi HTTP ingress không đồng nghĩa DICOM/OCT inference; endpoint hiện cần một ảnh và patient binding.
- Không tự suy receipt NiFi cũ thành bằng chứng camera hardware đã được nghiệm thu ở môi trường hiện tại.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:311](../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L311)
- [src/services/AURA.Analysis.Api/Upload/CameraDelegationClient.cs:23](../../../src/services/AURA.Analysis.Api/Upload/CameraDelegationClient.cs#L23)
- [src/services/AURA.Profile.Api/CameraDelegationEndpoints.cs:12](../../../src/services/AURA.Profile.Api/CameraDelegationEndpoints.cs#L12)

---
