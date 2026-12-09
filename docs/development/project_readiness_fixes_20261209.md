# Hoàn thiện backup, phân công bác sĩ, analytics và tài liệu —09/12/2026

Nhánh `fix/project-readiness-20261209`, từ develop@992f7e6. Không thay model/threshold/weights/AI image. Đã merge phần sửa vào develop ngày 09/12/2026; chưa push hoặc cập nhật web Docker demo. Backup là thay đổi vận hành đã áp dụng theo yêu cầu; web thuộc source nhánh mới.

## Backup tự động trên máy hiện tại

- Lỗi tác vụ02:00 ngày09/12: `0x80070002`, executable dưới phiên bản Codex WindowsApps đã bị gỡ. Script/settings/secrets vẫn còn; không phải hỏng dữ liệu backup.
- Installer không chọn pwsh từ PATH tùy phiên bản nữa; ưu tiên `C:\Program Files\PowerShell\7\pwsh.exe`, sau đó portable `%USERPROFILE%\.aura\tools\powershell\7\pwsh.exe`, hoặc `-PowerShellPath` rõ ràng. Chặn WindowsApps/missing executable, kiểm phiên bản>=7.3; ghim working directory và các thư mục Docker/.NET ổn định trong lệnh tác vụ.
- Máy này chưa có PS7 độc lập, nên đã sao chép runtime PowerShell hiện có sang portable độc lập. Tác vụ `AURA-DailyBackup-RetinalScreening` cập nhật tại chỗ, current user/Limited/Interactive,02:00/StartWhenAvailable/IgnoreNew/timeout4h; secrets vẫn DPAPI, retention14ngày.
- Đã chạy bằng Start-ScheduledTask, hoàn tất exit0; có archive mới09/12 và HMAC. Archive mới547.614.824byte; HMAC/giải mã hợp lệ, SHA dump và đủ1.556object riêng tư khớp manifest. Không restore vào DB/kho ảnh demo.
- Đây là scheduler local: khi máy tắt, tài khoản chưa đăng nhập, Docker không sẵn sàng hoặc chạy pin, không đảm bảo backup đúng02:00; cần vận hành máy luôn bật nếu yêu cầu backup mỗi ngày không gián đoạn. Không tự gỡ bản sao cũ.

## Phân công bác sĩ qua web

Sau khi build/rollout bản web mới: đăng nhập CLINIC_ADMIN của clinic ACTIVE → `/clinics/patients` → chọn bệnh nhân ACTIVE → Chi tiết → Phân công bác sĩ.

1. Chọn bác sĩ ACTIVE đã nhận lời mời tại clinic, bấm Phân công bác sĩ. Không nhận UUID nhập tùy ý.
2. Danh sách hiện rõ toàn bộ hồ sơ hay chỉ một ca. Thu hồi có xác nhận; sau thành công đọc lại server.
3. Muốn chuyển, chọn bác sĩ mới rồi bấm Chuyển phân công trên dòng cũ. Dùng API transfer nguyên tử, không ghép revoke/create phía browser.
4. DOCTOR/STAFF không có điều khiển quản trị này; API luôn kiểm quyền hiện hành. Lỗi403/409 hoặc phản hồi không đúng clinic/patient làm dọn dữ liệu quản trị và yêu cầu tải lại. Request cũ bị hủy khi đổi patient/clinic/context.
5. Việc phân công không thay model/kết quả AI, không tạo tài khoản Firebase và không liên kết tự động tài khoản cá nhân với clinic-managed patient.

## Test analytics

Bài `Analytics_structured_correction_without_clinical_risk_never_reuses_legacy_AI_risk` trước đó đòi bác sĩ chỉ approve làm HIGH của AI lịch sử trở thành risk thật. Production repository đã chỉ đếm corrected_risk_level bác sĩ cung cấp; giữ nguyên quy tắc đúng này.

Test mới kiểm: chưa review→unreviewed, chỉnh sửa không gán risk→unavailable, approve không cung cấp risk→vẫn unavailable, bác sĩ ghi LOW→LOW. Không sửa production analytics để đáp ứng kỳ vọng cũ, không dùng kết luận giả lập làm nguồn risk.

## Tài liệu hiện hành và phạm vi nghiệm thu

[Ma trận62 yêu cầu09/12](../requirements/current_status_20261209.md) là trạng thái mới. SRS/RTM/coverage/runbook lịch sử được gắn chỉ dẫn rõ; không rewrite các hash hoặc receipt cũ. Giữ FR-3/nguy cơ nghiên cứu, CPU10–20s chưa đạt, máy sạch/người nhận khác và các gate tải/uptime chưa nghiệm thu.

## Kết quả kiểm thử

| Kiểm tra | Kết quả và phạm vi |
|---|---|
| Scheduler checks | PASS; kiểm quoting, WhatIf, least privilege, overlap, retention, chặn plaintext credentials và executable mất/WindowsApps; không tạo task trong unit check |
| Backup Windows thật | PASS: Start-ScheduledTask hoàn tất exit0; lịch tiếp10/12 02:00; HMAC/giải mã, dump SHA và1.556object SHA đạt |
| Analysis API toàn bộ | **627/627 PASS,0fail,0skip**, PostgreSQL17.12 cô lập,56migration; bài analytics cũ đã PASS |
| Profile | Model/authority/HTTP/PostgreSQL checks PASS; DB guard ban đầu từ chối tên aura_dev ở port fixture ngoài allowlist; đã clone sang aura_readiness_profile_test đúng guard, không nới guard. Self-medical33/33 PASS |
| Frontend toàn bộ | **674PASS,5skip,0fail** ở lượt rộng sau bổ sung component; skip là artifact ngoài repo. Sau thêm3test parent theo role và rút gọn nhãn nút, kiểm trọng tâm cuối **23/23PASS** |
| TypeScript/build | `tsc -b` và production build cuối PASS; warnings lint/analyzer có ghi log, không gọi là zero-warning |
| Chromium | Desktop1440px/mobile390px: assign→transfer→revoke PASS, không page error hoặc tràn ngang; đã xem ảnh chụp cả hai kích thước. Đây là UI fixture/auth/HTTP giả lập dùng component/API client thật; không phải lượt live Firebase trên Docker |
| Tài liệu | Đủ39FR+23NFR không trùng, các liên kết tài liệu mới được đối chiếu file thật |

Receipt/log/TRX/ảnh private tại `.review-evidence/readiness-20261209/`. Các bước test không thay byte model hoặc container ứng dụng demo. Backup vận hành dùng bản script cố định ở `%USERPROFILE%\.aura\ops\backup-20261207`, không phụ thuộc vòng đời worktree. PowerShell portable có bản sao độc lập, cần cập nhật riêng khi nâng phiên bản vận hành.

Không tuyên bố nghiệm thu máy sạch, uptime dài hạn, clinical risk hoặc toàn bộ CI từ bộ kiểm local này. Source đã merge vào develop ngày 09/12/2026; chưa push và chưa build/rollout web Docker mới.
