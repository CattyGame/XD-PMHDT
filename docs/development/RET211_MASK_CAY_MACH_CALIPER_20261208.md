# RET211: điều tra mask → nhánh mạch → vị trí đo

Ngày: 08/12/2026. Nhánh: `fix/ret211-vessel-measurements`.

**Chưa đạt mục tiêu đo AVR, CRAE, CRVE cho hai ảnh RET211. Không có bản cải tiến đủ điều kiện đưa vào demo.** Đã thử các giả thuyết hậu xử lý và mask với cùng trọng số chính, đo lại toàn bộ Iowa40, sửa việc đối chiếu nguồn của công cụ gate. Bộ Docker phục vụ và mọi model/threshold phục vụ được giữ nguyên.

## 1. Tái hiện trên ảnh gốc

Hai ảnh `opth_452_211_L_FUNDUS.jpg`, `opth_453_211_L_FUNDUS.jpg` có kích thước 1536×1152, đều là mắt trái của hồ sơ RET-Amrita 211. SHA-256 ảnh được kiểm với inventory trước suy luận. Chạy RRWNet RITE và định vị đĩa thị ONNX đúng các artifact đang phục vụ. Không dùng mask tham chiếu hoặc số đo tay để làm đầu vào AI.

| Ảnh | Động mạch giữ được | Tĩnh mạch giữ được | Nhánh bị loại vì bề rộng/số lát cắt | AVR / CRAE / CRVE |
|---|---:|---:|---:|---|
| opth_452_211_L_FUNDUS.jpg | 3 | 0 | 14 | null / null / null |
| opth_453_211_L_FUNDUS.jpg | 2 | 2 | 14 | null / null / null |

Nguyên nhân không phải mất trường trong API hoặc PDF: pipeline thật trả `INSUFFICIENT_SIX_VESSEL_SETS`. Protocol v9 của dự án yêu cầu 6 mạch mỗi loại, ít nhất 3 lát cắt hợp lệ/nhánh, khoảng cách dọc nhánh tối thiểu 1,5 lần đường kính, CV bề rộng ≤0,25; toàn bộ đoạn caliper nằm trong Zone B và tránh lõi giao cắt. Ba lát cắt, khoảng cách và CV là quy tắc kỹ thuật của dự án, không được trình bày như quy định phổ quát của y khoa.

Các bề rộng ở nhiều nhánh dao động mạnh; một số nhánh ngắn chỉ còn 1–2 lát cắt sau khi loại vùng giao cắt và biên Zone B. Ảnh thứ nhất có 5 thành phần động mạch theo mask/phân lớp với đoạn ≥8 pixel, ngay cả trước khi xét chất lượng caliper. Đây là số thành phần hình học do máy tạo, **không phải bác sĩ đã xác nhận danh tính sinh học**. Việc đếm lại nhánh con/đoạn đứt thành mạch độc lập có thể làm đầy số nhưng sai phương pháp.

## 2. Các cách đã thử ngoại tuyến

| Thử nghiệm | Ảnh 452: A/V giữ được | Ảnh 453: A/V giữ được | Quyết định |
|---|---:|---:|---|
| Bản đang phục vụ | 3/0 | 2/2 | Giữ nguyên |
| Hiệu chỉnh tâm profile theo độ tối cục bộ, giữ điều kiện đo khác | 3/0 | 2/3 | Không đủ bộ mạch; còn làm MAE Iowa xấu hơn |
| TTA 4 phép lật, cùng trọng số, ngưỡng không đổi | 2/1 | 4/3 | Không đủ bộ mạch, tăng số lượt suy luận; không bật |
| Bổ sung mask Frangi hiện có tại nơi RRWNet A/V có hỗ trợ tuyệt đối ≥0,5 | 3/0 | 2/2 | Không khôi phục đủ mạch; không bật |

Một phép debug khác cho thấy giữ lại các đoạn chỉ có 1–2 lát cắt trước khi gom cây có thể tăng số mẫu ở vài cây tĩnh mạch, nhưng vẫn thiếu bộ mạch. Đây chỉ là kiểm tra nguyên nhân loại sớm; không phải thay đổi hợp lệ đã nghiệm thu. Không nới điều kiện này hoặc trộn số đo các nhánh con để tạo AVR.

Tất cả thử nghiệm nằm ngoài đường phục vụ. Giữ `null`, không thay bằng `0`, không quy thiếu số đo thành nguy cơ thấp, không chọn giá trị chỉ để gần nhãn Iowa. Không ghép số đo của hai góc chụp thành một bộ sáu mạch.

## 3. Đối chiếu Iowa40

Đã kiểm toàn bộ 40 ảnh với nhãn trung bình hai người đọc. Giữ cả ca sai số lớn image26 và cả các ca không đo được. Raw probability cache được kiểm bằng pixel SHA, trọng số, mã nguồn suy luận và phiên bản thư viện; các phép so sánh caliper sử dụng cùng đầu ra thần kinh/đĩa thị, không train hoặc hiệu chỉnh theo nhãn Iowa.

| Chỉ số | Bản đang phục vụ | Thử hiệu chỉnh tâm profile |
|---|---:|---:|
| Có số đo / tổng | 35/40 | 35/40 |
| Bias trên các ca đo được | +0,013590 | +0,006806 |
| MAE | 0,068186 | 0,074392 |
| RMSE | 0,122894 | 0,136663 |

Hai tập 35 ca không hoàn toàn giống nhau: thử nghiệm đo thêm image3 nhưng mất image32. Trên **34 ca cùng có số đo**, MAE tăng 0,068748 → 0,070883, RMSE tăng 0,124403 → 0,134621. Bias trung bình đạt ngưỡng không đủ chứng minh cải thiện chất lượng. Vì vậy không đưa cách này vào phục vụ.

Đã chạy lại benchmark đầy đủ bằng **mã nguồn hiện tại**, bao gồm bước kiểm tra chất lượng ảnh và định vị đĩa thị mới chạy lại; kết quả của từng ca, caliper, ảnh nguồn, trạng thái thiếu và tham chiếu đều giống bản đã chấp nhận. Coverage vẫn 87,5%, bias +0,013590, MAE 0,068186. Iowa vẫn là nghiệm thu nghiên cứu có hạn chế; không phải chứng nhận lâm sàng hoặc bảo đảm trên ảnh RET.

## 4. Lỗi gate nguồn đã sửa

Công cụ gate trước đó so SHA của toàn bộ `frangi_service.py` với snapshot 07/12. Việc bổ sung độ ngoằn ngoèo sau snapshot làm SHA đổi, khiến 4 test gate lỗi dù phép đo AVR/quality không đổi.

Đã thêm phiếu `docs/benchmarks/iowa40_source_revalidation_20261208.json`, có 40 cặp fingerprint trước/sau và SHA nguồn hiện tại. Công cụ chỉ chấp nhận phiếu nếu tất cả ca giống hệt, model/tham chiếu/giới hạn không đổi. Chế độ private đọc lại report mới và cũ, ảnh/GT gốc, artifact và source để xác minh các fingerprint, không chỉ tin cờ trong JSON.

Báo cáo `iowa40_baseline_20261207.json`, SHA của báo cáo đó và quyết định chấp nhận nghiên cứu 35/40 ban đầu **không sửa**. Mọi khác biệt kết quả hoặc thiếu ca đều bị từ chối. Gói tái lập chỉ thêm metadata dẫn xuất, không chứa ảnh, GT, cache hay trọng số. Tham số `freshBenchmarkExecuted=false` của công cụ gate có nghĩa công cụ gate không tự chạy suy luận; benchmark hiện tại đã được chạy riêng trước khi tạo phiếu kiểm lại nguồn.

## 5. Kiểm tra và bàn giao

- Các phép đo trên hai ảnh đều được chạy bằng code thật; có raw cache, snapshot từng nhánh, caliper và ảnh Zone B để truy vết.
- Benchmark Iowa hiện tại: đủ 40 ca, 40/40 fingerprint giống lịch sử; ảnh, GT và model SHA hợp lệ.
- Bộ test hình học, phép đo, gate và bàn giao artifact: **107 passed**, chạy với cả bằng chứng Iowa private thật, không bỏ qua phép kiểm ảnh/GT/artifact.
- Kiểm tra Docker: 13 container đang chạy, image phục vụ khớp bản demo trước lượt điều tra; AI core/worker và các model chính không đổi.
- Chưa merge vào `develop`; không build/rollout một thuật toán đo mới vì chưa đạt yêu cầu trên RET211.

Bằng chứng cục bộ: `.review-evidence/ret211-caliper-20261208/` trong checkout `sprint6-completion/XD-PMHDT`, gồm `baseline-summary.json`, `iowa-comparison.json`, `current-baseline/report.json`, `gate-private-verification.json`, log test và thư mục riêng từng ảnh. Các ảnh/NPZ/report private không đưa vào Git.

## 6. Điều kiện để tiến tiếp

Với hai ảnh này, chưa có căn cứ để chỉ thay hậu xử lý mà bảo đảm đủ AVR/CRAE/CRVE đúng protocol. Cần mask A/V và danh tính các mạch được người có chuyên môn đối chiếu trên ảnh native để phân biệt thiếu mạch do model, do chất lượng ảnh hay do quy tắc đo. Dùng các nhãn đó để đánh giá một cải tiến segmentation hoặc fine-tune riêng; chỉ đổi model chính sau khi có so sánh phù hợp và được duyệt. Không hardcode mask/số đo cho hai ca demo.

Tài liệu phương pháp tham chiếu: [ARIC retinal vessel measurement protocol](https://aric.cscc.unc.edu/aric9/sites/default/files/public/visitdocuments/v5/14b1%20ARIC%20NCS%20VM%20Protocol%2011.23.10.pdf), [Knudtson và cộng sự, 2003](https://pubmed.ncbi.nlm.nih.gov/14562179/). Quy tắc dự án và giới hạn được nêu riêng ở trên.
