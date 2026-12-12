# Phần 3 — AI, Docker và vận hành AURA

Sau [phần 2](02_BACKEND_VA_DU_LIEU.md), bạn đã theo được công việc đến Worker. Phần này đi vào AI Core rồi quay lại cách đóng gói, bảo vệ, kiểm tra và bàn giao toàn hệ thống. Đường dẫn tương đối tính từ source develop trong [README](README.md).

## Bài 1 — Python, môi trường và thư viện

Python là ngôn ngữ dùng cho AI và các công cụ hỗ trợ của AURA. Học: biến/list/dict → if/for → hàm → module/import → exception → class/dataclass → pathlib và đọc cấu hình. Sau đó mới học tensor và mô hình.

Ví dụ minh họa độc lập:

~~~python
def describe(result):
    if result.get('avr') is None:
        return result.get('reason', 'Chưa đo được')
    return f"AVR = {result['avr']:.3f}"
~~~

None của Python được biểu diễn thành null trong JSON. Dict gần với object dữ liệu ở TypeScript; list chứa nhiều phần tử. Thụt đầu dòng xác định khối lệnh.

venv là môi trường Python riêng cho một nhóm công việc. pip cài dependency vào interpreter được chọn. .venv-contract, .venv-dataset và .venv-handoff trong ảnh là môi trường local, không phải ba dịch vụ nghiệp vụ. requirements.txt mô tả thư viện trực tiếp; requirements.lock khóa/ràng buộc phiên bản dùng trong build; requirements-cnn.txt và requirements-avr.txt bổ sung thư viện mô hình. requirements-systemic.txt thuộc công cụ nghiên cứu riêng.

**Thực hành:** mở các file requirements trong src/ai-core; chia tên thư viện thành API, xử lý ảnh, deep learning, test. Kiểm tra interpreter bằng lệnh --version trên môi trường đã cài. Không cài lại torch/CUDA của Kaggle hoặc nâng hàng loạt thư viện chỉ vì một import lỗi.

## Bài 2 — FastAPI, Uvicorn và Pydantic

FastAPI ánh xạ HTTP endpoint tới hàm Python. Uvicorn chạy ứng dụng ASGI để nhận request. Pydantic mô tả và kiểm tra cấu trúc dữ liệu. Chúng đóng vai trò tương tự một phần nền tảng API .NET, nhưng không thay backend nghiệp vụ.

Đọc src/ai-core/app/main.py → schemas/analysis.py → services/integrated_inference.py. Tìm endpoint phân tích trong main.py, kiểu request/response trong schema và hàm process_integrated_analysis. Xem app/auth/ để hiểu service JWT được kiểm như thế nào.

AI Core không sở hữu wallet, quyết định bác sĩ hay toàn bộ hồ sơ bệnh nhân. Nó nhận đầu vào theo hợp đồng, chạy suy luận và trả đầu ra có phiên bản; Worker chịu trách nhiệm ghi kết quả nghiệp vụ theo luồng của mình.

**Bài tập:** viết bảng request cần gì, response gồm gì, lỗi nào làm request dừng. Phân biệt /health với readiness: tiến trình trả HTTP được chưa chắc đã nạp đủ artifact hợp lệ để phân tích.

## Bài 3 — Ảnh số, mask và thư viện xử lý ảnh

Ảnh RGB có chiều rộng, chiều cao và ba kênh màu. NumPy biểu diễn ảnh bằng mảng số. Mỗi pixel có tọa độ; khi resize, crop hoặc pad, cần giữ phép biến đổi để overlay khớp ảnh gốc. Không dùng tọa độ ảnh thumbnail như tọa độ native.

| Công cụ/khái niệm | Làm gì trong pipeline |
|---|---|
| Pillow | Mở, đọc, đổi định dạng và tạo ảnh đầu ra |
| NumPy | Tính toán trên mảng ảnh và mask |
| OpenCV | Các phép xử lý ảnh như tăng tương phản, biến đổi hình học tùy hàm |
| SciPy, scikit-image | Phép toán ảnh khoa học, bộ lọc, hình thái học và xử lý cấu trúc |
| Frangi | Làm nổi cấu trúc dạng ống giống mạch, không cần train trọng số |
| Mask | Bản đồ xác suất/nhãn theo pixel; không phải kết luận bệnh |
| Skeleton | Biểu diễn đường giữa mạch để hỗ trợ phân tích cấu trúc |
| Overlay | Ghép màu/mask lên ảnh để người xem đối chiếu |

Đọc image_preprocessor.py, preprocessing.py và frangi_service.py trong app/services. Một số hàm là tương thích hoặc nghiên cứu; phải xem caller mới biết đang dùng. Dữ liệu đầu vào còn cần kiểm giới hạn bytes/pixel, khả năng decode và chất lượng; không chỉ nhìn đuôi .jpg.

**Bài tập:** vẽ ảnh 100×100, đánh dấu điểm (20,30), resize gấp đôi rồi xác định tọa độ mới. Giải thích vì sao đo bề rộng trên ảnh đã kéo méo tỉ lệ sẽ sai. Không cần chạy model để làm bài này.

## Bài 4 — Deep learning, PyTorch và từng model

Mô hình là một cấu trúc tính toán cùng trọng số. Train điều chỉnh trọng số dựa trên dữ liệu; inference dùng trọng số đã chọn để tính đầu ra. PyTorch thực hiện tính toán tensor/gradient và chạy mạng; Torchvision cung cấp kiến trúc và công cụ thị giác.

| Thành phần đang dùng | Đầu vào và nhiệm vụ | Không nên hiểu nhầm |
|---|---|---|
| ResNet34 A trên APTOS | Ảnh đáy mắt → xác suất DR/không DR | Không tự cho phân độ ICDR hoặc mọi bệnh mắt/hệ thống |
| RRWNet RITE | Ảnh → xác suất/mask động mạch, tĩnh mạch, mạch máu | Phân đoạn tốt không tự bảo đảm AVR đúng |
| LU-Net v2 ONNX | Ảnh → hỗ trợ định vị đĩa thị | Không phải mô hình DR |
| Frangi | Ảnh → đặc trưng/mask mạch theo bộ lọc | Không phải một CNN được train |

ONNX là định dạng trao đổi mô hình; ONNX Runtime thực thi mô hình ONNX như LU-Net. Không phải mọi model trong AURA đều đã được chuyển sang ONNX.

Đọc services/dr_aptos_service.py, avr_rrwnet.py, avr_optic_disc.py rồi integrated_inference.py. Cấu hình compose.research-integrated.yaml chọn aptos_a; compose.research-avr.yaml gắn artifact AVR. Tên file/nhãn research không đồng nghĩa tự động được chạy; cấu hình triển khai thực tế quyết định.

**Bài tập:** vẽ ba hộp model và một hộp thuật toán hình học. Nối đúng đầu ra/đầu vào. Nếu thầy hỏi model chính, giải thích đây là pipeline nhiều model, từng model có một nhiệm vụ.

## Bài 5 — Grad-CAM và phép đo AVR

Grad-CAM tạo bản đồ vùng ảnh ảnh hưởng tới dự đoán của một mạng phân loại. Nó là cách giải thích, không phải bằng chứng nhân quả và không tự là mask tổn thương chính xác. Xem cách dr_aptos_service.py giữ hình học pad và tạo overlay.

Pipeline đo mạch cần nhiều bước hơn một lần model.predict:

~~~text
Ảnh → định vị đĩa thị → Zone B
     → mask A/V → cấu trúc/nhánh độc lập
     → loại vùng không hợp lệ → chọn caliper
     → tổng hợp khẩu kính → CRAE, CRVE → AVR
~~~

Caliper là đoạn cắt đo bề rộng mạch. Một mạch bị cắt thành nhiều fragment không mặc định là nhiều thân độc lập. Cần kiểm hình học, vị trí và quan hệ nhánh; không tự bịa đủ mạch để ra số.

CRAE tổng hợp khẩu kính động mạch; CRVE tổng hợp khẩu kính tĩnh mạch; AVR là CRAE/CRVE. Công thức Knudtson tổng hợp các khẩu kính theo quy trình đã chọn; pixel không tự đổi thành micromet khi không có hiệu chuẩn phù hợp.

Đọc services/avr_geometry.py và avr_service.py, tìm calculate_automatic_avr và các nhánh unavailable. Thiếu điều kiện đo thì trả measurement_available=false, avr=null và lý do. Kết quả DR hợp lệ vẫn có thể giữ lại. Nguy cơ thấp không được suy từ việc không đo được.

**Bài tập:** lập bảng hai ca: đo được AVR; không đủ mạch. Với mỗi ca ghi state UI, giá trị trả về và điều bác sĩ còn cần xem. Không thay null bằng 0 để biểu đồ đẹp hơn.

## Bài 6 — Train trên Kaggle và đọc độ chính xác

Kaggle là môi trường chạy notebook từ xa, thường dùng GPU để huấn luyện nhanh hơn. Notebook là tài liệu gồm ô mã và giải thích; .ipynb không phải service của web AURA. Dual GPU cần chương trình có cách phân phối dữ liệu/tính toán phù hợp; chọn T4×2 không tự bảo đảm mã dùng đủ hai GPU.

Học các khái niệm theo thứ tự:

1. Train: tập dùng để cập nhật trọng số.
2. Validation: chọn cấu hình/epoch, có thể bị tối ưu quá mức qua nhiều lần thử.
3. Holdout/test: giữ riêng để đánh giá theo kế hoạch, không lấy làm train hoặc chọn model.
4. Epoch: một lượt theo định nghĩa của trainer; patch sampling có thể dùng ngân sách bước cố định.
5. Batch/step: nhóm mẫu và một bước cập nhật; loss là hàm mục tiêu, không phải phần trăm sai.
6. Learning rate: độ lớn bước điều chỉnh; gradient norm: độ lớn gradient, phải hiểu trước/sau clipping theo code.
7. Checkpoint: trạng thái lưu được; last.pt để resume có thể khác model tốt nhất đã chọn.
8. Pseudo-label: nhãn do model tạo; không được đổi thành nhãn bác sĩ chỉ vì đã train xong.

| Chỉ số | Dùng cho việc gì | Giới hạn cần hiểu |
|---|---|---|
| Accuracy | Tỉ lệ dự đoán đúng theo ngưỡng | Có thể gây hiểu nhầm khi nhãn mất cân bằng |
| Sensitivity/recall | Tỉ lệ phát hiện đúng các ca dương tính | Phải ghi nhãn đích, ngưỡng và mẫu số |
| Specificity | Tỉ lệ loại đúng các ca âm tính | Không thay cho sensitivity |
| AUC | Khả năng xếp hạng hai nhóm qua nhiều ngưỡng | AUC 0,99 không có nghĩa chính xác 99% trên mọi bệnh nhân |
| Dice/IoU | Độ chồng lấp mask dự đoán và mask tham chiếu | Không đồng nhất với độ đúng AVR |
| Bias AVR | Sai lệch trung bình có dấu | Sai số dương/âm có thể triệt tiêu; cần đọc sai số và coverage |
| Coverage | Số ca đo được / tổng số ca | Không được loại ca không đo được khỏi mẫu số |

Đọc training_report.json của một gói đã được nhóm kiểm và script train/evaluate tương ứng trong src/ai-core/scripts. Một log COMPLETE/PARTIAL, export_succeeded hoặc runtime_promoted trả lời các câu khác nhau. Xuất ZIP thành công không chứng minh campaign hoàn tất hoặc model được đưa vào hệ thống.

**Bài tập:** viết một bảng so sánh bản cũ/mới cùng tập dữ liệu, cùng preprocessing, cùng định nghĩa chỉ số. Giải thích vì sao không so AUC APTOS với AUC HRF rồi kết luận cải thiện. Dữ liệu cùng bệnh nhân/gần trùng cần được kiểm; tên file khác không bảo đảm độc lập.

## Bài 7 — Artifact, hash, runtime registry và pytest

Artifact là sản phẩm cụ thể như trọng số, descriptor, cấu hình và báo cáo. SHA-256 là dấu vân tay bytes để phát hiện nhầm/thay file; nó không chứng minh mô hình có chất lượng. Safetensors là một định dạng lưu tensor; .pt có cơ chế tải khác, phải tuân thủ chính sách trusted artifact của code. Không mở checkpoint không rõ nguồn bằng cách bỏ kiểm tra.

Đọc services/runtime_registry.py, avr_model.py và configured_artifacts trong integrated_inference.py. Xem nơi kiểm đường dẫn/hash và xử lý thiếu model. V4/SSL hoặc RET V2 nghiên cứu không được trở thành bản phục vụ chỉ vì tên có số phiên bản cao hơn.

pytest chạy kiểm thử Python. Có test mock, test toán học và test cần artifact thật; chúng cung cấp các mức bằng chứng khác nhau. Mở tests/test_integrated_inference.py của AI và xem trường hợp thiếu AVR vẫn giữ DR. Chỉ chạy khi môi trường phù hợp đã được cài:

~~~powershell
python -m pytest tests/test_integrated_inference.py -q
~~~

Lệnh trên chạy từ src/ai-core, với interpreter của môi trường AI; một số máy dùng đường dẫn đầy đủ thay cho python. Không ép cài mọi dependency vào Python hệ thống chỉ để chạy bài học.

## Bài 8 — Docker, Compose, WSL2 và NGINX

| Khái niệm | Cách hiểu đúng |
|---|---|
| Dockerfile | Công thức build một image |
| Image | Gói ứng dụng/môi trường dùng để tạo container |
| Container | Một instance đang chạy hoặc đã dừng của image |
| Volume/bind mount | Nơi giữ dữ liệu/cấu hình/artifact ngoài lớp ghi tạm của container |
| Network | Cho phép container liên lạc theo cấu hình |
| Port mapping | Ánh xạ cổng host sang cổng container |
| Compose | Mô tả và phối hợp nhiều service, mạng, volume |
| WSL2/Docker Desktop | Môi trường giúp chạy Linux containers trên Windows hiện tại |
| NGINX | Phục vụ tệp web và proxy theo cấu hình; không train model |

Đọc compose.yaml, compose.workers.yaml, compose.pipeline.yaml, compose.research-avr.yaml và compose.research-integrated.yaml. Các file overlay được ghép theo thứ tự; một compose.yaml riêng lẻ chưa mô tả đủ bộ demo triển khai. Không chạy docker compose up chỉ từ một file mẫu rồi nghĩ đó là bản đã nghiệm thu.

Các lệnh chỉ đọc cho bộ demo, nếu Docker đã mở:

~~~powershell
docker compose ls
docker ps --format "table {{.Names}}\t{{.Image}}\t{{.Status}}"
~~~

Không in toàn bộ docker inspect/compose config ra tài liệu vì có thể chứa secret. Không dùng down -v, volume prune hoặc system prune để học: chúng có thể mất dữ liệu hoặc bản rollback. Một container healthy chưa chứng minh cả luồng nghiệp vụ chạy được.

**Bài tập:** chỉ vào từng container main: web, gateway, identity, profile, analysis, billing, notification, worker, ai-core, postgres, redis, rabbitmq, azurite. Với mỗi cái ghi đầu vào/đầu ra và nơi giữ dữ liệu. Phân biệt rollback image và khôi phục schema/dữ liệu DB; chúng không tự đi cùng nhau.

## Bài 9 — NiFi và camera giả lập

NiFi là công cụ thiết kế luồng dữ liệu. FlowFile mang nội dung và attributes; processor thực hiện một bước; connection nối bước và có hàng chờ; provenance hỗ trợ lần dấu dữ liệu. Đây là kiến thức nền để đọc flow, không thay cho quyền truy cập và lưu nghiệp vụ trong backend.

Camera simulator dùng ảnh có sẵn tạo request như thiết bị. Trong bản demo: simulator → camera ingress/NiFi → kiểm tra và chuẩn bị dữ liệu → Gateway → Analysis → queue/Worker/AI. NiFi không trực tiếp train hoặc chạy ResNet34.

Đọc docs/nifi/CAMERA_SIMULATOR_DEMO.md và infra/nifi/. File Simulate-CameraCapture.bat ở gốc là launcher gọi script PowerShell; runbook demo mới chỉ tới helper local/private của bộ đã triển khai. Không chạy launcher cũ mà chưa kiểm endpoint và cấu hình. Reporting PostgreSQL ghi receipt của nhánh camera, không mặc định thay DB nghiệp vụ chính. 200 từ ingress và receipt COMMITTED không có nghĩa AI đã hoàn tất.

**Bài tập:** mở flow đã cấu hình, chỉ quan sát các processor và đường nối. Vẽ nhánh ảnh hợp lệ, ảnh bị từ chối và ảnh gửi lại. Không sửa grant hoặc gửi ảnh của người khác khi chỉ học giao diện NiFi.

## Bài 10 — Bảo mật, backup và monitoring

Các công nghệ bảo vệ những lớp khác nhau:

| Công nghệ | Bảo vệ/chức năng | Không thay thế |
|---|---|---|
| HTTPS/TLS | Mã hóa đường truyền, xác minh server bằng chứng chỉ | Quyền xem bệnh nhân hoặc mã hóa ổ đĩa |
| JWT và quyền tài nguyên | Danh tính/audience/scope và quyền theo tài nguyên | TLS và kiểm tra đầu vào |
| BitLocker XTS-AES 128 theo yêu cầu đã chốt | Mã hóa ổ chứa dữ liệu khi ở trạng thái at rest | Backup và bảo vệ phiên đăng nhập đang mở |
| DPAPI | Bảo vệ bí mật gắn với ngữ cảnh Windows | Quyền đọc file/ACL và quản lý tài khoản |
| Windows Task Scheduler | Chạy backup theo lịch | Bảo đảm máy luôn bật hoặc restore đã thử thành công |
| Backup/restore | Khả năng phục hồi DB và private assets | Việc kiểm tra bản sao và đối soát dữ liệu sau phục hồi |
| Prometheus | Thu thập chuỗi chỉ số theo thời gian | Nhật ký nghiệp vụ đầy đủ |
| Grafana | Dashboard quan sát chỉ số | Tự sửa lỗi |
| Alertmanager | Nhóm/định tuyến cảnh báo | Đánh giá nguy cơ lâm sàng |

Đọc scripts/backup/Install-AuraDailyBackup.ps1, Backup-AuraDatabase.ps1, Restore-AuraDatabase.ps1; scripts/release/Test-AuraAtRestEncryption.ps1; compose.monitoring.yaml và infra/monitoring/. Monitoring là bộ triển khai riêng, không mặc định luôn chạy cùng demo.

Không chụp secret, token hoặc recovery key để làm bằng chứng. Không thêm/gỡ chứng chỉ Root hoặc đổi mã hóa ổ để làm bài tập; các thao tác đó thuộc vận hành có phê duyệt. Trong học tập chỉ đọc metadata đã được phép.

**Bài tập:** thiết kế checklist restore trên môi trường TEST riêng: đúng bản sao; hash; DB; blobs; quyền/secret đúng môi trường; tombstone/quyền riêng tư; mở ca synthetic; ghi kết quả. Một file ZIP tồn tại chưa đủ chứng minh restore được.

## Bài 11 — CI, kiểm thử toàn luồng và release

GitHub Actions chạy workflow khi có sự kiện như push hoặc pull request. .github/workflows/ci.yml mô tả build/test; các workflow security/release bổ sung điều kiện khác. Trivy quét lỗ hổng và secret theo cấu hình. Báo cáo scan phải gắn đúng source/image; tag image có thể đổi, digest/hash giúp xác định bytes.

Đọc .github/workflows/ci.yml → m1-sprint7-security.yml → release-candidate.yml; scripts/release/security_gate.py và release_candidate.py. Chỉ đọc để hiểu trình tự, không tạo release hoặc đẩy mã khi đang học.

Các mức kiểm tra: unit logic → tích hợp DB/broker → API contract → trình duyệt với fixture → toàn luồng AI thật → hiệu năng/khôi phục → bàn giao máy khác. Không đổi một bài test mock thành bằng chứng môi trường thật chỉ vì cùng tên chức năng.

Độ trễ p95 là ngưỡng mà khoảng 95% mẫu không vượt quá theo cách tính đã chọn; không phải thời gian lớn nhất. Ghi rõ warm/cold, kích thước ảnh, CPU/RAM, concurrency và số mẫu. Uptime dài hạn không được suy từ một lần mở trang thành công.

## Bài kết thúc — Tự bảo vệ đồ án

Tự vẽ sequence cho một ảnh và trả lời mười câu:

1. Ai là người gọi thật, backend lấy danh tính từ đâu?
2. Endpoint nhận ảnh thuộc dịch vụ nào?
3. Ảnh và metadata lưu khác nhau thế nào?
4. Vì sao request tiếp nhận không cần đợi AI chạy xong?
5. Ai xử lý khi queue giao lặp hoặc một Worker cũ quay lại?
6. ResNet34, RRWNet, LU-Net và Frangi làm gì khác nhau?
7. Vì sao AVR có thể null mà cả job vẫn có kết quả DR?
8. AI đề xuất khác bác sĩ xác nhận thế nào?
9. Chat, push, báo cáo đọc quyết định nào và kiểm quyền ở đâu?
10. Đổi image/khôi phục dữ liệu và chọn model mới cần bằng chứng gì?

Sản phẩm học tập cuối: một cây thành phần có chú thích; một sequence tự kể được; ba ví dụ thành công/không đủ điều kiện/lỗi phụ thuộc; một thay đổi nhỏ trên bản thực hành riêng kèm kiểm thử. Bạn không cần học thuộc mọi library API để hiểu và trình bày đúng AURA.
