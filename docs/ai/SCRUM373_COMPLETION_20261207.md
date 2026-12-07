# SCRUM-373 — nghiệm thu Iowa40 trong phạm vi nghiên cứu

Ngày đối soát: **07/12/2026**. Nhánh: **`fix/m4-iowa373-gate`**. Source nền: `81ef0a2befdad36a6031072dffcc5c1002d7b31f`.

## Kết quả và phạm vi được chấp nhận

Đã nối benchmark Iowa40 vào công cụ gate hiện hành, trạng thái **`PASS_RESEARCH_WITH_LIMITATIONS`**. Chủ dự án xác nhận: **“Chấp nhận phạm vi nghiên cứu 35/40, ghi đầy đủ hạn chế”**. Đây là chấp nhận hồi cứu đúng cohort và phiên bản đã đo; gate cũ chưa đặt mức coverage tối thiểu. Không trình bày 87,5% như ngưỡng đăng ký trước, accuracy hoặc cam kết trên bệnh nhân mới.

| Hạng mục | Kết quả |
|---|---:|
| Inventory / quality admission | 40/40 / 40/40 |
| Đo được / không đo được | **35 / 5** |
| Coverage | **87,5%** |
| Comparator chính, đã dùng trước lượt đo | Trung bình hai observer |
| Bias = mean(prediction − reference), trên 35 cặp | **+0,01359013** |
| Tiêu chí dự án `abs(bias) <= 0.02` | **Đạt** |
| MAE / RMSE | **0,06818635 / 0,12289386** |
| Limits of agreement, bias ± 1,96 SD | **[−0,22929951; +0,25647976]** |
| Sai số tuyệt đối lớn nhất, giữ trong thống kê | **0,62769546**, `image26` |

Các ca `image3`, `image10`, `image11`, `image15`, `image35` giữ `avr=null`, lý do `INSUFFICIENT_SIX_VESSEL_SETS`. Không ép đủ mạch, điền 0 hoặc loại ca khỏi mẫu số coverage. Bias nhỏ không chứng minh từng ca đo đúng. So riêng observer2 có bias **+0,02030441**, vượt 0,02; không tuyên bố mọi comparator đều đạt.

Giữ `clinicalValidation=false`, `autoCloseAllowed=false`; độc lập dữ liệu huấn luyện của component OD chưa được xác lập. Không dùng Iowa để train, chọn model hoặc hiệu chỉnh threshold. Không đổi model/container đang demo.

## Đã triển khai

- [Registry v1.2](../benchmarks/w8_current_serving_registry_v1.2.json) nối [receipt thống kê](../benchmarks/iowa40_baseline_20261207.json) qua SHA-256, ghi quyết định/phạm vi hồi cứu và pin predecessor v1.1. Model và ngưỡng serving giữ nguyên.
- [`verify_iowa_gate.py`](../../src/ai-core/scripts/verify_iowa_gate.py) kiểm toàn vẹn receipt, 40 ca, coverage, comparator, bias/MAE/RMSE nhất quán, ca unavailable, quyết định nghiệm thu, pin 3 artifact AVR và 7 tệp xử lý đang phục vụ. Sai dữ liệu/hash/source/phạm vi thì thất bại, không tự nới ngưỡng.
- Có hai mức bằng chứng: `FROZEN_PUBLIC_RECEIPT_ONLY` cho CI không có dữ liệu ngoài; `PRIVATE_EVIDENCE_VERIFIED` khi operator cung cấp ZIP gốc, full report, protocol, ảnh/GT và artifact. Mức private kiểm lại pairing, 40 ảnh/pixel hash không trùng, phép tính ba comparator, tỷ số CRAE/CRVE, 5 giá trị null và sai số lớn nhất. Cả hai đều ghi `freshBenchmarkExecuted=false`: đây là kiểm bằng chứng đã đo, không giả một lượt inference mới.
- Công cụ registry, candidate release manifest và repro pack dùng v1.2. Repro pack chỉ nhận đúng receipt thống kê đã khóa; không chứa ảnh/GT/NPZ/weights/credentials. Giữ nguyên mọi JSON lịch sử v1.0/v1.1/S7/S8; verifier lịch sử tiếp tục báo trạng thái theo snapshot cũ.
- Receipt raw SHA dùng LF cố định trong `.gitattributes` để không sai hash khi checkout Windows/Linux. Hướng dẫn dựng máy sạch đã sửa lệnh benchmark từ `--dataset iowa` không tồn tại sang `--dataset inspire-avr` cùng model/hash bắt buộc.

## Kiểm tra ca sai số lớn `image26`

Đã tái lập từ xác suất RRWNet đã khóa danh tính và ảnh native, chạy lại bước xác định OD từ ảnh. Không truyền reference vào suy luận; không đảo A/V, clip AVR hoặc bỏ ca.

| Đại lượng | Kết quả máy |
|---|---|
| Sáu khẩu kính được máy chọn là động mạch (px) | 34; 25; 24,75; 20,25; 19,75; 19,75 |
| Sáu khẩu kính được máy chọn là tĩnh mạch (px) | 22,25; 19,75; 14,25; 12,125; 10; 8,25 |
| CRAE / CRVE (px) | **42,458 / 32,718** |
| AVR | **1,2976954581575888** |
| Caliper đã kiểm | **73** |

OD, AVR, CRAE và CRVE tái lập khớp baseline. Các endpoint nằm trong ảnh native/Zone B, chiều dài caliper khớp khoảng cách Euclid, đủ mẫu theo guard, spacing theo cung hợp lệ và median khẩu kính khớp từng nhánh. ID nhánh nguồn không bị dùng lại trong bộ máy chọn. Đã xem ảnh native, overlay mask và caliper; hình học hợp lệ không chứng minh đúng biên giải phẫu hoặc đúng định danh sinh học.

Phép tổng hợp Knudtson và phép chia không gây ra tỷ số lớn: bộ khẩu kính được máy gán/chọn làm động mạch đã lớn hơn bộ tĩnh mạch trước phép chia. **Chưa đủ nhãn từng thân/biên để phân định lỗi A/V, grouping/chọn thân hay đo biên.** Muốn cải thiện phải đánh giá trên dữ liệu development có nhãn phù hợp, không sửa tay theo AVR reference của ca này.

Diagnostic riêng tư: `.review-evidence/scrum373-20261207/diagnostic/diagnostic.json`, SHA-256 `461a2b697b32d7b9cb665118b4c83d3b471fa0dab923d9731bdcd9951ac21d20`. Hai overlay chỉ giữ local; không phân phối ảnh Iowa trong Git/gói bàn giao. Regression giữ tỷ số >1 từ đúng các khẩu kính máy này, không đưa nhãn chuyên gia vào test suy luận.

## Kiểm thử và cách tái kiểm

| Phép kiểm đã chạy | Kết quả |
|---|---|
| Full AI suite, có cấu hình bằng chứng Iowa thật | **398 passed, 5 skipped**, 8 dependency deprecation warnings; 183,92 s |
| Release tools unittest suite | **73 tests, OK**, 11,41 s |
| Kiểm lại gate/registry/repro sau khi chốt tài liệu và LF | **48 passed**, không skip; 12,41 s |
| Gate private bắt buộc | **PASS**, `PRIVATE_EVIDENCE_VERIFIED` |
| Registry current + historical | **PASS metadata**, pin lịch sử giữ nguyên |
| Verifier nghiệm thu V2 lịch sử | **PASS snapshot lịch sử** |

Năm skip: test INSPIRE_AVR cũ chưa gắn thư mục; test shell yêu cầu POSIX; actual exported ResNet34 A chưa cấu hình trong checkout; hai test thiếu HRF giải nén. Test private Iowa mới **đã chạy và đạt**, không nằm trong các skip. Log/JUnit giữ tại `.review-evidence/scrum373-20261207/{ai-tests.log,ai-tests.xml,release-tests.log,final-targeted.log,gate-private.json}`. Repro pack kiểm thành công, 19 tệp metadata/config/docs cùng manifest; ảnh/GT/weights không được kèm.

Chạy từ repo, với môi trường Python AI đã cài:

```powershell
$env:PYTHONPATH = 'src/ai-core'
python src/ai-core/scripts/manage_w8_artifact_registry.py --verify --profile both
python src/ai-core/scripts/verify_iowa_gate.py
python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify
python src/ai-core/scripts/manage_w8_artifact_registry.py --profile current `
  --bundle-repro-pack '.review-evidence/scrum373-repro.zip'
```

Để kiểm private, thay các đường dẫn mẫu bằng vị trí bằng chứng được cấp quyền; không upload dữ liệu gốc lên Git. `$evidenceRoot` phải chứa `baseline/report.json`, `protocol.json`, `input-verification.json` và `dataset/INSPIRE-AVR/{GT/GT.txt,org/*.jpg}`. `$artifactRoot` chứa đúng 3 artifact AVR đã khóa.

```powershell
$evidenceRoot = 'D:\AURA-PRIVATE\iowa40-20261207'
$artifactRoot = 'D:\AURA-PRIVATE\avr-rrwnet-rite'
$originalZip = 'D:\AURA-PRIVATE\INSPIRE-AVR.zip'
python src/ai-core/scripts/verify_iowa_gate.py --require-private-evidence `
  --evidence-root $evidenceRoot --artifact-root $artifactRoot --archive $originalZip `
  --output '.review-evidence/scrum373-private-new.json'
```

Thiếu một thành phần hoặc hash không khớp sẽ FAIL, không hạ về metadata. Output đã có nội dung khác sẽ không bị ghi đè. Lượt đo baseline gốc và nguồn/hash đầy đủ xem [báo cáo baseline](IOWA40_BASELINE_20261207.md).

## Nội dung bàn giao / comment SCRUM-373

Đã hoàn tất nối evidence Iowa40 thật vào gate v1.2 và kiểm outlier image26. Inventory 40/40, đo được35/40, unavailable5 giữ null; bias so trung bình hai observer +0,01359013 đạt |bias|<=0,02, MAE0,06818635, sai số lớn nhất0,62769546 vẫn được giữ. Chủ dự án chấp nhận hồi cứu phạm vi nghiên cứu35/40, clinicalValidation=false. Gate PASS_RESEARCH_WITH_LIMITATIONS; private evidence đã kiểm hash/pairing/model/source và tính lại metrics. Image26 tái lập đúng số học/73caliper, còn hạn chế định danh A/V và độ đúng biên/chọn thân cần nhãn development. Full AI398pass/5skip, release73pass. Không thay model, không tune Iowa, không phân phối ảnh/GT.

Jira đọc ngày07/12 đã ở **Done** nhưng description còn số V8 và ghi chú giữ In Review. Lượt này **chưa đăng comment, chưa sửa description/trạng thái Jira**; nội dung trên để nhóm bổ sung bằng chứng mới, không thay metric cũ bằng metric của cohort/phiên bản khác.

## Tích hợp develop ngày 07/12/2026

Commit sửa Iowa được chuyển sang nền `develop` trước khi merge: đúng 14 tệp trong phạm vi gate/bằng chứng/hướng dẫn, không kéo theo 9 commit tính năng sơ đồ/camera/CDS/RET đang nằm trên nhánh nền cũ. Bảy tệp xử lý phép đo giữa hai nền khớp hoàn toàn; các nhánh tính năng khác được bảo toàn.

Kiểm sau hợp nhất: **48 bài gate/registry/repro đạt**, gồm private Iowa thật; **73 bài release đạt**. Registry hiện hành và verifier lịch sử đều đạt; `git diff --cached --check` không báo lỗi. Lịch sử Git xác định commit merge thực tế.

Chưa deploy container hoặc đổi model đang demo. Checkout mới không chứa 5 artifact external ở đường dẫn serving chuẩn nên `servingReady=false`; xác minh metadata không thay thế gate dựng máy sạch. Chưa chạy lại toàn bộ web/backend hoặc đánh giá bệnh hệ thống trong lần merge này.
