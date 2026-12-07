"""Software-only guards; real Docker/Firebase execution is separate evidence."""
import copy
from pathlib import Path
import sys
import tempfile
from types import SimpleNamespace
import unittest
import urllib.error
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'dev'))
import smoke_candidate as smoke
import create_candidate_manifest as ccm
import release_candidate as rc


class SmokeTests(unittest.TestCase):
    def setUp(self):
        self.project = 'aura-m1-s8-install-unit'
        names = ccm.REQUIRED_IMAGES + rc.INFRASTRUCTURE
        self.candidate = {'git': {'sha': 'a' * 40, 'tree': 'b' * 40},
                          'runtimeImages': [{'component': n, 'imageId': 'sha256:' + f'{i:064x}'} for i, n in enumerate(names)]}
        self.config = {'name': self.project, 'services': {n: {'environment': {}} for n in names}}
        self.config['services']['billing-api']['environment']['Billing__Environment'] = 'TEST'
        self.config['services']['ai-core']['environment'].update(AURA_ALLOW_MOCK='false', AURA_AI_ENGINE='frangi')
        self.rows = [{'Image': r['imageId'], 'Config': {'Labels': {
            'aura.fixture': self.project, 'com.docker.compose.project': self.project,
            'com.docker.compose.service': r['component'], 'org.opencontainers.image.revision': 'a' * 40,
            'org.aura.source-tree': 'b' * 40}}, 'State': {'Running': True, 'Health': {'Status': 'healthy'}}}
            for r in self.candidate['runtimeImages']]
        self.detail = {'analysisId': '11111111-1111-4111-8111-111111111111', 'processingStatus': 'COMPLETED',
                       'result': {'isMock': False, 'modelVersion': 'unit', 'configVersion': 'unit', 'thresholdVersion': 'unit',
                                  'riskAvailable': False, 'riskLevel': None,
                                  'research': {'avr': {'measurement_available': False, 'avr': None, 'unavailable_reason': 'INSUFFICIENT_VESSELS'}}}}

    def test_complete_test_inventory_is_required(self):
        actual = smoke.validate_runtime(self.candidate, self.config, self.rows, self.project)
        self.assertEqual({r['component']: r['imageId'] for r in self.candidate['runtimeImages']}, actual)
        with self.assertRaises(ValueError):
            smoke.validate_runtime(self.candidate, self.config, self.rows[:-1], self.project)

    def test_smoke_uses_the_same_trusted_loopback_scheme_as_install(self):
        self.assertEqual('http://127.0.0.1:5199',smoke.loopback_endpoint(self.config,'127.0.0.1:5199'))
        self.config['services']['api-gateway']['environment']={'ASPNETCORE_URLS':'https://+:8080'}
        self.assertEqual('https://127.0.0.1:5199',smoke.loopback_endpoint(self.config,'127.0.0.1:5199'))

    def test_web_deep_link_probe_keeps_tls_and_checks_html(self):
        config=copy.deepcopy(self.config)
        config['services']['api-gateway']['environment']={'ASPNETCORE_URLS':'https://+:8080'}
        calls=[]
        class Response:
            status=200
            body=b'<!doctype html><html></html>'
            def read(self):return self.body
            def __enter__(self):return self
            def __exit__(self,*args):pass
        class Transport:
            def open(self,url,**kwargs):calls.append(url);return Response()
        self.assertEqual(200,smoke.probe_web_deep_link(config,'127.0.0.1:5199',Transport()))
        self.assertEqual(['https://127.0.0.1:5199/login'],calls)
        Response.body=b'not a web application'
        with self.assertRaises(smoke.SmokeError):smoke.probe_web_deep_link(config,'127.0.0.1:5199',Transport())

    def test_wrong_identity_health_or_mock_cannot_mutate_fixture(self):
        for kind in ['image', 'owner', 'stopped', 'unhealthy', 'source', 'live', 'mock']:
            rows = copy.deepcopy(self.rows);config = copy.deepcopy(self.config)
            if kind == 'image': rows[0]['Image'] = 'sha256:' + 'f' * 64
            if kind == 'owner': rows[0]['Config']['Labels']['aura.fixture'] = 'other'
            if kind == 'stopped': rows[0]['State']['Running'] = False
            if kind == 'unhealthy': rows[0]['State']['Health']['Status'] = 'unhealthy'
            if kind == 'source': rows[0]['Config']['Labels']['org.aura.source-tree'] = 'c' * 40
            if kind == 'live': config['services']['billing-api']['environment']['Billing__Environment'] = 'LIVE'
            if kind == 'mock': config['services']['ai-core']['environment']['AURA_ALLOW_MOCK'] = 'true'
            with self.subTest(kind=kind), self.assertRaises(ValueError):
                smoke.validate_runtime(self.candidate, config, rows, self.project)

    def test_unavailable_stays_null_with_reason(self):
        result = smoke.validate_result(self.detail)
        self.assertIs(result['avrAvailable'], False)
        for kind in ['zero', 'no-reason', 'no-version', 'mock', 'not-completed', 'low-risk']:
            detail = copy.deepcopy(self.detail)
            if kind == 'zero': detail['result']['research']['avr']['avr'] = 0
            if kind == 'no-reason': detail['result']['research']['avr']['unavailable_reason'] = None
            if kind == 'no-version': detail['result']['configVersion'] = ''
            if kind == 'mock': detail['result']['isMock'] = True
            if kind == 'not-completed': detail['processingStatus'] = 'PROCESSING'
            if kind == 'low-risk': detail['result']['riskLevel'] = 'LOW'
            with self.subTest(kind=kind), self.assertRaises(ValueError): smoke.validate_result(detail)

    def test_available_avr_must_be_real_finite_measurement(self):
        avr = self.detail['result']['research']['avr'];avr.update(measurement_available=True, avr=0.8)
        self.assertTrue(smoke.validate_result(self.detail)['avrAvailable'])
        for value in [None, 0, float('nan'), float('inf'), True]:
            avr['avr'] = value
            with self.subTest(value=value), self.assertRaises(ValueError): smoke.validate_result(self.detail)

    def test_download_must_not_forward_bearer_to_another_origin(self):
        origin = 'http://127.0.0.1:5333'
        self.assertEqual(origin + '/api/v1/reports/unit/content', smoke.download_url(origin, '/api/v1/reports/unit/content'))
        for link in ['https://example.org/file', '//example.org/file', 'http://user@127.0.0.1:5333/file', 'http://127.0.0.1:5334/file']:
            with self.subTest(link=link), self.assertRaises(ValueError): smoke.download_url(origin, link)

    def test_recovery_always_restarts_owned_worker_after_failure(self):
        for error in [RuntimeError('transport failed'), TimeoutError('deadline')]:
            calls = []
            def action(): calls.append('work');raise error
            with self.assertRaises(type(error)): smoke.recover_worker(action, lambda: calls.append('restart'))
            self.assertEqual(['work', 'restart'], calls)

    def test_avr_result_binds_descriptor_not_the_segmentation_weights(self):
        expected = {'rrwnet': 'weights-hash', 'avr-descriptor': 'descriptor-hash', 'dr-resnet34': 'dr-hash'}
        research = {'avr': {'model_sha256': 'descriptor-hash'}, 'dr': {'checkpoint_sha256': 'dr-hash',
            'model_version':'resnet34-aptos-unit','gradcam_geometry':'FUNDUS_FOV_PAD_384_V1'}}
        self.assertTrue(smoke.validate_model_binding(research, expected))
        for kind in ['weights-instead-of-descriptor', 'changed-dr']:
            changed = copy.deepcopy(research)
            if kind == 'weights-instead-of-descriptor': changed['avr']['model_sha256'] = 'weights-hash'
            else: changed['dr']['checkpoint_sha256'] = 'other'
            with self.subTest(kind=kind), self.assertRaises(ValueError): smoke.validate_model_binding(changed, expected)

    def test_retired_dr_geometry_cannot_pass_a_current_model_smoke(self):
        expected={'avr-descriptor':'descriptor-hash','dr-resnet34':'dr-hash'}
        research={'avr':{'model_sha256':'descriptor-hash'},'dr':{'checkpoint_sha256':'dr-hash',
            'model_version':'resnet34-aptos-unit','gradcam_geometry':'FUNDUS_FOV_PAD_384_V1'}}
        self.assertTrue(smoke.validate_model_binding(research,expected))
        for change in ({'gradcam_geometry':'IMAGENET_CENTER_CROP_224'},{'model_version':'resnet34-hrf-unit'},
                       {'gradcam_geometry':None},{'model_version':None}):
            changed=copy.deepcopy(research);changed['dr'].update(change)
            with self.subTest(change=change),self.assertRaises(smoke.SmokeError):
                smoke.validate_model_binding(changed,expected)

    def test_systemic_release_requires_available_pinned_research_output(self):
        expected={'avr-descriptor':'descriptor-hash','dr-resnet34':'dr-hash','systemic-v1':'systemic-hash'}
        research={'avr':{'model_sha256':'descriptor-hash'},'dr':{'checkpoint_sha256':'dr-hash',
            'model_version':'resnet34-aptos-unit','gradcam_geometry':'FUNDUS_FOV_PAD_384_V1'},
            'systemic':{'status':'AVAILABLE','model_sha256':'systemic-hash','model_version':'aura-systemic-findings-linear-v1',
                        'clinical_risk_available':False,'clinical_risk_level':None}}
        self.assertTrue(smoke.validate_model_binding(research,expected))
        for change in ({'status':'UNAVAILABLE'},{'model_sha256':'old'},{'clinical_risk_available':True}):
            bad=copy.deepcopy(research);bad['systemic'].update(change)
            with self.subTest(change=change),self.assertRaises(smoke.SmokeError):smoke.validate_model_binding(bad,expected)

    def test_per_item_rejection_is_not_a_staged_or_accepted_image(self):
        rejected = {'uploadStatus': 'REJECTED', 'analysisId': None, 'error': {'code': 'ERR_VALIDATION'}}
        self.assertEqual({'uploadStatus': 'REJECTED', 'errorCode': 'ERR_VALIDATION'}, smoke.validate_rejection(rejected))
        for status in ['STAGED', 'ACCEPTED', 'UNKNOWN']:
            with self.subTest(status=status), self.assertRaises(ValueError):
                smoke.validate_rejection(dict(rejected, uploadStatus=status))

    def test_anonymous_probe_omits_authorization_header_and_requires_401(self):
        calls = []
        class Transport:
            def open(self, req, **kw):
                calls.append(req)
                raise urllib.error.HTTPError(req.full_url, 401, 'Denied', {}, None)
        self.assertEqual(401, smoke.expect_unauthenticated('http://127.0.0.1:5333/unit', Transport()))
        self.assertEqual(1, len(calls))
        self.assertIsNone(calls[0].get_header('Authorization'))
        class Public:
            def open(self, *a, **kw): return None
        with self.assertRaises(ValueError): smoke.expect_unauthenticated('http://127.0.0.1:5333/unit', Public())

    def test_missing_session_exports_fixed_reason_without_private_exception(self):
        with tempfile.TemporaryDirectory() as folder:
            args = SimpleNamespace(output=Path(folder) / 'evidence.json', project=self.project,
                                   confirm_project=self.project, project_directory=Path(folder), compose=Path(folder) / 'private.json')
            with patch.object(smoke.os, 'environ', {**smoke.os.environ, 'AURA_TEST_FIREBASE_TOKEN': ''}): result = smoke.execute(args)
            self.assertEqual('FAIL', result['status'])
            self.assertEqual('Real Firebase session required', result.get('reason'))
            original = args.output.read_bytes()
            with self.assertRaises(FileExistsError): smoke.execute(args)
            self.assertEqual(original, args.output.read_bytes())


if __name__ == '__main__': unittest.main()
