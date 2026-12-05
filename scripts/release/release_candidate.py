"""SCRUM-416: portable TEST candidate inventory; draft packaging never waives acceptance."""
import argparse
import copy
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import sys
import xml.etree.ElementTree as ET
import zipfile

import create_candidate_manifest as ccm

INFRASTRUCTURE=('postgres','redis','rabbitmq','azurite')
ACCEPTANCE_CHECKS=('security','at-rest','tls','capacity','resilience','rtm','backend-regression',
                   'ai-handoff','browser-regression','rollback')
GROUPS=('migrations','contracts','dependencyInputs','modelConfiguration','modelArtifacts')
MAX_BYTES=1024**3
ID=re.compile(r'sha256:[a-f0-9]{64}')


def digest(data):return hashlib.sha256(data).hexdigest()


def json_bytes(value):return (json.dumps(value,ensure_ascii=False,sort_keys=True,indent=2)+'\n').encode()


def image_lock(candidate):
    return {'services':{r['component']:{'image':r['imageId']} for r in candidate['runtimeImages'] if r.get('status')=='INSPECTED' and isinstance(r.get('imageId'),str) and ID.fullmatch(r['imageId'])}}


def check_name(name):
    if not isinstance(name,str):raise ValueError('Unsafe bundle member')
    path=PurePosixPath(name)
    if '\\' in name or ':' in name or path.is_absolute() or str(path)!=name or '..' in path.parts:
        raise ValueError('Unsafe bundle member')
    if name not in ('candidate.json','compose.images.json','FILE_MANIFEST.json') and not re.fullmatch(r'files/[a-f0-9]{64}',name):
        raise ValueError('Unexpected bundle member')


def safe_content(path,data):
    if path.name.startswith('.env') or path.suffix.lower() in ('.pem','.key','.pfx','.p12') or path.name in ('env.json','compose.json'):
        raise ValueError('Private runtime configuration cannot be packaged')
    if b'PRIVATE KEY-----' in data or re.search(rb'eyJ[A-Za-z0-9_-]{15,}\.[A-Za-z0-9_-]{15,}\.[A-Za-z0-9_-]{15,}',data):
        raise ValueError('Private key or bearer token detected')
    if re.search(rb'"(?:password|clientSecret|refreshToken|idToken)"\s*:\s*"[^"$][^"]+"',data,re.I):
        raise ValueError('Private credential field detected')


def record_bytes(record,files):
    if not isinstance(record,dict) or record.get('exists') is not True or record.get('lfsPointerOnly'):
        return None
    name=record.get('bundlePath')
    if not isinstance(name,str) or name not in files or not name.startswith('files/'):
        raise ValueError('Missing bundled evidence')
    data=files[name]
    if digest(data)!=record.get('sha256') or len(data)!=record.get('bytes'):
        raise ValueError('Evidence bytes differ from record')
    return data


def readiness(candidate,files):
    if not isinstance(candidate,dict):raise ValueError('Candidate must be an object')
    if candidate.get('schemaVersion')!='AURA_TEST_CANDIDATE_V1' or candidate.get('mode')!='TEST':
        raise ValueError('Unsupported candidate schema/mode')
    git=candidate.get('git',{})
    if not all(isinstance(git.get(k),str) and re.fullmatch(r'[a-f0-9]{40}',git[k]) for k in ['sha','tree']):
        raise ValueError('Exact source SHA/tree required')
    blockers=[]
    if git.get('dirty') is not False:blockers.append('Source working tree is not clean')
    if not candidate.get('evidenceRunIds'):blockers.append('Evidence run identity missing')
    if not record_bytes(candidate.get('initializer'),files):blockers.append('Initializer missing')
    for group in GROUPS:
        rows=candidate.get(group)
        if not isinstance(rows,list):raise ValueError('Malformed inventory '+group)
        if not rows or any(not record_bytes(r,files) for r in rows):blockers.append('Missing inventory: '+group)
    registry = record_bytes(candidate.get('servingRegistry'),files)
    blockers.extend(ccm.serving_artifact_errors(candidate, registry))
    orders=[r.get('order') for r in candidate['migrations']]
    if orders!=list(range(1,len(orders)+1)):blockers.append('Migration order is incomplete')
    images=candidate.get('runtimeImages')
    if not isinstance(images,list):raise ValueError('Runtime image inventory missing')
    names=[r.get('component') for r in images]
    if len(set(names))!=len(names) or set(names)-set(ccm.REQUIRED_IMAGES+INFRASTRUCTURE):
        raise ValueError('Unknown or duplicate runtime component')
    for name in ccm.REQUIRED_IMAGES+INFRASTRUCTURE:
        row=next((r for r in images if r.get('component')==name),{})
        if not row: blockers.append('Missing image: '+name);continue
        if row.get('status') in ('NOT_BUILT','UNAVAILABLE'):
            blockers.append('Image unavailable: '+name);continue
        if row.get('status')!='INSPECTED' or not isinstance(row.get('imageId'),str) or not ID.fullmatch(row['imageId']):
            raise ValueError('Runtime image must have an inspected immutable image ID')
        if name in ccm.REQUIRED_IMAGES and (row.get('sourceRevision')!=git['sha'] or row.get('sourceTree')!=git['tree']):
            blockers.append('Image source mismatch: '+name)
    checks=candidate.get('checks',{})
    if not isinstance(checks,dict):raise ValueError('Malformed check inventory')
    for name,row in checks.items():
        if not isinstance(row,dict):raise ValueError('Malformed check record')
        if row.get('status')!='PASS':blockers.append('Required check not PASS: '+name)
    for name in ccm.REQUIRED_CHECKS:
        row=checks.get(name,{})
        if row.get('status')!='PASS':blockers.append('Required check not PASS: '+name)
        if name in ccm.TRX_REQUIRED_CHECKS:
            reports=row.get('artifacts',[])
            if row.get('source')!='TRX_COUNTERS' or not reports:
                blockers.append('Actual TRX required: '+name);continue
            for report in reports:
                data=record_bytes(report,files)
                try:
                    counters=next(n for n in ET.fromstring(data).iter() if n.tag.split('}')[-1]=='Counters')
                    values={k:int(v) for k,v in counters.attrib.items()}
                    passed=values.get('passed',0);total=values.get('total',0)
                    if total<=0 or passed!=total or any(values.get(k,0) for k in ['notExecuted','failed','error','timeout','aborted']):raise ValueError()
                except (ET.ParseError,TypeError,StopIteration,ValueError):blockers.append('Failed/skipped/invalid TRX: '+name)
        elif row.get('source')!='OPERATOR_OR_CI_STEP_STATUS' or not record_bytes(row.get('artifact'),files):
            blockers.append('Check evidence missing: '+name)
    acceptance=candidate.get('acceptance')
    if not isinstance(acceptance,dict):blockers.append('Release acceptance evidence missing')
    else:
        if acceptance.get('schemaVersion')!='AURA_RELEASE_ACCEPTANCE_V1' or acceptance.get('candidateSha')!=git['sha'] or acceptance.get('candidateTree')!=git['tree'] or acceptance.get('mode')!='TEST':
            blockers.append('Acceptance source/mode mismatch')
        defects=acceptance.get('defects')
        if not isinstance(defects,list) or any(not isinstance(d,dict) or d.get('severity') in ('P0','P1') and d.get('status')!='CLOSED' for d in defects):
            blockers.append('Open or undeclared critical defects')
        for name in ACCEPTANCE_CHECKS:
            data=record_bytes(acceptance.get('checks',{}).get(name),files)
            try: report=json.loads(data) if data else {}
            except (TypeError,ValueError):report={}
            if report.get('status')!='PASS' or report.get('candidateSha')!=git['sha'] or report.get('candidateTree')!=git['tree']:
                blockers.append('Acceptance gate not verified for this candidate: '+name)
    return sorted(set(blockers))


def package(root,source,infrastructure,acceptance,output):
    if output.exists():raise FileExistsError('Use a new candidate archive path')
    if source.get('schemaVersion')!='1.0':raise ValueError('Expected create_candidate_manifest.py schema1.0')
    files={};candidate=copy.deepcopy(source);candidate['schemaVersion']='AURA_TEST_CANDIDATE_V1'
    candidate.pop('images',None);candidate['runtimeImages']=copy.deepcopy(source.get('images',[])+infrastructure)
    candidate['acceptance']=copy.deepcopy(acceptance)
    def embed(record):
        if not isinstance(record,dict):return record
        if record.get('exists') is not True:return record
        path=Path(record['path']);path=path if path.is_absolute() else root/path
        data=path.read_bytes()
        if len(data)>MAX_BYTES or digest(data)!=record.get('sha256'):raise ValueError('Changed/oversized input artifact')
        safe_content(path,data)
        name='files/'+digest(data)
        if name not in files and sum(map(len,files.values()))+len(data)>MAX_BYTES:raise ValueError('Candidate exceeds1GiB; transport images separately')
        files[name]=data
        record['path']=path.resolve().relative_to(root.resolve()).as_posix() if path.resolve().is_relative_to(root.resolve()) else path.name
        record['bundlePath']=name
        return record
    embed(candidate.get('initializer'))
    embed(candidate.get('servingRegistry'))
    for group in GROUPS:
        for record in candidate.get(group,[]):embed(record)
    for row in candidate.get('checks',{}).values():
        if row.get('artifact'):embed(row['artifact'])
        for record in row.get('artifacts',[]):embed(record)
    if candidate['acceptance']:
        for record in candidate['acceptance'].get('checks',{}).values():embed(record)
    candidate['releaseBlockers']=readiness(candidate,files);candidate['releaseReady']=not candidate['releaseBlockers']
    candidate['scope']='TEST FUNDUS/Sandbox; explicit unavailable; SCRUM-373 remains OPEN. Integrity/completeness is not independent approval or clinical certification.'
    files['candidate.json']=json_bytes(candidate)
    files['compose.images.json']=json_bytes(image_lock(candidate))
    files['FILE_MANIFEST.json']=json_bytes({n:digest(v) for n,v in files.items()})
    output.parent.mkdir(parents=True,exist_ok=True)
    created=False
    try:
        with zipfile.ZipFile(output,'x',compression=zipfile.ZIP_DEFLATED) as z:
            created=True
            for name,data in sorted(files.items()):z.writestr(name,data)
        return verify(output)
    except Exception:
        if created:output.unlink(missing_ok=True)
        raise


def verify(path):
    with zipfile.ZipFile(path) as z:
        rows=z.infolist();names=[r.filename for r in rows]
        if len(rows)>4096 or len(set(names))!=len(names) or sum(r.file_size for r in rows)>MAX_BYTES:
            raise ValueError('Duplicate or oversized bundle')
        for name in names:check_name(name)
        if 'FILE_MANIFEST.json' not in names or z.getinfo('FILE_MANIFEST.json').file_size>2**20:raise ValueError('Bundle index missing/oversized')
        if not {'candidate.json','compose.images.json'}.issubset(names):raise ValueError('Required bundle metadata missing')
        index=json.loads(z.read('FILE_MANIFEST.json'))
        if not isinstance(index,dict) or set(names)!=set(index)|{'FILE_MANIFEST.json'}:raise ValueError('Unindexed/missing bundle files')
        files={}
        for name,sha in index.items():
            data=z.read(name)
            if digest(data)!=sha:raise ValueError('Bundle checksum mismatch')
            files[name]=data
    candidate=json.loads(files['candidate.json']);blockers=readiness(candidate,files)
    if candidate.get('releaseBlockers')!=blockers or candidate.get('releaseReady')!=(not blockers):raise ValueError('Forged/stale readiness flags')
    lock=json.loads(files['compose.images.json'])
    if lock!=image_lock(candidate):raise ValueError('Image override does not match inventory')
    return candidate


def main():
    parser=argparse.ArgumentParser(description=__doc__);sub=parser.add_subparsers(dest='command',required=True)
    build=sub.add_parser('package');build.add_argument('--manifest',type=Path,required=True)
    build.add_argument('--root',type=Path,default=Path(__file__).resolve().parents[2])
    build.add_argument('--infrastructure',action='append',default=[],metavar='SERVICE=IMAGE')
    build.add_argument('--acceptance',type=Path);build.add_argument('--output',type=Path,required=True)
    check=sub.add_parser('verify');check.add_argument('archive',type=Path)
    for cmd in [build,check]:cmd.add_argument('--require-release',action='store_true')
    args=parser.parse_args()
    try:
        if args.command=='package':
            images=[ccm.inspect_image(args.root,name,value) for name,value in ccm.pairs(args.infrastructure).items()]
            result=package(args.root,json.loads(args.manifest.read_text(encoding='utf-8-sig')),images,
                json.loads(args.acceptance.read_text(encoding='utf-8-sig')) if args.acceptance else None,args.output)
        else:result=verify(args.archive)
        print(json.dumps({'releaseReady':result['releaseReady'],'releaseBlockers':result['releaseBlockers'],'source':result['git']},ensure_ascii=False))
        return 1 if args.require_release and not result['releaseReady'] else 0
    except (OSError,ValueError,KeyError,TypeError,zipfile.BadZipFile) as error:
        print(json.dumps({'releaseReady':False,'error':str(error)}),file=sys.stderr);return 2


if __name__=='__main__':raise SystemExit(main())
