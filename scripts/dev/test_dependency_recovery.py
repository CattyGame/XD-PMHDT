"""SCRUM-401 live fault drill; only explicitly labelled disposable containers."""
import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import socket
import ssl
import subprocess
import time
import urllib.error
import urllib.parse
import uuid

from test_real_batch import request, save_evidence


def require_loopback_origin(url):
    origin=urllib.parse.urlsplit(url)
    if (origin.scheme not in ['http','https'] or origin.hostname not in ['localhost','127.0.0.1']
            or origin.path not in ['', '/'] or origin.username is not None or origin.query or origin.fragment):
        raise ValueError('Fault drill requires an explicit loopback fixture origin')


def require_inflight(summary):
    if summary.get('total',0)<1 or summary.get('active',0)<1:
        raise AssertionError('In-flight recovery requires unfinished work before each interruption')


def redis_command(state, ca, server_name, *parts):
    ports=state.get('NetworkSettings',{}).get('Ports',{}).get('6379/tcp')
    if not ports or len(ports)!=1 or ports[0]['HostIp'] not in ['127.0.0.1','::1']:
        raise ValueError('Redis must expose one loopback port on the owned fixture')
    endpoint=(ports[0]['HostIp'],int(ports[0]['HostPort']))
    password=next((x.partition('=')[2] for x in state.get('Config',{}).get('Env',[])
                   if x.startswith('REDISCLI_AUTH=')),None)
    context=ssl.create_default_context(cafile=ca) if ca else None
    with socket.create_connection(endpoint,timeout=15) as raw:
        # The certificate name never selects the destination of destructive commands.
        with (context.wrap_socket(raw,server_hostname=server_name) if context else raw) as connection:
            with connection.makefile('rb') as stream:
                def exchange(values):
                    encoded=[str(value).encode('utf-8') for value in values]
                    frame=b'*'+str(len(encoded)).encode()+b'\r\n'
                    for value in encoded:
                        frame+=b'$'+str(len(value)).encode()+b'\r\n'+value+b'\r\n'
                    connection.sendall(frame)
                    reply=stream.readline(4097)
                    if len(reply)>4096 or not reply.endswith(b'\r\n') or reply[:1] not in [b'+',b':']:
                        raise RuntimeError('Redis command failed or returned an unexpected response')
                    return reply[:-2].decode('utf-8')
                if password and exchange(['AUTH',password])!='+OK':
                    raise RuntimeError('Redis fixture authentication failed')
                return exchange(parts)


def require_fixture(container, expected_label, inspect):
    obj=json.loads(inspect(['docker','inspect',container]))[0]
    if not expected_label or obj['Config'].get('Labels',{}).get('aura.acceptance')!=expected_label:
        raise ValueError('Refusing to interrupt a container outside the explicit acceptance fixture')
    return obj['Id']


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url',required=True)
    parser.add_argument('--batch-id',type=uuid.UUID,required=True)
    parser.add_argument('--fixture-label',required=True)
    parser.add_argument('--require-active',action='store_true',help='Reject idle or already-terminal batches before each interruption')
    parser.add_argument('--redis-tls-ca',help='Trusted public CA file on the host; enables certificate and hostname verification')
    parser.add_argument('--redis-tls-host',default='redis',help='Expected certificate name only; destination is the validated container loopback port')
    for service in ['postgres','redis','rabbitmq']:parser.add_argument('--'+service,required=True)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args();require_loopback_origin(args.url)
    token=os.environ['AURA_TEST_FIREBASE_TOKEN']
    def docker(command):return subprocess.check_output(command,text=True,stderr=subprocess.PIPE)
    services={name:require_fixture(getattr(args,name),args.fixture_label,docker) for name in ['redis','rabbitmq','postgres']}
    if len(set(services.values()))!=3:raise ValueError('Expected three independent dependencies')
    path='/api/v1/batches/'+str(args.batch_id)
    def read():return request(args.url.rstrip('/'),token,path)
    def recovered():
        deadline=time.monotonic()+120
        while True:
            try:
                value=read()
                if value['summary']['total']<1:raise ValueError('Empty batch is not a recovery test')
                return value['summary']
            except (urllib.error.URLError,TimeoutError):
                if time.monotonic()>=deadline:raise
                time.sleep(2)
    evidence={'status':'RUNNING','startedAt':datetime.now(timezone.utc).isoformat(),
              'fixtureLabel':args.fixture_label,'batchId':str(args.batch_id),'checks':[],
              'scope':'Real dependency interruptions and batch reads; settlement/replay and FCM require their separate gates'}
    try:
        evidence['before']=recovered()
        for service,cid in services.items():
            entry={'dependency':service,'before':recovered()};started=time.monotonic()
            if args.require_active:require_inflight(entry['before'])
            try:
                docker(['docker','stop','-t','15',cid])
                try:
                    summary=read()['summary'];entry['duringStatus']=200
                    if service=='postgres':raise AssertionError('Database outage must fail closed')
                    if summary['total']!=evidence['before']['total']:raise AssertionError('Batch inventory changed')
                except urllib.error.HTTPError as error:
                    entry['duringStatus']=error.code
                    if service!='postgres' or error.code!=503:raise
            finally:
                docker(['docker','start',cid])
                entry['after']=recovered()
                entry['recoverySeconds']=time.monotonic()-started
                evidence['checks'].append(entry)
                save_evidence(args.output,evidence)
        redis_state=json.loads(docker(['docker','inspect',services['redis']]))[0]
        if redis_command(redis_state,args.redis_tls_ca,args.redis_tls_host,'FLUSHDB')!='+OK':
            raise AssertionError('Owned Redis flush was not acknowledged')
        evidence['afterCacheDeletion']=recovered()
        # Match the deployed namespace rather than accepting a healthy-but-empty cache.
        count_script="local c='0';local n=0;repeat local r=redis.call('SCAN',c,'MATCH',ARGV[1],'COUNT',100);c=r[1];n=n+#r[2] until c=='0';return n"
        count=redis_command(redis_state,args.redis_tls_ca,args.redis_tls_host,
                            'EVAL',count_script,'0','*'+str(args.batch_id)+'*')
        evidence['rebuiltCacheKeyCount']=int(count.removeprefix(':'))
        if evidence['rebuiltCacheKeyCount']<1:raise AssertionError('PostgreSQL read did not rebuild the deleted batch cache')
        evidence['status']='PASS'
    except Exception as error:
        evidence.update(status='FAIL',errorType=type(error).__name__)
        raise
    finally:
        evidence['completedAt']=datetime.now(timezone.utc).isoformat()
        save_evidence(args.output,evidence)


if __name__=='__main__':main()
