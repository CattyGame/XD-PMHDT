"""Build the documented AURA workflows without application or network dependencies.

The catalog is the editable source; HTML is the visual source for SVG export.
Export SVG with Diagram Design's export_svg.py after running this builder.
"""
from __future__ import annotations

import argparse
import html
import json
import re
import textwrap
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / 'docs/design/diagrams'
INK, MUTED, PAPER, ACCENT, LINK = '#2d3142', '#4f5d75', '#f5f5f5', '#bf4520', '#2e5aa8'
FONT = "Geist, 'Segoe UI', sans-serif"
MONO = "'Geist Mono', ui-monospace, monospace"
FONTS = 'https://fonts.googleapis.com/css2?family=Instrument+Serif:ital@0;1&family=Geist:wght@400;500;600&family=Geist+Mono:wght@400;500;600&display=swap'


def esc(value):
    return html.escape(str(value), quote=True)


def text(x, y, value, size=16, color=INK, anchor='middle', family=FONT):
    return f'<text x="{x}" y="{y}" font-size="{size}" font-family="{esc(family)}" fill="{color}" text-anchor="{anchor}">{esc(value)}</text>'


def multiline(x, y, value, width=39, size=16):
    lines = textwrap.wrap(value, width=width, break_long_words=False, break_on_hyphens=False)
    assert len(lines) <= 2, (value, lines)
    first = y - (10 if len(lines) == 2 else 0)
    return ''.join(text(x, first + i * 20, line, size=size) for i, line in enumerate(lines))


def rect(x, y, w, h, stroke=INK, fill=PAPER, radius=6):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{radius}" fill="{fill}" stroke="{stroke}" stroke-width="1"/>'


def arrow(path, slug, kind='call', accent=False):
    color = ACCENT if accent else (MUTED if kind != 'call' else LINK)
    marker = 'open' if kind == 'async' else ('accent' if accent else ('link' if kind == 'call' else 'arrow'))
    dash = ' stroke-dasharray="5,4"' if kind in ('return', 'async') else ''
    return f'<path d="{path}" fill="none" stroke="{color}" stroke-width="1.4"{dash} marker-end="url(#{slug}-{marker})"/>'


def label(x, y, value, anchor='middle', color=MUTED):
    # 8px of empty paper separates the mask's bottom from its connector.
    w = max(28, len(value) * 9 + 16)
    left = x - w / 2 if anchor == 'middle' else x - 8
    return f'<rect x="{left:g}" y="{y-12}" width="{w}" height="16" fill="{PAPER}"/>' + text(x, y, value, size=12, color=color, anchor=anchor)


def svg_header(slug, title, desc, height):
    return f'''<svg viewBox="0 0 1280 {height}" xmlns="http://www.w3.org/2000/svg" role="img" aria-labelledby="{slug}-title {slug}-desc">
<title id="{slug}-title">{esc(title)}</title><desc id="{slug}-desc">{esc(desc)}</desc>
<defs>
<marker id="{slug}-arrow" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{MUTED}"/></marker>
<marker id="{slug}-accent" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{ACCENT}"/></marker>
<marker id="{slug}-link" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polygon points="0 0, 8 3, 0 6" fill="{LINK}"/></marker>
<marker id="{slug}-open" markerWidth="8" markerHeight="6" refX="7" refY="3" orient="auto"><polyline points="0 0, 8 3, 0 6" fill="none" stroke="{MUTED}" stroke-width="1.2"/></marker>
</defs><rect width="1280" height="{height}" fill="{PAPER}"/>'''


def legend(y, values):
    out = [f'<path d="M40 {y-20} H1240" stroke="#bfc0c0" fill="none"/>']
    for i, value in enumerate(values):
        out.append(text(48 + i * 400, y + 4, value, size=13, anchor='start', color=MUTED))
    return ''.join(out)


def activity(flow):
    slug = flow['slug'] + '-activity'
    gate_after = flow['gate_after']
    ys = [88 + 96 * i + (144 if i > gate_after else 0) for i in range(5)]
    cy = ys[gate_after] + 148
    failure_y = cy + 100
    end_y = max(ys[-1] + 148, failure_y + 132)
    height = end_y + 116
    edges, nodes = [], []
    edges.append(arrow('M360 44 V88', slug))
    for i in range(4):
        if i != gate_after:
            edges.append(arrow(f'M360 {ys[i]+68} V{ys[i+1]}', slug))
    edges.append(arrow(f'M360 {ys[gate_after]+68} V{cy-48}', slug))
    edges.append(arrow(f'M360 {cy+48} V{ys[gate_after+1]}', slug))
    edges.append(label(408, cy + 72, 'CÓ'))
    edges.append(arrow(f'M504 {cy} H984 Q992 {cy} 992 {cy+8} V{failure_y}', slug))
    edges.append(label(700, cy - 12, 'KHÔNG'))
    edges.append(arrow(f'M360 {ys[-1]+68} V{end_y-12}', slug))
    edges.append(arrow(f'M992 {failure_y+68} V{end_y-8} Q992 {end_y} 984 {end_y} H372', slug))
    nodes.append(f'<circle cx="360" cy="36" r="8" fill="{INK}"/>')
    for i, (action, y) in enumerate(zip(flow['actions'], ys)):
        nodes.append(rect(144, y, 432, 68, stroke=ACCENT if i == 4 else INK))
        nodes.append(text(164, y + 18, action['owner'].upper(), size=11, color=MUTED, anchor='start', family=MONO))
        nodes.append(multiline(360, y + 46, action['text'], width=39))
    nodes.append(f'<polygon points="360,{cy-48} 504,{cy} 360,{cy+48} 216,{cy}" fill="{PAPER}" stroke="{INK}" stroke-width="1"/>')
    nodes.append(multiline(360, cy + 5, flow['gate'], width=25, size=15))
    nodes.append(rect(816, failure_y, 352, 68))
    nodes.append(multiline(992, failure_y + 38, flow['rejected'], width=31))
    nodes.append(f'<circle cx="360" cy="{end_y}" r="12" fill="{PAPER}" stroke="{INK}"/><circle cx="360" cy="{end_y}" r="7" fill="{INK}"/>')
    return svg_header(slug, flow['title'] + ' — Activity', 'Luồng điều khiển UML: initial, actions, decision với guards CÓ/KHÔNG và activity final; trách nhiệm ghi trong action.', height) + ''.join(edges + nodes) + legend(end_y + 72, ['● Initial / ◉ Final: kết thúc lượt', 'Hình thoi: decision; nhánh có guard', 'Nhãn nhỏ: đơn vị chịu trách nhiệm']) + '</svg>'


def sequence(flow):
    slug = flow['slug'] + '-sequence'
    guard = flow.get('sequence_gate', flow['gate'])
    actors = flow['actors']
    count = len(actors)
    xs = {a['id']: 4 * round((128 + i * 1024 / (count-1)) / 4) for i, a in enumerate(actors)}
    rows, cursor = [], 160
    for m in flow['sequence']['before']:
        rows.append((m, cursor + 32)); cursor += 80
    frame_top = cursor + 8
    guard_yes = frame_top + 44
    cursor = frame_top + 88
    for m in flow['sequence']['success']:
        rows.append((m, cursor)); cursor += 80
    divider = cursor - 40
    guard_no = divider + 32
    cursor = divider + 76
    for m in flow['sequence']['failure']:
        rows.append((m, cursor)); cursor += 80
    frame_bottom = cursor - 36
    end_y = frame_bottom + 40
    height = end_y + 100
    branch_ids = {m[k] for region in ('success', 'failure') for m in flow['sequence'][region] for k in ('from','to')}
    left, right = min(xs[x] for x in branch_ids)-48, max(xs[x] for x in branch_ids)+48
    # Transparent paths form fragment frames, not process-node rectangles.
    zones = [f'<path d="M{left} {frame_top} H{right} V{frame_bottom} H{left} Z" fill="none" stroke="#bfc0c0"/>',
             f'<path d="M{left} {frame_top} H{left+48} V{frame_top+24} H{left} Z" fill="{PAPER}" stroke="#bfc0c0"/>',
             f'<path d="M{left} {divider} H{right}" fill="none" stroke="#bfc0c0" stroke-dasharray="4,3"/>',
             text(left+12,frame_top+18,'ALT',size=11,anchor='start',family=MONO),
             text(left+12,guard_yes,'[CÓ] '+guard,size=13,anchor='start',color=MUTED),
             text(left+12,guard_no,'[KHÔNG] '+guard,size=13,anchor='start',color=MUTED)]
    for a in actors:
        x = xs[a['id']]
        zones.append(f'<path d="M{x} 112 V{end_y}" stroke="#bfc0c0" fill="none" stroke-dasharray="4,4"/>')
    for i, (m, y) in enumerate(rows):
        if m['kind'] != 'call' or m['from'] == m['to']:
            continue
        # A short activation ends at the recipient's next outgoing message.
        stop = next((ny for later, ny in rows[i+1:] if later['from'] == m['to']), y+24)
        stop = min(stop, divider-16) if y < divider else stop
        if stop > y:
            zones.append(rect(xs[m['to']]-4,y,8,stop-y,stroke=MUTED,fill='#ececec',radius=0))
    edges, labels = [], []
    success = flow['sequence']['success']
    focal = next((m for m in reversed(success) if m['kind'] == 'return'), None)
    for m,y in rows:
        x1,x2 = xs[m['from']],xs[m['to']]
        if x1 == x2:
            path=f'M{x1} {y} H{x1+56} Q{x1+64} {y} {x1+64} {y+8} V{y+24} Q{x1+64} {y+32} {x1+56} {y+32} H{x1}'
            lx,anchor=x1+88,'start'
        else:
            path=f'M{x1} {y} H{x2}'
            lx,anchor=(x1+x2)//2,'middle'
        edges.append(arrow(path,slug,m['kind'],accent=m is focal))
        labels.append(label(lx,y-12,m['label'],anchor=anchor,color=ACCENT if m is focal else MUTED))
    heads=[]
    for a in actors:
        x=xs[a['id']]
        heads.append(rect(x-104,48,208,64))
        heads.append(multiline(x,86,a['name'],width=22,size=15))
    return svg_header(slug,flow['title']+' — Sequence','Thời gian từ trên xuống; participant, lifeline, message và fragment alt có guards. Xem bảng thông điệp trong thuyết minh để đọc nhãn đầy đủ.',height) + ''.join(zones+edges+labels+heads) + legend(end_y+60,['Nét liền: gọi đồng bộ','Nét đứt + đầu kín: phản hồi','Nét đứt + đầu mở: sự kiện']) + '</svg>'


def plantuml(flow,kind):
    lines=['@startuml',f"title {flow['id']} · {flow['title']} — {kind.title()}",'skinparam backgroundColor #f5f5f5','skinparam defaultFontName Segoe UI','skinparam shadowing false']
    if kind=='activity':
        lines += ['|'+flow['actions'][0]['owner']+'|','start']
        for i,a in enumerate(flow['actions']):
            lines += [f"|{a['owner']}|",':'+a['text']+';']
            if i==flow['gate_after']:
                lines += ['if ('+flow['gate']+') then (CÓ)']
        lines += ['else (KHÔNG)',':'+flow['rejected']+';','endif','stop']
    else:
        for a in flow['actors']:
            lines.append('participant "'+a['name']+'" as '+a['id'])
        def emit(m):
            arrow_kind={'call':'->','return':'-->','async':'-->>'}[m['kind']]
            return m['from']+' '+arrow_kind+' '+m['to']+' : '+m['detail']
        lines += [emit(m) for m in flow['sequence']['before']]
        lines += ['alt [CÓ] '+flow.get('sequence_gate',flow['gate'])]
        lines += [emit(m) for m in flow['sequence']['success']]
        lines += ['else [KHÔNG] '+flow.get('sequence_gate',flow['gate'])]
        lines += [emit(m) for m in flow['sequence']['failure']]
        lines += ['end']
    return '\n'.join(lines+['@enduml',''])


def page(flow,kind,svg,revision,date):
    title=flow['title']+' — '+kind.title()
    # Based on Diagram Design's minimal-light template; Vietnamese labels use Geist.
    return f'''<!DOCTYPE html>
<html lang="vi"><head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>{esc(title)}</title><link href="{esc(FONTS)}" rel="stylesheet">
<style>*,*::before,*::after{{box-sizing:border-box}}body{{margin:0;padding:32px;background:{PAPER};color:{INK};font-family:{FONT}}}.frame{{max-width:1440px;min-width:0;margin:auto}}.diagram-container{{width:100%;overflow-x:auto}}svg{{width:100%;min-width:1280px;display:block}}.eyebrow{{font:12px {MONO};color:{MUTED};letter-spacing:.12em}}h1{{font:36px 'Instrument Serif',Georgia,serif;font-weight:400;margin:12px 0 24px}}p,li{{line-height:1.6}}footer{{margin-top:24px;color:{MUTED};font-size:14px}}@media print{{body{{padding:0}}.diagram-container{{overflow-x:visible}}svg{{min-width:0}}}}</style>
</head><body><main class="frame"><p class="eyebrow">AURA · {flow['id']} · UML {kind.upper()} · DIAGRAM DESIGN</p><h1>{esc(title)}</h1>
<div class="diagram-container">{svg}</div><footer>Phạm vi: {esc(flow['scope'])}. Baseline {esc(revision[:7])} · {esc(date)}. Nhãn thông điệp viết tắt; xem thuyết minh nguồn và ngoại lệ trong bộ tài liệu đi kèm. AI nghiên cứu, thanh toán Sandbox.</footer></main></body></html>'''


def validate(catalog):
    seen=set()
    for f in catalog['workflows']:
        assert re.fullmatch(r'[a-z0-9-]+',f['slug']) and f['slug'] not in seen
        seen.add(f['slug'])
        assert len(f['actions'])==5 and 0<=f['gate_after']<4
        ids={a['id'] for a in f['actors']}
        assert 2<=len(ids)<=5 and len(ids)==len(f['actors'])
        messages=[m for region in f['sequence'].values() for m in region]
        assert len(messages)<=12 and f['sequence']['success'] and f['sequence']['failure']
        for m in messages:
            assert m['from'] in ids and m['to'] in ids
            assert m['kind'] in ('call','return','async') and len(m['label'])<=14,(f['slug'],m['label'])
        for s in f['sources']:
            p=ROOT/s['path']
            assert p.is_file(),str(p)
            assert 0<s['line']<=len(p.read_text(encoding='utf-8-sig').splitlines()),s
        for value in [a['text'] for a in f['actions']]+[f['gate'],f['rejected']]:
            assert '\n' not in value and ';' not in value,(f['slug'],value)
    assert {r for f in catalog['workflows'][1:] for r in f['requirements']}==set(range(1,40))


def build():
    catalog=json.loads((DOCS/'catalog.json').read_text(encoding='utf-8'))
    validate(catalog)
    for folder in ('html','svg','plantuml','workflows'):
        (DOCS/folder).mkdir(exist_ok=True)
    book=['# AURA — Bộ sơ đồ Activity và Sequence','',
          f"**Ngày:** {catalog['date']} · **Baseline:** `{catalog['source_revision']}` · **{len(catalog['workflows'])} luồng / {len(catalog['workflows'])*2} hình**.",'',
          'Bản ghép để đọc và đưa vào báo cáo. Mỗi hình có tên, bảng thông điệp đầy đủ và truy vết source. Xem [danh mục](README.md), [phủ yêu cầu](COVERAGE.md) và [kết quả kiểm](VERIFICATION.md).','']
    for f in catalog['workflows']:
        stem=f["id"]+'-'+f['slug']
        for kind,render in [('activity',activity),('sequence',sequence)]:
            (DOCS/'html'/f'{stem}-{kind}.html').write_text(page(f,kind,render(f),catalog['source_revision'],catalog['date']),encoding='utf-8',newline='\n')
            (DOCS/'plantuml'/f'{stem}-{kind}.puml').write_text(plantuml(f,kind),encoding='utf-8',newline='\n')
        content=[f"# {f['id']}. {f['title']}",'',f"**Nhóm:** {f['group']} · **Phạm vi source:** `{f['scope']}` · **SRS:** "+', '.join('FR-'+str(x) for x in f['requirements']),'',
                 '## Activity','',f'![Activity — {f["title"]}](../svg/{stem}-activity.svg)','',f'[Mở HTML](../html/{stem}-activity.html) · [PlantUML](../plantuml/{stem}-activity.puml)','',
                 '## Sequence','',f'![Sequence — {f["title"]}](../svg/{stem}-sequence.svg)','',f'[Mở HTML](../html/{stem}-sequence.html) · [PlantUML](../plantuml/{stem}-sequence.puml)','',
                 '## Thông điệp và nhánh','',f"**Điều kiện Sequence:** {f.get('sequence_gate',f['gate'])}",'', '| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |','|---|---|---|']
        names={a['id']:a['name'] for a in f['actors']}
        for region,title in [('before','Trước điều kiện'),('success','CÓ'),('failure','KHÔNG')]:
            for m in f['sequence'][region]:
                content.append(f"| {title} | {names[m['from']]} → {names[m['to']]} | {m['detail'].replace('|',' / ')} |")
        content += ['', '## Ràng buộc và ngoại lệ','']+['- '+n for n in f['notes']]
        content += ['', '## Truy vết mã nguồn','']
        for s in f['sources']:
            content.append(f"- [{s['path']}:{s['line']}](../../../../{s['path']}#L{s['line']})")
        content+=['','[Về danh mục](../README.md)','']
        (DOCS/'workflows'/f'{stem}.md').write_text('\n'.join(content),encoding='utf-8',newline='\n')
        section='\n'.join(content[:-3]).replace('](../svg/','](svg/').replace('](../html/','](html/').replace('](../plantuml/','](plantuml/').replace('](../../../../','](../../../')
        book.extend([section,'','---',''])
    (DOCS/'AURA_ACTIVITY_SEQUENCE.md').write_text('\n'.join(book),encoding='utf-8',newline='\n')
    index=['# AURA — Activity và Sequence theo implementation','',f"**Baseline:** `{catalog['source_revision']}` · **Ngày đối chiếu:** {catalog['date']} · **Số luồng:** {len(catalog['workflows'])} · **Số sơ đồ:** {len(catalog['workflows'])*2}.",'',
           'Bộ tài liệu dùng cho báo cáo môn học. Mỗi chức năng có Activity, Sequence, bảng thông điệp đầy đủ, ngoại lệ và đường dẫn mã nguồn. Sơ đồ mô tả source; không tự nâng trạng thái nghiệm thu SRS/RTM thành PASS.','',
           '[Mở thư viện HTML](index.html) · [Tài liệu ghép đầy đủ](AURA_ACTIVITY_SEQUENCE.md) · [Bảng phủ 39 yêu cầu](COVERAGE.md) · [Cách dựng và kiểm tra](MAINTENANCE.md) · [Nguồn công cụ và giấy phép](THIRD_PARTY_NOTICES.md)','',
           '## Cách đọc','',
           '- Activity dùng initial/final UML, action và decision có guards CÓ/KHÔNG. Trách nhiệm được ghi trong từng action; không phải sơ đồ swimlane đầy đủ. Các action được nhóm để một hình vẫn đọc được; bảng Sequence giữ chi tiết call.',
           '- Sequence đọc từ trên xuống, tối đa 5 lifeline và 12 message/hình. `alt` hiển thị một quyết định chính. Đường liền là call; đường đứt đầu kín là response; đường đứt đầu mở là async event. Không có trục thời gian định lượng.',
           '- Hình tổng quan nhóm nhiều dịch vụ trong một lifeline có tên rõ ràng; hình chi tiết mở các ranh giới phù hợp. Các lỗi phụ/retry và khác biệt source được ghi ở phần ràng buộc.',
           '- `IMPLEMENTED` chỉ có nghĩa có luồng tương ứng trong source đã đối chiếu. `OPTIONAL_PROFILE` cần profile triển khai riêng. Cả hai không đồng nghĩa kiểm định production/lâm sàng.','',
           '## Danh mục chức năng','', '| ID | Chức năng | Activity | Sequence | Thuyết minh |','|---|---|---|---|---|']
    cards=[]
    for f in catalog['workflows']:
        stem=f['id']+'-'+f['slug']
        index.append(f"| {f['id']} | {f['title']} | [SVG](svg/{stem}-activity.svg) | [SVG](svg/{stem}-sequence.svg) | [Nguồn và ngoại lệ](workflows/{stem}.md) |")
        cards.append(f'<article><p class="eyebrow">{f["id"]} · {esc(f["group"])}</p><h2>{esc(f["title"])}</h2><p><a href="html/{stem}-activity.html">Activity</a> · <a href="html/{stem}-sequence.html">Sequence</a> · <a href="workflows/{stem}.md">Thuyết minh</a></p><p class="muted">'+esc(f['gate'])+'</p></article>')
    index += ['', '## Ranh giới nghiệp vụ cần giữ','',
              '- AI phục vụ: ResNet34 APTOS A cho DR/Không DR; RRWNet RITE + LU-Net v2 cho AVR khi bật integrated research. Không gán V4/SSL đang nghiên cứu thành model phục vụ.',
              '- AVR thiếu giữ null và reason; COMPLETED không có nghĩa đã đo được AVR hay đã được bác sĩ duyệt. NO_DR không phải mắt khỏe/nguy cơ thấp.',
              '- Thanh toán Sandbox; reserve trừ credit, capture không trừ lại, release chỉ khi có bằng chứng phù hợp.',
              '- Tài nguyên riêng tư được kiểm quyền hiện hành; push/deep link không cấp quyền. Admin không có wildcard đọc mọi ảnh.',
              '- OCT inference, DICOM/FHIR export, training tự động và tự liên kết clinic patient-account không được mô tả là đã hoàn thiện.',
              '- Không sửa/xóa các sơ đồ Sprint cũ; SAD và README liên kết tới bộ hiện hành này.', '']
    (DOCS/'README.md').write_text('\n'.join(index),encoding='utf-8',newline='\n')
    gallery=f'''<!DOCTYPE html><html lang="vi"><head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>AURA · Thư viện UML</title><link href="{esc(FONTS)}" rel="stylesheet"><style>*{{box-sizing:border-box}}body{{margin:0;padding:40px;background:{PAPER};color:{INK};font-family:{FONT}}}main{{max-width:1200px;margin:auto}}h1{{font:48px 'Instrument Serif',Georgia,serif}}h2{{font-size:20px;font-weight:600}}.eyebrow{{font:12px {MONO};color:{MUTED}}}.grid{{display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:20px}}article{{padding:24px;border:1px solid #bfc0c0;border-radius:6px}}a{{color:{LINK}}}.muted{{color:{MUTED};font-size:14px}}p{{line-height:1.6}}</style></head><body><main><p class="eyebrow">AURA · UML · {esc(catalog["date"])}</p><h1>Từ chức năng đến hệ thống</h1><p>{len(catalog['workflows'])} luồng · {len(catalog['workflows'])*2} sơ đồ Activity/Sequence · baseline {esc(catalog["source_revision"][:7])}. Hình chi tiết mở ở kích thước đọc được; màn hình nhỏ cuộn trong từng sơ đồ.</p><p><a href="README.md">Danh mục Markdown</a> · <a href="COVERAGE.md">Đối chiếu SRS</a> · <a href="MAINTENANCE.md">Dựng lại và kiểm tra</a></p><div class="grid">{''.join(cards)}</div></main></body></html>'''
    (DOCS/'index.html').write_text(gallery,encoding='utf-8',newline='\n')
    requirements=[]
    for line in (ROOT/'docs/requirements/srs_v0.2.md').read_text(encoding='utf-8').splitlines():
        match=re.match(r'\| FR-(\d+) \| (.*?) \| (.*?) \|',line)
        if match:
            requirements.append((int(match[1]),match[2],match[3]))
    coverage=['# Phủ yêu cầu chức năng FR-1–FR-39','',
              f"Đối chiếu SRS v0.2 với baseline source {catalog['source_revision'][:7]}. Cột SRS giữ nguyên trạng thái gốc theo tài liệu, không phải đánh giá Done mới. Hình `00` chỉ tổng quan; bảng dưới chỉ tính các hình chi tiết.",'',
              '| Yêu cầu | Nội dung SRS | Sơ đồ chi tiết | Trạng thái SRS được bảo toàn |','|---|---|---|---|']
    for number,desc,status in requirements:
        matches=[f for f in catalog['workflows'][1:] if number in f['requirements']]
        assert matches,('missing detail',number)
        links=', '.join(f"[{f['id']}](workflows/{f['id']}-{f['slug']}.md)" for f in matches)
        coverage.append(f'| FR-{number} | {desc} | {links} | {status} |')
    coverage += ['', '## Những phần chỉ được phủ một phần trong implementation','',
                 '- FR-2: FUNDUS có luồng, OCT inference bị từ chối; không có sơ đồ giả cho OCT.',
                 '- FR-5/29: hiển thị khuyến nghị/cảnh báo chỉ khi có dữ liệu/quy tắc hợp lệ; integrated research không có mức nguy cơ lâm sàng được chứng nhận.',
                 '- FR-7: PDF/CSV/ZIP có luồng; DICOM/FHIR ngoài phạm vi hiện hành.',
                 '- FR-19/33: có feedback và cấu hình versioned; không có pipeline retraining tự động được suy ra từ đó.',
                 '- FR-23: có registry/membership/assignment; không có self-service link clinic patient-account.',
                 '- FR-30: research summary pseudonymized, không phải xuất mask/ảnh để train.',
                 '- FR-39: có safe templates và device subscription; không suy ra có API lưu preferences cho mọi kênh.', '']
    (DOCS/'COVERAGE.md').write_text('\n'.join(coverage),encoding='utf-8',newline='\n')
    print(f"Built {len(catalog['workflows'])} workflows / {len(catalog['workflows'])*2} HTML and PlantUML diagrams")


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check',action='store_true',help='Validate source references and semantic budgets without writing')
    args=parser.parse_args()
    if args.check:
        validate(json.loads((DOCS/'catalog.json').read_text(encoding='utf-8')))
        print('PASS: catalog references, diagram budgets and FR coverage')
    else:
        build()
