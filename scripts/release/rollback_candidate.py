"""Guarded TEST fixture application rollback. Never downgrade schema, restore data, or delete volumes."""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
import urllib.parse
import uuid

import create_candidate_manifest as ccm
import release_candidate as rc

PROTECTED_TABLES=('billing.credit_ledger_entries','billing.credit_reservations','billing.settlement_inbox',
                  'notification.inbox_items','analysis.images','analysis.analysis_results',
                  'analysis.annotation_refs','analysis.report_snapshots')


def plan(current_path,target_path):
    current=rc.verify(current_path);target=rc.verify(target_path)
    for candidate in [current,target]:
        if candidate['git'].get('dirty') is not False:raise ValueError('Rollback requires clean source identities')
        for row in candidate['runtimeImages']:
            if row.get('status')!='INSPECTED' or not isinstance(row.get('imageId'),str) or not rc.ID.fullmatch(row['imageId']):
                raise ValueError('Rollback requires every immutable image to be built and inspected')
            if row['component'] in ccm.REQUIRED_IMAGES and (row.get('sourceRevision')!=candidate['git']['sha'] or row.get('sourceTree')!=candidate['git']['tree']):
                raise ValueError('Application source identity mismatch')
    for group in ('migrations','contracts','modelConfiguration','modelArtifacts'):
        signature=lambda c:[(r.get('name',r.get('path')),r.get('sha256'),r.get('order')) for r in c[group]]
        if not current[group] or signature(current)!=signature(target):
            raise ValueError('Rollback requires identical '+group+'; separate compatibility review required')
    if current['initializer']['sha256']!=target['initializer']['sha256']:
        raise ValueError('Initializer differs; compatibility review required')
    before={r['component']:r['imageId'] for r in current['runtimeImages']}
    after={r['component']:r['imageId'] for r in target['runtimeImages']}
    required=set(ccm.REQUIRED_IMAGES+rc.INFRASTRUCTURE)
    if set(before)!=required or set(after)!=required:raise ValueError('All13 runtime component identities required')
    if any(before[n]!=after[n] for n in rc.INFRASTRUCTURE):raise ValueError('Infrastructure changes are not application rollback')
    if all(before[n]==after[n] for n in ccm.REQUIRED_IMAGES):raise ValueError('No application image changes; not a rollback measurement')
    return {'mode':'TEST','currentSource':current['git'],'targetSource':target['git'],
            'currentImages':before,'applicationImages':{n:after[n] for n in ccm.REQUIRED_IMAGES},
            'changesDatabaseSchema':False,'changesInfrastructureImages':False,'releaseApprovalClaimed':False,
            'scope':'Exact migration/contract/model/config compatibility only. Draft fixture rehearsal is not release approval.'}


def authenticated_probe(args):
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'dev'))
    from test_real_batch import request
    token=os.environ.get('AURA_TEST_FIREBASE_TOKEN')
    if not token:raise ValueError('Explicit Firebase token required')
    path='/api/v1/analyses/'+str(uuid.UUID(args.analysis_id))
    if args.clinic_context_id:path+='?clinicContextId='+str(uuid.UUID(args.clinic_context_id))
    return request(args.url.rstrip('/'),token,path)


def execute(args,run=subprocess.run,clock=time.monotonic,probe=authenticated_probe):
    if args.output.exists():raise FileExistsError('Preserve previous rollback evidence')
    started=clock();report={'status':'FAIL','mode':'TEST','releaseApprovalClaimed':False,
                          'targetSeconds':300,'applicationMutationStarted':False,'currentImagesRestored':False}
    base=['docker','compose','-p',args.project,'--project-directory',str(args.project_directory),'-f',str(args.compose)]
    current_override=None
    def command(cmd,limit=None):
        remaining=300-(clock()-started)
        if remaining<=0 and limit is None:raise TimeoutError('Rollback exceeded300seconds')
        result=run(cmd,check=True,capture_output=True,text=True,timeout=limit or max(1,min(remaining,120)))
        return result.stdout
    def inspect(cid,limit=None):return json.loads(command(['docker','inspect',cid],limit))[0]
    def ownership(row):
        labels=row['Config']['Labels']
        if labels.get('aura.fixture')!=args.fixture_label or labels.get('com.docker.compose.project')!=args.project:
            raise ValueError('Container is not the confirmed owned TEST fixture')
        return labels.get('com.docker.compose.service')
    def deploy(override,limit=None):
        cmd=base+['-f',str(override),'up','-d','--no-build','--pull','never','--no-deps','--wait','--wait-timeout','120',*ccm.REQUIRED_IMAGES]
        return command(cmd,limit)
    try:
        if not re.fullmatch(r'aura-m1-s8-[a-z0-9][a-z0-9_-]{0,42}',args.project) or args.confirm_project!=args.project or not args.fixture_label:
            raise ValueError('Explicit owned Sprint8 fixture project confirmation required')
        report['plan']=plan(args.current,args.target)
        config=json.loads(command(base+['config','--format','json']))
        if set(config['services'])!=set(ccm.REQUIRED_IMAGES+rc.INFRASTRUCTURE):raise ValueError('Unsupported fixture component inventory')
        if config['services']['billing-api'].get('environment',{}).get('Billing__Environment')!='TEST':
            raise ValueError('Only TEST billing allowed')
        parsed=urllib.parse.urlsplit(args.url)
        if parsed.scheme not in ('http','https') or parsed.hostname not in ('127.0.0.1','localhost') or parsed.username or parsed.password or parsed.path not in ('','/') or parsed.query or parsed.fragment:
            raise ValueError('Only the owned loopback Gateway is allowed')
        ports=config['services']['api-gateway'].get('ports',[])
        if not any(str(p.get('published'))==str(parsed.port) and p.get('host_ip') in ('127.0.0.1','::1') for p in ports):raise ValueError('Probe port differs from fixture Gateway')
        uuid.UUID(args.analysis_id)
        if args.clinic_context_id:uuid.UUID(args.clinic_context_id)
        containers=command(base+['ps','-q']).split();seen=set();postgres=None
        for cid in containers:
            row=inspect(cid);name=ownership(row);seen.add(name)
            if row['Image']!=report['plan']['currentImages'].get(name) or not row['State']['Running']:
                raise ValueError('Running fixture differs from declared current images')
            if name=='postgres':postgres=cid
        if seen!=set(config['services']) or not postgres:raise ValueError('Fixture is incomplete')
        for image in set(report['plan']['applicationImages'].values()):
            row=json.loads(command(['docker','image','inspect',image]))[0]
            if row['Id']!=image:raise ValueError('Target immutable image is not available locally')
            labels=row.get('Config',{}).get('Labels') or {}
            if labels.get('org.opencontainers.image.revision')!=report['plan']['targetSource']['sha'] or labels.get('org.aura.source-tree')!=report['plan']['targetSource']['tree']:
                raise ValueError('Local target image was built from another source identity')
        environment=config['services']['postgres']['environment']
        user=environment['POSTGRES_USER'];database=environment['POSTGRES_DB']
        protected=','.join("'"+table+"',(SELECT md5(COALESCE(string_agg(row_to_json(t)::text,E'\\n' ORDER BY row_to_json(t)::text),'')) FROM "+table+' t)' for table in PROTECTED_TABLES)
        schema="(SELECT md5(COALESCE(string_agg(row_to_json(c)::text,E'\\n' ORDER BY table_schema,table_name,ordinal_position),'')) FROM information_schema.columns c WHERE table_schema IN ('analysis','billing','billing_poc','identity','profile','notification','reporting'))"
        sql="SELECT json_build_object('active',(SELECT count(*) FROM analysis.jobs WHERE status IN ('QUEUED','RUNNING','RETRY_READY')),'schema',"+schema+",'protected',json_build_object("+protected+'))'
        def state():return json.loads(command(['docker','exec',postgres,'psql','-X','-U',user,'-d',database,'-At','-v','ON_ERROR_STOP=1','-c',sql]))
        before=state()
        if before['active']!=0:raise ValueError('Quiesce admission and finish/reconcile jobs before rollback')
        if not before.get('protected') or not isinstance(before.get('schema'),str) or not re.fullmatch(r'[a-f0-9]{32}',before['schema']):raise ValueError('Protected data/schema fingerprint is missing')
        report['protectedBefore']=before['protected']
        report['schemaBefore']=before['schema']
        args.output.parent.mkdir(parents=True,exist_ok=True)
        with tempfile.TemporaryDirectory(prefix='aura-rollback-',dir=args.output.parent) as temporary:
            folder=Path(temporary).resolve();assert folder.is_relative_to(args.output.parent.resolve())
            current_override=folder/'current.json';target_override=folder/'target.json'
            current_override.write_bytes(rc.json_bytes({'services':{n:{'image':report['plan']['currentImages'][n]} for n in ccm.REQUIRED_IMAGES}}))
            target_override.write_bytes(rc.json_bytes({'services':{n:{'image':v} for n,v in report['plan']['applicationImages'].items()}}))
            try:
                report['applicationMutationStarted']=True
                command(base+['stop','--timeout','30',*ccm.REQUIRED_IMAGES])
                if state()!=before:raise ValueError('Protected data or quiescence changed while stopping applications')
                deploy(target_override)
                rows=[inspect(cid) for cid in command(base+['ps','-q']).split()]
                if {ownership(r) for r in rows}!=set(config['services']):raise ValueError('Target fixture incomplete')
                for row in rows:
                    name=ownership(row);expected=report['plan']['applicationImages'].get(name,report['plan']['currentImages'][name])
                    if row['Image']!=expected or not row['State']['Running'] or row['State'].get('Health',{}).get('Status','healthy')!='healthy':
                        raise ValueError('Target container identity/readiness mismatch')
                reply=probe(args)
                if reply.get('analysisId')!=args.analysis_id or reply.get('processingStatus')!='COMPLETED' or reply.get('result',{}).get('isMock') is not False:
                    raise ValueError('Authenticated real-result positive probe failed')
                after=state();report['protectedAfter']=after['protected'];report['schemaAfter']=after['schema'];report['protectedRowsUnchanged']=after==before
                if not report['protectedRowsUnchanged']:raise ValueError('Canonical protected rows changed')
                if clock()-started>=300:raise TimeoutError('Rollback missed300second target')
                report.update(status='PASS',authorizedProbe={'analysisId':reply['analysisId'],'isMock':False},
                              dataScope=list(PROTECTED_TABLES),privateAssetVolumesModified=False)
            except Exception:
                try:
                    deploy(current_override,limit=180)
                    restored=[inspect(cid,limit=30) for cid in command(base+['ps','-q'],limit=30).split()]
                    report['currentImagesRestored']=bool(restored) and {ownership(r) for r in restored}==set(config['services']) and all(r['Image']==report['plan']['currentImages'].get(ownership(r)) and r['State']['Running'] for r in restored)
                except Exception:report['restoreCurrentFailed']=True
                raise
    except Exception as error:
        report['errorType']=type(error).__name__
        # Do not export server responses, resolved environment, tokens or command stderr.
    finally:
        report['elapsedSeconds']=clock()-started
        args.output.parent.mkdir(parents=True,exist_ok=True)
        args.output.write_bytes(rc.json_bytes(report))
    return report


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--current',type=Path,required=True);parser.add_argument('--target',type=Path,required=True)
    parser.add_argument('--execute',action='store_true');parser.add_argument('--project');parser.add_argument('--confirm-project')
    parser.add_argument('--fixture-label');parser.add_argument('--compose',type=Path)
    parser.add_argument('--project-directory',type=Path,default=Path.cwd())
    parser.add_argument('--url');parser.add_argument('--analysis-id');parser.add_argument('--clinic-context-id')
    parser.add_argument('--output',type=Path)
    args=parser.parse_args()
    try:
        if not args.execute:print(json.dumps(plan(args.current,args.target),indent=2));return 0
        if not all([args.project,args.confirm_project,args.fixture_label,args.compose,args.url,args.analysis_id,args.output]):
            parser.error('Execution requires project confirmation, fixture, private Compose, Gateway URL, analysis ID and a fresh evidence output')
        result=execute(args);print(json.dumps({k:result.get(k) for k in ['status','elapsedSeconds','protectedRowsUnchanged','currentImagesRestored','errorType']}))
        return 0 if result['status']=='PASS' else 1
    except (OSError,ValueError,KeyError,TypeError) as error:
        print(json.dumps({'status':'FAIL','errorType':type(error).__name__}),file=sys.stderr);return 2


if __name__=='__main__':raise SystemExit(main())
