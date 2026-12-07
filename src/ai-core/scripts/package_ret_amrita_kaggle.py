"""Build a self-contained Private Kaggle input and notebook, preserving V1 bytes."""
import argparse
import copy
import json
from pathlib import Path
import shutil
import sys
import zipfile

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
from train_ret_amrita_kaggle import CONFIG, TARGETS, V1_SHA256, baseline_vectors, safe_extract, training_plan, verify_files
from train_systemic_findings import atomic_json
from app.systemic_findings import ENCODER_SHA256, score_head, sha256_file

BOOTSTRAP = r'''from pathlib import Path, PurePosixPath
import hashlib, importlib.util, json, subprocess, sys, zipfile
PIN = "__PIN__"
INPUT = Path('/kaggle/input')
def sha(path):
    with path.open('rb') as stream: return hashlib.file_digest(stream, 'sha256').hexdigest()
def verify(root):
    assert sha(root/'FILE_MANIFEST.json') == PIN, 'Input manifest changed.'
    for name, digest in json.loads((root/'FILE_MANIFEST.json').read_text()).items():
        p = PurePosixPath(name)
        assert not p.is_absolute() and '..' not in p.parts and ':' not in name and '\\' not in name
        path = root.joinpath(*p.parts)
        assert path.resolve().is_relative_to(root.resolve()) and sha(path) == digest, 'Input file changed: '+name
roots = [p.parent for p in INPUT.rglob('PROTOCOL.json') if (p.parent/'FILE_MANIFEST.json').is_file() and sha(p.parent/'FILE_MANIFEST.json') == PIN]
if not roots:
    archives = list(INPUT.rglob('AURA_RET_AMRITA_V2_INPUT*.zip'))
    assert len(archives) == 1, 'Attach the original Private RET-Amrita V2 input Dataset.'
    target = Path('/kaggle/working/ret_amrita_v2_input')
    with zipfile.ZipFile(archives[0]) as archive:
        info = archive.infolist()
        assert len(info) < 20000 and sum(i.file_size for i in info) < 8_000_000_000
        for i in info:
            p = PurePosixPath(i.filename)
            assert not p.is_absolute() and '..' not in p.parts and ':' not in i.filename and '\\' not in i.filename
            assert ((i.external_attr >> 16) & 0o170000) != 0o120000
        assert len({i.filename.casefold() for i in info}) == len(info)
        archive.extractall(target)
    roots = [target]
assert len(roots) == 1, 'Keep exactly one matching V2 input attached.'
BUNDLE = roots[0]; verify(BUNDLE)
print('VERIFIED_INPUT', BUNDLE, flush=True)
for module, package in [('sklearn','scikit-learn'), ('PIL','Pillow')]:
    if importlib.util.find_spec(module) is None:
        subprocess.run([sys.executable,'-m','pip','install','--quiet',package],check=True)
sys.path.insert(0,str(BUNDLE/'scripts'))
from train_ret_amrita_kaggle import restore_recovery, run
WORK = Path('/kaggle/working/aura_ret_amrita_v2')
if not (WORK/'RUN_CONFIG.json').is_file():
    recoveries = list(INPUT.rglob('RECOVERY_MANIFEST.json'))
    if recoveries:
        assert len(recoveries) == 1, 'Attach only the newest RET V2 recovery.'
        restore_recovery(recoveries[0].parent, WORK)
    else:
        archives = list(INPUT.rglob('AURA_RET_AMRITA_V2_RECOVERY*.zip'))
        assert len(archives) <= 1, 'Attach only one recovery ZIP.'
        if archives: restore_recovery(archives[0], WORK)
status = run(BUNDLE, WORK, Path('/kaggle/working'), PIN, hours=10.5)
print('TRAINING_STATUS:', status)
print('Read AURA_RET_AMRITA_V2_STATUS.json. Download RESULTS.zip and RECOVERY.zip from saved version Output.')
'''


def make_notebook(pin):
    intro = '''# AURA — RET-Amrita V2: ba nhánh, đối chiếu V1

Giữ Notebook và Dataset **Private**, dùng cho nghiên cứu môn học. Chỉ cần Dataset từ **AURA_RET_AMRITA_V2_INPUT_20261207.zip**; không cần APTOS/ODIR hoặc tài khoản cũ. Dữ liệu ảnh đã có nhãn nguồn, không gán nhãn giả.

Chọn **GPU T4 x2** (cũng hỗ trợ một GPU). Không cài lại Torch/CUDA. Sau khi gắn input, chọn **Save Version → Save & Run All**; kiểm trang Logs của version báo Running trước khi đóng máy. Chạy batch trên Kaggle không cần máy cá nhân treo. Internet chỉ cần nếu thiếu thư viện phụ.

Một cấu hình ResNet34 layer4/head, ảnh384, tối đa40epoch/lượt, patience8; năm fold có inner-validation và một lượt cuối. Giữ đúng 500 ảnh/230 record, split V1 160/35/35. CV trên195 development records, test35 cũ chỉ là đối chiếu lịch sử đã xem. V1 so test giữ nguyên; baseline CV phải refit riêng mỗi fold để không leak. Báo từng nhánh và ảnh đơn/nhiều view.

Notebook tự checkpoint và xuất **RESULTS.zip**, **RECOVERY.zip** và **STATUS.json**. `COMPLETE` là đủ sáu lượt và báo cáo; `PARTIAL` cần resume; `FAILED` cần đọc lỗi. `export_succeeded` không đồng nghĩa train xong. Chủ động dừng trước10,5giờ để xuất; vẫn có thể cần nhiều phiên. Nếu reset: tạo Dataset Private từ recovery mới nhất, gắn cùng input gốc, chạy lại notebook; fold hoàn tất được kiểm hash rồi bỏ qua. Không cần upload sidecar.sha256 làm Dataset.

Đây là candidate nghiên cứu, không tự thay model AURA và không bảo đảm tăng độ chính xác. RECORD ID chưa được xác minh độc lập người bệnh qua nhiều lần khám; score không là xác suất bệnh cá nhân. Tiền sử stroke không phải dự báo stroke tương lai.

Nguồn: https://ibdc.dbt.gov.in/ibia/study_details_print/OPTHS_1000000049/
Vận hành Kaggle: https://www.kaggle.com/docs/notebooks
'''
    gpu = """import torch, sys
print('Python:', sys.version)
print('Torch:', torch.__version__, 'CUDA:', torch.version.cuda)
assert torch.cuda.is_available(), 'Chọn GPU trong Session options trước.'
print('GPU count:',torch.cuda.device_count())
for n in range(torch.cuda.device_count()): print(n,torch.cuda.get_device_name(n))
"""
    return dict(nbformat=4, nbformat_minor=4, metadata=dict(kernelspec=dict(display_name='Python 3', language='python', name='python3'),
                 language_info=dict(name='python')), cells=[
        dict(cell_type='markdown', metadata={}, source=intro.splitlines(keepends=True)),
        dict(cell_type='code', execution_count=None, metadata={}, outputs=[], source=gpu.splitlines(keepends=True)),
        dict(cell_type='code', execution_count=None, metadata={}, outputs=[], source=BOOTSTRAP.replace('__PIN__',pin).splitlines(keepends=True))])


def package(manifest_path, cache, v1, output):
    manifest_path, cache, v1, output = map(Path, [manifest_path, cache, v1, output])
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    rows = manifest['records']
    if len(rows) != 230 or {r['dataset'] for r in rows} != {'RET_AMRITA'} or sum(len(r['images']) for r in rows) != 500:
        raise ValueError('Expected the inspected 230-record/500-image RET-Amrita source.')
    if sha256_file(v1/'model.json') != V1_SHA256: raise ValueError('Original V1 model changed.')
    if sha256_file(v1/'resnet34-imagenet-b627a593.pth') != ENCODER_SHA256: raise ValueError('V1 encoder changed.')
    complete = json.loads((cache/'FEATURE_COMPLETE.json').read_text())
    if complete['manifest_sha256'] != sha256_file(manifest_path) or complete['features_sha256'] != sha256_file(cache/'features.npy'):
        raise ValueError('Feature cache does not match inspected source manifest.')
    root = output/'input'; root.mkdir(parents=True, exist_ok=True)
    records, files, seen = copy.deepcopy(rows), [], set()
    for row in records:
        for image in row['images']:
            old = Path(image['path']); name = old.name
            if name.casefold() in seen: raise ValueError('Duplicate portable image name.')
            seen.add(name.casefold())
            if sha256_file(old) != image['sha256']: raise ValueError('Source image bytes changed.')
            with Image.open(old) as view:
                view.load(); rgb=view.convert('RGB')
                digest=__import__('hashlib').sha256(f'{rgb.width}x{rgb.height}:RGB:'.encode()+rgb.tobytes()).hexdigest()
                if digest != image['pixel_sha256']: raise ValueError('Decoded source pixels changed.')
            target=root/'images'/name; target.parent.mkdir(exist_ok=True)
            shutil.copyfile(old,target); files.append(target)
            image['path']='images/'+name; image['kind']='file'
    baseline=root/'baseline_v1'; baseline.mkdir(exist_ok=True)
    for name in ['model.json','resnet34-imagenet-b627a593.pth','training_report.json','MODEL_CARD.md']:
        shutil.copyfile(v1/name,baseline/name); files.append(baseline/name)
    shutil.copyfile(cache/'features.npy',baseline/'features.npy'); files.append(baseline/'features.npy')
    source=Path(__file__).resolve().parent
    for name in ['train_ret_amrita_kaggle.py','train_systemic_findings.py','prepare_systemic_findings.py']:
        dest=root/'scripts'/name; dest.parent.mkdir(exist_ok=True); shutil.copyfile(source/name,dest); files.append(dest)
    dest=root/'app/systemic_findings.py'; dest.parent.mkdir(exist_ok=True)
    shutil.copyfile(source.parent/'app/systemic_findings.py',dest); files.append(dest)
    (root/'app/__init__.py').write_text(''); files.append(root/'app/__init__.py')
    protocol=dict(schema='AURA_RET_AMRITA_V2_PROTOCOL_V1', config=CONFIG, plan=training_plan(records),
        targets=TARGETS, source_archives=manifest['sources'], source_manifest_sha256=sha256_file(manifest_path),
        encoder_sha256=ENCODER_SHA256, original_v1_sha256=V1_SHA256,
        baseline_cache=complete, clinical_validation=False, runtime_promoted=False,
        no_new_patients=True, historical_test_already_seen=True, independence_limit=manifest['independence_limit'])
    atomic_json(root/'records.json',records); files.append(root/'records.json')
    atomic_json(root/'PROTOCOL.json',protocol); files.append(root/'PROTOCOL.json')
    (root/'NOTICE.md').write_text('RET-Amrita OPTHS_1000000049. Non-commercial academic research; keep Dataset/Notebook Private.\n'
        'Source: https://ibdc.dbt.gov.in/ibia/study_details_print/OPTHS_1000000049/\n'
        'Public 500-image release only; no redistribution permission is inferred for other releases.\n'
        'Preserved source hashes, clinical labels and RECORD ID groups. No new patient labels.\n'
        'No clinical validation or future-stroke prediction; physician review required.\n',encoding='utf-8'); files.append(root/'NOTICE.md')
    # Prove the packaged cached baseline is exactly the already evaluated V1, before delivery.
    means,singles=baseline_vectors(root,records)
    model=json.loads((v1/'model.json').read_text()); expected=json.loads((v1/'holdout_predictions.json').read_text())
    errors=[]
    for row in expected:
        if row['dataset']!='RET_AMRITA': continue
        head=model['heads'][row['label']]
        errors.extend([abs(score_head(means[row['record_id']],head)-row['score']),
                       abs(score_head(singles[row['record_id']],head)-row['single_view_score'])])
    if len(errors)!=210 or max(errors)>1e-12: raise ValueError('Packaged baseline differs from V1 holdout scores.')
    atomic_json(root/'BASELINE_PARITY.json',dict(status='PASS',compared_scores=len(errors),max_absolute_error=max(errors)))
    files.append(root/'BASELINE_PARITY.json')
    atomic_json(root/'FILE_MANIFEST.json',{p.relative_to(root).as_posix():sha256_file(p) for p in sorted(files)})
    pin=sha256_file(root/'FILE_MANIFEST.json'); verify_files(root,pin)
    notebook=output/'AURA_RET_Amrita_V2.ipynb'; atomic_json(notebook,make_notebook(pin))
    target=output/'AURA_RET_AMRITA_V2_INPUT_20261207.zip'
    with zipfile.ZipFile(target,'w',zipfile.ZIP_DEFLATED,compresslevel=1) as archive:
        for p in files+[root/'FILE_MANIFEST.json']: archive.write(p,p.relative_to(root).as_posix())
    target.with_suffix('.zip.sha256').write_text(sha256_file(target)+'  '+target.name+'\n')
    result=dict(status='PREPARED_NOT_GPU_TRAINED',images=500,records=230,input_manifest_sha256=pin,
                zip_sha256=sha256_file(target),zip_bytes=target.stat().st_size,baseline_parity_max_error=max(errors))
    atomic_json(output/'PREPARATION_RECEIPT.json',result)
    print(json.dumps(result),flush=True)
    return result


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    for name in ['manifest','cache','v1','output']: parser.add_argument('--'+name,type=Path,required=True)
    args=parser.parse_args(); package(args.manifest,args.cache,args.v1,args.output)
