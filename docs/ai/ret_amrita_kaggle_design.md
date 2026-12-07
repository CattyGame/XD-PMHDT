# Thiết kế lượt RET-Amrita V2 trên Kaggle

Ngày 07/12/2026. Theo yêu cầu: chuẩn bị đầy đủ dữ liệu/notebook train ba nhánh hypertension, CAD, stroke history trên RET-Amrita hiện có; giữ V1 làm đối chiếu. Không thu thêm bệnh nhân, không tự promote model, không thay DR/RRWNet/web.

## Lựa chọn

Giữ V1 đóng băng là baseline. Chỉ chuyển phép fit tuyến tính cũ lên GPU không thay thuật toán; huấn luyện CNN từ đầu không phù hợp 230 hồ sơ. Lượt V2 dùng ResNet34 ImageNet, fine-tune layer4/head, đóng băng BatchNorm, ảnh full-frame/pad 384, augmentation nhẹ, weighted BCE ba nhãn. Một cấu hình/seed42; không chọn seed hoặc đảo score theo test.

## Dữ liệu và phép so sánh

Gói Private chứa 500 ảnh gốc đã hash/decode, 230 record, split V1 160/35/35 giữ nguyên, model.json/encoder V1 nguyên byte, feature cache V1 và provenance. Giữ nhóm RECORD ID; độc lập bệnh nhân qua nhiều record chưa được xác minh. Không dùng tuổi/giới/ID làm feature. Thiếu nhãn không thành âm tính.

Cross-validation: 5 outer folds trên 195 development records (train+validation V1); mỗi outer-training tiếp tục tách inner-validation để chọn epoch/ngưỡng. Outer-validation không chọn epoch. Mỗi fold refit phương pháp V1 bằng inner-train và ngưỡng inner-validation để tránh so sánh với V1 đã nhìn outer-fold. Ghi rõ đây là V1_METHOD_REFIT, không phải artifact V1 cố định.

Bản cuối train đúng 160, chọn epoch/ngưỡng trên 35 validation, so với artifact V1 cố định trên 35 test. Test đã được xem ở V1 nên gọi HISTORICAL_COMPARISON, không độc lập mới. Báo riêng mọi nhãn, single-view (tên ảnh đầu) và mean-logit nhiều view, AUC/PR-AUC/sensitivity/specificity/BA/accuracy/confusion/CI và chênh lệch paired AUC. Score chưa hiệu chuẩn. CAD/stroke V1 bị chặn khi phục vụ vẫn có raw score để đối chiếu nghiên cứu, không phát nhận định cho người bệnh.

## Chạy và bàn giao

Batch16 record; mỗi record train một view ngẫu nhiên/epoch, không để record nhiều ảnh có trọng số lớn hơn. AdamW backbone1e-5/head1e-4, weight_decay1e-3, cosine40epoch, patience8, FP32. Một hoặc hai GPU DataParallel, không thay Torch/CUDA Kaggle. Epoch RNG reseed xác định; checkpoint atomic sau epoch có last/best/optimizer/scheduler/history và hash giao thức/code/input. Resume chỉ khi khớp. Completed fold bỏ qua sau kiểm hash.

Notebook Save & Run All tự verify input, train, xuất RESULTS và RECOVERY (không kèm ảnh) trong finally. Giới hạn chủ động 10,5 giờ, kiểm deadline trong batch; epoch dở được làm lại từ checkpoint cuối. Trạng thái COMPLETE/PARTIAL/FAILED tách khỏi export_succeeded. Kaggle hard kill trước khi xuất vẫn có thể mất tiến độ chưa được lưu thành Output. Recovery có manifest SHA-256, giải nén an toàn. Không cam kết đủ mọi fold trong một session hoặc hiệu năng tăng.

Artifacts có notebook, ZIP input, hash sidecar và hướng dẫn tiếng Việt. Không cần dataset ODIR/APTOS hoặc tài khoản train cũ. Chỉ dùng Private cho mục đích học thuật, giữ citation/điều khoản nguồn. Kiểm CPU local chứng minh code/forward/backward/resume/export; không coi là kiểm GPU Kaggle hay độ chính xác đã tăng.
