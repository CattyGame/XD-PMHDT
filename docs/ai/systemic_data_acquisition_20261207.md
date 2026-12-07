# Bổ sung dữ liệu bệnh mạch vành và tiền sử đột quỵ

Ngày đối soát: **07/12/2026**. Mục tiêu: bổ sung ảnh đáy mắt gắn nhãn bệnh từ hồ sơ của chính người được chụp, phục vụ model nhận định gợi ý cho bác sĩ.

**Kết quả hiện tại: chưa có ca mới đủ điều kiện được thêm vào train.** Đã xác định nguồn để xin quyền và chuẩn bị nội dung liên hệ. Không có thư nào được gửi, đơn nào được nộp, hoặc quyền sử dụng dữ liệu nào được nhận trong lượt này. Không thay model V1, split hoặc serving registry.

## Dữ liệu đang có

Đã tải lại metadata RET-Amrita từ máy chủ IBIA và so sánh byte với bản đã phân tích. SHA-256 vẫn là `7446900bdce278e4d73e012eea80174866dd8a12b58e2495fd1b14967e26b850`; bản công khai được kiểm tra vẫn có 230 hồ sơ, 49 nhãn CAD, 33 nhãn stroke. Không tính việc tải lại là thêm bệnh nhân. [Trang nguồn RET-Amrita](https://ibdc.dbt.gov.in/ibia/study_details_print/OPTHS_1000000049/).

| Nhãn RET-Amrita | Train dương tính | Validation dương tính | Test dương tính |
|---|---:|---:|---:|
| Tăng huyết áp | 78 | 17 | 15 |
| Bệnh mạch vành | 34 | 7 | 8 |
| Tiền sử đột quỵ | 23 | 5 | 5 |

Số ca lấy từ manifest đã kiểm trong lượt V1, đối chiếu bằng hash metadata không đổi. Các ảnh cùng hồ sơ không được tính thành nhiều người bệnh.

## Nguồn ưu tiên và việc cần thực hiện

| Ưu tiên | Nguồn | Nhãn và quy mô được công bố | Truy cập thực tế / việc tiếp theo |
|---|---|---|---|
| 1 | [RET-Amrita](https://ibdc.dbt.gov.in/ibia/study_details_print/OPTHS_1000000049/) | Đúng cả CAD và stroke; nguồn hiện tại đã dùng | Xin bản phát hành mở rộng và mapping người bệnh; liên hệ Gopal S Pillai hoặc Merin Dickson. Chưa biết có bản mới có thể chia sẻ hay không. |
| 2 | [Beijing Tongren, BMJ Open 2026](https://doi.org/10.1136/bmjopen-2025-106135) | 417 người; 227 CAD, 190 không CAD; CAD được định nghĩa hẹp lòng mạch ≥50% trên CAG | Bài báo cho phép đề nghị chia sẻ, cần thỏa thuận dữ liệu và phê duyệt đạo đức của đơn vị. Xin ảnh gốc ghép ID, không chỉ bảng đặc trưng. Liên hệ Caixia Guo: `cxgbbtty@126.com`. |
| 3 | [DeepRETStroke](https://doi.org/10.1038/s41551-025-01413-9) | Có các cohort SBI, biến cố đột quỵ và tái phát; phải xin đúng thông tin tiền sử ở thời điểm chụp | Ảnh/hồ sơ cá nhân không công khai. Liên hệ `wongtienyin@tsinghua.edu.cn`; hội đồng dữ liệu xét duyệt và yêu cầu thỏa thuận chuyển giao. Thời gian phản hồi khoảng một tháng là thông tin tác giả công bố, không bảo đảm. |
| 4 | [Stanford systemic features](https://doi.org/10.3390/diagnostics12071714) | 1.277 ảnh / 760 người; có nhãn cardiac disease, bảng đặc điểm có stroke | Dữ liệu lâm sàng Model 1 phải xin tác giả. Phải hỏi định nghĩa CAD và khả năng chia sẻ stroke trước; không đổi cardiac disease thành CAD. Liên hệ qua tác giả liên hệ David Myung trên bài báo. |
| 5 | [Stroke-Data / BViT](https://arxiv.org/html/2608.14722v1) | 802 ảnh / 220 người: 73 stroke, 26 TIA, 121 chứng | Chưa xác minh được đường tải dữ liệu gốc công khai hoặc điều khoản cấp quyền. Hỏi tác giả về khả năng chia sẻ, thời điểm stroke và TIA riêng; không gộp TIA vào stroke history. |
| 6 | [Vienna CAD](https://doi.org/10.1007/s40123-026-01444-8) | Công bố 632 người; nhãn dựa trên Gensini, khác định nghĩa CAD của nguồn khác | Bài báo ghi dữ liệu không công khai do quy định đơn vị; chỉ có thể hỏi khả năng hợp tác, không khẳng định được cấp. Liên hệ `Stefan.Sacu@meduniwien.ac.at`. |
| 7 | [Nghiên cứu CAD đa trung tâm JACC](https://doi.org/10.1016/j.jacadv.2025.102341) | 383 người: 218 CAD, 165 chứng | Chưa xác minh được đường tải/thỏa thuận truy cập. Có thể hỏi `wangjunhong@jsph.org.cn`; không tính số người công bố là dữ liệu đã có. |
| 8 | [UK Biobank](https://www.ukbiobank.ac.uk/about-us/how-we-work/access-to-uk-biobank-data/) | Có ảnh và hồ sơ sức khỏe liên kết; cần định nghĩa bệnh theo mốc thời gian | Yêu cầu tư cách nghiên cứu, đơn đăng ký và thỏa thuận của tổ chức. Không coi là ZIP tự do tải hoặc mặc định có thể đưa lên Kaggle. |

Ưu tiên là khả năng phù hợp với đích học và đường xin quyền rõ ràng, không phải cam kết nguồn nào sẽ cấp dữ liệu. [Danh mục máy đọc được](systemic_data_sources_20261207.json) phân biệt số lượng được công bố với số ca thực tế đã nhận.

## Các nguồn đã loại khỏi việc bổ sung nhãn CAD/stroke

| Nguồn | Lý do không dùng làm nhãn cho hai nhánh |
|---|---|
| [mBRSET](https://physionet.org/content/mbrset/1.0/) | Dictionary có `acute_myocardial_infarction` tự khai và `vascular_disease`, không có biến stroke được liệt kê. Tiền sử nhồi máu cơ tim không thay nhãn toàn bộ CAD; phải giữ đích riêng nếu dùng. Nguồn cần credential, đào tạo và DUA. |
| [China-Fundus-CIMT](https://doi.org/10.1038/s41597-025-04930-z) | 2.903 người, đích chính là CIMT; bài báo nêu thiếu tiền sử chi tiết. Không đổi CIMT thành nhãn CAD hoặc stroke. |
| [RAO fundus](https://data.mendeley.com/datasets/5428684j44/1) | Tắc động mạch võng mạc, không phải nhãn tiền sử đột quỵ não. |
| [Mendeley z227d626vm](https://data.mendeley.com/datasets/z227d626vm/1) | 1.222 ảnh gốc thuộc DR/AMD/glaucoma; không có nhãn CAD/stroke dù một số bài nghiên cứu dùng nguồn này để diễn giải nguy cơ tim mạch. |
| ODIR, RFMiD2 và APTOS đang có | Nhãn bệnh mắt không tạo ra nhãn CAD/stroke của người được chụp. Không gán nhãn từ tên folder, nhận định của máy hoặc mức DR. |

Không tải thêm bộ ảnh lớn chỉ vì có chữ “cardiovascular” trong tên bài. Không ghép CSV stroke/heart-disease độc lập với ảnh của người khác. Không tính ảnh tăng cường thành bệnh nhân mới.

## Hồ sơ xin dữ liệu đã chuẩn bị

[Mẫu liên hệ ba nguồn ưu tiên](systemic_data_requests_20261207.md) gồm người nhận/nguồn xác thực, nội dung tiếng Anh và các chỗ cần điền: họ tên, trường, giảng viên phụ trách, email trường. Người dùng hoặc giảng viên gửi từ danh tính thật; chưa gửi thay người dùng.

Đề nghị cung cấp cả ca dương và ca âm được xác định, ảnh gốc, bảng ghép ID và dictionary. Hỏi riêng quyền huấn luyện trên cloud/Kaggle, lưu dữ liệu và chia sẻ trọng số. Dataset Private không tự tạo quyền đưa dữ liệu lên cloud.

## Quy tắc tiếp nhận vào pipeline khi được cấp

1. Lưu bản cấp quyền, version/DOI và SHA-256 archive; không đưa ảnh/hồ sơ nguồn vào Git.
2. Kiểm toàn bộ ảnh và bảng ghép: `source_id`, `patient_id`, `record_id`, `image_id`, `eye`, `view`, đường ảnh, nhãn và nguồn xác nhận. Ghi thời điểm chụp so với sự kiện hoặc cờ before/after đã xác thực; không cần lưu định danh thật.
3. CAD phải giữ định nghĩa nguồn (CAG ≥50%, Gensini, chẩn đoán hồ sơ...) để quyết định có thể học chung hay cần đầu ra riêng. Stroke history phải là tiền sử trước/tại thời điểm chụp; TIA, SBI, stroke cấp và biến cố tương lai giữ riêng. Thiếu nhãn giữ null, không chuyển thành 0.
4. Dùng mapping bệnh nhân để gom cả mắt/lần khám; kiểm ảnh trùng và gần trùng với V1, cách ly ID/nhãn bất đồng. Không chia ảnh cùng người qua train/test.
5. Chỉ sau khi có archive/schema thật mới thêm adapter vào `prepare_systemic_findings.py`; tái sử dụng kiểm hash, image decoding và quarantine sẵn có. Chưa tạo adapter dựa trên schema tưởng tượng hoặc sửa nhãn RET.
6. Phân vai dữ liệu trước train: test V1 đã xem chỉ còn là đối chiếu lịch sử; chọn cấu hình/ngưỡng trong dữ liệu phát triển, giữ cohort ngoài mới để đánh giá độc lập. Báo từng nguồn, nhãn, số người dương tính và khoảng bất định.

## Bằng chứng và phần còn thiếu

- Đã lưu trang nguồn công khai, hash, trạng thái HTTP và lần kiểm lại RET trong `.review-evidence/systemic-data-acquisition-20261207/`.
- `RETRIEVAL_RECEIPT.json`: tải metadata/trang công bố, **0 ảnh bệnh nhân mới**, **0 nhãn mới đưa vào train**. Một số trang trả 403 với trình tải local; dùng nội dung nguồn chính thức đọc được qua công cụ web để đối soát, không bỏ xác minh TLS hoặc vượt đăng nhập.
- `RET_RELEASE_RECHECK.json`: bản metadata tải mới byte-identical với bản V1 đã parse và manifest đã kiểm, không có thay đổi bản nhãn được quan sát.
- **Chưa thể hoàn thành bổ sung dữ liệu huấn luyện** vì chưa được chủ dữ liệu cấp ảnh kèm nhãn mới. Chưa huấn luyện lại, chưa đo cải thiện và chưa bật nhận định CAD/stroke.
