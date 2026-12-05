"""Guard tests with software fixtures; no clinical or live release acceptance is implied."""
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
import rollback_candidate as rb
import test_release_candidate as fixtures


class RollbackTests(unittest.TestCase):
    def setUp(self):
        self.billing_mode='TEST'
        self.fixture=fixtures.CandidateTests();self.fixture.setUp();self.addCleanup(self.fixture.doCleanups)
        f=self.fixture;self.root=f.root
        self.current=self.root/'current.zip';self.target=self.root/'target.zip'
        rc.package(self.root,f.candidate,f.infra,None,self.current)
        self.target_source=copy.deepcopy(f.candidate);self.target_source['git'].update(sha='d'*40,tree='e'*40)
        for row in self.target_source['images']:row.update(sourceRevision='d'*40,sourceTree='e'*40,imageId='sha256:'+'f'*64)
        self.make_target()
        self.args=SimpleNamespace(current=self.current,target=self.target,project='aura-m1-s8-unit',confirm_project='aura-m1-s8-unit',
            fixture_label='unit-only',compose=self.root/'private-compose.json',project_directory=self.root,
            url='http://127.0.0.1:1234',analysis_id='11111111-1111-4111-8111-111111111111',clinic_context_id=None,output=self.root/'rollback-run.json')
        self.calls=[];self.active=0;self.changed=False;self.label='unit-only';self.deployed='sha256:'+'c'*64;self.image_source='d'*40

    def make_target(self):
        self.target.unlink(missing_ok=True)
        rc.package(self.root,self.target_source,self.fixture.infra,None,self.target)

    def run_command(self,cmd,**kwargs):
        self.calls.append(cmd);data=''
        names=ccm.REQUIRED_IMAGES+rc.INFRASTRUCTURE
        if cmd[:2]==['docker','inspect']:
            name=cmd[2];data=json.dumps([{'Id':name,'Image':self.deployed if name in ccm.REQUIRED_IMAGES else 'sha256:'+'d'*64,
              'Config':{'Labels':{'aura.fixture':self.label,'com.docker.compose.project':self.args.project,'com.docker.compose.service':name}},
              'State':{'Running':True,'Health':{'Status':'healthy'}}}])
        elif cmd[:3]==['docker','image','inspect']:data=json.dumps([{'Id':cmd[3],'Config':{'Labels':{
            'org.opencontainers.image.revision':self.image_source,'org.aura.source-tree':'e'*40}}}])
        elif 'config' in cmd:
            data=json.dumps({'services':{n:{'environment':{'POSTGRES_USER':'unit','POSTGRES_DB':'aura_dev','Billing__Environment':self.billing_mode},'ports':[{'target':8080,'published':'1234','host_ip':'127.0.0.1'}]} for n in names}})
        elif 'ps' in cmd:data='\n'.join(names)
        elif cmd[:2]==['docker','exec']:
            data=json.dumps({'active':self.active,'schema':'a'*32,'protected':{'unit-table':'changed' if self.changed else 'original'}})
        elif 'up' in cmd:
            override=Path(cmd[cmd.index('-f',cmd.index('-f')+1)+1]);images=json.loads(override.read_text())['services']
            self.deployed=images['api-gateway']['image']
        return subprocess.CompletedProcess(cmd,0,data,'')

    def probe(self,args):return {'analysisId':args.analysis_id,'processingStatus':'COMPLETED','result':{'isMock':False}}

    def test_default_probe_uses_existing_real_batch_token_contract(self):
        import sys
        sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'dev'))
        import test_real_batch
        with patch.object(os,'environ',{**os.environ,'AURA_TEST_FIREBASE_TOKEN':'unit-only'}), patch.object(test_real_batch,'request',return_value=self.probe(self.args)) as request:
            self.assertEqual(self.probe(self.args),rb.authenticated_probe(self.args))
            request.assert_called_once_with(self.args.url,'unit-only','/api/v1/analyses/'+self.args.analysis_id)
        with patch.object(os,'environ',{}),self.assertRaises(ValueError):rb.authenticated_probe(self.args)

    def test_compatible_immutable_app_plan_does_not_downgrade_schema_or_infra(self):
        plan=rb.plan(self.current,self.target)
        self.assertEqual(9,len(plan['applicationImages']))
        self.assertFalse(plan['changesDatabaseSchema']);self.assertFalse(plan['changesInfrastructureImages'])
        self.assertFalse(plan['releaseApprovalClaimed'])

    def test_changed_migrations_models_contracts_or_infra_are_denied(self):
        original=copy.deepcopy(self.target_source)
        for field in ['migrations','contracts','modelConfiguration','modelArtifacts']:
            self.target_source=copy.deepcopy(original);self.target_source[field]=[];self.make_target()
            with self.subTest(field=field),self.assertRaises(ValueError):rb.plan(self.current,self.target)
        self.target_source=original;self.make_target()
        self.fixture.infra[0]['imageId']='sha256:'+'1'*64;self.make_target()
        with self.assertRaises(ValueError):rb.plan(self.current,self.target)

    def test_confirm_project_wrong_label_or_active_jobs_never_stops_services(self):
        for kind in ['confirm','label','active']:
            self.calls=[];self.args.confirm_project=self.args.project;self.label='unit-only';self.active=0
            if kind=='confirm':self.args.confirm_project='wrong-project'
            if kind=='label':self.label='another-fixture'
            if kind=='active':self.active=1
            self.args.output=self.root/(kind+'.json')
            result=rb.execute(self.args,run=self.run_command,probe=self.probe)
            self.assertEqual('FAIL',result['status'])
            self.assertFalse(any('stop' in cmd or 'up' in cmd for cmd in self.calls))

    def test_application_rollback_preserves_rows_and_checks_real_read_contract(self):
        result=rb.execute(self.args,run=self.run_command,probe=self.probe)
        self.assertEqual('PASS',result['status']);self.assertTrue(result['protectedRowsUnchanged'])
        self.assertLess(result['elapsedSeconds'],300)
        self.assertFalse(any('down' in cmd or '--volumes' in cmd or 'pg_restore' in cmd for cmd in self.calls))
        up=next(cmd for cmd in self.calls if 'up' in cmd)
        self.assertIn('--no-build',up);self.assertIn('--no-deps',up);self.assertIn('never',up)
        self.assertFalse(any(n in up for n in rc.INFRASTRUCTURE))

    def test_bad_probe_or_changed_data_fails_and_restores_current_images(self):
        for kind in ['probe','data']:
            self.calls=[];self.deployed='sha256:'+'c'*64;self.changed=False;self.args.output=self.root/(kind+'-failure.json')
            def probe(args):
                if kind=='data':self.changed=True
                return self.probe(args) if kind=='data' else {'analysisId':'wrong-resource'}
            result=rb.execute(self.args,run=self.run_command,probe=probe)
            self.assertEqual('FAIL',result['status']);self.assertTrue(result['currentImagesRestored'])
            self.assertEqual('sha256:'+'c'*64,self.deployed)

    def test_wrong_local_target_source_is_denied_before_any_stop(self):
        self.image_source='1'*40
        result=rb.execute(self.args,run=self.run_command,probe=self.probe)
        self.assertEqual('FAIL',result['status'])
        self.assertFalse(any('stop' in cmd for cmd in self.calls))

    def test_rollback_must_not_claim_pass_after_deadline(self):
        ticks=[0]
        def run(cmd,**kwargs):
            result=self.run_command(cmd,**kwargs)
            if 'up' in cmd:ticks[0]=301
            return result
        result=rb.execute(self.args,run=run,clock=lambda:ticks[0],probe=self.probe)
        self.assertEqual('FAIL',result['status']);self.assertGreaterEqual(result['elapsedSeconds'],300)
        self.assertTrue(result['currentImagesRestored'])
        self.assertEqual('sha256:'+'c'*64,self.deployed)

    def test_live_billing_profile_is_denied_before_rollback_mutation(self):
        self.billing_mode='LIVE'
        result=rb.execute(self.args,run=self.run_command,probe=self.probe)
        self.assertEqual('FAIL',result['status']);self.assertFalse(result['applicationMutationStarted'])
        self.assertFalse(any('stop' in cmd or 'up' in cmd for cmd in self.calls))


if __name__=='__main__':unittest.main()
