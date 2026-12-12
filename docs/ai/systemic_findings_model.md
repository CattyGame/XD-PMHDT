# Model nhận định gợi ý cho bác sĩ

Nhánh: `feat/m4-systemic-findings-model`. Model này độc lập với ResNet34 A phân loại DR và RRWNet đang phục vụ. Không tự cập nhật registry hoặc luồng web.

## Bản chính được chốt

Ngày **07/12/2026**, chủ dự án xác nhận chọn **systemic V1** làm bản chính cho nhánh nhận định bệnh hệ thống sau khi đối chiếu [kết quả RET-Amrita V2](RET_AMRITA_V2_REVIEW_20261207.md).

- Phiên bản: `aura-systemic-findings-linear-v1`.
- Artifact: `model-artifacts/systemic-findings-v1/model.json`; SHA-256 `867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d`.
- Giữ nguyên trọng số, preprocessing, ngưỡng và cơ chế chặn nhận định của V1. `odir_h_label` và `hypertension` có thể trả tín hiệu nghiên cứu; CAD và stroke history tiếp tục `INSUFFICIENT_EVIDENCE`, không phát score/nhận định bệnh như một kết quả đạt.
- V2 giữ làm candidate đối chiếu nghiên cứu, không thay V1 và không ghép head CAD V2 vào bản chính trong quyết định này.
- Trạng thái lựa chọn: **đã chốt V1**. Trạng thái triển khai: **công cụ offline, chưa tích hợp API/web**. Quyết định chọn bản chính không tự xác nhận đã triển khai, hiệu chuẩn hoặc kiểm định lâm sàng.

ResNet34 APTOS cho DR và RRWNet RITE cho đo mạch giữ vai trò hiện hành riêng. Bác sĩ vẫn xem xét/xác nhận các nhận định được phép trả trong phạm vi nghiên cứu.

## Đầu ra

| Nhãn | Đích học từ nguồn | Phạm vi |
|---|---|---|
| `odir_h_label` | H trong ODIR, ở cấp bệnh nhân dựa trên hai mắt | Tín hiệu tương ứng nhãn nguồn; không là tổn thương riêng ở mỗi mắt |
| `hypertension` | Chẩn đoán tăng huyết áp trong hồ sơ RET-Amrita | Nhãn bệnh đã ghi nhận |
| `coronary_artery_disease` | Bệnh mạch vành trong hồ sơ RET-Amrita | Nhãn bệnh đã ghi nhận |
| `stroke_history` | Tiền sử đột quỵ trong hồ sơ RET-Amrita | Không dự báo đột quỵ tương lai hoặc chẩn đoán đột quỵ cấp |

Mỗi nhận định có score, ngưỡng validation, nguồn, phiên bản/hash, báo cáo holdout và `physician_review_required=true`. `REVIEW_SIGNAL` nghĩa là tín hiệu vượt ngưỡng nghiên cứu; `NO_MODEL_SIGNAL` không loại trừ bệnh. `clinical_risk_available=false` và `clinical_risk_level=null` ở cả hai trường hợp. Không sinh hướng dẫn điều trị hoặc thuốc từ score.

Sau khi xem holdout V1, đã bổ sung chặn nhận định khi chưa có bằng chứng: trên mọi tập test, cả đa ảnh và ảnh đại diện phải có cận dưới CI AUC bootstrap theo record >0,5 và balanced accuracy >0,5. Nếu không, trả `INSUFFICIENT_EVIDENCE`, score/ngưỡng đầu ra null; trọng số và kết quả thô vẫn giữ để nghiên cứu. Đây là quy tắc dừng tối thiểu bổ sung sau đánh giá, không phải tiêu chí nghiệm thu lâm sàng đã định trước; không dùng để thay đổi trọng số hoặc ngưỡng đã học.

## Huấn luyện

1. `prepare_systemic_findings.py` đọc ZIP ODIR và TAR RET-Amrita, kiểm tra metadata, ghép ID và cách ly nhãn bất đồng/view sai/nhóm ảnh trùng. Một hồ sơ không tách qua nhiều tập. Không đưa tuổi, giới, từ khóa chẩn đoán hay ID vào đặc trưng.
2. `train_systemic_findings.py extract` dùng ResNet34 ImageNet đóng băng, full-frame giữ tỷ lệ/pad 224, normalization ImageNet, average pool 512 chiều. Trích xuất mỗi ảnh một lần, cache có manifest/encoder/geometry/hash và progress ghi nguyên tử.
3. `fit` gộp trung bình đặc trưng các ảnh cùng hồ sơ. StandardScaler fit trên train; Logistic Regression C=0.01 và balanced weights fit trên train; chọn ngưỡng Youden trên validation, đặt giữa hai score để tránh sai khác dấu phẩy động ngay tại ngưỡng. Holdout không dùng chọn cấu hình/trọng số/ngưỡng.
4. Báo cáo riêng ROC-AUC, PR-AUC, độ nhạy/đặc hiệu và confusion matrix. Phép đo `single_view` chỉ dùng ảnh đầu trong manifest: mắt trái ODIR hoặc tên ảnh đầu theo thứ tự RET, không là bằng chứng cho mọi ảnh/mắt.

### Môi trường

Dependency nghiên cứu tùy chọn trong `src/ai-core/requirements-systemic.txt`. Lượt local trích xuất bằng Python 3.14.8/PyTorch 2.15 CPU và fit bằng Python 3.12.10/scikit-learn 1.9.1, trao đổi feature cache float32; scaler/head tính float64 để khớp suy luận xuất. Trên CPU, cài torch/torchvision bằng index CPU chính thức trước; không thay `requirements.lock` của serving.

Lượt local dùng môi trường PyTorch đã có để trích xuất và môi trường scikit-learn đã có để fit; trao đổi qua NumPy, không cài lại môi trường đang chạy của AURA. Bộ encoder được kiểm bằng SHA-256 `b627a593bcbe140c234610266fe4f8ae95ea42fc881d091c9b6052e6b1d0590f`.

### Lệnh tái lập

Chạy từ repo root; thay các đường dẫn nguồn bằng vị trí trên máy thực tế. Dữ liệu và artifact phải nằm trong thư mục được Git ignore.

```powershell
python src/ai-core/scripts/prepare_systemic_findings.py `
  --odir C:/data/OIA-ODIR.zip `
  --ret-amrita C:/data/OPTHS_1000000049.tar.gz `
  --ret-metadata C:/data/METADATA_and_DESCRIPTION.zip `
  --output .review-evidence/systemic/data

python src/ai-core/scripts/train_systemic_findings.py extract `
  --manifest .review-evidence/systemic/data/manifest.json `
  --encoder C:/data/resnet34-b627a593.pth `
  --cache .review-evidence/systemic/features --threads 2

python src/ai-core/scripts/train_systemic_findings.py fit `
  --manifest .review-evidence/systemic/data/manifest.json `
  --encoder C:/data/resnet34-b627a593.pth `
  --cache .review-evidence/systemic/features `
  --output .review-evidence/systemic/model

python src/ai-core/scripts/train_systemic_findings.py predict `
  --model .review-evidence/systemic/model/model.json `
  --sha256 <SHA256_MODEL_JSON> --images C:/data/fundus.jpg `
  --output .review-evidence/systemic/example.json
```

Các ảnh đưa cùng một lệnh phải thuộc cùng người và cùng đợt khám. Một ảnh có thể thiếu thông tin từ mắt/góc chụp còn lại. Nếu ảnh không đọc được hoặc model/hash không hợp lệ, công cụ trả lỗi thay vì nhận định âm tính.

## Nguồn và giới hạn

- [ODIR](https://odir2019.grand-challenge.org/dataset/): giữ train gốc để chia train/validation; off-site/on-site giữ làm test. 5 ca bất đồng Anh/Trung, ca 4580 view sai và ca 4143 trùng ảnh được cách ly trong nguồn đã kiểm.
- [RET-Amrita](https://ibdc.dbt.gov.in/ibia/study_details_browse/OPTHS_1000000049/): nguồn 500 ảnh/230 hồ sơ, 110 nhãn hypertension, 49 CAD, 33 stroke history. Metadata đính kèm được pin hash; nếu TAR có metadata, nội dung phải khớp. Không lấy N/A thành No.
- Chưa xác minh toàn bộ ảnh gần trùng sau xoay/cắt/nén lại. RET dùng RECORD ID; cần mapping người bệnh trước khi tuyên bố độc lập bệnh nhân giữa các record.
- Các score chưa hiệu chuẩn xác suất; sample nhỏ có khoảng bất định lớn. Có bác sĩ xem xét không biến model thành kết quả đã được kiểm định lâm sàng.
- Không tự động chốt FR-3 toàn phạm vi; chưa có mục tiêu biến cố tương lai/follow-up. Giữ giới hạn nguồn bên cạnh nhận định và quyết định bác sĩ.

## Kiểm thử

`tests/test_systemic_findings.py` bao phủ missing label, chia record, đường dẫn archive, geometry, chống trùng liên thông, train-only scaling, ngưỡng validation, parity hệ số xuất, nonfinite/hash/scope và ý nghĩa âm tính. Kết quả huấn luyện thực tế được ghi trong `training_report.json` của gói model, không tự tạo số đo trong tài liệu.

Lượt kiểm tra ngày 07/12/2026: **16 kiểm thử mới đạt**; toàn bộ bộ kiểm thử `src/ai-core/tests` đạt **350 passed, 5 skipped**, 8 cảnh báo deprecation Starlette, trong 120,23 giây. Các kiểm thử bỏ qua không được tính là đã xác minh. Bằng chứng local: `.review-evidence/systemic-model-20261207/unit-tests.xml` và `ai-regression.xml`. Đây là kiểm thử mã nguồn AI, không thay thế đánh giá lâm sàng hoặc nghiệm thu toàn hệ thống.

## Kết quả lượt local 07/12/2026

Đã trích xuất đủ **10.486 ảnh / 5.223 hồ sơ hợp lệ** từ hai nguồn. ODIR: 4.993 hồ sơ, cách ly 7 ca. RET-Amrita: 230 hồ sơ, đủ 500 ảnh và không có pixel trùng chính xác với ODIR.

Trích xuất ODIR trên CPU 2 thread mất 1.401,43 giây; RET trên CPU 1 thread mất 100,59 giây. Hai nguồn có phần chạy đồng thời nên không cộng thành wall time của toàn lượt. Fit bốn head và báo cáo mất 18,59 giây. Không sử dụng GPU, không dừng Docker, không sửa dữ liệu nguồn hoặc serving registry.

| Nhãn / holdout | Hồ sơ test | Dương tính | ROC-AUC đa ảnh | ROC-AUC ảnh đại diện | Kết quả đầu ra |
|---|---:|---:|---:|---:|---|
| ODIR H / off-site | 500 | 16 | 0,6900 | 0,6632 | Tín hiệu nghiên cứu; độ nhạy đa ảnh chỉ 31,25% |
| ODIR H / on-site | 999 | 29 | 0,7710 | 0,7801 | Tín hiệu nghiên cứu; độ nhạy đa ảnh chỉ 37,93% |
| RET hypertension | 35 | 15 | 0,8033 | 0,7867 | Tín hiệu nghiên cứu sơ bộ cho bác sĩ |
| RET CAD | 35 | 8 | 0,4444 | 0,4213 | `INSUFFICIENT_EVIDENCE`; không sinh gợi ý bệnh |
| RET stroke history | 35 | 5 | 0,4533 | 0,4533 | `INSUFFICIENT_EVIDENCE`; không sinh gợi ý bệnh |

Không đảo score hoặc đổi ngưỡng theo test để làm đẹp kết quả. Trọng số hai head chưa đạt vẫn có trong gói để đối soát nghiên cứu; chương trình suy luận không phát nhận định cho các head đó. Ngay cả nhánh hypertension chưa được kiểm định ngoài cohort này; không gọi AUC là tỷ lệ chính xác hoặc xác suất bệnh cá nhân.

Đã chạy chương trình trên một ảnh holdout chỉ để kiểm tra chức năng/parity: điểm hai head khả dụng khớp feature cache với sai số tuyệt đối 0; hai head yếu trả score/ngưỡng null như thiết kế. CLI của gói trả kết quả trùng module suy luận. Một lần cold gồm load thư viện/model mất 9,52 giây, peak working set của tiến trình khoảng 494 MiB. Đây không là chứng nhận độ trễ/RAM cho toàn pipeline AURA.

Model SHA-256: `867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d`. Artifact local: `model-artifacts/systemic-findings-v1/`, gói `model-artifacts/AURA_SYSTEMIC_FINDINGS_V1_20261207.zip`, sidecar `.sha256`. Không chứa ảnh nguồn trong gói.

Lượt tìm dữ liệu bổ sung CAD/stroke ngày 07/12/2026: [nguồn, quyền truy cập và hồ sơ xin dữ liệu](systemic_data_acquisition_20261207.md). Chưa nhận ca mới để train; model V1 và kết quả trên không thay đổi.

Đã hoàn tất và kiểm tra [lượt RET-Amrita V2 trên Kaggle](RET_AMRITA_V2_REVIEW_20261207.md): đủ năm fold và bản final, đối chiếu V1, chạy lại35record/64ảnh test trên CPU. CAD có tín hiệu cải thiện; hypertension chưa cho lợi ích nhất quán, stroke history còn yếu. Chủ dự án đã chốt V1 làm bản chính cho nhánh systemic; V2 chỉ giữ đối chiếu nghiên cứu. Chưa tích hợp nhánh systemic vào API/web hoặc tự xác nhận FR-3 toàn phạm vi.
