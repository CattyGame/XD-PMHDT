# Dựng lại và sử dụng bộ sơ đồ

## Đầu vào và đầu ra

- `catalog.json` là nguồn dữ liệu chỉnh sửa chính: actors, actions, điều kiện, thông điệp, source references và ngoại lệ.
- `scripts/docs/render_aura_diagrams.py` dựng HTML, nguồn PlantUML, thuyết minh Markdown, danh mục và bảng phủ FR.
- `html/` chứa bản hiển thị theo phong cách mặc định Diagram Design. `svg/` được xuất từ chính HTML bằng helper upstream, không phải renderer thứ hai tự thay đổi nội dung.
- `plantuml/` là nguồn UML có thể mở trong công cụ PlantUML. Nếu sửa trực tiếp bản xuất này, lần dựng tiếp sẽ ghi đè; muốn thay đổi lâu dài hãy sửa catalog.
- `AURA_ACTIVITY_SEQUENCE.md` ghép đủ 36 chức năng cho báo cáo; `workflows/` chứa từng chức năng để review riêng.

## Dựng lại

Tại repository root:

```powershell
python scripts/docs/render_aura_diagrams.py --check
python scripts/docs/render_aura_diagrams.py
```

Xuất SVG bằng plugin đã cài (thay phiên bản nếu cập nhật plugin):

```powershell
$diagramSkillPath = Join-Path $env:USERPROFILE '.codex\plugins\cache\diagram-design\diagram-design\2.6.193\skills\diagram-design'
$diagramFiles = Get-ChildItem -LiteralPath 'docs/design/diagrams/html' -Filter '*.html'
foreach ($diagramFile in $diagramFiles) {
    python (Join-Path $diagramSkillPath 'scripts/self_check.py') $diagramFile.FullName
    if ($LASTEXITCODE -ne 0) { throw 'Diagram self-check failed' }
    python (Join-Path $diagramSkillPath 'scripts/verify_geometry.py') $diagramFile.FullName
    if ($LASTEXITCODE -ne 0) { throw 'Diagram geometry check failed' }
    $diagramSvg = Join-Path 'docs/design/diagrams/svg' ($diagramFile.BaseName + '.svg')
    python (Join-Path $diagramSkillPath 'scripts/export_svg.py') $diagramFile.FullName $diagramSvg
    if ($LASTEXITCODE -ne 0) { throw 'Diagram SVG export failed' }
    python -c "from pathlib import Path; p=Path(r'$diagramSvg'); p.write_bytes(p.read_bytes().replace(bytes([13,10]),bytes([10])))"
}
```

Kiểm cú pháp PlantUML cục bộ nếu có Java/PlantUML:

```powershell
java '-Djava.awt.headless=true' -jar '<plantuml.jar>' -checkonly -failfast2 -charset UTF-8 docs/design/diagrams/plantuml
```

Không gửi sơ đồ hoặc mã nguồn lên PlantUML server công cộng để kiểm cú pháp.

## Cách đọc và đưa vào báo cáo

1. Mở `index.html` để chọn chức năng; mở Activity hoặc Sequence tương ứng.
2. Dùng hình SVG khi chèn vào trình soạn thảo hỗ trợ vector. Caption lấy từ ID/tên trong thuyết minh. Bản PNG đi kèm gói bàn giao được render từ SVG của HTML cùng phiên bản.
3. Khi trình bày, mở hình riêng thay vì ép nhiều sơ đồ phức tạp vào một slide; nhãn ngắn trên hình được giải nghĩa bằng bảng thông điệp.
4. Sửa caption/nhận xét báo cáo theo phạm vi thật: FUNDUS, AI nghiên cứu, thanh toán Sandbox; không gọi source coverage là clinical/production acceptance.

## Thiết kế, độ trung thực và nguồn

- Kiểu mặc định: minimal light Diagram Design, paper `#f5f5f5`, ink `#2d3142`, accent `#bf4520`. Người dùng chọn phong cách này ngày 06/12/2026.
- Fonts: Geist, Geist Mono, Instrument Serif qua Google Fonts. Mở offline vẫn có system fallback; font metric có thể khác. Khi cần bản offline giống hệt, dùng PNG đã xuất.
- Activity: đúng initial/action/decision/guards/final UML; responsibility là nhãn action. HTML không vẽ swimlane, nguồn PlantUML có thể dùng lane để biểu diễn responsibility.
- Sequence: tối đa 5 lifeline, 12 message, một fragment `alt`; activation bars hiển thị đoạn xử lý. Cấu hình vòng lặp/retry, nhiều authority checks và state chi tiết được giải thích trong thuyết minh thay vì nhồi hết vào một hình.
- Hình tổng thể nhóm lifeline rõ tên. Grouped participants không làm mất ranh giới transaction; không có distributed transaction xuyên toàn hệ thống.
- Trạng thái `IMPLEMENTED` là mô tả source tại baseline; không thay các trạng thái SRS/RTM hoặc gate nghiệm thu. Camera/NiFi được ghi `OPTIONAL_PROFILE`.
- Không có dữ liệu bệnh nhân, tài khoản thử nghiệm, token hoặc mật khẩu trong bộ sơ đồ.

## Khi source thay đổi

Đối chiếu endpoint, ordering, trạng thái, quyền và transaction trước khi sửa catalog; cập nhật `source_revision` và source lines. Kiểm kỹ các nhánh null AVR, review conflict, invitation email verified, journal UNKNOWN, ledger refund và revoke chat. Dựng lại tất cả đầu ra để không lệch PlantUML/HTML/SVG/Markdown.

Các hình chỉ mô tả một quyết định chính và những action đã nhóm. Không sử dụng hình làm đặc tả đầy đủ thay cho API contract/source hoặc test case.

Các file nguồn/hình vector dùng UTF-8 và LF để hash ổn định trên Windows/Linux. Khi thay nội dung, tính lại `FILE_MANIFEST.json` sau bước chuẩn hóa, không lấy hash CRLF của file trước khi Git chuẩn hóa làm hash bản bàn giao.

Ngày và revision hiển thị lấy từ `catalog.json`; không ghi cứng trong renderer. Baseline hiện hành là mã nguồn đã đối chiếu, không phải bằng chứng mọi gate đã đạt. Lần cập nhật 07/12 bổ sung CDS/review, phân trang registry, tìm tên và ranh giới feedback; giữ nguyên lịch sử kiểm hình ngày 06/12 trong `VERIFICATION.md`.
