"""Draw the camera NiFi delivery boundary from the checked-in flow, not a live deployment."""
import json
from pathlib import Path

from render_aura_diagrams import ACCENT, INK, MONO, MUTED, PAPER, ROOT, arrow, label, multiline, page, plantuml, rect, sequence, svg_header, text

OUT=ROOT/'docs/nifi/diagrams'
FLOW=ROOT/'infra/nifi/camera_ingestion_flow_v2.json'


def box(x,y,w,h,title,lines=(),focal=False):
    result=[rect(x,y,w,h,stroke=ACCENT if focal else INK),multiline(x+w//2,y+30,title,width=max(20,(w-40)//10),size=17)]
    for n,line in enumerate(lines):
        result.append(text(x+w//2,y+54+n*18,line,size=12,color=MUTED,family=MONO))
    return ''.join(result)


def figure(slug,title,desc,width,height,nodes,edges,labels,footnotes):
    head=svg_header(slug,title,desc,height).replace('0 0 1280 ',f'0 0 {width} ').replace('<rect width="1280"',f'<rect width="{width}"')
    body=head+''.join(edges+labels+nodes)
    for n,note in enumerate(footnotes):body+=text(48,height-72+n*24,note,size=14,color=MUTED,anchor='start')
    body+='</svg>'
    html=page({'id':'NIFI','title':title,'scope':'OPTIONAL_PROFILE — source flow v2'},'flow',body).replace('min-width:1280px',f'min-width:{width}px').replace('max-width:1440px',f'max-width:{width}px')
    (OUT/(slug+'.html')).write_text(html,encoding='utf-8',newline='\n')


def overview():
    s='01-gui-anh-toan-he-thong'
    nodes=[box(64,144,240,88,'Người dùng',['Chọn nguồn gửi ảnh']),
           box(408,80,280,96,'Tải ảnh trên Web',['Manifest / item / finalize']),
           box(408,288,280,96,'Camera → NiFi',['JSON ký HMAC / ảnh Base64']),
           box(784,176,280,96,'Gateway / Analysis',['Quyền + reserve + original','DB journal + outbox']),
           box(1136,176,240,96,'RabbitMQ',['Job bất đồng bộ']),
           box(1136,400,240,96,'Worker + AI Core',['Chất lượng / AVR / DR']),
           box(784,400,280,96,'Kết quả riêng tư',['Result / mask / report']),
           box(408,624,280,96,'Web xem kết quả',['Qua API có kiểm quyền'],True),
           box(48,432,280,104,'Reporting DB',['Receipt sau HTTP 202','Không chờ AI hoàn tất'])]
    paths=[('M304 172 H344 Q352 172 352 164 V136 Q352 128 360 128 H408','call'),
           ('M304 204 H344 Q352 204 352 212 V328 Q352 336 360 336 H408','call'),
           ('M688 128 H744 Q752 128 752 136 V200 Q752 208 760 208 H784','call'),
           ('M688 336 H744 Q752 336 752 328 V248 Q752 240 760 240 H784','call'),
           ('M1064 224 H1136','async'),('M1256 272 V400','async'),
           ('M1136 448 H1064','call'),
           ('M924 496 V552 Q924 560 916 560 H556 Q548 560 548 568 V624','return'),
           ('M548 384 V440 Q548 448 540 448 H368 Q360 448 360 456 V476 Q360 484 352 484 H328','call')]
    edges=[arrow(p,s,k) for p,k in paths]
    labels=[label(1100,212,'JOB'),label(1312,340,'GIAO JOB'),label(1100,436,'COMMIT'),label(716,548,'API ĐỌC'),label(464,436,'RECEIPT 202')]
    figure(s,'Từ người dùng gửi ảnh đến kết quả AI','Web upload đi trực tiếp vào Analysis; camera có thể dùng NiFi. Receipt tiếp nhận và kết quả AI là hai thời điểm khác nhau.',1440,832,nodes,edges,labels,
           ['Web gửi trực tiếp vào API; NiFi là nhánh camera/simulator, không phải bước bắt buộc của upload Web.',
            'HTTP 202 / receipt xác nhận đã tiếp nhận bền vững; không có nghĩa AI đã xử lý xong.'])


def delivery():
    s='02-luong-xu-ly-trong-nifi'
    nodes=[box(64,112,320,88,'Nhận ảnh camera',['HTTPS ingress → ListenHTTP','POST /ingest/camera']),
           box(496,112,384,88,'Trích và kiểm metadata',['EvaluateJsonPath-Metadata','RouteOnAttribute-Validation']),
           box(992,112,384,88,'Giải mã và kiểm ảnh',['ExecuteScript-ValidateImage','JPEG/PNG / dimensions / SHA-256']),
           box(992,344,384,104,'Xác minh chữ ký / multipart',['ExecuteScript-PrepareMultipart','Verify HMAC riêng từng device']),
           box(496,344,384,104,'Gửi tới Gateway',['Send-Camera-To-Gateway','Service JWT + key=request_id'],True),
           box(64,344,320,104,'Receipt đã được khớp',['Accepted-Camera-Receipt','Nhánh Reporting riêng']),
           box(64,592,320,104,'Reporting ghi nhận',['COMMITTED / RETRY / HOLD','Chi tiết ở hình 03']),
           box(496,592,384,104,'Phân loại lỗi / retry',['Route-Camera-Retry','Bounded-Camera-Retry…v2: 10']),
           box(992,592,384,104,'Cách ly lỗi',['UpdateAttribute-Quarantine','PutFile-QuarantinePersistence'])]
    paths=[('M384 156 H496','call'),('M880 156 H992','call'),('M1184 200 V344','call'),
           ('M992 396 H880','call'),('M496 396 H384','return'),('M224 448 V592','call'),
           ('M688 448 V592','call'),
           ('M880 644 H920 Q928 644 928 636 V428 Q928 420 920 420 H880','call'),
           ('M880 672 H992','call'),
           ('M688 112 V56 Q688 48 696 48 H1416 Q1424 48 1424 56 V612 Q1424 620 1416 620 H1408 A8 8 0 0 0 1392 620 H1376','call'),
           ('M1376 156 H1440 Q1448 156 1448 164 V644 Q1448 652 1440 652 H1408 A8 8 0 0 0 1392 652 H1376','call'),
           ('M1376 396 H1392 Q1400 396 1400 404 V676 Q1400 684 1392 684 H1376','call')]
    edges=[arrow(p,s,k) for p,k in paths]
    labels=[label(440,144,'JSON'),label(936,144,'FUNDUS'),label(1236,280,'ẢNH HỢP LỆ'),
            label(936,384,'MULTIPART'),label(440,384,'202 ĐÚNG'),label(284,528,'RECEIPT'),
            label(752,528,'GỬI LỖI'),label(972,512,'RETRY'),label(936,704,'STOP'),label(1032,36,'SAI METADATA')]
    figure(s,'Luồng NiFi khi người vận hành gửi ảnh camera','Các processor đang có trong camera_ingestion_flow_v2.json, được nhóm để giữ hình đọc được. Retry delivery khác retry Reporting.',1472,824,nodes,edges,labels,
           ['Retry delivery: network / 5xx / 401 / 408 / 429 / 409 REQUEST_IN_PROGRESS; giữ nguyên key, tối đa 10 lượt.',
            'Không retry được hoặc hết lượt → Quarantine. Backend quyết định duplicate; flow v2 không có bộ lọc hash cục bộ.'])


def reporting():
    s='03-reporting-receipt'
    nodes=[box(64,112,320,96,'Accepted-Camera-Receipt',['Receipt JSON đã được khớp']),
           box(496,112,384,96,'Ghi receipt an toàn',['Record-Camera-Receipt-Safe-v2','CALL record_camera_receipt']),
           box(992,112,320,96,'Recorded-Receipt',['COMMITTED + cleanup thành công'],True),
           box(496,344,384,96,'Phân loại Reporting',['Route-Reporting-Result-v2','Chỉ retry NOT_COMMITTED']),
           box(64,344,320,96,'Retry Reporting',['Bounded-Reporting-Retry…v1','Tối đa 10 lượt']),
           box(992,344,320,96,'Reporting-Reconcile',['HOLD / COMMIT_UNKNOWN','Cần đối soát, không gửi lại ảnh']),
           box(64,592,320,88,'Reporting-Exhausted',['Hết budget retry Reporting'])]
    paths=[('M384 160 H496','call'),('M880 160 H992','return'),('M688 208 V344','call'),
           ('M496 392 H384','call'),('M880 392 H992','call'),
           ('M224 344 V272 Q224 264 232 264 H448 Q456 264 456 256 V192 Q456 184 464 184 H496','call'),
           ('M224 440 V592','call')]
    edges=[arrow(p,s,k) for p,k in paths]
    labels=[label(936,148,'SUCCESS'),label(748,280,'FAILURE'),label(440,380,'RETRY'),label(936,380,'HOLD'),label(336,252,'RETRY ≤ 10'),label(292,528,'HẾT LƯỢT')]
    figure(s,'Ghi receipt sau khi Gateway đã nhận ảnh','Reporting sử dụng receipt, không gửi lại ảnh đã được Analysis tiếp nhận. Commit chưa rõ được giữ HOLD để đối soát.',1376,816,nodes,edges,labels,
           ['Chỉ retry lỗi transient khi chưa commit và cleanup thành công. COMMIT_UNKNOWN không được tự đánh dấu thành công.',
            'Reporting là nhánh ghi nhận; không phải nơi chạy AI, không phải bản sao toàn bộ bệnh án.'])


def sequence_diagrams():
    def message(a,b,label,detail,kind='call'):
        return {'from':a,'to':b,'label':label,'detail':detail,'kind':kind}
    camera={
        'id':'N04','slug':'camera-nifi-ingest','title':'Tuần tự gửi ảnh camera qua NiFi',
        'scope':'OPTIONAL_PROFILE — camera ingestion v2',
        'gate':'HTTP 202 và receipt khớp?',
        'actors':[{'id':k,'name':v} for k,v in [('c','Người vận hành / Camera'),('n','Apache NiFi'),('i','Identity API'),('a','Gateway / Analysis API'),('d','Reporting DB')]],
        'sequence':{
            'before':[
                message('c','n','HTTP INGEST','POST /ingest/camera: metadata + image_base64 + device signature'),
                message('n','c','HTTP 200','ListenHTTP xác nhận NiFi nhận request; chưa phải Analysis acceptance hay kết quả AI','return'),
                message('n','n','KIỂM ẢNH','Metadata, FUNDUS, decode JPEG/PNG, SHA-256, verify HMAC; prepare multipart'),
                message('n','i','XIN JWT','POST /internal/v1/identity/service-tokens; audience aura-profile, scope profile:camera'),
                message('i','n','SERVICE JWT','Service token cho nifi-camera; không phải Firebase user token','return'),
                message('n','a','POST CAMERA','POST /api/v1/analyses/camera; key=request_id; device/tenant/hash headers'),
                message('a','n','HTTP RESPONSE','202 receipt sau kiểm delegation + durable admission, hoặc HTTP lỗi','return'),
                message('n','n','SO RECEIPT','Chỉ với 202: kiểm request/device/hash/version/count/IDs/sourceAcceptedAt')],
            'success':[
                message('n','d','GHI RECEIPT','Record-Camera-Receipt-Safe-v2: validate contract và prepared CALL reporting.record_camera_receipt'),
                message('d','n','SQL / ACK','Kết quả SQL/commit hoặc lỗi JDBC; writer phân loại ở NiFi','return'),
                message('n','n','ĐỐI SOÁT GHI','COMMITTED nếu chắc chắn; transient chưa commit -> retry Reporting; unknown -> HOLD')],
            'failure':[
                message('n','n','RETRY / LỖI','Lỗi retryable -> sender retry giữ key, tối đa 10; lỗi còn lại/hết lượt -> Quarantine')]
        }
    }
    catalog=json.loads((ROOT/'docs/design/diagrams/catalog.json').read_text(encoding='utf-8'))
    worker=next(f for f in catalog['workflows'] if f['slug']=='worker')
    worker={**worker,'id':'N05','slug':'camera-ai-async','title':'Sau tiếp nhận: Worker và AI bất đồng bộ','scope':'CAMERA_ACCEPTED — same Analysis worker pipeline'}
    for stem,flow in [('04-camera-nifi-sequence',camera),('05-camera-ai-async-sequence',worker)]:
        assert len(flow['actors'])<=5
        assert sum(map(len,flow['sequence'].values()))<=12
        assert all(len(m['label'])<=14 for part in flow['sequence'].values() for m in part)
        (OUT/(stem+'.html')).write_text(page(flow,'sequence',sequence(flow)),encoding='utf-8',newline='\n')
        (OUT/(stem+'.puml')).write_text(plantuml(flow,'sequence'),encoding='utf-8',newline='\n')


def main():
    c=json.loads(FLOW.read_text(encoding='utf-8'))['flowContents']
    names={p['name'] for p in c['processors']}
    assert {'ListenHTTP-CameraSimulator','EvaluateJsonPath-Metadata','RouteOnAttribute-Validation','ExecuteScript-ValidateImage','ExecuteScript-PrepareMultipart','Send-Camera-To-Gateway','Route-Camera-Retry','Bounded-Camera-Retry-Delivery-v2','UpdateAttribute-Quarantine','PutFile-QuarantinePersistence'}<=names
    assert not any('Deduplicate' in n for n in names)
    reporting_group=next(g for g in c['processGroups'] if g['name']=='AURA-S3-Reporting-Delivery-v1')
    assert {'Record-Camera-Receipt-Safe-v2','Route-Reporting-Result-v2','Bounded-Reporting-Retry-Delivery-v1'}<={p['name'] for p in reporting_group['processors']}
    OUT.mkdir(exist_ok=True,parents=True)
    overview();delivery();reporting();sequence_diagrams()
    print('Built 3 NiFi flow diagrams + 2 sequence diagrams')


if __name__=='__main__':main()
