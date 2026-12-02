"""SCRUM-427: explicit TEST installation into new owned volumes; never certify a clean VM automatically."""
import argparse
import base64
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid
import zipfile

import create_candidate_manifest as ccm
import release_candidate as rc

ROLES=('identity','profile','analysis','billing','notification','analysis_publisher')


class InstallError(ValueError):
    """Only fixed public diagnostic messages; never include runtime values."""
    pass


def validate_ai_readiness(ready):
    if (not isinstance(ready,dict) or ready.get('status')!='ready' or ready.get('api_version')!='1.4.0'
            or ready.get('engine')!='frangi' or ready.get('jwt_verification_ready') is not True):
        raise InstallError('AI readiness/version mismatch')
    return ready['api_version']


def loopback_endpoint(config,address):
    parsed=urllib.parse.urlsplit('//'+address)
    if (parsed.hostname not in ('127.0.0.1','::1') or not parsed.port or parsed.username or parsed.password
            or parsed.path or parsed.query or parsed.fragment or any(c.isspace() for c in address)):
        raise InstallError('Unexpected non-loopback endpoint')
    urls=config['services']['api-gateway'].get('environment',{}).get('ASPNETCORE_URLS','')
    return ('https' if urls.startswith('https://') else 'http')+'://'+address


def preflight(args,run=subprocess.run):
    if args.output.exists():raise FileExistsError('Preserve previous installation evidence')
    if not re.fullmatch(r'aura-m1-s8-install-[a-z0-9][a-z0-9_-]{0,38}',args.project) or args.confirm_project!=args.project:
        raise InstallError('Confirm a new owned installation project')
    candidate=rc.verify(args.candidate)
    if not candidate['releaseReady'] and not args.draft_rehearsal:raise InstallError('Draft requires explicit rehearsal mode')
    if candidate['git'].get('dirty') is not False:raise InstallError('Clean source identity required')
    config=json.loads(args.compose.read_text(encoding='utf-8-sig'))
    secrets=json.loads(args.secrets.read_text(encoding='utf-8-sig'))
    for key in ['RABBITMQ_PASSWORD',*(n.upper()+'_DB_PASSWORD' for n in ROLES)]:
        if not isinstance(secrets.get(key),str) or not secrets[key].strip() or re.search(r'replace_with|change_me',secrets[key],re.I):raise InstallError('Runtime credentials missing/placeholder')
    if not os.environ.get('AURA_TEST_FIREBASE_TOKEN'):raise InstallError('Real Firebase session required')
    names=set(ccm.REQUIRED_IMAGES+rc.INFRASTRUCTURE)
    if set(config.get('services',{}))!=names or config.get('name')!=args.project:raise InstallError('Unsupported component/project inventory')
    if config.get('secrets') or config.get('configs') or config.get('include'):raise InstallError('Use explicit private read-only binds')
    for group in ['volumes','networks']:
        if not config.get(group):raise InstallError('Explicit owned resources required')
        for entry in config[group].values():
            if entry.get('external') or entry.get('driver_opts') or entry.get('driver','local' if group=='volumes' else 'bridge') not in ('local','bridge') or not entry.get('name','').startswith(args.project+'_'):raise InstallError('Shared/external resource denied')
    if config['services']['billing-api'].get('environment',{}).get('Billing__Environment')!='TEST':raise InstallError('TEST billing required')
    ai=config['services']['ai-core'].get('environment',{})
    if ai.get('AURA_ALLOW_MOCK')!='false' or ai.get('AURA_AI_ENGINE')!='frangi':raise InstallError('Mock fallback denied')
    if (ai.get('AURA_INTEGRATED_RESEARCH_ENABLED')!='true' or ai.get('AURA_INTEGRATED_DR_MODEL')!='aptos_a'
            or any(key.startswith('AURA_DR_CNN_') for key in ai)):
        raise InstallError('Current integrated APTOS A profile required')
    pg=config['services']['postgres'].get('environment',{})
    if pg.get('POSTGRES_DB')!='aura_dev' or pg.get('POSTGRES_USER')!='aura_dev':raise InstallError('Unsupported bootstrap database')
    for name in ['identity-api','profile-api','analysis-api','analysis-worker','billing-api','notification-api']:
        e=config['services'][name].get('environment',{})
        if not e.get('ServiceAuth__ClientSecret') or 'replace_with' in e['ServiceAuth__ClientSecret']:raise InstallError('Service credential missing')
        if name=='notification-api':
            if e.get('NotificationDatabase__Host')!='postgres' or e.get('NotificationDatabase__Database')!='aura_dev':raise InstallError('External runtime database denied')
        else:
            for key,dsn in e.items():
                if key not in ('ConnectionStrings__Postgres','ConnectionStrings__OutboxPublisher'):continue
                fields={k.lower():v for k,v in re.findall(r'(?:^|;)\s*(Host|Database)\s*=\s*"?([^;"\s]+)',dsn,re.I)}
                if fields!={'host':'postgres','database':'aura_dev'}:raise InstallError('External runtime database denied')
            if not e.get('ConnectionStrings__Postgres'):raise InstallError('Runtime database credential missing')
    blob=urllib.parse.urlsplit(config['services']['analysis-api'].get('environment',{}).get('Storage__PublicBlobEndpoint',''))
    ports=config['services']['azurite'].get('ports',[])
    scheme=urllib.parse.urlsplit(loopback_endpoint(config,'127.0.0.1:10000')).scheme
    if blob.scheme!=scheme or blob.hostname!='127.0.0.1' or blob.port!=10000 or blob.path.rstrip('/')!='/devstoreaccount1' or blob.query or blob.fragment or blob.username or not any(str(p.get('target'))=='10000' and str(p.get('published'))=='10000' for p in ports):raise InstallError('Azurite requires public loopback port10000 and the pinned Gateway scheme')
    if not candidate['modelArtifacts'] or not candidate['modelConfiguration']:raise InstallError('Required model inventory missing')
    binds=[]
    for name,svc in config['services'].items():
        if svc.get('labels',{}).get('aura.fixture')!=args.project:raise InstallError('Fixture ownership label required')
        if any(svc.get(k) for k in ['privileged','devices','cap_add','container_name','network_mode','pid','ipc','volumes_from','secrets','configs']):raise InstallError('Host/shared capability denied')
        for port in svc.get('ports',[]):
            if port.get('host_ip') not in ('127.0.0.1','::1'):raise InstallError('Only loopback ports allowed')
        for mount in svc.get('volumes',[]):
            if mount['type']=='volume':
                if mount['source'] not in config['volumes']:raise InstallError('Undeclared data volume')
            elif mount['type']=='bind':
                p=Path(mount['source'])
                if not mount.get('read_only') or not p.exists() or 'docker.sock' in str(p):raise InstallError('Missing/unsafe private bind')
                binds.append(p)
            else:raise InstallError('Unsupported mount type')
        svc.pop('build',None)
    for row in candidate['modelArtifacts']:
        basename=Path(row['path']).name
        choices=[p if p.is_file() else p/basename for p in binds]
        if not any(p.is_file() and ccm.file_record(p,args.project_directory)['sha256']==row['sha256'] for p in choices):raise InstallError('Required mounted model bytes missing or changed')
    images={r['component']:r for r in candidate['runtimeImages']}
    if set(images)!=names:raise InstallError('All immutable runtime images required')
    for name,row in images.items():
        if row.get('status')!='INSPECTED' or not rc.ID.fullmatch(row.get('imageId','')):raise InstallError('Missing immutable image')
        inspected=json.loads(run(['docker','image','inspect',row['imageId']],check=True,capture_output=True,text=True,encoding="utf-8").stdout)[0]
        if inspected['Id']!=row['imageId']:raise InstallError('Image ID mismatch')
        labels=inspected.get('Config',{}).get('Labels') or {}
        if name in ccm.REQUIRED_IMAGES and (labels.get('org.opencontainers.image.revision')!=candidate['git']['sha'] or labels.get('org.aura.source-tree')!=candidate['git']['tree']):raise InstallError('Image source mismatch')
        config['services'][name]['image']=row['imageId']
    if run(['docker','ps','-aq','--filter','label=com.docker.compose.project='+args.project],check=True,capture_output=True,text=True,encoding="utf-8").stdout.strip():raise InstallError('Installation project already exists')
    for volume in config['volumes'].values():
        if run(['docker','volume','inspect',volume['name']],capture_output=True,text=True,encoding="utf-8").returncode==0:raise InstallError('Existing volume must not be adopted')
    return ({'status':'PASS','scope':'Existing-host empty-volume preflight; cache available',
        'freshMachineVerified':False,'secondOperatorVerified':False,'downloadTimingStatus':'NOT_OBSERVED',
        'downloadSeconds':None,'cachedImages':len(images),'releaseReady':candidate['releaseReady'],
        'releaseBlockers':candidate['releaseBlockers'],'candidateSource':candidate['git']},config,candidate)


def execute(args):
    if args.output.exists():raise FileExistsError('Preserve previous evidence')
    started=time.monotonic();report={'status':'FAIL','stage':'preflight','freshMachineVerified':False,'secondOperatorVerified':False}
    def command(cmd,**kw):
        remaining=900-(time.monotonic()-started)
        if remaining<=0:raise TimeoutError('Setup exceeded900seconds')
        return subprocess.run(cmd,check=True,capture_output=True,text=True,encoding="utf-8",timeout=min(180,remaining),**kw).stdout.strip()
    try:
        pre,config,candidate=preflight(args);report.update(pre);report['status']='FAIL'
        report['candidateSha256']=ccm.file_record(args.candidate,args.project_directory)['sha256']
        # Read auxiliary setup code from the pinned commit, never an uncommitted working file.
        pinned={p:command(['git','-C',str(args.project_directory),'show',candidate['git']['sha']+':'+p]) for p in ['infra/rabbitmq/m1.topology.json','scripts/storage/initialize_local_storage.py']}
        raw=args.sample_image.read_bytes()
        if hashlib.sha256(raw).hexdigest()!=args.sample_sha256:raise InstallError('Sample image checksum mismatch')
        secret=json.loads(args.secrets.read_text(encoding='utf-8-sig'))
        effective=args.compose.parent/(args.project+'.effective.json')
        with effective.open('x',encoding='utf-8') as f:json.dump(config,f)
        report['privateConfigurationSha256']=ccm.file_record(effective,args.project_directory)['sha256']
        base=['docker','compose','-p',args.project,'--project-directory',str(args.project_directory),'-f',str(effective)]
        def dc(*a):return command(base+list(a))
        def container(name):
            cid=dc('ps','-q',name);row=json.loads(command(['docker','inspect',cid]))[0]
            if row['Config']['Labels'].get('aura.fixture')!=args.project or row['Config']['Labels'].get('com.docker.compose.project')!=args.project:raise InstallError('Fixture ownership mismatch')
            return cid
        def endpoint(name,port):
            return loopback_endpoint(config,dc('port',name,str(port)))
        def sql(query):
            return command(['docker','exec','-i',container('postgres'),'psql','-X','-At','-U','aura_dev','-d','aura_dev','-v','ON_ERROR_STOP=1'],input=query)
        report['stage']='infrastructure'
        dc('up','-d','--no-build','--pull','never','--wait','--wait-timeout','120',*rc.INFRASTRUCTURE)
        if sql("SELECT count(*) FROM information_schema.tables WHERE table_schema='analysis'")!='0':raise InstallError('Database is not fresh')
        sql('CREATE ROLE aura_analysis_publisher LOGIN;')
        report['stage']='migrations'
        with zipfile.ZipFile(args.candidate) as z:
            for row in candidate['migrations']:
                data=z.read(row['bundlePath'])
                if hashlib.sha256(data).hexdigest()!=row['sha256']:raise InstallError('Migration changed after preflight')
                sql(data.decode('utf-8-sig'))
        for role in ROLES:
            password=secret[role.upper()+'_DB_PASSWORD'].replace("'","''")
            sql("ALTER ROLE aura_"+role+"_app LOGIN PASSWORD '"+password+"';" if role!='analysis_publisher' else "ALTER ROLE aura_analysis_publisher LOGIN PASSWORD '"+password+"';")
        report['migrationsApplied']=len(candidate['migrations']);report['stage']='broker-and-storage'
        topology=json.loads(pinned['infra/rabbitmq/m1.topology.json'])
        rabbit=config['services']['rabbitmq']['environment']
        auth='Basic '+base64.b64encode((rabbit['RABBITMQ_DEFAULT_USER']+':'+rabbit['RABBITMQ_DEFAULT_PASS']).encode()).decode()
        class NoRedirect(urllib.request.HTTPRedirectHandler):
            def redirect_request(self,*a):return None
        opener=urllib.request.build_opener(NoRedirect())
        rb=endpoint('rabbitmq',15672)
        for user in sorted({p['user'] for p in topology['permissions']}):
            req=urllib.request.Request(rb+'/api/users/'+urllib.parse.quote(user,safe=''),data=json.dumps({'password':secret['RABBITMQ_PASSWORD'],'tags':''}).encode(),method='PUT',headers={'Authorization':auth,'Content-Type':'application/json'})
            with opener.open(req,timeout=30) as r:r.read()
        req=urllib.request.Request(rb+'/api/definitions',data=json.dumps(topology).encode(),method='POST',headers={'Authorization':auth,'Content-Type':'application/json'})
        with opener.open(req,timeout=30) as r:r.read()
        storage_env={**os.environ,'AURA_STORAGE_TEST_ENDPOINT':endpoint('azurite',10000)}
        command([sys.executable,'-c',pinned['scripts/storage/initialize_local_storage.py']],env=storage_env)
        report['privateStorageAclVerified']=True;report['stage']='applications'
        dc('up','-d','--no-build','--pull','never','--wait','--wait-timeout','180',*ccm.REQUIRED_IMAGES)
        with opener.open(endpoint('ai-core',8000)+'/ready',timeout=180) as r:ready=json.load(r)
        report['aiReadiness']=validate_ai_readiness(ready);report['stage']='native-sample'
        sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'dev'))
        from test_real_batch import request
        token=os.environ['AURA_TEST_FIREBASE_TOKEN'];gateway=endpoint('api-gateway',8080)
        def api(path,method='GET',body=None,key=None):return request(gateway,token,path,method,None if body is None else json.dumps(body).encode(),key=key)
        identity=api('/api/v1/identity/bootstrap','POST');profile=api('/api/v1/profiles/me')
        if identity.get('profileProvisioningStatus')!='READY':raise InstallError('Firebase/profile bootstrap unavailable')
        account=str(uuid.UUID(identity['accountId']));tenant=str(uuid.UUID(profile['personalTenantId']));patient=str(uuid.UUID(profile['patientId']));wallet=str(uuid.uuid4())
        sql(f"""BEGIN; INSERT INTO billing.credit_wallets(id,owner_type,owner_id,environment,balance) VALUES('{wallet}','ACCOUNT','{account}','TEST',2);
INSERT INTO billing.credit_ledger_entries(wallet_id,tenant_id,entry_type,amount,balance_after,idempotency_key,request_fingerprint,metadata)
VALUES('{wallet}','{tenant}','CREDIT',2,2,'{uuid.uuid4()}','scrum427-software-fixture','{{"purpose":"SOFTWARE_TEST_NOT_PAYMENT"}}'); COMMIT;""")
        report['testCreditGrant']=2;item=str(uuid.uuid4());key=str(uuid.uuid4())
        batch=api('/api/v1/analysis-upload-batches','POST',{'items':[{'itemId':item,'patientId':patient,'fileName':args.sample_image.name,'sha256':args.sample_sha256,'modality':'FUNDUS','eyeSide':'unknown'}]},key)['batchId']
        boundary='aura-'+uuid.uuid4().hex
        body=(f'--{boundary}\r\nContent-Disposition: form-data; name="image"; filename="{args.sample_image.name}"\r\nContent-Type: image/jpeg\r\n\r\n'.encode()+raw+f'\r\n--{boundary}--\r\n'.encode())
        request(gateway,token,f'/api/v1/analysis-upload-batches/{batch}/items/{item}','PUT',body,'multipart/form-data; boundary='+boundary,key=item)
        final=api(f'/api/v1/analysis-upload-batches/{batch}/finalize','POST',{},str(uuid.uuid4()));aid=str(uuid.UUID(final['items'][0]['analysisId']))
        while True:
            detail=api('/api/v1/analyses/'+aid);state=detail['processingStatus']
            if state in ['COMPLETED','LOW_QUALITY','FAILED','REJECTED','DUPLICATE']:break
            if time.monotonic()-started>=900:raise TimeoutError('Sample never reached terminal state')
            time.sleep(2)
        if state!='COMPLETED' or detail['result'].get('isMock') is not False:raise InstallError('Real positive sample failed')
        avr=detail['result']['research']['avr']
        if not avr['measurement_available'] and (avr.get('avr') is not None or not avr.get('unavailable_reason')):raise InstallError('Unavailable AVR provenance invalid')
        pdf=api('/api/v1/analyses/'+aid+'/reports','POST',{'format':'pdf'})
        link=urllib.parse.urlsplit(pdf['downloadUrl']);origin=urllib.parse.urlsplit(gateway)
        if link.netloc and (link.scheme,link.netloc)!=(origin.scheme,origin.netloc):raise InstallError('Protected download origin mismatch')
        path=link.path+('?' +link.query if link.query else '')
        req=urllib.request.Request(gateway+path,headers={'Authorization':'Bearer '+token})
        with opener.open(req,timeout=120) as r:pdf_bytes=r.read()
        if not pdf_bytes.startswith(b'%PDF-'):raise InstallError('Protected PDF unavailable')
        try:request(gateway,'','/api/v1/analyses/'+aid)
        except urllib.error.HTTPError as error:
            if error.code!=401:raise InstallError('Expected unauthenticated401')
        else:raise InstallError('Unauthenticated result exposed')
        actual={}
        for cid in dc('ps','-q').split():
            row=json.loads(command(['docker','inspect',cid]))[0];labels=row['Config']['Labels'];name=labels['com.docker.compose.service']
            if labels.get('aura.fixture')!=args.project or row['State'].get('Health',{}).get('Status','healthy')!='healthy':raise InstallError('Final ownership/readiness mismatch')
            actual[name]=row['Image']
        if actual!={r['component']:r['imageId'] for r in candidate['runtimeImages']}:raise InstallError('Final image inventory differs')
        if time.monotonic()-started>=900:raise TimeoutError('Setup target exceeded')
        report.update(status='PASS',stage='complete',sample={'analysisId':aid,'processingStatus':state,'isMock':False,'avrAvailable':avr['measurement_available'],'pdfSha256':hashlib.sha256(pdf_bytes).hexdigest(),'unauthenticatedStatus':401},actualImages=actual)
    except Exception as error:
        report.update(status='FAIL',errorType=type(error).__name__)
        if isinstance(error,InstallError):report['reason']=str(error)
    finally:
        report['setupSeconds']=time.monotonic()-started;report['targetSeconds']=900
        report['acceptanceScope']='Installation rehearsal only; clean machine, another operator, release and clinical gates are not certified'
        args.output.parent.mkdir(parents=True,exist_ok=True)
        with args.output.open('xb') as f:f.write(rc.json_bytes(report))
    return report


def main():
    p=argparse.ArgumentParser(description=__doc__)
    for n in ['candidate','compose','secrets','output']:p.add_argument('--'+n,type=Path,required=True)
    p.add_argument('--project',required=True);p.add_argument('--confirm-project',required=True)
    p.add_argument('--project-directory',type=Path,default=Path.cwd());p.add_argument('--draft-rehearsal',action='store_true')
    p.add_argument('--execute',action='store_true');p.add_argument('--sample-image',type=Path);p.add_argument('--sample-sha256')
    args=p.parse_args()
    try:
        if args.execute:
            if not args.sample_image or not re.fullmatch(r'[a-f0-9]{64}',args.sample_sha256 or ''):p.error('Execute requires native sample and SHA256')
            result=execute(args)
        else:
            result=preflight(args)[0];args.output.parent.mkdir(parents=True,exist_ok=True)
            with args.output.open('xb') as f:f.write(rc.json_bytes(result))
        print(json.dumps({k:result.get(k) for k in ['status','stage','setupSeconds','freshMachineVerified','releaseReady','errorType']}))
        return 0 if result['status']=='PASS' else 1
    except Exception as error:
        result={'status':'FAIL','errorType':type(error).__name__}
        if isinstance(error,InstallError):result['reason']=str(error)
        print(json.dumps(result));return 2


if __name__=='__main__':raise SystemExit(main())
