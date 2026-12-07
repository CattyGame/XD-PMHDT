# Đối chiếu đề tài với bộ AI và luồng hỗ trợ bác sĩ

**Ngày:** 07/12/2026. **Nhánh triển khai:** `feat/ai-clinical-decision-support`.

**Cập nhật tích hợp 07/12:** CDS đã được hợp nhất vào nhánh `fix/project-completion-20261207` cùng các phần sửa hệ thống. Iowa/SCRUM-373 đã được chủ dự án chấp nhận ở phạm vi nghiên cứu 35/40, gate `PASS_RESEARCH_WITH_LIMITATIONS`, không phải kiểm định lâm sàng. RET V2 vẫn chờ kết quả. Xem [báo cáo hoàn thiện và bằng chứng hiện hành](../testing/PROJECT_COMPLETION_WORKLOG_20261207.md) để phân biệt phần mềm đã kiểm, NFR chưa đạt và các đầu vào còn thiếu; không dùng snapshot dưới đây để ghi toàn bộ FR-3 là Done.

## 1. Kết luận phạm vi

Đề tài SP26SE025 yêu cầu ứng dụng hỗ trợ quyết định lâm sàng: nhận định AI, mức nguy cơ, cảnh báo/khuyến nghị và bác sĩ xác nhận/chỉnh sửa. Bộ model hiện hành chưa bao phủ toàn bộ mục tiêu dự báo bệnh hệ thống. Triển khai phần mềm có thể bổ sung nhận định sàng lọc DR có căn cứ, nhưng không biến AVR thành model dự báo tăng huyết áp/đột quỵ hoặc biến điểm DR chưa hiệu chuẩn thành xác suất bệnh.

Phần bổ sung lần này là lớp tổng hợp xác định theo đầu ra thực tế, không phải LLM sinh chẩn đoán, không huấn luyện hoặc thay weights. Bác sĩ thấy nhận định, điểm/ngưỡng, model/rule version và ảnh giải thích; xác nhận hoặc lưu nhận định DR khác/chưa xác định, kết luận và khuyến nghị riêng. Kết quả AI gốc được giữ nguyên.

**FR-3 vẫn còn phần thiếu về mức nguy cơ lâm sàng của bệnh hệ thống.** Không đánh dấu toàn bộ đề tài đã đạt chỉ vì có một thẻ nhận định mới. FR-5 được bổ sung cảnh báo/đề nghị tự động trong phạm vi sàng lọc nghiên cứu; khuyến nghị điều trị cá nhân hóa và kiểm định lâm sàng vẫn ngoài khả năng model hiện tại.

## 2. Model thực tế và trách nhiệm

| Thành phần | Đầu ra thực tế | Hỗ trợ được | Không được suy ra |
|---|---|---|---|
| ResNet34 APTOS A | Điểm DR/NO_DR từ ảnh FUNDUS chuẩn hóa pad384; Grad-CAM | Tín hiệu sàng lọc nhị phân và vùng ảnh ảnh hưởng dự đoán | Năm mức ICDR, mức độ bệnh, nguy cơ tim mạch/đột quỵ; NO_DR không đồng nghĩa khỏe |
| RRWNet RITE | Mask động mạch/tĩnh mạch | Đầu vào phân tích hình thái và đo mạch | Chẩn đoán bệnh hoặc vùng tổn thương DR được xác nhận |
| LU-Net v2 ONNX | Đĩa thị | Định vị vùng đo mạch | Chẩn đoán glaucoma hoặc bệnh thần kinh |
| Frangi | Trích xuất mạch/overlay và chỉ số hình thái | Hỗ trợ ảnh chú thích/đo lường | Một model phân loại bệnh đã huấn luyện |
| Pipeline AVR native-edge-v9 | Caliper, CRAE/CRVE, AVR khi đủ điều kiện | Chỉ số đo và lý do không đo được | Tự ánh xạ một ngưỡng AVR thành tăng huyết áp/đột quỵ |

Runtime được pin bằng hash, không chọn theo tên file ZIP train mới:

- ResNet34 A: `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`.
- RRWNet RITE: `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485`.
- LU-Net v2: `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f`.
- AVR runtime bundle: `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa`.

Các checkpoint Kaggle V4/SSL chưa được tự nâng thành runtime. [Registry model hiện hành](../benchmarks/w8_current_serving_registry_v1.1.json) và [hướng dẫn ResNet34 A](resnet34_a_only.md) là nguồn đối soát; receipt local được kiểm lại khi triển khai.

## 3. Những điểm lệch so với đề tài gốc

| Yêu cầu / mục tiêu | Trước lần sửa | Xử lý / giới hạn sau lần sửa |
|---|---|---|
| FR-2: FUNDUS hoặc OCT | Chỉ nhận FUNDUS; OCT bị từ chối | Giữ từ chối rõ ràng; chưa có model OCT. Đây là khoảng thiếu phạm vi, không phải một loại ảnh âm tính |
| FR-3: kết quả chẩn đoán gợi ý và mức nguy cơ | Có điểm DR/AVR nhưng thiếu nhận định rõ; nguy cơ null | Có nhận định sàng lọc DR và ưu tiên xem xét. Nguy cơ lâm sàng bệnh hệ thống vẫn không khả dụng; FR-3 toàn phạm vi còn PARTIAL |
| FR-4: ảnh vùng mạch bị ảnh hưởng | Có ảnh gốc, mask/overlay A/V và Grad-CAM | Có bằng chứng hình ảnh để bác sĩ đối chiếu; Grad-CAM không phải mask tổn thương, không chứng minh đã định vị mọi bất thường bệnh lý |
| FR-5: khuyến nghị/cảnh báo tự động | Chủ yếu giới hạn kỹ thuật, chưa có bước tiếp theo gắn nhận định | Bổ sung cảnh báo DR, thiếu phép đo, giới hạn model và đề nghị bác sĩ/khám đối chiếu. Không sinh thuốc, lịch điều trị hay cấp cứu từ score |
| FR-14: bác sĩ review AI/annotations | Đã có quyền phân công, ảnh và review | Dùng lại; thêm cùng thẻ nhận định có provenance ở trang bác sĩ |
| FR-15: xác nhận/chỉnh sửa nhận định | Form chủ yếu xác nhận hoặc chỉnh mức nguy cơ; dễ phải chọn LOW dù không có nguy cơ AI | Lưu DR/NO_DR/UNDETERMINED, conclusion, recommendation, reason, aiResultVersion/cdsVersion; không ép cấp nguy cơ khi chỉnh DR |
| FR-16: ghi chú/chẩn đoán/khuyến nghị | Có doctorNotes và ICDR do bác sĩ ghi qua API | Bổ sung trường kết luận/khuyến nghị rõ ràng, hiển thị lại cho người có quyền và trong báo cáo; không tự phân độ ICDR bằng AI |
| FR-19: feedback cải thiện và retraining | Có feedback, train/evaluate riêng | Không có tự học từ nút xác nhận. Duy trì feedback truy vết; mọi retrain/promote cần đánh giá riêng |
| FR-25/29/36: tổng hợp nguy cơ/cảnh báo ca cao | Có các luồng risk/review và cảnh báo nghiên cứu | Không dùng ưu tiên DR mới thay mức nguy cơ lâm sàng trong thống kê. Tự động cảnh báo nguy cơ bệnh hệ thống vẫn thiếu model tương ứng |
| FR-33/NFR-23: phiên bản/tham số | Model/config/threshold đã được truy vết | Thêm `aura-cds-dr-v1`, ngưỡng phân lớp nhị phân và ràng buộc doctor review/report snapshot |
| NFR-1: 10–20 giây/ảnh | Có các kết quả lịch sử vượt 20 giây trên CPU local | Lần này không tối ưu hoặc chứng nhận SLA. Thêm thẻ không giải quyết giới hạn hiệu năng của pipeline CNN |
| NFR-15/22: diễn giải rõ, heatmap/annotation | Có hình và thông số; thiếu kết luận dễ hiểu | Có summary/cảnh báo/bước tiếp theo, giữ model provenance; explainability không thay ground truth lâm sàng |

Các yêu cầu không liên quan trực tiếp tới AI (ví dụ thanh toán LIVE, uptime, mã hóa, quy trình máy sạch) không được nghiệm thu lại bởi báo cáo này.

## 4. Quy tắc nhận định bổ sung

`ClinicalDecisionSupport.Create` kiểm đúng checkpoint, model version, geometry, cấu hình tích hợp, nonmock và điểm hữu hạn [0,1]. Thiếu/khác model/legacy không xác minh được trả `UNAVAILABLE`; không biến thành âm tính.

- Điểm DR ≥ 0,5: `POSITIVE`, ưu tiên bác sĩ xem xét. Đây là quy tắc phân lớp nhị phân, không phải ngưỡng nguy cơ bệnh hoặc cấp cứu đã được thẩm định.
- Điểm DR < 0,5: `NEGATIVE`, vẫn cần bác sĩ xem xét; nhắc rằng âm tính không loại trừ bệnh.
- Thiếu bằng chứng hợp lệ: `UNAVAILABLE`, không có score hoặc ngưỡng giả.
- AVR không đo được: giữ null và đề nghị kiểm chất lượng/đĩa thị/vị trí đo; không ép đủ mạch.
- `clinicalRiskAvailable=false`, `clinicalRiskLevel=null` cho cả ba nhánh. Nguy cơ lâm sàng tổng thể cũ không bị đổi thành điểm phân loại DR.

Thẻ mới ghi rõ phạm vi và trường hợp chưa hỗ trợ. Bản result legacy có nguy cơ khả dụng theo contract cũ không bị gán thêm CDS DR trái ngữ nghĩa. Model mới cần thay rule/version có chủ đích thay vì tự chấp nhận hash khác.

## 5. Xác nhận/chỉnh sửa và báo cáo

Request có `clinicalReview` gồm nhận định DR, kết luận, khuyến nghị, phiên bản kết quả AI và phiên bản quy tắc. Chỉnh sửa cần lý do; có thể chọn chưa xác định. Xác nhận chỉ được lưu nếu trùng nhận định DR đã xác minh của đúng result hiện hành.

Backend kiểm phân công hiện hành, khóa image và kiểm row_version/result version. Sai nguồn/rule trả 409; xác nhận ngược nhận định hoặc xác nhận bằng chứng không khả dụng bị từ chối. Review/audit append-only; không sửa metrics gốc. API chỉ trình bày latestReview gắn đúng result và giới hạn row_version đã đọc, tránh mang review cũ sang lần phân tích mới.

PDF lưu nhận định AI và kết luận/khuyến nghị bác sĩ thành hai mục riêng; snapshot pin cả rule và review. CSV batch thêm các cột screening và doctor clinical conclusion riêng với aiRiskLevel; không đưa nhãn DR vào thống kê nguy cơ LOW/MODERATE/HIGH. Không viết lại report snapshot đã tạo trước đây.

Rà soát consumer phát hiện thống kê trước đây luôn lấy nguy cơ AI khi correctedRiskLevel trống. Với review chỉnh DR mới, điều này có thể gán nhầm nguy cơ HIGH của result legacy thành kết luận bác sĩ. Đã giới hạn kế thừa nguy cơ AI cho review xác nhận; review chỉnh DR không đánh giá nguy cơ được thống kê là không khả dụng. Kiểm thử DB bao phủ trường hợp này và giữ tương thích xác nhận/correction nguy cơ cũ.

Contract: [clinical-decision-support-v1.md](../../contracts/clinical-decision-support-v1.md). Migration: [019_clinical_review.sql](../../infra/postgres/migrations/analysis/019_clinical_review.sql). Thứ tự cài mới đã bổ sung migration, readiness kiểm cột mới trước khi nhận trạng thái sẵn sàng.

## 6. Bằng chứng và giới hạn đánh giá model

ResNet34 A đạt 515/529 ảnh đúng (~97,35%) và AUC ~0,9977 trên holdout APTOS nội bộ đã đánh giá. Đây không phải độ chính xác toàn dự án, độ chính xác AVR hoặc bảo đảm trên bệnh nhân mới. Tính độc lập theo bệnh nhân chưa được xác lập; score chưa hiệu chuẩn để coi là xác suất bệnh cá nhân.

RRWNet được đánh giá bằng metric phân vùng; không chuyển Dice thành phần trăm chẩn đoán bệnh. Phép đo AVR cần đối chiếu tham chiếu và sai số, không thể dùng một ảnh đo được để tuyên bố Iowa/SCRUM-373 đạt. Bản vá CDS không thay model, không tăng các số đo accuracy/Dice hoặc tự đóng gate khoa học.

Biên bản [kiểm thử và triển khai local](../testing/CDS_LOCAL_ACCEPTANCE_20261207.md) đã ghi PASS phần mềm: hai ca DR âm/dương, ca mới qua AI thật bị thiếu AVR vẫn hoàn tất, bác sĩ TEST xác nhận/chỉnh sửa, bảo vệ phiên bản/quyền và PDF/CSV/ZIP nhất quán. Không thay weights, không coi review TEST là nhãn lâm sàng. Bằng chứng local/credentials ở `.review-evidence/cds-20261207/`, không commit bí mật.

## 7. Muốn đạt toàn bộ mục tiêu bệnh hệ thống cần bổ sung gì?

1. Chốt bệnh/đích dự đoán và đối tượng sử dụng với chuyên môn: DR có/không, mức độ DR, hay nguy cơ tăng huyết áp/đột quỵ trong một thời hạn cụ thể là các bài toán khác nhau.
2. Có nhãn tham chiếu đúng bài toán, dữ liệu lâm sàng cần thiết và phân tách theo bệnh nhân; không lấy mask mạch hoặc nhãn DR thay nhãn bệnh hệ thống.
3. Huấn luyện/đánh giá độc lập, hiệu chuẩn score, chọn ngưỡng cùng phân tích âm/dương giả và nhóm bệnh nhân. Chỉ khi có cơ sở mới định nghĩa các mức nguy cơ và khuyến nghị tương ứng.
4. Kiểm định ngoài nguồn train, quy trình bác sĩ và điều kiện sử dụng; ghi version của evidence, model và decision rules.

Nếu chưa có các bằng chứng này, nhóm cần thống nhất phạm vi môn học với giảng viên: bản CDS nghiên cứu có chức năng đầy đủ trong phạm vi DR, cùng hạn chế của nguy cơ bệnh hệ thống. Không thay đổi đề tài gốc hoặc tuyên bố FR-3 toàn phần đã đạt chỉ bằng giao diện.

## 8. Tham khảo cho cách trình bày hỗ trợ bác sĩ

Thiết kế trình bày cơ sở nhận định để người chuyên môn tự đối chiếu, thay vì buộc dựa vào một khuyến nghị không giải thích, tham khảo [FDA — Clinical Decision Support, Step 6](https://www.fda.gov/medical-devices/digital-health-center-excellence/step-6-software-function-intended-provide-clinical-decision-support). Đây là nguyên tắc thiết kế tham khảo; không là kết luận pháp lý hoặc chứng nhận FDA cho AURA.

Kết luận DR cần đặt trong đánh giá mắt của bác sĩ; [National Eye Institute — Diabetic Retinopathy](https://www.nei.nih.gov/eye-health-information/eye-conditions-and-diseases/diabetic-retinopathy) mô tả khám mắt giãn đồng tử trong phát hiện bệnh. Vì vậy phần mềm chỉ đề nghị bác sĩ đối chiếu/khám, không sinh toa thuốc hoặc lịch điều trị từ điểm model.
