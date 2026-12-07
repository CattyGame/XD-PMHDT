# Iowa40 baseline thực tế — 07/12/2026

## Kết luận

**Bổ sung sau khi chốt phạm vi:** chủ dự án đã chấp nhận nghiệm thu nghiên cứu **35/40**, giữ đầy đủ hạn chế. Công cụ gate hiện hành dùng [registry v1.2](../benchmarks/w8_current_serving_registry_v1.2.json), trạng thái `PASS_RESEARCH_WITH_LIMITATIONS`; xem [biên bản hoàn tất SCRUM-373](SCRUM373_COMPLETION_20261207.md). Đây là chấp nhận hồi cứu riêng cohort này, không phải ngưỡng coverage đã định trước. Các đoạn dưới ghi lại thời điểm lập baseline trước quyết định đó.

**Đã chạy đủ inventory 40 ca. Điều kiện số học `|bias| <= 0.02` đạt trên 35 ca có phép đo, với comparator là trung bình hai observer đã chọn trước lượt chạy.** Coverage là **35/40 = 87,5%**; 5 ca không đủ sáu thân mạch mỗi loại giữ `avr=null`, không bị loại khỏi mẫu số coverage.

Đây là benchmark mới trên Iowa40 thực, khác với số liệu surrogate AVRDB29 lịch sử. Không so hai cohort như cùng một tập để tuyên bố model cải thiện một tỷ lệ nào đó. Không train lại, hiệu chỉnh threshold, thay weights hoặc loại outlier để có kết quả này.

Kết quả này **không chứng minh mọi ảnh đo chính xác**: MAE là 0,06819, có một sai số tuyệt đối 0,62770 và độ phân tán đáng kể. Gate hiện hành trong registry/Jira chưa tự đổi trạng thái: báo cáo riêng ghi nhận điều kiện bias PASS; ngưỡng coverage chưa được định nghĩa trong gate cũ và nguồn training OD chưa được artifact xác lập. Không tự thêm một ngưỡng coverage rồi tuyên bố đã đạt, cũng không giấu 5 ca không đo được.

## Dữ liệu và tính toàn vẹn

- Người dùng cung cấp `INSPIRE-AVR (1).zip`, 80.435.582 bytes; cấu trúc khớp bộ Iowa40 được [Đại học Iowa mô tả](https://eye.medicine.uiowa.edu/inspire-datasets). Không có checksum nhà phát hành để xác thực độc lập nguồn ZIP.
- CRC hợp lệ; trích xuất đúng 40 ảnh và bảng `GT/GT.txt`; bỏ qua 11 entry thư mục/metadata macOS không dùng cho benchmark.
- 40 ảnh RGB native **2392×2048**, không trùng SHA tệp hoặc SHA pixel; 40 ID khớp một-một với bảng hai observer.
- Archive SHA-256: `062596abc54748d2cca563d09f8256ad5db1ee7156c2b7417d08dbde1e1c369e`.
- Reference SHA-256: `21d5da690f6a26aa0d3678845ce86400c3c8a9aa8d4eef88fe2fb4ce03bfa395`.
- Dữ liệu gốc và báo cáo chi tiết có reference nằm trong `.review-evidence/iowa40-20261207/`, được Git ignore. Không đưa ảnh hoặc bảng reference gốc vào tài liệu bàn giao/Git.

## Model, source và môi trường

| Artifact | SHA-256 |
|---|---|
| Runtime descriptor | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` |
| RRWNet RITE | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` |
| LU-Net v2 ONNX | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` |

Đã đọc hash ba tệp trong Docker `aura-retinal-screening-ai-core-1`: khớp hoàn toàn với artifact offline. Bảy tệp xử lý cốt lõi `avr_model`, `avr_rrwnet`, `avr_optic_disc`, `avr_geometry`, `avr_service`, `frangi_service`, `vision_runtime` cũng khớp SHA giữa checkout và image serving. Không thay container/config/model đang demo.

Checkout: `81ef0a2befdad36a6031072dffcc5c1002d7b31f`. Offline Windows CPU, Python3.14.8, Torch2.15.0+cpu, NumPy2.5.3, ONNXRuntime1.31.1, 2 Torch thread. Serving dùng Linux/Python3.12.3, cùng phiên bản Torch/NumPy/ONNXRuntime. Đây không phải phép kiểm HTTP, độ trễ production hoặc thay thế nghiệm thu liên dịch vụ.

Giao thức: `zone-b-six-native-edge-graph-v9`, descriptor threshold 0,5, native caliper, CRAE/CRVE theo Knudtson. Chạy `benchmark_expert_references.py --dataset inspire-avr`; đóng băng model/source/reference và giữ ca quality/measurement unavailable. Không truyền landmark/mask/AVR reference vào hàm suy luận. Thời gian toàn lượt **20,06 phút**, có khởi tạo và cache xác định danh tính; không dùng timing cache-hit làm SLO inference.

## Kết quả

| Chỉ tiêu | Giá trị | Phạm vi |
|---|---:|---|
| Inventory đã xử lý | 40/40 | Không bỏ ca |
| Qua kiểm chất lượng ảnh | 40/40 | Chỉ là admission của thuật toán |
| Có phép đo AVR | 35/40 | Coverage 87,5%, không là accuracy |
| Không đo được | 5/40 | `INSUFFICIENT_SIX_VESSEL_SETS` |
| Bias so trung bình hai observer | **+0,01359013** | 35 cặp; `prediction - reference` |
| `abs(bias) <= 0.02` | **PASS số học** | Trên 35 ca có phép đo |
| MAE | 0,06818635 | Không nhầm với bias |
| RMSE | 0,12289386 | 35 cặp |
| Median absolute error | 0,04642002 | 35 cặp |
| Bias ± 1,96 SD | −0,22929951 đến +0,25647976 | Giới hạn đồng thuận mô tả; không phải CI của bias |
| Sai số tuyệt đối lớn nhất | **0,62769546** | `image26`; giữ nguyên trong mọi chỉ tiêu |

### Báo đầy đủ từng comparator

| Tham chiếu | Số cặp | Bias | MAE |
|---|---:|---:|---:|
| **Trung bình hai observer — comparator chính** | 35 | **+0,01359013** | 0,06818635 |
| Observer1 | 35 | +0,00687584 | 0,07333810 |
| Observer2 | 35 | +0,02030441 | 0,06909796 |

Riêng comparator observer2 vượt 0,02 một chút; không tuyên bố cả ba cách so đều đạt và không đổi comparator sau khi nhìn kết quả. Khác biệt giữa hai observer trên toàn bộ 40 ca có MAE 0,052 và bias +0,0065; mẫu số khác 35 ca đo được nên không dùng hai MAE đó để tính phần trăm model tốt/xấu hơn.

## Năm ca không đo được

| Ca | Thân động mạch hợp lệ | Thân tĩnh mạch hợp lệ | Lý do |
|---|---:|---:|---|
| image3 | 4 | 6 | Không đủ bộ 6+6 |
| image10 | 4 | 5 | Không đủ bộ 6+6 |
| image11 | 5 | 6 | Không đủ bộ 6+6 |
| image15 | 6 | 3 | Không đủ bộ 6+6 |
| image35 | 5 | 5 | Không đủ bộ 6+6 |

Trong các nhánh bị loại của năm ca này có 85 lượt `UNSTABLE_NATIVE_EDGE_WIDTH` và 7 lượt `AMBIGUOUS_AV_CLASS`. Đây là lý do guard loại nhánh, chưa là kết luận bác sĩ về giải phẫu hoặc chứng minh nguyên nhân của bias. Không nới guard/đếm trùng mạch để ép đủ sáu.

`image26` có AVR dự đoán lớn hơn 1 và sai số rất lớn so với reference. Chưa có nhãn riêng từng thân mạch/caliper để quy nguyên nhân; cần kiểm A/V, grouping sáu thân và edge measurement. Không loại ảnh hoặc clip AVR về 1 sau khi thấy ground truth.

## Hướng xử lý tiếp

1. **Ghi nhận kết quả thực:** điều kiện bias đã có phép đo đạt, lý do “chưa có Iowa” đã được giải quyết cho operator này. Các JSON nghiệm thu lịch sử vẫn là snapshot cũ, không viết lại số liệu cũ.
2. **Nối evidence hiện hành:** thêm đường nhận receipt đã xác minh vào công cụ tổng hợp/gate mới; ghi rõ bias tính trên 35 ca, coverage35/40, comparator, hash và giới hạn nguồn huấn luyện. Không chỉ sửa hằng `NOT_TESTED` thành `PASS`.
3. **Chốt phạm vi nghiệm thu:** gate cũ chưa quy định coverage. Không tự diễn giải `bias PASS` thành mọi ảnh đo được, “accuracy98%” hay chứng nhận lâm sàng. Nếu nhóm nghiệm thu research/demo với abstention, ghi rõ 87,5% coverage và giới hạn sai số từng ca.
4. **Cải thiện độ đúng từng ca trên dữ liệu development khác:** ưu tiên kiểm phần native-edge và chọn thân mạch, đánh giá A/V với mask phù hợp; dùng AVRDB validation hoặc bộ nhãn development được phép. RET-Amrita V2 là nhánh bệnh hệ thống, không tự sửa được phép đo AVR.
5. **Giữ ngoại kiểm trung thực:** không train/tune/chọn threshold theo 40 reference này. Nếu dùng Iowa để chọn cấu hình nhiều lần, cần khai báo tái sử dụng test và cohort mới để kết luận ngoại kiểm độc lập.

## Bằng chứng và kiểm chéo

- [JSON tổng hợp không chứa ảnh/reference gốc](../benchmarks/iowa40_baseline_20261207.json), SHA-256 `e891cc9e68e94793b70951cb931ee47098cf83d2ecb03f39c4a0a184ec635a45`.
- Full report riêng tư: `.review-evidence/iowa40-20261207/baseline/report.json`, SHA-256 `4333fb9e64fc9bc2ba784cf50074c6902109a683425921ac6099e3ee9d385583`.
- Input receipt, protocol, log và đọc hash serving cùng thư mục riêng tư. Protocol SHA-256 `0b4ca9647ab750c867be4d491c7030e32aa255b894793728684c779fe4b49579`.
- Chương trình kết thúc exit0; đúng 40 ID, source/reference/ảnh/model không thay trong lượt đo. Đã tính lại bias/MAE bằng Python standard library, khớp kết quả NumPy trong sai số `1e-12`; kiểm pairing với manifest gốc; mọi ca unavailable giữ `predicted_avr=null`.

Tại thời điểm lập baseline: chưa train model mới, chưa sửa thuật toán đo, chưa sửa gate registry hoặc Jira. Registry hiện hành được nối sau đó theo bổ sung đầu tài liệu; các snapshot cũ không đổi. Chưa xác lập độc lập dữ liệu huấn luyện của component OD và chưa đánh giá khả năng dự báo bệnh hệ thống từ AVR.
