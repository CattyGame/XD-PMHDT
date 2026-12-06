# Sửa CI Profile security — 06/12/2026

## Nguyên nhân và phạm vi

Workflow [ADR005 PostgreSQL acceptance, run 47550714452](https://github.com/CattyGame/XD-PMHDT/actions/runs/47550714452) thất bại ở bước Profile security trên source `6e48773`, exit134. Đã tái hiện bằng PostgreSQL17, 54 initializer entries và nguyên lệnh `dotnet run ... -- --database`: các kiểm tra Profile trước đó đạt, sau đó `SelfMedicalProfileChecks` ném lỗi yêu cầu database test.

CI/harness truyền fixture `aura_dev` được bộ kiểm tra cũ cho phép rõ ràng tại `127.0.0.1:55432` với `AURA_TEST_ALLOW_DATABASE=aura_dev`. Bộ y tế mới chỉ chấp nhận tên database có `test`; `Program` gọi trực tiếp bằng cùng connection nên hai hợp đồng fixture không khớp. Không có bằng chứng từ lỗi này rằng phân quyền nghiệp vụ cho phép truy cập sai; lỗi nằm ở cách chạy test tích hợp.

## Bản sửa

- Dùng chung `DatabaseChecks.FixtureSettings` để kiểm source fixture. Giữ điều kiện cho phép cũ, đồng thời từ chối tên database rỗng.
- `SelfMedicalProfileChecks.RunInCloneAsync` tạo database `aura_profile_medical_test_<GUID>` từ fixture đã kiểm. Chỉ bộ y tế chạy trong clone này; đích của bộ y tế vẫn bắt buộc là database test.
- Cả `--database` và `--self-medical-only` đi qua đường gọi có tạo/thu dọn clone. Workflow và harness local dùng cùng cách sửa, không cần đặt ngoại lệ hoặc bỏ test.
- Dùng `finally` xóa đúng clone vừa tạo, gồm khi test thất bại. Không xóa fixture nguồn, không thay quyền SQL, không sửa API hoặc logic nghiệp vụ.
- Không sửa workflow thành `continue-on-error`, không tính SKIP thành PASS, không bỏ các test quyền/tenant/erase/concurrency.

Tài khoản kết nối test cần quyền tạo database từ template. Đây là quyền của operator fixture, không cấp thêm cho `aura_profile_app`; các thao tác nghiệp vụ trong clone vẫn kiểm bằng role runtime đó.

## Bằng chứng local

Log gốc trong `.review-evidence/profile-security-ci-20261206/`; không đưa private connection hoặc credentials vào Git.

| Phép kiểm | Kết quả |
|---|---|
| Lệnh CI trước sửa, PostgreSQL17 fixture tên aura_dev | Tái hiện exception tại SelfMedicalProfileChecks sau khi Profile security47/47 đạt |
| Build project sau sửa | 0 lỗi, 0 warning |
| Nguyên lệnh CI sau sửa | Exit0; giữ đầy đủ các nhóm kiểm HTTP/PostgreSQL cũ |
| Self medical | 33/33 PASS |
| Guard từ chối source không hợp lệ | 4 trường hợp: production, aura_dev sai cổng, aura_dev sai host, tên database rỗng |
| Cách ly nguồn khi chạy riêng self-medical | Số patient nguồn trước/sau: 36/36 |
| Cleanup thành công | Không còn clone sau test |
| Cleanup khi thất bại | Cố ý dùng template test thiếu schema; test thất bại như mong đợi, clone vẫn được xóa |

Đã dùng PostgreSQL17 fixture độc lập có nhãn sở hữu. Runtime AURA dùng chung không bị thay đổi. Kết quả workflow remote phải đối chiếu với commit có bản sửa; bằng chứng local này không tự biến thành remote PASS, release-ready, rollout hoặc nghiệm thu máy sạch.
