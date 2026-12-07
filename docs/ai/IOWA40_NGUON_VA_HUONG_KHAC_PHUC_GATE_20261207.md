# Iowa40: nguồn dữ liệu và hướng khắc phục gate — 07/12/2026

**Cập nhật nghiệm thu:** đã nối baseline vào gate v1.2 và kiểm tra ca sai số lớn; chủ dự án chấp nhận phạm vi nghiên cứu 35/40. Xem [biên bản SCRUM-373](SCRUM373_COMPLETION_20261207.md) để chạy verifier hiện hành. Các mục tìm nguồn/kế hoạch bên dưới được giữ theo thời điểm trước khi nhận dữ liệu; không dùng chúng thay trạng thái nghiệm thu mới.

**Cập nhật sau khi người dùng cung cấp dữ liệu:** đã kiểm ZIP `INSPIRE-AVR (1).zip` (80.435.582 bytes), CRC hợp lệ, đủ 40 ảnh RGB native 2392×2048 và `GT/GT.txt` hai observer; không trùng file/pixel. Archive SHA-256 `062596abc54748d2cca563d09f8256ad5db1ee7156c2b7417d08dbde1e1c369e`; reference SHA-256 `21d5da690f6a26aa0d3678845ce86400c3c8a9aa8d4eef88fe2fb4ce03bfa395`. Ba artifact runtime/RRWNet/LU-Net đã khớp pin. **Baseline đã xong 40 ca: bias +0,01359013 trên 35 ca đo được, coverage87,5%; điều kiện bias đạt, còn giới hạn sai số/abstention.** Xem [báo cáo thực tế](IOWA40_BASELINE_20261207.md). Chưa thay model phục vụ. Evidence riêng tư: `.review-evidence/iowa40-20261207/`; không đưa ảnh/reference gốc lên Git.

## Kết quả tìm kiếm

Đã tìm thấy **INSPIRE-AVR của University of Iowa**, chính là cohort 40 ảnh mà dự án gọi `Iowa40`. Trang trường mô tả có 40 ảnh màu và AVR tham chiếu từ đánh giá của hai chuyên gia bằng IVAN; tham chiếu công bố trên trang là trung bình hai chuyên gia. Dung lượng ZIP được trang ghi khoảng 80 MB. Không nhầm với INSPIRE-stereo hoặc AVRDB100 đang nằm trong thư mục mang tên INSPIRE_AVR cũ. [Nguồn trường](https://eye.medicine.uiowa.edu/inspire-datasets).

Nguồn chính thức hiện chuyển người dùng sang **Download Request của Qualtrics**, không cung cấp một URL ZIP trực tiếp trong phần nội dung đã đọc:

- [Trang giới thiệu của trường](https://eye.medicine.uiowa.edu/inspire-datasets) → mục **INSPIRE-AVR**.
- [Biểu mẫu tải đúng bộ INSPIRE-AVR](https://uiowa.qualtrics.com/jfe/form/SV_bI7SRfh1NayG2wJ?Q_JFE=qdg).

Biểu mẫu yêu cầu JavaScript; công cụ trình duyệt của chat hiện không mở được browser local. Chưa đọc được các trường bên trong, chưa điền/gửi biểu mẫu, chưa xác nhận có link tải ngay hay phải chờ xử lý. Không tự tạo thông tin người yêu cầu hoặc gửi một yêu cầu thay mặt nhóm.

Trang trường cho phép dùng miễn phí cho nghiên cứu/giáo dục, cấm thương mại và phân phối lại, yêu cầu lấy dữ liệu trực tiếp từ trường và trích dẫn công trình tương ứng. Giữ dữ liệu gốc ngoài Git/gói bàn giao; không dùng mirror không rõ nguồn làm benchmark chính thức. [Điều kiện trên trang trường](https://eye.medicine.uiowa.edu/inspire-datasets).

## Cần làm để nhận dữ liệu

1. Người đại diện nhóm mở biểu mẫu chính thức bằng browser, điền thông tin thật theo các trường biểu mẫu yêu cầu.
2. Mục đích có thể mô tả bằng nội dung: “Academic software engineering project: independent evaluation of automated retinal arteriolar-to-venular ratio measurements against INSPIRE-AVR references; no commercial use or dataset redistribution.” Đây là gợi ý nội dung, không phải xác nhận đã gửi.
3. Nhận và tải bộ gốc theo hướng dẫn trường. Lưu URL nguồn, ngày nhận và điều kiện đi kèm; giữ nguyên ZIP để tính SHA-256.
4. Đặt tại thư mục riêng, ví dụ `D:\AURA-PRIVATE\Iowa40`; không chép vào training split hoặc Kaggle input của RRWNet/RET V2.
5. Kiểm thực tế archive trước khi chạy. Chưa có ZIP nên cấu trúc file và định dạng reference dưới đây chỉ là **kỳ vọng của parser hiện tại**, chưa phải cấu trúc đã xác minh của bản trường cấp.

## Những điểm cần chỉnh trong công cụ dự án

| Nơi | Hiện trạng | Hướng xử lý đúng |
|---|---|---|
| `src/ai-core/scripts/benchmark_expert_references.py:48` | Parser đòi `GT/GT.txt`, 40 dòng `image1.jpg`…`image40.jpg`, hai cột observer; ảnh trong `org/`; kích thước 2392×2048 | Đối chiếu archive thật. Nếu layout khác, viết adapter có test và mapping 1:1; không tự tạo cột observer hoặc ghép reference theo thứ tự đoán |
| `benchmark_expert_references.py:121` | Đã tính coverage, MAE/bias/RMSE/limits of agreement với trung bình và từng observer | Tái sử dụng; giữ toàn bộ 40 ca trong mẫu số và xuất lý do từng ca không đo được |
| CLI của benchmark | `--dataset` chỉ nhận `inspire-avr` hoặc `hrf-od`; cần `--model` và `--sha256` | Hướng dẫn acquisition cũ dùng `--dataset iowa` và thiếu model/hash không chạy được. Dùng lệnh đúng bên dưới |
| `evaluate_v2_protocol.py:455` | `evaluate_iowa40()` tạo cố định `NOT_TESTED_MISSING_EXTERNAL_DATASET` | Giữ nguyên báo cáo lịch sử. Tạo đường nhận receipt Iowa mới có provenance/model/source/reference hashes; không đổi hằng số thành PASS |
| `verify_w8_v2_acceptance.py` và các registry/receipt lịch sử | Cố định gate mở để bảo toàn snapshot cũ | Giữ validator lịch sử; bổ sung phiên bản evidence/validator hiện hành nhận benchmark thật, không tháo guard lịch sử để có màu xanh |
| Gate `|bias| <= 0.02` | Là yêu cầu dự án; chưa có receipt mới | Giữ ngưỡng. Khóa cách xử lý ca không đo được và mức coverage cần nghiệm thu trước khi xem kết quả; không tính 1–2 ca đo được là đã đạt đủ cohort |

Trang dataset dùng tham chiếu trung bình hai chuyên gia; bài báo gốc mô tả dùng observer 1 làm chuẩn và observer 2 để đo khác biệt giữa người đọc. Vì thế cần ghi rõ comparator chính **trước khi xem dự đoán**, đồng thời báo cáo cả ba cách so. Không chọn comparator nào cho bias đẹp hơn. [Bài báo gốc: Niemeijer và cộng sự, DOI 10.1109/TMI.2011.2159619](https://pubmed.ncbi.nlm.nih.gov/21690008/).

## Quy trình đánh giá và cải thiện

### 1. Khóa dữ liệu và bản đo

Kiểm ZIP/hash, đủ 40 ảnh, định danh không trùng, RGB/native geometry, reference hữu hạn và đúng ca. Lập manifest ảnh/reference. Khóa model descriptor, RRWNet, LU-Net, source, threshold và config; không thay model đang demo. Kiểm nguồn training của các component để không mặc định cohort độc lập nếu artifact không chứng minh được.

Đây là bộ đánh giá AVR, không có nghĩa đã có nhãn CAD/stroke hoặc có thể dùng train RET V2.

### 2. Chạy bản hiện hành làm baseline

Chỉ chạy khi đã có dữ liệu và đủ artifact đúng hash. Ví dụ PowerShell dưới đây lấy đúng hash descriptor hiện có trong registry; đường dẫn artifact phải tồn tại hoặc được operator trỏ đến bản đang phục vụ đã xác minh:

```powershell
$env:PYTHONPATH = Join-Path (Get-Location) 'src\ai-core'
$iowaRoot = 'D:\AURA-PRIVATE\Iowa40'
$avrDescriptor = Join-Path (Get-Location) 'model-artifacts\avr-rrwnet-rite\runtime.json'
$descriptorSha = 'a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa'
if (-not (Test-Path -LiteralPath $avrDescriptor)) { throw 'Thiếu descriptor; lấy đúng bộ artifact phục vụ trước khi chạy.' }
if ((Get-FileHash -LiteralPath $avrDescriptor -Algorithm SHA256).Hash.ToLowerInvariant() -ne $descriptorSha) { throw 'Descriptor không khớp bản đã khóa.' }
python src/ai-core/scripts/benchmark_expert_references.py `
  --dataset inspire-avr --root $iowaRoot `
  --model $avrDescriptor --sha256 $descriptorSha `
  --output '.review-evidence/iowa40-baseline-20261207/report.json' `
  --prediction-cache '.review-evidence/iowa40-baseline-20261207/neural-cache'
```

Dùng môi trường nghiên cứu đã có torch/scipy/skimage/onnxruntime/xlrd và model phụ thuộc; không tự cài lại dependencies của container serving. Report không ghi đè nếu tên output đã tồn tại. Đổi tên thư mục cho mỗi lượt mới. Cache chỉ giúp chẩn đoán/đo hình học; không dùng timing cache-hit làm benchmark độ trễ thực.

### 3. Xác định nguyên nhân trên dữ liệu phát triển riêng

Chưa có kết quả 40 ca nên chưa kết luận nguyên nhân hiện tại. Cần kiểm từng tầng, ưu tiên lỗi được chứng minh thay vì train lại toàn bộ:

| Tầng | Cần kiểm | Cải thiện nếu phát hiện lỗi |
|---|---|---|
| Đĩa thị/Zone B | Tâm, bán kính, mapping resize→native; vùng đo 2R–3R từ tâm | Sửa geometry hoặc cải thiện OD trên dữ liệu development có nhãn; không dùng tâm tham chiếu Iowa ở serving |
| Mask và A/V | Mất mạch nhỏ, nhầm động/tĩnh mạch, ảnh hưởng nén/scale | So RRWNet hiện hành/candidate trên mask validation riêng; fine-tune bằng dữ liệu có mask phù hợp nếu thực sự cần |
| Cây mạch | Một thân bị đếm nhiều lần, parent/child, crossing và bifurcation | Sửa grouping/topology với regression; không lấy các mảnh cùng thân thành nhiều mạch để đủ sáu |
| Caliper | Vuông góc, hai biên native, CLR, gần junction/ngoài Zone B | Sửa lỗi đo cụ thể; giữ guard khoảng cách và vùng đo, không ép đủ năm vị trí |
| Tổng hợp AVR | Chọn sáu thân độc lập mỗi lớp, thứ tự ghép Knudtson, CRAE/CRVE | Đối chiếu công thức và selection; không thay bằng trung bình tùy ý hay cộng offset theo nhãn Iowa |
| Ca unavailable | Quality/OD/thiếu mạch/thiếu caliper | Báo nguyên nhân, cải thiện đúng tầng trên development; không loại ca khỏi mẫu số để làm đẹp bias |

Code hiện tại đã có Knudtson 0.88/0.95, đo native, guard Zone B và thiếu sáu thân thì abstain. Không mặc định viết lại các phần này khi chưa có lỗi tái hiện.

Hiệu chỉnh/chọn model trên AVRDB validation 15 ca và các tập development có nhãn phù hợp. Giữ Iowa ngoài train/threshold/model selection. Nếu đã dùng lỗi Iowa để chọn cấu hình nhiều lần, phải khai báo việc tái sử dụng test và cần cohort mới để tuyên bố ngoại kiểm độc lập.

### 4. Khóa candidate và xác minh gate

- Chạy đủ cohort, giữ ca không đo được kèm lý do và mẫu số 40.
- Báo `bias = mean(prediction - reference)`, MAE, RMSE, limits of agreement, coverage và các hash/provenance; so thêm từng observer.
- Tiêu chí bias dự án giữ `abs(bias) <= 0.02`. Bias nhỏ có thể do lỗi dương/âm triệt tiêu nên không bỏ MAE/coverage hoặc gọi là accuracy 98%.
- Không ký gate nếu receipt thiếu ca, sai nguồn/model/reference, số đo không hữu hạn, không đạt coverage đã chốt hoặc nguồn độc lập chưa được làm rõ.
- Chỉ cập nhật trạng thái **gate hiện hành** từ receipt đủ điều kiện; lưu báo cáo lịch sử nguyên vẹn. Chạy regression phần mềm, kiểm model artifact và rollout/rollback trước khi thay serving.

Không bảo đảm nhận dataset hoặc train thêm sẽ đạt bias mục tiêu. Phần tìm nguồn/hướng dẫn ở trên được lập trước khi nhận ZIP; cập nhật tình trạng thực tế xem đầu tài liệu và báo cáo baseline mới. Không tự thay model hoặc đóng SCRUM-373 từ việc kiểm ZIP hợp lệ.
