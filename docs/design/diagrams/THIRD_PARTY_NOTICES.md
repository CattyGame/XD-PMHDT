# Nguồn thiết kế và giấy phép

Bộ sơ đồ dùng skill/template/style và script kiểm/xuất của [Diagram Design](https://github.com/cathrynlavery/diagram-design), tác giả Cathryn Lavery / LittleMight.

- Plugin: `diagram-design@diagram-design`, phiên bản `2.6.193`.
- Upstream revision đã đối chiếu: `d493a68c765801dc4dd656f023d30534df41f51a`.
- Style do người dùng chọn: default minimal light.
- Template và primitives được điều chỉnh cho tiếng Việt và danh mục UML AURA. Script dựng của dự án chỉ dùng Python standard library.
- Helper upstream đã dùng: `self_check.py`, `verify_geometry.py`, `export_svg.py`. Không đưa cache plugin, thư viện render hoặc JAR vào source ứng dụng.
- Nội dung nghiệp vụ và source references thuộc dự án AURA. Công cụ thiết kế không xác nhận tính đúng của nghiệp vụ hay kết quả AI.

Giấy phép upstream áp dụng cho template/primitives được tái sử dụng:

```text
MIT License

Copyright (c) 2025 Cathryn Lavery

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

Fonts do Google Fonts phân phối có giấy phép riêng của từng family. HTML/SVG có thể yêu cầu tải font khi mở; request font không chứa nội dung sơ đồ. Xem [privacy policy upstream](https://github.com/cathrynlavery/diagram-design/blob/main/PRIVACY.md).
