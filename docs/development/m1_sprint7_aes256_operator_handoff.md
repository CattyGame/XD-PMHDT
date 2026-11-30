# SCRUM-398 — lịch sử phương án AES-256 (đã được thay thế)

**Cập nhật 30/11/2026:** người dùng chuyển yêu cầu volume sang **XTS-AES 128**, chấp nhận cả XTS-AES 256. Dùng [tiêu chí và lệnh thu bằng chứng hiện hành](../requirements/nfr9_xts128_amendment_20261130.md). Không cần nâng Windows hoặc giải mã/mã hóa lại để đáp ứng yêu cầu mới. Phần bên dưới chỉ bảo lưu lịch sử quyết định trước sửa đổi, không phải các bước bắt buộc hiện hành.

Yêu cầu giữ nguyên: AES-256 at rest theo SRS NFR-9. Không dùng ngoại lệ AES-128, không coi mã hóa backup là mã hóa volume đang phục vụ.

## Hiện trạng và phạm vi

- Bằng chứng `manage-bde` người vận hành đã cung cấp: C và D đạt 100%, Protection On, **XTS-AES 128**; chưa đạt yêu cầu 256 bit.
- Phiên kiểm tra 29/11/2026 đọc `EditionID=CoreSingleLanguage`. Đây là Windows Home; cần xác minh tính năng quản trị mã hóa được cấp phép trước khi chọn phương án thay đổi cipher. Không mặc định có đầy đủ công cụ BitLocker của Windows Pro/Enterprise.
- Bộ thu CIM chạy bằng quyền hiện tại trả `NOT_TESTED` do không truy vấn được thông tin volume. Không suy kết quả từ nút “Encrypted” hoặc metadata của ứng dụng.
- Chưa giải mã, mã hóa lại, đổi protector, tải recovery key, đổi Secure Boot hoặc chuyển dữ liệu Docker.

## Bước vận hành cần chuẩn bị

1. Chọn máy TEST hỗ trợ AES-256 thực tế: Windows có chức năng BitLocker phù hợp hoặc máy Linux có volume AES-256 đã được quản trị viên thiết lập. Lập bảng đường dẫn → volume cho Docker data/root, PostgreSQL, blob/annotation/PDF, RabbitMQ, Redis persistence, AI runtime state, backup và bí mật ứng dụng. Kiểm tra cả bind mount, không chỉ named volume.
2. Sao lưu và kiểm tra khả năng khôi phục trước khi đổi cipher hoặc di chuyển. Giữ recovery key ở nơi quản trị riêng, không gửi vào chat/Git/báo cáo. Dừng workload và Docker đúng quy trình trước khi sao chép VHDX.
3. Quản trị viên thực hiện thay đổi trên máy đã chọn. Với volume BitLocker đang dùng 128 bit, đổi policy không tự mã hóa lại dữ liệu hiện có; không chỉ sửa registry rồi ghi nhận đạt. Chọn phương án vận hành và thời gian gián đoạn trước khi giải mã/mã hóa lại. Nếu máy hiện tại không hỗ trợ, triển khai trên máy TEST phù hợp thay vì cố sửa firmware hoặc bỏ gate.
4. Kiểm tra đường dẫn thực tế sau triển khai. Trên Windows, mở **Windows PowerShell — Run as administrator**, chạy bộ thu chỉ đọc dưới đây từ thư mục repo. Thay danh sách ổ bằng các ổ thực sự chứa dữ liệu/bí mật/backup; không bỏ ổ để làm kết quả đạt.

```powershell
& .\scripts\release\Test-AuraAtRestEncryption.ps1 `
    -MountPoint @('C:', 'D:') `
    -OutputFile "$env:USERPROFILE\Downloads\AURA_M1_AES256_EVIDENCE.json"
```

Bộ thu không xuất protector, password hoặc recovery key. PASS chỉ khi mọi ổ được khai báo có phương thức AES-256, conversion hoàn tất, tỷ lệ 100% và protection bật. Thiếu quyền/volume trả NOT_TESTED; AES-128, đang chuyển đổi hoặc protection tắt trả FAIL. Các mã WMI được lưu để đối chiếu, không thay bằng giá trị registry policy.

5. Bàn giao JSON cùng bảng đường dẫn → volume. Với Linux cần bằng chứng cipher/key size và mount/block-device chain tương ứng; bộ thu Windows không chứng nhận Linux. Sau khi kiểm tra bằng chứng, chạy lại restore và workload trên chính target đó. Chỉ chốt SCRUM-398 khi cả mã hóa, TLS và scan của candidate đều đạt; không tự chuyển Done từ tài liệu hướng dẫn.

## Phương án cho chính máy hiện tại — không có máy TEST khác

Phương án có hỗ trợ chính thức được chuẩn bị là **nâng cấp Windows Home lên Pro bằng bản quyền hợp lệ**, giữ máy và dữ liệu hiện tại, sau đó quản trị viên cấu hình BitLocker XTS-AES-256. Chưa mua bản quyền, nâng cấp Windows hoặc chạy thao tác đổi cipher. Không dùng công cụ kích hoạt không chính thức hoặc registry hack để thay thế tính năng không có trên edition.

1. Kiểm tra bản quyền Pro đã có hay cần mua. Theo hướng dẫn Microsoft, vào **Settings → System → Activation → Upgrade your edition of Windows**; dùng Microsoft Store hoặc product key hợp lệ. Không gửi product key vào chat. Đây là bước người dùng quyết định, không phải một thay đổi mã nguồn.
2. Trước thay đổi hệ thống, lưu recovery key C/D vào nơi quản trị riêng và chuẩn bị backup đã kiểm tra khôi phục. Kiểm tra ngày và hash của bản backup hiện hành; archive trước khi chuyển Docker tháng 11 không đại diện cho dữ liệu Sprint 6/7 mới.
3. Quan sát 29/11/2026: VHDX Docker tại `D:\DockerDesktopData\DockerDesktopWSL\disk\docker_data.vhdx` có logical file length khoảng **112,57 GiB**. C còn khoảng 69,9 GiB và D khoảng 43,1 GiB tại thời điểm chuẩn bị. Nếu chọn sao chép VHDX nguyên tệp, cần nơi lưu độc lập có đủ dung lượng thực tế và headroom; hai số free hiện tại không đủ cho một bản sao 112,57 GiB. Có thể dùng backup nén đã xác minh hoặc ổ ngoài, nhưng phải đo dung lượng và thử restore, không suy đoán rằng file nén sẽ vừa.
4. Chốt cửa sổ bảo trì. Sau khi backup đạt, thoát Docker Desktop và đóng dữ liệu đang sử dụng đúng quy trình. Nâng edition theo Microsoft; xác minh Windows đã nhận Pro trước khi dùng hướng dẫn quản lý BitLocker đầy đủ. Không giải mã hai ổ chỉ để thử khả năng hỗ trợ.
5. Trong policy BitLocker của Pro, chọn **Choose drive encryption method and cipher strength (Windows 10 [Version 1511] and later)**; đặt OS drive và fixed data drive thành **XTS-AES 256-bit**. Policy áp dụng cho lần mã hóa mới, không đổi cipher của ổ đã mã hóa 128 bit.
6. Quản trị viên thực hiện **giải mã rồi mã hóa lại từng ổ**, lần lượt theo kế hoạch bảo trì, bằng giao diện BitLocker hoặc quy trình PowerShell chính thức với `XtsAes256`. Xác minh backup trước mỗi bước và lưu recovery key mới. Không dùng “Suspend protection” như một cách đổi cipher; tránh giải mã đồng thời C/D. Tài liệu này không tự chạy `Disable-BitLocker`/`manage-bde -off` hoặc thay protector.
7. Chỉ sau khi mọi ổ trong bảng đường dẫn đạt AES-256, conversion hoàn tất và Protection On, mới mở Docker và đối chiếu dữ liệu/volumes. Chạy bộ thu JSON, bài restore và workload lại. Ghi rõ downtime bảo trì; không cộng khoảng này thành bằng chứng uptime liên tục.

Nếu chưa có bản quyền hoặc chưa có backup khôi phục được, giữ nguyên bảo vệ AES-128 hiện tại và trạng thái **SCRUM-398 chưa đạt**; các phần mã nguồn và kiểm thử độc lập vẫn tiếp tục. Một giải pháp volume AES-256 của bên thứ ba chỉ được chọn sau khi có thiết kế target, kiểm chứng tương thích Docker/WSL, hiệu năng và khôi phục riêng; chưa được cài hoặc tính là đạt ở đây.

## Nguồn chính thức

- [Microsoft — Configure BitLocker](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/configure): thay đổi policy không khởi động lại encryption.
- [Microsoft — BitLocker operations](https://learn.microsoft.com/en-us/windows/security/operating-system-security/data-protection/bitlocker/operations-guide?tabs=powershell): quy trình vận hành và lưu recovery key.
- [Microsoft — GetEncryptionMethod](https://learn.microsoft.com/en-us/windows/win32/secprov/getencryptionmethod-win32-encryptablevolume): mã WMI 2/4/7 là AES-256; mã 6 là XTS-AES-128.
- [Microsoft — GetConversionStatus](https://learn.microsoft.com/en-us/windows/win32/secprov/getconversionstatus-win32-encryptablevolume): số phần trăm làm tròn không đủ để xác nhận conversion hoàn tất.
- [Microsoft — BitLocker Drive Encryption](https://support.microsoft.com/en-gb/windows/security/encryption/bitlocker-drive-encryption): quản lý mã hóa từng ổ có trên Pro/Enterprise/Education, không có trên Home.
- [Microsoft — Upgrade Windows Home to Pro](https://support.microsoft.com/en-gb/windows/deployment/install-upgrade/upgrade-windows-home-to-windows-pro): nâng edition bằng Microsoft Store hoặc product key hợp lệ.
