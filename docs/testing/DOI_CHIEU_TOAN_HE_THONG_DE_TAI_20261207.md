# Đối chiếu toàn hệ thống AURA với đề tài — 07/12/2026

## 1. Kết luận và mục đích chính

**AURA có nền phần mềm hoạt động để demo nghiên cứu trên máy hiện tại, nhưng chưa đáp ứng đầy đủ toàn bộ phạm vi đề tài gốc.** Phần thiếu lớn nhất là dự đoán/đánh giá nguy cơ bệnh hệ thống từ ảnh võng mạc. Các giới hạn AI đã được chủ dự án chấp nhận cho demo phải được giữ trong phần hạn chế, không chuyển thành tuyên bố đã đáp ứng mọi yêu cầu khoa học.

Đề tài SP26SE025, *System for Retinal Vascular Health Screening / Hệ Thống Sàng Lọc Sức Khỏe Mạch Máu Võng Mạc*, hướng đến **sàng lọc sớm, không xâm lấn các dấu hiệu/nguy cơ sức khỏe hệ thống thông qua đặc điểm mạch máu võng mạc, cung cấp thông tin giải thích được để bác sĩ quyết định**. Tăng huyết áp, biến chứng đái tháo đường, tim mạch và đột quỵ là các đích được nêu trong đề tài. Upload, hồ sơ, phòng khám, thanh toán và chat là các phần hỗ trợ quy trình này.

Luồng cốt lõi: nhận ảnh → xác thực người gửi và phạm vi bệnh nhân → lưu ảnh riêng tư → xếp hàng/phân tích AI → hiển thị thông số, ảnh chú thích, nhận định được hỗ trợ → bác sĩ xác nhận/chỉnh sửa → báo cáo, thông báo và theo dõi. Có bác sĩ quyết định là đúng định hướng đề tài; điều đó không biến mô hình DR thành mô hình bệnh mạch vành hoặc biến nhãn tiền sử đột quỵ thành dự báo biến cố tương lai.

## 2. Phạm vi và nguồn đối chiếu

- Đề tài gốc: văn bản người dùng cung cấp tại `C:/Users/nguye/.codex/attachments/d04489b7-3920-4354-a6a3-2d66e241b529/Văn bản đã dán.txt`; gồm 39 FR và 23 NFR.
- [SRS bản môn học](../requirements/srs_v0.2.md): Fundus JPEG/PNG, nghiên cứu V2, thanh toán TEST/Sandbox; OCT và DICOM/FHIR được hoãn. Các cột trạng thái tháng 11 là baseline, không phải trạng thái nghiệm thu ngày 07/12.
- [Điều chỉnh NFR-9](../requirements/nfr9_xts128_amendment_20261130.md): người dùng đã chấp thuận XTS-AES 128. Không tiếp tục yêu cầu mã hóa lại thành AES-256 cho phạm vi đã điều chỉnh.
- [Nghiệm thu CDS local 07/12](CDS_LOCAL_ACCEPTANCE_20261207.md), [đối chiếu CDS và đề tài](../ai/DOI_CHIEU_DE_TAI_VA_CDS_20261207.md), [tích hợp runtime 06/12](RUNTIME_SYNC_INTEGRATION_20261206.md).
- Evidence demo 06/12 trong `.review-evidence/demo-readiness-20261206/`: bản tổng hợp `summary.json`, chat và FCM cuối đã PASS, gồm người dùng xác nhận click toast Windows. Chứng chỉ CA được giữ theo yêu cầu rõ ràng của người dùng; không coi mục cleanup cũ đang chờ trong báo cáo trước đó là tình trạng hiện hành.
- [Registry đang phục vụ](../benchmarks/w8_current_serving_registry_v1.1.json), [mô hình systemic V1](../ai/systemic_findings_model.md), [gói Kaggle RET V2](../ai/ret_amrita_kaggle_guide.md).

Lần này kiểm mã nguồn hiện tại, các hợp đồng API, route web, luồng nghiệp vụ, tài liệu và bằng chứng đã có; chạy lại kiểm thử bên dưới. Không cập nhật Jira hoặc thay đổi dữ liệu nghiệp vụ, model, cấu hình mã hóa, chứng chỉ hay container.

### Phiên bản phải phân biệt

| Nơi | Trạng thái quan sát |
|---|---|
| Checkout kiểm tra | `feat/m4-systemic-findings-model` tại `81ef0a2befdad36a6031072dffcc5c1002d7b31f` |
| `develop` và ref `origin/develop` local | `3a0e195d6e38b87bf47bb4c3c67715236976ea98`; chưa fetch remote trong lượt này |
| Chênh lệch | Checkout hơn `develop` 9 commit, không có commit chỉ thuộc `develop` |
| Web và Analysis API đang chạy | OCI source revision `707e392027764cdd5709ee89baa9190b9ffa78eb` — đã có CDS |
| AI Core đang chạy | OCI source revision `86ed355ae7e90469a12b3a661548acf59d96e010` — không thay model trong lượt CDS |
| Docker | 13 container ứng dụng/hạ tầng của `aura-retinal-screening`; thêm 3 container profile camera riêng |

Khác source revision giữa các image không tự nó là lỗi: có thành phần không thay đổi. Bàn giao cần manifest truy được revision/digest từng image và chứng minh phần mã tương ứng, không chỉ ghi tên một nhánh. Các phần CDS và research mới trong checkout chưa thể gọi là đã nằm hết trong `develop`.

## 3. AI thực tế đang làm được gì

| Thành phần | Hiện trạng | Không được suy rộng thành |
|---|---|---|
| ResNet34 A / APTOS, FOV-pad 384 | Phân loại DR/NO_DR; Grad-CAM; kết quả APTOS holdout nội bộ 515/529, AUC khoảng 0,9977 | Độ chính xác chung của AURA; phân độ ICDR; chẩn đoán đái tháo đường, tăng huyết áp, CAD hoặc đột quỵ |
| RRWNet RITE + LU-Net + thuật toán AVR | Mask động/tĩnh mạch, đĩa thị, dựng nhánh và đo khi đủ điều kiện; thiếu bộ mạch giữ AVR/CRAE/CRVE `null` kèm lý do | Bảo đảm mọi ảnh đo được; bảo đảm gate bias Iowa đã đạt |
| CDS đang phục vụ | Nhận định/khuyến nghị/cảnh báo trong phạm vi DR nghiên cứu, bác sĩ xác nhận/chỉnh sửa, lưu phiên bản và báo cáo riêng AI/bác sĩ | Phân tầng nguy cơ bệnh hệ thống đã được kiểm định |
| Systemic Findings V1 | Công cụ nghiên cứu offline; RET tăng huyết áp AUC ảnh đại diện 0,7867 trên 35 hồ sơ test; CAD 0,4213, stroke 0,4533 | Model mới đã chạy trong web; nhận định CAD/stroke đáng tin cậy |
| RET-Amrita V2 Kaggle | Đã chuẩn bị dữ liệu/notebook, giữ V1 để so sánh | Đã train xong hoặc đã có kết quả V2 vượt V1 |

Nguồn trực tiếp: `ClinicalDecisionSupport.Create` trong `src/services/AURA.Analysis.Api/Upload/ClinicalDecisionSupport.cs:26–71` kiểm hash/model/geometry và trả `clinicalRiskAvailable=false`, `clinicalRiskLevel=null`; danh sách chưa hỗ trợ có hypertension/stroke/cardiovascular risk/ICDR/OCT. Tìm trong `src/ai-core/app`, `src/services` và web không thấy nối model systemic offline vào serving.

Registry hiện hành giữ `clinicalValidation=false`, `SCRUM-373=OPEN_NOT_PASSED`, `iowaGatePassed=false`. RRWNet V4/SSL Kaggle không tự thay weights RITE đang phục vụ. Số bias baseline cũ trong registry không phải phép đo mới cho mọi candidate.

## 4. Các phần còn thiếu, xếp theo việc cần xử lý

### A01 — Phạm vi nguy cơ bệnh hệ thống chưa được thực thi đầy đủ

- **Liên quan:** FR-3, FR-5 và ý nghĩa của số liệu/cảnh báo FR-25/29/36; NFR-15/22.
- **Bằng chứng:** CDS chỉ DR; systemic V1 là công cụ offline, CAD/stroke bị giữ `INSUFFICIENT_EVIDENCE`. RET V2 chưa có kết quả train/evaluation.
- **Ảnh hưởng:** demo có AI thật và bác sĩ duyệt, nhưng chưa trình bày được toàn bộ lời hứa sàng lọc nguy cơ bệnh hệ thống của đề tài gốc.
- **Hướng đúng:** đánh giá RET V2 với V1 trên đúng các split đã khóa; giữ các nhánh không đạt ở trạng thái không đủ bằng chứng; chỉ tích hợp từng nhánh đã được chọn bằng contract/version/rollback và UI bác sĩ. Tách rõ tiền sử bệnh với biến cố tương lai. Nếu nghiệm thu môn học theo nghiên cứu, ghi giới hạn phạm vi và không gọi đây là mô hình dự báo tim mạch/đột quỵ hoàn chỉnh.
- **Phối hợp:** M4 → M2 → M5/M6; M1 giữ artifact và triển khai.

### A02 — Hai đường kiểm hợp đồng API đang thất bại

- `scripts/validate_adr005_contracts.py` FAIL với `None for not nullable`. Đã kiểm riêng từng spec: lỗi nằm ở `contracts/ai_service_openapi.yaml` và bản JSON; `ai-openapi-1.4.yaml` PASS.
- Tại `ai_service_openapi.yaml:820`, `risk_assessment` bọc `$ref` bằng `allOf`, đặt `nullable: true`/`default: null` bên ngoài; validator vẫn áp ràng buộc object không nullable của schema tham chiếu lên `null`.
- `.github/workflows/sprint3-handoff.yml:20` gọi validator ADR005 này. Có nguy cơ chặn CI khi chạy cùng bộ kiểm, dù runtime có xử lý thiếu nguy cơ đúng.
- `scripts/validate_analysis_contract.py:41–61` quét mọi JSON ví dụ, nhưng bảng ánh xạ tên không có `clinic-membership-add-201.json`; dừng trước khi kiểm hết.
- **Hướng đúng:** đồng bộ hai alias AI đang được kiểm với nullable semantics của OpenAPI; phân luồng fixture theo đúng contract/service. Giữ nguyên baseline lịch sử đã pin byte, kiểm bằng suite riêng; không tắt validator hoặc bỏ toàn bộ fixture mới. Chạy lại workflow hợp đồng sau sửa.
- **Owner:** M2/M4, M1 kiểm CI. Bộ CDS riêng PASS không thay thế hai gate đang lỗi.

### A03 — Danh bạ bệnh nhân web chỉ tải 100 hồ sơ đầu

- **Bằng chứng:** `src/web/aura-web/src/pages/ClinicPatientPage.tsx:124` gọi `{ search, limit: 100 }`, không truyền offset hoặc có điều khiển phân trang. API `ProfilePatientEndpoints.cs:78` hỗ trợ `limit/offset`; UI chỉ hiển thị `totalCount`.
- **Tình huống:** clinic có hơn 100 bệnh nhân; người dùng không biết tên để tìm thì không có đường duyệt sang bệnh nhân thứ 101. Tìm theo tên trên API vẫn có, không kết luận các hồ sơ phía sau đã mất.
- **Hướng đúng:** thêm phân trang/tải thêm từ offset API có sẵn, giữ search/clinic/selection và xử lý hủy request; kiểm với 101+ hồ sơ, quyền bác sĩ chỉ thấy bệnh nhân được phân công.
- **Liên quan:** FR-13/18/23, NFR-8. **Owner:** M5/M6.

### A04 — Tìm kiếm trực tiếp theo tên ở worklist bác sĩ còn thiếu

- **Bằng chứng:** `DoctorWorkspacePage.tsx:413–420` chỉ lọc `patientId/analysisId`, ngày, trạng thái, nguy cơ; form tại dòng 539 ghi “Mã bệnh nhân hoặc ca”. `AnalysisEndpoints.cs:143` nhận clinic/limit/cursor, không có tên bệnh nhân.
- Đã có `Tải thêm` và `Tải tất cả để lọc`, cùng thông báo bộ lọc chỉ áp dụng ca đã tải. Không lặp lại lỗi cũ “không có pagination worklist”. Danh bạ clinic có tìm tên, nhưng chưa tạo trải nghiệm tìm tên và lọc nguy cơ ngay trên worklist.
- **Hướng đúng:** nối tìm kiếm tên có kiểm quyền trong phạm vi phân công; ưu tiên lọc/phân trang phía server cho tập lớn. Không mở danh bạ toàn clinic cho bác sĩ để sửa tiện ích tìm kiếm.
- **Liên quan:** FR-18. **Owner:** M2/M5/M6.

### A05 — Backup theo lịch và khôi phục bản bàn giao chưa có đủ bằng chứng

- Đã có `scripts/backup/Install-AuraDailyBackup.ps1`, runner, bảo vệ secrets và test đăng ký lịch. Kiểm đọc `Get-ScheduledTask -TaskName 'AURA-*'` trong tài khoản hiện tại ngày 07/12 trả danh sách rỗng. Chưa chứng minh một tác vụ backup AURA hằng ngày đang chạy; không khẳng định không thể có hệ thống backup tên khác ngoài phạm vi kiểm.
- Có dump/assets backup và diễn tập rollback image local ngày 06/12. Kiểm giải mã cùng hash hoặc đổi image về bản cũ không chứng minh restore toàn bộ DB/assets lên máy khác.
- **Hướng đúng:** cài lịch cho đúng bộ dữ liệu đang chạy, xác minh quyền chạy/khóa/retention, nhận receipt một lần chạy theo lịch; diễn tập restore vào fixture mới kèm kiểm tombstone/privacy và tính toàn vẹn DB/assets. Không thử restore đè bộ đang demo.
- **Liên quan:** NFR-5/6, bàn giao SCRUM-427. **Owner:** M1/M6.

### A06 — Các NFR hiệu năng, ổn định và mở rộng chưa thể ký đạt toàn bộ

- Còn thiếu benchmark hiện hành cùng candidate cho AI p95 sau warm-up 10–20 giây; cold/queue/quality ghi riêng. Health/readiness 200 không là benchmark.
- Chưa có bộ bằng chứng cuối cùng cho kết quả/dashboard dưới 3 giây trên workload đại diện, soak đã định nghĩa để chứng minh uptime 99%, tải nhiều clinic/nghìn hồ sơ/người dùng và full AI với 1/4 worker trong ngân sách RAM.
- Có queue, admission, batch 100 và bằng chứng thành phần/lượt cũ; chưa chạy lại batch 100 thật trong audit này. Không gọi các phần đó là chưa có mã, cũng không dùng unit test để ký SLA.
- Gate resolver `<5 ms` của task có số lịch sử 6,51/5,83 ms đã được người dùng chấp nhận để hạn chế và đo lại sau. Đây là gate riêng, không nhầm với AI 10–20 giây hoặc thời gian UI quan sát revoke.
- Atomic rollout/rollback, pin request đang xử lý đã có; smoke candidate vẫn dùng slot CNN, chưa chứng minh không gián đoạn dưới tải đầy đủ.
- **Liên quan:** NFR-1/2/3/4/7/8/16. **Owner:** M1 phối hợp M2/M4/M5/M6 theo đường đo.

### A07 — Bản bàn giao chưa thống nhất hoàn toàn với checkout và tài liệu mới

- Checkout hơn `develop` 9 commit. Runtime Web/Analysis đã có CDS, trong khi phần research mới chỉ ở checkout/artifact. Không suy từ runtime chạy được rằng `develop` đã có đủ thay đổi.
- Bộ 72 sơ đồ/36 luồng ghi baseline `3a0e195` ngày 06/12, trước CDS 07/12. Một số bảng SRS/RTM giữ trạng thái tháng 11; một số biên bản cũ vẫn ghi FCM click chưa kiểm trong khi evidence cuối đã PASS.
- **Hướng đúng:** sửa các gate xác định được trước, chốt mã/manifest bàn giao, cập nhật delta CDS và trạng thái hiện hành bằng cách dẫn đúng evidence; giữ snapshot cũ có ngày và không xóa lịch sử. Kiểm cài/restore/rollback bởi máy sạch hoặc người nhận khác.
- **Liên quan:** NFR-17/23 và hồ sơ bàn giao. **Owner:** M1, từng owner xác nhận phần mình; M6 điều phối nghiệm thu.

### A08 — Vòng phản hồi bác sĩ đến model mới chưa được nghiệm thu trọn vẹn

- Có feedback API/UI, export có phạm vi, công cụ train, artifact/hash và rollout. Chưa có bằng chứng cuối cho một lượt feedback thật → tuyển chọn nhãn có thẩm định → dataset đúng quyền/ẩn danh → train/evaluate → chọn model → rollout/rollback.
- Đề tài không bắt buộc hệ thống tự học sau mỗi nút xác nhận. Không bổ sung tự học tự động chỉ để đánh dấu FR-19/33 hoàn thành.
- **Hướng đúng:** quy trình vận hành có người duyệt, provenance và kiểm dữ liệu; chạy một lượt tái lập có evidence, không nhập review SYNTHETIC của test vào ground truth.
- **Owner:** M4/M6, M2 export, M1 artifact/deploy.

### A09 — Giới hạn nghiên cứu và phần hoãn phải được thể hiện đúng

- Iowa/SCRUM-373 vẫn chưa PASS; độ đúng dựng cây/caliper và đo AVR cần dữ liệu đối chiếu đúng. Đây là hạn chế khoa học đã biết, không tự ngăn demo phần mềm nếu báo cáo trung thực.
- OCT chưa có pipeline; DICOM/FHIR hoãn; thanh toán thật chưa bật, chỉ TEST/Sandbox. Đây là chênh lệch với tầm nhìn ban đầu hoặc phần tùy điều kiện, đã được thu hẹp trong SRS môn học; không phải yêu cầu mới phải làm ngay.
- Camera/NiFi đã có profile simulator/delegated upload hoạt động; chưa chứng minh tương thích thiết bị fundus thương mại thực.
- Accessibility bằng công cụ hỗ trợ, luồng bác sĩ tối đa 3 click, kiểm bảo vệ dữ liệu theo quy trình vận hành thực vẫn cần nghiệm thu riêng. Không tự yêu cầu chứng chỉ pháp lý không được đề tài nêu, và không tự tuyên bố compliance chỉ vì có RBAC/TLS.

## 5. Đối chiếu 39 yêu cầu chức năng

“Có luồng local” nghĩa là có mã và một số bằng chứng tích hợp, không phải mọi đầu vào/quyền đều được audit lại trên browser lần này. “Có mã” nghĩa là tìm thấy triển khai, còn thiếu nghiệm thu đầy đủ tương ứng. Các lỗi AUD-01..13 của báo cáo 05/12 đã có bản sửa và regression tiếp theo, không tự liệt kê lại là còn mở.

| FR | Chức năng | Hiện trạng 07/12 | Căn cứ / phần còn thiếu |
|---|---|---|---|
| 1 | Email/Google login | Có luồng local | Identity bootstrap, Firebase, BackendSession; Email UI 06/12 và Google trong hồ sơ trước; không đăng nhập Google mới trong audit này |
| 2 | Gửi một/nhiều Fundus/OCT | Fundus có; OCT hoãn | Analysis upload/staged batch; OCT từ chối rõ ràng |
| 3 | Kết quả và mức nguy cơ AI | PARTIAL | DR/morphology/CDS có; nguy cơ bệnh hệ thống chưa được cung cấp đầy đủ — A01 |
| 4 | Ảnh chú thích | Có luồng; giới hạn nghiên cứu | Mask/overlay/Grad-CAM có auth; chưa chứng minh định vị tổn thương bệnh hệ thống |
| 5 | Gợi ý/cảnh báo sức khỏe | PARTIAL | CDS DR đã local PASS; cảnh báo bệnh hệ thống chưa đủ — A01 |
| 6 | Lịch sử/báo cáo cá nhân | Có luồng local | PersonalHistory, patient history, report snapshots/version |
| 7 | PDF/CSV | Có luồng local | Reports/Exports; CDS export 07/12 đã kiểm consistency và private access |
| 8 | Hồ sơ/thông tin y tế | Có luồng local | Self medical profile, 409 version, từ chối roles injection; không còn thiếu toàn bộ self-medical như báo cáo cũ |
| 9 | Thông báo kết quả | Có luồng local | Inbox/FCM; evidence 06/12 có foreground, background và OS click |
| 10 | Người dùng chat bác sĩ | Có luồng local | Consultation REST/SignalR, assignment/revoke, reconnect/read/dedupe |
| 11 | Mua/gia hạn gói | Có trong TEST/Sandbox | Purchase/catalog/credit; chưa LIVE payment |
| 12 | Lịch sử thanh toán/credit | Có luồng local | Orders/usage/wallet; replay không cộng/trừ hai lần |
| 13 | Bác sĩ quản lý bệnh nhân phân công | Có luồng; cần sửa duyệt danh bạ lớn | Doctor worklist/Profile authority; A03 |
| 14 | Bác sĩ xem AI/annotation | Có luồng local | Doctor workspace + private files; metadata chọn đúng geometry |
| 15 | Xác nhận/chỉnh sửa AI | Có luồng local | DoctorReview/CDS review/version conflict; giữ nguyên AI gốc |
| 16 | Ghi chú/chẩn đoán/khuyến nghị | Có luồng local | Clinical review và PDF tách AI/bác sĩ; fixture là test phần mềm |
| 17 | Lịch sử/xu hướng | Có mã, cần thêm nghiệm thu | PatientHistory/Analytics trends; giá trị thiếu và model khác nhau không gộp tùy tiện |
| 18 | Tìm ID/tên/nguy cơ | PARTIAL | Có ID/risk tại worklist, tên tại clinic; A03/A04 |
| 19 | Feedback cải thiện AI | PARTIAL | Có Feedback/export; vòng curate/train/promote còn A08 |
| 20 | Bác sĩ chat | Có luồng local | Consultation hai phía; không suy quyền từ tên role đơn thuần |
| 21 | Thống kê bác sĩ | Có mã, cần thêm nghiệm thu | Doctor summary với assignment và phiên bản review; không tự chứng nhận độ chính xác AI |
| 22 | Đăng ký/xác minh clinic | Có mã và local một phần | ClinicRegistrationPage, Profile creation, admin approval; không còn thiếu form đăng ký |
| 23 | Quản lý bác sĩ/người dùng/bệnh nhân clinic | Có mã/local, còn A03 | Membership/invitation/assignment/patient APIs; thêm nghiệm thu invite email verified trọn vòng |
| 24 | Clinic upload hàng loạt | Có luồng local | ClinicUpload/staged inventory; admission 100 và full workload phân biệt — A06 |
| 25 | Báo cáo/tổng hợp nguy cơ clinic | PARTIAL | Campaign/Analytics có; không có nguy cơ hệ thống thì không suy HIGH/LOW — A01 |
| 26 | Báo cáo chiến dịch | Có mã, cần thêm nghiệm thu cuối | Campaign/Reports/export theo full patient scope; regression đã sửa các lỗi 05/12 |
| 27 | Clinic xem usage | Có mã/local | Billing summary/usage, entitlement theo clinic |
| 28 | Clinic mua gói | Có trong TEST/Sandbox | Clinic wallet/purchase; không là cổng thanh toán production |
| 29 | Cảnh báo nguy cơ/xu hướng bất thường | PARTIAL | Alert source/read/state có; hệ thống không phát hiện nguy cơ hệ thống chưa được model hỗ trợ |
| 30 | Export nghiên cứu/quản lý | Có mã, cần thêm nghiệm thu | Exports/privacy/purpose/auth; A08 về dữ liệu retraining |
| 31 | Admin quản lý tài khoản | Có mã/local một phần | Identity admin status/roles; admin không có PHI wildcard |
| 32 | Phân quyền | Có mã/local + negative tests | Identity/Profile authority; cần ma trận quyền cuối cùng trên candidate bàn giao |
| 33 | Tham số AI/threshold/retraining policy | PARTIAL | Config/version/activation/rollback có; chu trình chính sách retraining chưa nghiệm thu — A08 |
| 34 | Gói/giá | Có mã/local TEST | Catalog price version/retire/history; chính sách TEST rõ ràng |
| 35 | Dashboard tổng hợp | Có mã, cần thêm nghiệm thu | Analytics + billing/revenue/usage; chỉ số AI không đồng nghĩa ground-truth accuracy |
| 36 | Số ảnh/nguy cơ/lỗi | PARTIAL | Counters/Analytics/monitoring có; ý nghĩa nguy cơ và evidence tải/soak còn A01/A06 |
| 37 | Audit/privacy | Có controls; cần nghiệm thu vận hành | Audit, privacy export/erase/restore cleanup; không tuyên bố đã có chứng nhận compliance |
| 38 | Duyệt/ngừng clinic | Có mã/local | Profile lifecycle + Admin; version/auth và tác động quyền được kiểm trong regression |
| 39 | Template/policy thông báo | Có mã, cần thêm nghiệm thu | PushTemplates/API/portal versioned allowlist; chưa lặp trọn admin change → delivery trong audit này |

## 6. Đối chiếu 23 yêu cầu phi chức năng

| NFR | Yêu cầu | Đánh giá hiện tại / việc còn thiếu |
|---|---|---|
| 1 | AI 10–20 giây/ảnh | Chưa đủ benchmark current p95 warm/cold tách biệt — A06 |
| 2 | Batch ít nhất 100 | Có queue/admission/batch test; chưa ký current full-workload SLO — A06 |
| 3 | Dashboard/kết quả dưới 3 giây | Chưa đủ benchmark journey + workload/network đại diện |
| 4 | Uptime ít nhất 99% | Chưa có observation/soak đủ và cách tính được chốt trên candidate cuối |
| 5 | Graceful failure, giữ ảnh | Có originals, retry/terminal/credit recovery; luồng thiếu AVR vẫn hoàn tất; chưa chứng minh mọi failure mode |
| 6 | Backup tự động hằng ngày | Script có; chưa thấy task AURA trong account hiện tại; thiếu scheduled receipt/final restore — A05 |
| 7 | Scale AI ngang | Worker/admission có; chưa ký throughput/CPU/RAM/SLO của full profile 1/4 worker |
| 8 | Nhiều clinic/hàng nghìn user | Có tenancy và synthetic workload trước; còn A03, benchmark final và workload thực |
| 9 | TLS/mã hóa lưu trữ | Đã điều chỉnh XTS-AES128; có admin C/D evidence cũ và storage mapping, current TLS readiness PASS. Cần gắn scan/mapping đúng final manifest; không yêu cầu đổi AES256 lại |
| 10 | Bảo vệ dữ liệu/tuân thủ | RBAC/audit/privacy/encryption có; chưa nghiệm thu đầy đủ quy trình vận hành theo luật/chính sách áp dụng |
| 11 | Ẩn danh trước retrain | Có de-identification/export/provenance controls; cần kiểm consent/quyền nguồn và record/patient independence — A08 |
| 12 | RBAC | Có API authority, object/clinic scope và regression; không lấy frontend guard làm bằng chứng duy nhất |
| 13 | Responsive/accessibility | Có responsive/screenshots/keyboard tests; chưa manual assistive-tech đầy đủ hành trình cuối |
| 14 | Bác sĩ upload→result tối đa 3 click | Có luồng/instrumentation trước; cần receipt kịch bản final, định nghĩa điểm bắt đầu/kết thúc rõ |
| 15 | Annotation/giải thích dễ hiểu | Có giải thích/giới hạn và bác sĩ review; ý nghĩa lâm sàng toàn phạm vi còn PARTIAL |
| 16 | Đổi model/config không downtime | Atomic activation/rollback có; chưa full-load zero-downtime — A06 |
| 17 | Modular, dễ bảo trì | Microservices/common contracts/OOP có; cần cập nhật UML cho CDS và giảm trôi tài liệu — A07 |
| 18 | Logging/audit tập trung | Có trace/audit/redaction/monitoring profile; chưa chứng minh đầy đủ retention/alert delivery/truy vết final deployment |
| 19 | Camera fundus | Simulator + NiFi + delegated upload local có; chưa vendor/device thật |
| 20 | PDF/CSV và chuẩn y tế khi phù hợp | PDF/CSV có; DICOM/FHIR hoãn có ghi nhận, không coi mọi chuẩn tùy chọn là bắt buộc |
| 21 | REST AI | FastAPI/auth/contracts và live Worker→AI có; A02 là lỗi bộ kiểm hợp đồng cần chốt |
| 22 | Explainability | Mask/overlay/Grad-CAM thật có; Grad-CAM không là segmentation tổn thương hoặc bằng chứng nhân quả |
| 23 | Version model/threshold/report | Hash/geometry/config/review snapshot có; còn đồng nhất manifest/tài liệu/develop — A07 |

## 7. Kiểm chứng mới trong lượt audit

Log local lưu dưới `.review-evidence/requirements-audit-20261207-*`; không có credential/ảnh bệnh nhân trong báo cáo này.

| Phép kiểm | Kết quả |
|---|---|
| AI full suite | 362 passed, 5 skipped, 8 cảnh báo deprecation; 179,59 giây |
| Analysis API suite | 524 passed, 44 skipped, 0 failed; không cấp connection DB thật cho lượt này |
| Release tools unit suite | 73/73 passed; không phải release deployment/soak acceptance |
| Web full lần đầu | 624 passed, 5 skipped, 1 timeout 5 giây ở ClinicUploadPage.test.tsx |
| Web upload chạy riêng sau timeout | 6/6 passed; timeout toàn suite chưa chứng minh là lỗi nghiệp vụ |
| Web full giới hạn 2 worker | 625 passed, 5 skipped, 0 failed; 154,73 giây. Không sửa mã hoặc tăng timeout để đạt lượt này |
| Web TypeScript + production build | PASS |
| Web lint | Exit0, 4 warnings React; chưa sửa trong lượt audit |
| CDS contract validator | PASS 3 spec/schema/guards; lượt này không truyền runtime DTO sample nên sample count=0 |
| ADR005 validator | FAIL — A02; tái hiện cả Python3.12 với dependency schema-tools có sẵn |
| Analysis legacy validator | FAIL — `clinic-membership-add-201.json`, A02 |
| HTTPS Web/Analysis/AI | `https://localhost:5320/login`, `https://localhost:5316/health/ready`, `https://localhost:5313/ready` đều 200; không bỏ xác minh TLS |
| Backup OS task query | `AURA-*` trong tài khoản hiện tại: danh sách rỗng |

44 test DB/điều kiện bị bỏ qua của Analysis, 5 test AI và 5 test web bị bỏ qua không được tính là PASS. Ca upload timeout ở lần chạy web đầu đạt khi chạy riêng và khi chạy lại toàn suite với 2 worker; ghi nhận độ nhạy tài nguyên của test, chưa đủ căn cứ kết luận upload nghiệp vụ bị hỏng. Bằng chứng PostgreSQL/full browser trước đó được dẫn theo ngày và source của chính nó, không tính là được chạy mới trong lượt audit.

## 8. Thứ tự hoàn thiện đề xuất

1. **M2/M4 + M1:** sửa hai validator/contract gate; **M5/M6:** thêm pagination clinic và tìm tên bác sĩ đúng scope. Đây là các sửa phần mềm cụ thể, có thể thực hiện ngay mà không chờ train.
2. **M1/M6:** chuẩn hóa candidate manifest và các commit cần bàn giao, cài/kiểm backup theo lịch; cập nhật SRS/RTM/UML theo CDS và evidence cuối.
3. **M1 phối hợp cả nhóm:** chạy benchmark và failure/restore/soak trên candidate đã freeze; cài và bàn giao trên máy sạch/người nhận khác. Không dùng máy đang demo làm đích restore phá dữ liệu.
4. **M4 phối hợp M2/M5/M6:** nhận kết quả RET V2, so V1, chọn/giữ từng head, tích hợp có version/rollback và bác sĩ xác nhận. Có thể làm song song với bước 1–3, nhưng không ký vượt phạm vi dữ liệu/nhãn.
5. Giữ OCT, thanh toán LIVE, chuẩn y tế và camera vendor thật trong phần hoãn/mở rộng đã thống nhất, trừ khi nhóm quyết định mở lại phạm vi.

**Nghiệm thu demo môn học:** chứng minh được AI thật, luồng người dùng–bác sĩ–clinic–admin, dữ liệu riêng tư, báo cáo và xử lý thiếu/lỗi; trình bày rõ giới hạn nghiên cứu. **Nghiệm thu đầy đủ tầm nhìn ban đầu:** còn A01/A08/A09 và các NFR vận hành cần bằng chứng. Hai mức này không được gộp thành một câu “đã hoàn thiện 100%”.

## 9. Giới hạn của lượt kiểm

Không chạy lại mọi hành trình trên trình duyệt, thanh toán LIVE, đăng nhập Google mới, batch100, soak24h, benchmark đa máy, restore trên máy khác, thiết bị camera vendor, đánh giá lâm sàng hoặc xác minh compliance pháp lý. Không truy vấn Jira mới và không fetch remote. Không thay mã production hoặc tự đóng task.
