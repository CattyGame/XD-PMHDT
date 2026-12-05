# Báo cáo khắc phục M2, M4 và M6 — 05/12/2026

**Nhánh sửa:** `fix/m2-m4-m6-completion` · **Nền mã nguồn:** `155e9334ce9f50ca26f44f7dd8fde28421c32117`.

Đã sửa và kiểm chứng các lỗi recovery M2, verifier/bàn giao M4 và cleanup Redis M6 trên local. Phần nghiệm thu chung một candidate qua Firebase–Gateway–trình duyệt và người nhận máy sạch vẫn **CHƯA HOÀN TẤT**. Không dùng kết quả local để tự đóng release gate hoặc Jira.

## 1. Kết quả theo phát hiện

| Mã | Lỗi trước sửa | Kết quả hiện tại |
|---|---|---|
| M2-01 | Initializer thiếu `017`, truy vấn `hold_reason` lỗi `42703` | Bổ sung `017` và migration mới `018` trước grants cuối; 54 migration chạy mới và chạy lại trên dữ liệu có sẵn đều PASS. |
| M2-02 | Recovery đổi lý do release sau mất ACK, cùng key nhưng khác fingerprint Billing | Replay nguyên `AbortReason` đã ghi; regression kiểm cả key và reason. |
| M2-03 | `ABORTING → HOLD` vi phạm CHECK; catch dùng revision cũ | SQL/C# cùng giữ provenance khi HOLD; đọc revision mới nhất dưới operation lease trước khi HOLD. Regression SQL thật và mất ACK PASS. |
| M2-04 | Parent UNKNOWN mãi dù child đã ABORTED và staging không còn | Kiểm binding patient/owner/clinic/fingerprint/ảnh, giữ lease, lưu REJECTED rồi finalize parent. Không reserve lại credit. |
| M4-01 | Đổi cờ artifact thành optional có thể né strict readiness | Năm artifact phục vụ bắt buộc theo ID cố định; thiếu/sai binary không được báo sẵn sàng. Negative control PASS. |
| M4-02 | Metadata hiện hành còn v8 trong khi runtime là v9 | Registry, protocol pin và hai ví dụ hiện hành đồng bộ v9. Snapshot lịch sử HRF224/v8 giữ nguyên. |
| M4-03 | Runbook thiếu biến HOST bắt buộc của Compose | Bổ sung ba biến HOST, đường dẫn tuyệt đối và thứ tự bốn overlay; không nhầm với đường dẫn trong container. |
| M4-04 | Repro pack profile current bỏ registry current | CLI và API trực tiếp đều xác minh/đóng gói cả current và historical bằng đúng verifier; ZIP chỉ có metadata/config/license/docs. |
| M6-01 | Cleanup chỉ xóa khóa legacy, bỏ hash/set tiến trình; chưa kiểm Redis thật | Owner xóa đủ ba khóa. Restore thật kiểm chín khóa và hai lượt owner drain; dữ liệu clinic/người khác được giữ. CI đã nối Redis, chưa có kết quả CI mới. |
| M6-02 | RTM/index dùng mốc cũ; thiếu nghiệm thu tích hợp/người nhận | Đã thêm mốc và bằng chứng hiện hành vào RTM/index. Phần Firebase/Gateway/browser chung candidate và người nhận độc lập giữ OPEN. |

## 2. Bằng chứng đã chạy

[Biên nhận máy đọc được](evidence/m2_m4_m6_20261205/verification.json) ghi loại môi trường, counters và SHA-256 nguồn được kiểm tra. Log đầy đủ và TRX nằm trong `.review-evidence/m2-m4-m6-completion-20261205/`; gói bàn giao được kê trong biên nhận.

| Kiểm tra | Kết quả | Phạm vi |
|---|---|---|
| Build `AURA.sln` Release | PASS, 0 lỗi, 24 cảnh báo | Compile toàn solution; không phải live deployment. |
| Analysis kết hợp | 143/143 PASS, 0 skip | Recovery/upload, history, worklist (có patient 201), review concurrency, quyền tenant, privacy; PostgreSQL thật và các authority/test doubles được ghi trong test. |
| Billing | 5/5 PASS, 0 skip | Credit reconciliation và privacy; pool fixture giới hạn 12 connection trên PostgreSQL cap 40. Không phải phép đo hiệu năng. |
| Worker | 43/43 PASS, 0 skip | Durable completion, recovery, AI result/quality validation và PostgreSQL. |
| Profile | 47/47 kiểm tra bảo mật PostgreSQL PASS | Có thêm 70/70 kiểm tra 5 clinic và 51/51 HTTP TestServer × PostgreSQL cho 2 clinic/4 vai trò. Identity/Analysis authority có test doubles. |
| Consultation | PASS | PostgreSQL, replay, pagination, socket revoke và privacy; FCM/authority test doubles, không gọi là receipt thiết bị thật. |
| AI đầy đủ | 316 PASS, 4 SKIP | Ba kiểm tra tùy chọn thiếu dataset local và một kiểm tra tùy chọn thiếu checkpoint A local. Không đổi SKIP thành PASS. |
| M4 sau review | 14/14 PASS | Registry, direct API/CLI pack, protocol, defense và rollout invariants. |
| Artifact thực tế | 5/5 đúng SHA-256 | Model volume thật được mount chỉ đọc trong container kiểm tra riêng; không phải xác nhận người nhận máy sạch. |
| Restore DB + assets + Redis + token | PASS, hai lượt drain | Blob cá nhân/token bị xóa; ba khóa erased còn 0; sáu khóa clinic/người khác còn đủ; ledger giữ đúng policy. Identity directory là stub loopback. |
| Contract, báo cáo và gate regression | PASS | 45 route Analysis/Campaign, Compose, 62 ID RTM, 4 report tests, 14 gate tests. Gate regression PASS không đồng nghĩa release gate PASS. |

Đã tái hiện lỗi trước sửa: reason release sai, HOLD không lưu được, parent không hội tụ, verifier optional báo sẵn sàng sai, pack current thiếu metadata. Restore Redis trước sửa còn **2 khóa erased**, trong khi **6 khóa unrelated** vẫn nguyên. Sau sửa erased còn **0**, unrelated vẫn **6** ở cả hai lượt drain.

Rà soát độc lập phát hiện thêm lỗi default registry của API đóng gói current; đã sửa, có RED/GREEN regression, reviewer kiểm lại không còn phát hiện P1/P2 cụ thể trong diff.

## 3. Artifact vận hành

Kiểm tra strict phát hiện volume đang phục vụ thiếu `WEIGHTS_LICENSE_CC_BY_NC_4.0.txt`. Đã lấy đúng license từ revision nhà phát hành, xác minh SHA-256 `517acfe79046fca3d989a5a6f8b55b8c3919bb442609bd9ed0e81af6e25deb3a` và bổ sung riêng tệp này. Không đổi bytes model, image ứng dụng hoặc restart dịch vụ.

Giữ nguyên ResNet34 APTOS A, RRWNet RITE và LU-Net. Binary DR không phải ICDR. `null + reason`, provenance máy/bác sĩ và các hạn chế khoa học vẫn giữ nguyên. Không ép đủ sáu mạch để tạo AVR.

## 4. Phần còn cần nghiệm thu

1. Build/inspect đủ image của **một commit sạch chung**, triển khai fixture TEST riêng rồi kiểm Firebase → Gateway → browser với bốn vai trò/hai clinic. Cụm chia sẻ đang chạy không được dùng làm bằng chứng toàn bộ backend mới.
2. Người nhận khác dựng lại, replay và ký receipt. Thực hiện theo [hướng dẫn bàn giao](../development/m2_m4_m6_receiver_handoff_20261205.md).
3. CI ADR005 chạy lại sau push; kiểm TRX không skip ở nhóm required. Bản sửa hiện chưa có CI run mới và chưa merge/push `develop`.

`S7-CLUSTER-E2E-GAP`, `releaseReady=false`, Iowa/SCRUM-373, hiệu năng đã hoãn và nghiệm thu máy sạch tiếp tục ghi đúng trạng thái. Không tự tạo xác nhận bác sĩ hay xác nhận người nhận.
