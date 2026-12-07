"""SCRUM-428: explicit owned TEST smoke; no release or clinical approval."""
import argparse
import hashlib
import json
import math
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

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'release'))
import create_candidate_manifest as ccm
import release_candidate as rc
from install_candidate import loopback_endpoint
from test_real_batch import request


class SmokeError(ValueError):
    """Fixed public diagnostics only; no runtime response or credential interpolation."""



def validate_runtime(candidate, config, rows, project):
    names = set(ccm.REQUIRED_IMAGES + rc.INFRASTRUCTURE)
    if config.get('name') != project or set(config.get('services', {})) != names:
        raise SmokeError('Fixture inventory mismatch')
    if config['services']['billing-api'].get('environment', {}).get('Billing__Environment') != 'TEST':
        raise SmokeError('Only TEST billing allowed')
    ai = config['services']['ai-core'].get('environment', {})
    if ai.get('AURA_ALLOW_MOCK') != 'false' or ai.get('AURA_AI_ENGINE') != 'frangi':
        raise SmokeError('Implicit/mock engine denied')
    expected = {r['component']: r['imageId'] for r in candidate['runtimeImages']}
    if set(expected) != names or len(rows) != len(names):
        raise SmokeError('Complete image inventory required')
    actual = {}
    for row in rows:
        labels = row['Config']['Labels']; name = labels.get('com.docker.compose.service')
        if name in actual or labels.get('aura.fixture') != project or labels.get('com.docker.compose.project') != project:
            raise SmokeError('Container ownership mismatch')
        if row['Image'] != expected.get(name) or not row['State']['Running'] or row['State'].get('Health', {}).get('Status', 'healthy') != 'healthy':
            raise SmokeError('Runtime identity/readiness mismatch')
        if name in ccm.REQUIRED_IMAGES and (labels.get('org.opencontainers.image.revision') != candidate['git']['sha'] or labels.get('org.aura.source-tree') != candidate['git']['tree']):
            raise SmokeError('Application source mismatch')
        actual[name] = row['Image']
    if set(actual) != names:
        raise SmokeError('Missing component')
    return actual


def validate_result(detail):
    uuid.UUID(detail['analysisId'])
    result = detail.get('result') or {}
    if detail.get('processingStatus') != 'COMPLETED' or result.get('isMock') is not False:
        raise SmokeError('Real completed result required')
    if not all(isinstance(result.get(k), str) and result[k].strip() for k in ['modelVersion', 'configVersion', 'thresholdVersion']):
        raise SmokeError('Missing result provenance')
    if result.get('riskAvailable') is not False or any(result.get(k) is not None for k in ['riskLevel', 'riskScore', 'confidenceScore']):
        raise SmokeError('Research profile must preserve unavailable risk')
    avr = result['research']['avr']; available = avr.get('measurement_available'); value = avr.get('avr')
    if available is True:
        if type(value) not in (int, float) or not math.isfinite(value) or value <= 0:
            raise SmokeError('Invalid available AVR')
    elif available is not False or value is not None or not avr.get('unavailable_reason'):
        raise SmokeError('Unavailable AVR must keep null and reason')
    return {'analysisId': detail['analysisId'], 'isMock': False, 'avrAvailable': available,
            **{k: result[k] for k in ['modelVersion', 'configVersion', 'thresholdVersion']}}


def download_url(origin, link):
    url = urllib.parse.urljoin(origin, link)
    parsed = urllib.parse.urlsplit(url); base = urllib.parse.urlsplit(origin)
    if (parsed.scheme, parsed.netloc) != (base.scheme, base.netloc) or parsed.username or parsed.password or parsed.fragment:
        raise SmokeError('Download origin mismatch')
    return url


def validate_model_binding(research, expected):
    # AVR result identifies its verified runtime descriptor; weights are pinned inside that descriptor.
    if research['avr']['model_sha256'] != expected['avr-descriptor'] or research['dr']['checkpoint_sha256'] != expected['dr-resnet34']:
        raise SmokeError('Result artifact identity mismatch')
    dr=research['dr']
    if (dr.get('gradcam_geometry')!='FUNDUS_FOV_PAD_384_V1'
            or not isinstance(dr.get('model_version'),str) or not dr['model_version'].startswith('resnet34-aptos-')):
        raise SmokeError('Current APTOS A geometry/provenance required')
    if 'systemic-v1' in expected:
        systemic = research.get('systemic', {})
        if (systemic.get('status') != 'AVAILABLE' or systemic.get('model_sha256') != expected['systemic-v1']
                or systemic.get('model_version') != 'aura-systemic-findings-linear-v1'
                or systemic.get('clinical_risk_available') is not False or systemic.get('clinical_risk_level') is not None):
            raise SmokeError('Selected systemic V1 evidence required')
    return True


def recover_worker(action, restart):
    try:
        return action()
    finally:
        restart()


def validate_rejection(receipt):
    error = receipt.get('error') or {}
    if receipt.get('uploadStatus') != 'REJECTED' or receipt.get('analysisId') is not None or not error.get('code'):
        raise SmokeError('Invalid image must be rejected before processing')
    return {'uploadStatus': 'REJECTED', 'errorCode': error['code']}


def expect_unauthenticated(url, opener):
    try:
        response = opener.open(urllib.request.Request(url), timeout=30)
        if response is not None: response.close()
    except urllib.error.HTTPError as error:
        if error.code == 401: return 401
        raise SmokeError('Unexpected anonymous response') from None
    raise SmokeError('Anonymous content exposed')


def probe_web_deep_link(config,address,opener):
    with opener.open(loopback_endpoint(config,address)+'/login',timeout=30) as response:
        if response.status!=200 or b'<html' not in response.read().lower():
            raise SmokeError('Web deep-link failed')
    return 200


def execute(args):
    if args.output.exists():
        raise FileExistsError('Preserve previous evidence')
    started = time.monotonic()
    report = {'status': 'FAIL', 'stage': 'preflight', 'mode': 'TEST', 'releaseApprovalClaimed': False,
              'freshMachineVerified': False, 'clinicalValidationClaimed': False, 'workerRestarted': False,
              'driverSha256': hashlib.sha256(Path(__file__).read_bytes()).hexdigest()}
    base = ['docker', 'compose', '-p', args.project, '--project-directory', str(args.project_directory), '-f', str(args.compose)]
    def command(cmd, **kwargs):
        remaining = 600 - (time.monotonic() - started)
        if remaining <= 0:
            raise TimeoutError('Smoke exceeded bounded execution time')
        return subprocess.run(cmd, check=True, capture_output=True, text=True, encoding='utf-8', timeout=min(120, remaining), **kwargs).stdout.strip()
    def dc(*a): return command(base + list(a))
    try:
        if not re.fullmatch(r'aura-m1-s8-install-[a-z0-9][a-z0-9_-]{0,38}', args.project) or args.confirm_project != args.project:
            raise SmokeError('Explicit owned installed fixture confirmation required')
        token = os.environ.get('AURA_TEST_FIREBASE_TOKEN')
        if not token: raise SmokeError('Real Firebase session required')
        candidate = rc.verify(args.candidate)
        if not candidate['releaseReady'] and not args.draft_rehearsal: raise SmokeError('Draft needs rehearsal flag')
        installed = json.loads(args.install_report.read_text(encoding='utf-8'))
        config = json.loads(args.compose.read_text(encoding='utf-8-sig'))
        if installed.get('status') != 'PASS' or installed.get('candidateSha256') != ccm.file_record(args.candidate, args.project_directory)['sha256'] or installed.get('privateConfigurationSha256') != hashlib.sha256(args.compose.read_bytes()).hexdigest():
            raise SmokeError('Installed candidate/config identity mismatch')
        raw = args.sample_image.read_bytes()
        if not 0 < len(raw) <= 10 * 1024 * 1024 or not re.fullmatch(r'[a-f0-9]{64}', args.sample_sha256) or hashlib.sha256(raw).hexdigest() != args.sample_sha256:
            raise SmokeError('Native sample identity mismatch')
        ids = dc('ps', '-aq').split()
        if not ids: raise SmokeError('Fixture not running')
        rows = json.loads(command(['docker', 'inspect', *ids]))
        report['actualImages'] = validate_runtime(candidate, config, rows, args.project)
        by_name = {r['Config']['Labels']['com.docker.compose.service']: r['Id'] for r in rows}
        binds = [Path(m['source']) for s in config['services'].values() for m in s.get('volumes', []) if m.get('type') == 'bind' and m.get('read_only')]
        for model in candidate['modelArtifacts']:
            paths = [p if p.is_file() else p / Path(model['path']).name for p in binds]
            if not any(p.is_file() and ccm.file_record(p, args.project_directory)['sha256'] == model['sha256'] for p in paths):
                raise SmokeError('Mounted model bytes changed')
        def sql(query):
            return command(['docker', 'exec', '-i', by_name['postgres'], 'psql', '-X', '-At', '-U', 'aura_dev', '-d', 'aura_dev', '-v', 'ON_ERROR_STOP=1'], input=query)
        if sql("SELECT (SELECT count(*) FROM analysis.jobs WHERE status IN ('QUEUED','RUNNING','RETRY_READY')) + (SELECT count(*) FROM notification.device_registrations)") != '0':
            raise SmokeError('Fixture must be quiescent without external push devices')
        if sql(f"SELECT count(*) FROM analysis.images WHERE sha256='{args.sample_sha256}'") != '0':
            raise SmokeError('Recovery requires a distinct native sample')
        origin = loopback_endpoint(config,dc('port', 'api-gateway', '8080'))
        parsed = urllib.parse.urlsplit(origin)
        if parsed.hostname != '127.0.0.1' or parsed.username or parsed.path or parsed.query or parsed.fragment:
            raise SmokeError('Only fixture loopback Gateway allowed')
        def api(path, method='GET', body=None, key=None, mime='application/json'):
            return request(origin, token, path, method, body if isinstance(body, bytes) else None if body is None else json.dumps(body).encode(), mime, key)
        def expect_denied(path):
            return expect_unauthenticated(origin + path, opener)
        class NoRedirect(urllib.request.HTTPRedirectHandler):
            def redirect_request(self, *a): return None
        opener = urllib.request.build_opener(NoRedirect())
        def pdf(aid):
            exported = api('/api/v1/analyses/' + aid + '/reports', 'POST', {'format': 'pdf'})
            url = download_url(origin, exported['downloadUrl'])
            with opener.open(urllib.request.Request(url, headers={'Authorization': 'Bearer ' + token}), timeout=60) as response: data = response.read()
            if not data.startswith(b'%PDF-'): raise SmokeError('Protected PDF unavailable')
            expect_denied(url[len(origin):])
            return hashlib.sha256(data).hexdigest()
        def real_result(aid):
            detail = api('/api/v1/analyses/' + aid); summary = validate_result(detail)
            expected = {m['name']: m['sha256'] for m in candidate['modelArtifacts']}
            research = detail['result']['research']
            validate_model_binding(research, expected)
            return summary
        def counts():
            return json.loads(sql("SELECT json_build_object('images',(SELECT count(*) FROM analysis.images),'reservations',(SELECT count(*) FROM billing.credit_reservations),'ledger',(SELECT count(*) FROM billing.credit_ledger_entries),'results',(SELECT count(*) FROM analysis.analysis_results),'balance',(SELECT sum(balance) FROM billing.credit_wallets))"))
        def declare(data, name):
            item = str(uuid.uuid4())
            batch = api('/api/v1/analysis-upload-batches', 'POST', {'items': [{'itemId': item, 'patientId': patient, 'fileName': name, 'sha256': hashlib.sha256(data).hexdigest(), 'modality': 'FUNDUS', 'eyeSide': 'unknown'}]}, str(uuid.uuid4()))['batchId']
            return batch, item
        def upload(batch, item, data, name):
            boundary = 'aura-smoke-' + uuid.uuid4().hex
            body = (f'--{boundary}\r\nContent-Disposition: form-data; name="image"; filename="{name}"\r\nContent-Type: image/jpeg\r\n\r\n'.encode() + data + f'\r\n--{boundary}--\r\n'.encode())
            return api(f'/api/v1/analysis-upload-batches/{batch}/items/{item}', 'PUT', body, item, 'multipart/form-data; boundary=' + boundary)
        profile = api('/api/v1/profiles/me'); patient = str(uuid.UUID(profile['patientId']))
        report.update(candidateSource=candidate['git'], candidateSha256=installed['candidateSha256'], privateConfigurationSha256=installed['privateConfigurationSha256'], sampleSha256=args.sample_sha256)
        report['stage'] = 'positive-before-negative'
        aid = str(uuid.UUID(installed['sample']['analysisId']))
        report['savedSample'] = real_result(aid); report['savedPdfSha256'] = pdf(aid)
        report['anonymousResultStatus'] = expect_denied('/api/v1/analyses/' + aid)
        report['anonymousPdfStatus'] = 401
        report['webDeepLinkStatus'] = probe_web_deep_link(config,dc('port','aura-web','8080'),opener)
        report['stage'] = 'invalid-image'
        before = counts(); invalid = b'\xff\xd8invalid-smoke-image'; batch, item = declare(invalid, 'invalid.jpg')
        try: report['invalidImageReceipt'] = validate_rejection(upload(batch, item, invalid, 'invalid.jpg'))
        except urllib.error.HTTPError as error:
            if error.code not in (400, 415, 422): raise SmokeError('Unexpected invalid-image status') from None
            report['invalidImageStatus'] = error.code
        if counts() != before: raise SmokeError('Invalid image changed durable processing/finance')
        report['invalidImageNoFinancialEffect'] = True
        report['stage'] = 'worker-recovery'
        def restart():
            # Cleanup has its own budget even if the smoke deadline has expired.
            subprocess.run(base + ['start', 'analysis-worker'], check=True, capture_output=True, text=True, encoding='utf-8', timeout=120)
            report['workerRestarted'] = True
        def interrupted():
            dc('stop', '--timeout', '30', 'analysis-worker')
            row = json.loads(command(['docker', 'inspect', by_name['analysis-worker']]))[0]
            if row['State']['Running']: raise SmokeError('Worker did not stop')
            batch, item = declare(raw, 'native.jpg'); upload(batch, item, raw, 'native.jpg')
            key = str(uuid.uuid4()); final = api(f'/api/v1/analysis-upload-batches/{batch}/finalize', 'POST', {}, key)
            aid = str(uuid.UUID(final['items'][0]['analysisId'])); report['recoveryAnalysisId'] = aid
            detail = api('/api/v1/analyses/' + aid)
            if detail['processingStatus'] not in ('PENDING', 'QUEUED'): raise SmokeError('Expected durable pending work during outage')
            report['observedWhileWorkerStopped'] = detail['processingStatus']
            return batch, key, aid
        batch, key, aid = recover_worker(interrupted, restart)
        while True:
            detail = api('/api/v1/analyses/' + aid)
            if detail['processingStatus'] in ('COMPLETED', 'FAILED', 'LOW_QUALITY', 'REJECTED'): break
            if time.monotonic() - started >= 540: raise TimeoutError('Worker failed to recover')
            time.sleep(2)
        report['recoveredSample'] = real_result(aid); report['recoveredPdfSha256'] = pdf(aid)
        while True:
            financial = json.loads(sql(f"SELECT json_build_object('reservations',(SELECT count(*) FROM billing.credit_reservations WHERE analysis_id='{aid}'),'captured',(SELECT count(*) FROM billing.credit_reservations WHERE analysis_id='{aid}' AND state='CAPTURED'),'reserve',(SELECT count(*) FROM billing.credit_ledger_entries l JOIN billing.credit_reservations r ON r.id=l.reservation_id WHERE r.analysis_id='{aid}' AND l.entry_type='RESERVE' AND l.amount=-1),'capture',(SELECT count(*) FROM billing.credit_ledger_entries l JOIN billing.credit_reservations r ON r.id=l.reservation_id WHERE r.analysis_id='{aid}' AND l.entry_type='CAPTURE' AND l.amount=0),'release',(SELECT count(*) FROM billing.credit_ledger_entries l JOIN billing.credit_reservations r ON r.id=l.reservation_id WHERE r.analysis_id='{aid}' AND l.entry_type='RELEASE'),'results',(SELECT count(*) FROM analysis.analysis_results WHERE image_id='{aid}'),'inbox',(SELECT count(*) FROM notification.inbox_items WHERE analysis_id='{aid}'))"))
            if financial == {'reservations': 1, 'captured': 1, 'reserve': 1, 'capture': 1, 'release': 0, 'results': 1, 'inbox': 1}: break
            if time.monotonic() - started >= 570: raise TimeoutError('Durable settlement/notification did not converge')
            time.sleep(2)
        report['settlementAndNotification'] = financial
        before = counts(); replay = api(f'/api/v1/analysis-upload-batches/{batch}/finalize', 'POST', {}, key)
        if replay['items'][0]['analysisId'] != aid or counts() != before: raise SmokeError('Finalize replay duplicated effects')
        report['finalizeReplayNoDuplicateEffect'] = True
        final_rows = json.loads(command(['docker', 'inspect', *ids]))
        validate_runtime(candidate, config, final_rows, args.project)
        if sql("SELECT count(*) FROM analysis.jobs WHERE status IN ('QUEUED','RUNNING','RETRY_READY')") != '0': raise SmokeError('Jobs remain active')
        report.update(status='PASS', stage='complete', activeJobs=0)
    except Exception as error:
        report['errorType'] = type(error).__name__
        if isinstance(error, SmokeError): report['reason'] = str(error)
        # Do not export server response bodies, tokens, private config or subprocess stderr.
    finally:
        report['elapsedSeconds'] = time.monotonic() - started
        report['scope'] = 'Owned existing-host TEST fixture; no clean machine, load, clinical or external FCM acceptance'
        args.output.parent.mkdir(parents=True, exist_ok=True)
        with args.output.open('xb') as stream: stream.write(rc.json_bytes(report))
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ['candidate', 'install-report', 'compose', 'sample-image', 'output']:
        parser.add_argument('--' + name, type=Path, required=True)
    for name in ['project', 'confirm-project', 'sample-sha256']: parser.add_argument('--' + name, required=True)
    parser.add_argument('--project-directory', type=Path, default=Path.cwd())
    parser.add_argument('--draft-rehearsal', action='store_true')
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not args.execute: parser.error('Explicit --execute required; smoke writes TEST data and restarts its worker')
    result = execute(args)
    print(json.dumps({k: result.get(k) for k in ['status', 'stage', 'elapsedSeconds', 'workerRestarted', 'errorType']}))
    return 0 if result['status'] == 'PASS' else 1


if __name__ == '__main__': raise SystemExit(main())
