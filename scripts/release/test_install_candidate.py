"""Software guard fixtures; not proof of a clean VM or clinical accuracy."""
import copy
import json
import os
from pathlib import Path
from types import SimpleNamespace
import subprocess
import unittest
from unittest.mock import patch

import create_candidate_manifest as ccm
import release_candidate as rc
import test_release_candidate as fixtures
import install_candidate as install


class InstallTests(unittest.TestCase):
    def setUp(self):
        self.fixture=fixtures.CandidateTests();self.fixture.setUp();self.addCleanup(self.fixture.doCleanups)
        self.root=self.fixture.root;self.calls=[];self.existing=False;self.unavailable=False
        self.args=SimpleNamespace(candidate=self.fixture.package(acceptance=False),project='aura-m1-s8-install-unit',
            confirm_project='aura-m1-s8-install-unit',draft_rehearsal=True,compose=self.root/'private.json',
            secrets=self.root/'secrets.json',project_directory=self.root,output=self.root/'result.json')
        self.secret={'RABBITMQ_PASSWORD':'unit-only-password'}
        for name in ['identity','profile','analysis','billing','notification','analysis_publisher']:self.secret[name.upper()+'_DB_PASSWORD']='unit-only-password'
        self.args.secrets.write_text(json.dumps(self.secret))
        self.config={'name':self.args.project,'services':{n:{'image':'ignored-mutable-tag','labels':{'aura.fixture':self.args.project},'ports':[]} for n in ccm.REQUIRED_IMAGES+rc.INFRASTRUCTURE},
            'networks':{'aura_network':{'name':self.args.project+'_net'}},'volumes':{'data':{'name':self.args.project+'_data'}}}
        self.config['services']['billing-api']['environment']={'Billing__Environment':'TEST'}
        self.config['services']['postgres']['environment']={'POSTGRES_DB':'aura_dev','POSTGRES_USER':'aura_dev'}
        for name in ['identity','profile','analysis','billing']:
            self.config['services'][name+'-api'].setdefault('environment',{}).update(ConnectionStrings__Postgres='Host=postgres;Database=aura_dev;Username=aura_'+name+'_app;Password=unit-only',ServiceAuth__ClientSecret='unit-only')
        self.config['services']['analysis-worker']['environment']=dict(self.config['services']['analysis-api']['environment'])
        self.config['services']['analysis-api']['environment'].update(Storage__PublicBlobEndpoint='http://127.0.0.1:10000/devstoreaccount1')
        self.config['services']['azurite']['ports']=[{'target':10000,'published':'10000','host_ip':'127.0.0.1'}]
        self.config['services']['notification-api']['environment']={'NotificationDatabase__Host':'postgres','NotificationDatabase__Database':'aura_dev','ServiceAuth__ClientSecret':'unit-only'}
        self.config['services']['ai-core']['environment']={'AURA_ALLOW_MOCK':'false','AURA_AI_ENGINE':'frangi',
            'AURA_INTEGRATED_RESEARCH_ENABLED':'true','AURA_INTEGRATED_DR_MODEL':'aptos_a'}
        self.config['services']['ai-core']['volumes']=[{'type':'bind','source':str(self.fixture.source),'target':'/run/unit-model','read_only':True}]
        self.write_config()

    def write_config(self):self.args.compose.write_text(json.dumps(self.config))

    def command(self,cmd,**kw):
        self.calls.append(cmd)
        if cmd[:3]==['docker','image','inspect']:
            if self.unavailable:raise subprocess.CalledProcessError(1,cmd)
            value=[{'Id':cmd[3],'Config':{'Labels':{'org.opencontainers.image.revision':self.fixture.sha,'org.aura.source-tree':self.fixture.tree}}}]
            return subprocess.CompletedProcess(cmd,0,json.dumps(value),'')
        if cmd[:3]==['docker','volume','inspect']:
            return subprocess.CompletedProcess(cmd,0 if self.existing else 1,'[]','')
        if cmd[:2]==['docker','ps']:return subprocess.CompletedProcess(cmd,0,'existing' if self.existing else '','')
        return subprocess.CompletedProcess(cmd,0,'','')

    def check(self):
        with patch.object(os,'environ',{**os.environ,'AURA_TEST_FIREBASE_TOKEN':'unit-only'}):return install.preflight(self.args,self.command)

    def test_draft_rehearsal_pins_all_images_but_never_claims_clean_machine(self):
        result,cfg,candidate= self.check()
        self.assertEqual('PASS',result['status']);self.assertFalse(result['freshMachineVerified'])
        self.assertEqual('NOT_OBSERVED',result['downloadTimingStatus']);self.assertFalse(result['releaseReady'])
        self.assertEqual(13,result['cachedImages']);self.assertTrue(all(s['image'].startswith('sha256:') for s in cfg['services'].values()))
        self.assertFalse(any('up' in c for c in self.calls))

    def test_draft_or_missing_secrets_cannot_deploy(self):
        self.args.draft_rehearsal=False
        with self.assertRaises(ValueError):self.check()
        self.args.draft_rehearsal=True;self.args.secrets.unlink()
        with self.assertRaises(FileNotFoundError):self.check()
        self.assertFalse(any('up' in c for c in self.calls))

    def test_existing_project_or_volume_is_never_adopted(self):
        self.existing=True
        with self.assertRaises(ValueError):self.check()
        self.assertFalse(any('up' in c or 'rm' in c for c in self.calls))

    def test_missing_image_or_changed_model_fails_closed(self):
        self.unavailable=True
        with self.assertRaises(subprocess.CalledProcessError):self.check()
        self.unavailable=False;self.fixture.source.write_text('changed actual model')
        with self.assertRaises(ValueError):self.check()

    def test_unsafe_runtime_config_and_mock_are_denied(self):
        original=copy.deepcopy(self.config)
        for kind in ['host-port','writable-bind','privileged','shared-volume','external-network','mock','live-billing','external-db','missing-client-secret','blob-port','implicit-engine']:
            self.config=copy.deepcopy(original);svc=self.config['services']['ai-core']
            if kind=='host-port':svc['ports']=[{'published':'8000','host_ip':'0.0.0.0'}]
            if kind=='writable-bind':svc['volumes'][0]['read_only']=False
            if kind=='privileged':svc['privileged']=True
            if kind=='shared-volume':self.config['volumes']['data']['name']='somebody-elses-data'
            if kind=='external-network':self.config['networks']['aura_network']['external']=True
            if kind=='mock':svc['environment']['AURA_ALLOW_MOCK']='true'
            if kind=='live-billing':self.config['services']['billing-api']['environment']['Billing__Environment']='LIVE'
            if kind=='external-db':self.config['services']['billing-api']['environment']['ConnectionStrings__Postgres']='Host=some-old-db;Database=aura_dev;Username=aura_billing_app'
            if kind=='missing-client-secret':self.config['services']['identity-api']['environment']['ServiceAuth__ClientSecret']=''
            if kind=='blob-port':self.config['services']['analysis-api']['environment']['Storage__PublicBlobEndpoint']='http://127.0.0.1:10001/devstoreaccount1'
            if kind=='implicit-engine':svc['environment'].pop('AURA_AI_ENGINE')
            self.write_config()
            with self.subTest(kind=kind),self.assertRaises(ValueError):self.check()

    def test_wrong_confirmation_or_existing_evidence_is_denied(self):
        self.args.confirm_project='other'
        with self.assertRaises(ValueError):self.check()
        self.args.confirm_project=self.args.project;self.args.output.write_text('preserve')
        with self.assertRaises(FileExistsError):self.check()
        self.assertEqual('preserve',self.args.output.read_text())

    def test_subprocess_transport_is_explicit_utf8_on_windows_and_linux(self):
        def utf8_command(cmd,**kwargs):
            self.assertEqual('utf-8',kwargs.get('encoding'))
            return self.command(cmd,**kwargs)
        with patch.object(os,'environ',{**os.environ,'AURA_TEST_FIREBASE_TOKEN':'unit-only'}):install.preflight(self.args,utf8_command)

    def test_draft_rehearsal_does_not_waive_required_model_inventory(self):
        candidate=copy.deepcopy(self.fixture.candidate);candidate['modelArtifacts']=[]
        self.args.candidate=self.root/'no-model.zip'
        rc.package(self.root,candidate,self.fixture.infra,None,self.args.candidate)
        with self.assertRaises(ValueError):self.check()

    def test_safe_prerequisite_reason_is_reported_but_transport_details_are_not(self):
        with patch.object(install,'preflight',side_effect=install.InstallError('Required model inventory missing')):
            report=install.execute(self.args)
        self.assertEqual('FAIL',report['status']);self.assertEqual('Required model inventory missing',report['reason'])
        self.args.output=self.root/'transport-error.json'
        with patch.object(install,'preflight',side_effect=subprocess.CalledProcessError(1,['private-command','private-secret'])):
            report=install.execute(self.args)
        self.assertNotIn('private-secret',self.args.output.read_text());self.assertNotIn('reason',report)

    def test_current_ai_readiness_requires_contract_and_verified_auth(self):
        ready={'status':'ready','api_version':'1.4.0','engine':'frangi','jwt_verification_ready':True}
        self.assertEqual('1.4.0',install.validate_ai_readiness(ready))
        for change in ({'api_version':'1.3.0'},{'status':'starting'},{'jwt_verification_ready':False},{'engine':'mock'}):
            with self.subTest(change=change),self.assertRaises(install.InstallError):
                install.validate_ai_readiness({**ready,**change})

    def test_retired_or_implicit_dr_profile_is_rejected_before_deployment(self):
        original=copy.deepcopy(self.config['services']['ai-core']['environment'])
        for change in ({'AURA_INTEGRATED_DR_MODEL':'hrf'},{'AURA_INTEGRATED_DR_MODEL':''},
                       {'AURA_INTEGRATED_RESEARCH_ENABLED':'false'},{'AURA_DR_CNN_CHECKPOINT':'retired.pt'}):
            self.config['services']['ai-core']['environment']={**original,**change}
            self.write_config();self.calls.clear()
            with self.subTest(change=change),self.assertRaises(install.InstallError):self.check()
            self.assertFalse(any('up' in call for call in self.calls))

    def test_tls_loopback_install_preserves_https_without_disabling_verification(self):
        self.config['services']['api-gateway']['environment']={'ASPNETCORE_URLS':'https://+:8080'}
        self.config['services']['analysis-api']['environment']['Storage__PublicBlobEndpoint']='https://127.0.0.1:10000/devstoreaccount1'
        self.write_config()
        self.assertEqual('PASS',self.check()[0]['status'])
        self.assertEqual('https://127.0.0.1:5199',install.loopback_endpoint(self.config,'127.0.0.1:5199'))
        for address in ('example.com:5199','user@127.0.0.1:5199','127.0.0.1:5199/path','127.0.0.1:5199?token=x'):
            with self.subTest(address=address),self.assertRaises(ValueError):install.loopback_endpoint(self.config,address)


if __name__=='__main__':unittest.main()
