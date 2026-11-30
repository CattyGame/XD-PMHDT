# NFR-9 / SCRUM-398 — thay đổi yêu cầu ngày 30/11/2026

Người dùng quyết định: **“Tôi chuyển yêu cầu sang XTS-AES 128”**. Từ ngày này, yêu cầu mã hóa volume lưu dữ liệu là **XTS-AES 128**; volume đang dùng XTS-AES 256 vẫn được chấp nhận, không yêu cầu hạ cipher. Quyết định này thay thế yêu cầu bắt buộc AES-256 cho volume trong SRS, RTM và hướng dẫn Sprint 7/8. Các báo cáo trước ngày thay đổi giữ nguyên kết quả theo tiêu chí cũ.

## Phạm vi giữ nguyên

- Mọi volume thực sự chứa Docker/WSL VHDX, DB, blob, annotation/PDF, broker/cache persistence, AI state, backup và secrets phải được đối chiếu bằng bảng đường dẫn → volume. Không bỏ ổ khỏi kiểm tra để tạo PASS.
- Mỗi volume phải hoàn tất mã hóa **100%**, conversion hoàn tất, **Protection On**. AES-CBC 128/256, hardware encryption không xác định và ổ chưa mã hóa không thuộc profile XTS này.
- TLS **1.2 trở lên**, quản lý khóa, phân quyền và scan source/dependencies/images không đổi. Backup AES-256 và token AES-256-GCM hiện có giữ nguyên; backup mã hóa không chứng minh active volume đã mã hóa.
- Không mua/nâng Windows, giải mã/mã hóa lại, đổi protector hoặc firmware để áp dụng sửa đổi yêu cầu này.

## Thu bằng chứng trên máy triển khai

Mở Windows PowerShell bằng **Run as administrator** từ repo chứa bộ thu đã cập nhật:

```powershell
& .\scripts\release\Test-AuraAtRestEncryption.ps1 `
    -MountPoint @('C:', 'D:') `
    -OutputFile "$env:USERPROFILE\Downloads\AURA_M1_AT_REST_EVIDENCE.json"
```

Bộ thu chỉ đọc, không xuất recovery key/password/protector. Schema 2 chấp nhận WMI method **6 (XTS-AES 128)** hoặc **7 (XTS-AES 256)**, conversion status 1, encryptedPercent 100 và protection status 1. Thiếu quyền/volume hoặc query lỗi trả `NOT_TESTED`; sai điều kiện trả `FAIL`. Bàn giao JSON cùng bảng đường dẫn → volume, không gửi recovery key.

## Trạng thái bằng chứng

Output người vận hành đã gửi cho C/D ghi XTS-AES 128, 100%, Protection On: **phù hợp tiêu chí cipher mới tại thời điểm output đó**. Chưa thu lại bằng quyền quản trị và chưa chứng nhận toàn bộ mapping storage từ lần thay đổi này. Không đổi kết quả thu cũ `NOT_TESTED` thành PASS hoặc sửa các báo cáo scan/hiệu năng lịch sử.

SCRUM-398 vẫn cần nghiệm thu evidence at-rest đúng target, TLS và scan cùng candidate. 143 finding High/Critical của bốn image hạ tầng trong báo cáo 29/11 vẫn là tồn đọng lịch sử cần sửa/quét lại hoặc đánh giá ngoại lệ có căn cứ; không tự biến mất khi đổi cipher. Không tự chuyển task Done.

**Đối soát tiếp 30/11:** [candidate hạ tầng mới](../testing/m1_sprint7_security_remediation_20261130.md) đã vá/quét source, dependencies và 13 image đạt 0 blocker/exception, kèm TLS/tương thích dữ liệu. Kết quả này áp dụng cho image mới được ghim; không sửa báo cáo image cũ. Storage mapping C/D đã xác minh, JSON mã hóa quản trị hiện còn thiếu nên encryption vẫn NOT_TESTED.

## Đối soát thay đổi

- Kiểm thử CIM test doubles: XTS-AES 128/256 được chấp nhận; cipher ngoài profile, mã hóa 99%, protection tắt, conversion chưa hoàn tất bị từ chối; thiếu quyền trả NOT_TESTED; đường dẫn không phải ký tự ổ bị từ chối. Đã chạy RED trên logic cũ, GREEN sau sửa.
- 5 kiểm thử `test_security_gate.py` đạt; đây là kiểm thử bộ gate, không phải quét mới mọi image.
- Collector thật ngày 30/11 trả `NOT_TESTED` cho C/D vì không truy vấn được BitLocker; JSON ở Downloads không chứa recovery key.
- Cập nhật Jira qua connector bị từ chối vì thiếu scope `write:jira:agent-interface`, cần xác thực lại. Mô tả Jira chưa được sửa, task chưa chuyển trạng thái. Có thể dùng chính biên bản này làm nội dung sửa đổi.
- SRS/RTM/test plan trong repo được cập nhật. Các ZIP SRS v0.2 và gói bàn giao đã phát hành giữ nguyên bytes/lịch sử; khi dùng chúng phải gửi kèm biên bản sửa đổi này.
