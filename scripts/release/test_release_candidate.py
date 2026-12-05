"""Software fixtures only; these tests do not certify a real release or clinical model."""
import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
import zipfile
from unittest.mock import patch

import create_candidate_manifest as ccm
import release_candidate as rc


class CandidateTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name);self.sha='a'*40;self.tree='b'*40
        self.source=self.root/'unit-evidence.log';self.source.write_text('UNIT_TEST_ONLY\n')
        record=ccm.file_record(self.source,self.root)
        registry=self.root/'unit-registry.json';registry.write_text('{"unitFixtureOnly":true}')
        self.serving_policy_patch=patch.object(ccm,'current_serving_policy',return_value=(ccm.registry_digest(registry.read_bytes()),{'unit-model':record['sha256']}))
        self.serving_policy_patch.start();self.addCleanup(self.serving_policy_patch.stop)
        self.candidate={'schemaVersion':'1.0','git':{'sha':self.sha,'tree':self.tree,'dirty':False},
            'mode':'TEST','releaseReady':True,'releaseBlockers':[],'evidenceRunIds':['unit-test-only'],
            'initializer':record,'migrations':[dict(record,order=1)],'contracts':[record],
            'dependencyInputs':[record],'modelConfiguration':[record],
            'modelArtifacts':[dict(record,name='unit-model')],
            'servingRegistry':ccm.file_record(registry,self.root),
            'images':[{'component':n,'status':'INSPECTED','imageId':'sha256:'+'c'*64,
                       'sourceRevision':self.sha,'sourceTree':self.tree} for n in ccm.REQUIRED_IMAGES],
            'checks':{n:{'status':'PASS','source':'OPERATOR_OR_CI_STEP_STATUS','artifact':record} for n in ccm.REQUIRED_CHECKS}}
        trx=self.root/'unit.trx';trx.write_text('<TestRun><ResultSummary><Counters total="2" passed="2" failed="0" notExecuted="0"/></ResultSummary></TestRun>')
        for n in ccm.TRX_REQUIRED_CHECKS:
            self.candidate['checks'][n]={'status':'PASS','source':'TRX_COUNTERS','artifacts':[ccm.file_record(trx,self.root)]}
        self.infra=[{'component':n,'status':'INSPECTED','imageId':'sha256:'+'d'*64} for n in rc.INFRASTRUCTURE]
        self.acceptance={'schemaVersion':'AURA_RELEASE_ACCEPTANCE_V1','candidateSha':self.sha,'candidateTree':self.tree,'mode':'TEST','defects':[],
            'checks':{}}
        for n in rc.ACCEPTANCE_CHECKS:
            p=self.root/(n+'.json');p.write_text(json.dumps({'status':'PASS','candidateSha':self.sha,'candidateTree':self.tree,'fixture':'UNIT_TEST_ONLY'}))
            self.acceptance['checks'][n]=ccm.file_record(p,self.root)

    def package(self,candidate=None,acceptance=True):
        output=self.root/'candidate.zip'
        rc.package(self.root,candidate or self.candidate,self.infra,self.acceptance if acceptance else None,output)
        return output

    def test_complete_software_fixture_has_pinned_images_and_rehashed_files(self):
        path=self.package();result=rc.verify(path)
        self.assertTrue(result['releaseReady']);self.assertEqual([],result['releaseBlockers'])
        self.assertEqual(13,len(result['runtimeImages']))
        with zipfile.ZipFile(path) as z:
            lock=json.loads(z.read('compose.images.json'))
            self.assertEqual(13,len(lock['services']))
            self.assertTrue(all(set(v)=={'image'} for v in lock['services'].values()))
            self.assertTrue(all(v['image'].startswith('sha256:') for v in lock['services'].values()))
            self.assertFalse(any(n.endswith(('.env','.key','.pem')) for n in z.namelist()))

    def test_default_aura_policy_cannot_approve_arbitrary_model_bytes(self):
        self.serving_policy_patch.stop()
        result=rc.verify(self.package())
        self.assertFalse(result['releaseReady'])

    def test_registry_rehash_does_not_allow_retired_or_unrelated_profile(self):
        registry=self.root/'unit-registry.json';registry.write_text('{"drProfile":"retired"}')
        self.candidate['servingRegistry']=ccm.file_record(registry,self.root)
        self.assertFalse(rc.verify(self.package())['releaseReady'])

    def test_missing_or_relabelled_model_digest_remains_blocked(self):
        self.candidate['modelArtifacts'][0]['sha256']='0'*64
        with self.assertRaises(ValueError):self.package()

    def test_null_registry_cannot_crash_or_approve_a_draft(self):
        self.candidate['servingRegistry']=None
        self.assertFalse(rc.verify(self.package())['releaseReady'])

    def test_draft_retains_absent_failed_or_wrong_revision_acceptance(self):
        for kind in ['missing','failed','wrong-sha','defect']:
            with self.subTest(kind=kind):
                if kind=='failed':
                    p=self.root/'security.json';j=json.loads(p.read_text());j['status']='FAIL';p.write_text(json.dumps(j))
                    self.acceptance['checks']['security']=ccm.file_record(p,self.root)
                if kind=='wrong-sha':self.acceptance['candidateSha']='e'*40
                if kind=='defect':self.acceptance['defects']=[{'key':'UNIT-P1','severity':'P1','status':'OPEN'}]
                output=self.root/(kind+'.zip')
                rc.package(self.root,self.candidate,self.infra,None if kind=='missing' else self.acceptance,output)
                result=rc.verify(output);self.assertFalse(result['releaseReady']);self.assertTrue(result['releaseBlockers'])

    def test_dirty_source_missing_images_and_skipped_trx_cannot_approve(self):
        self.candidate['git']['dirty']=True;self.candidate['images'][0]['sourceRevision']='e'*40
        self.infra.pop();self.candidate['checks']['analysis-tests']['status']='SKIP'
        result=rc.verify(self.package());self.assertFalse(result['releaseReady']);self.assertGreaterEqual(len(result['releaseBlockers']),4)

    def test_changed_file_or_private_key_is_rejected_before_packaging(self):
        self.source.write_text('changed')
        with self.assertRaises(ValueError):self.package()
        self.source.write_text('-----BEGIN PRIVATE KEY-----\nunit-fixture')
        record=ccm.file_record(self.source,self.root)
        self.candidate['initializer']=record
        with self.assertRaises(ValueError):self.package()
        self.assertFalse((self.root/'candidate.zip').exists())

    def test_unsafe_or_unknown_runtime_image_and_repeated_service_are_rejected(self):
        for image in ['latest','postgres:17','sha256:bad']:
            self.infra[0]['imageId']=image
            with self.subTest(image=image),self.assertRaises(ValueError):self.package()
        self.infra[0]['imageId']='sha256:'+'d'*64
        self.infra.append(copy.deepcopy(self.infra[0]))
        with self.assertRaises(ValueError):self.package()

    def test_bundle_tamper_extra_file_and_path_traversal_are_rejected(self):
        original=self.package()
        for kind in ['tamper','extra','traversal','duplicate']:
            path=self.root/(kind+'.zip')
            with zipfile.ZipFile(original) as src,zipfile.ZipFile(path,'w') as dst:
                for n in src.namelist():
                    data=src.read(n)
                    if kind=='tamper' and n=='compose.images.json':data=b'{}'
                    dst.writestr(n,data)
                if kind=='extra':dst.writestr('not-indexed.txt','unit')
                if kind=='traversal':dst.writestr('../escape','unit')
                if kind=='duplicate':dst.writestr('candidate.json',src.read('candidate.json'))
            with self.subTest(kind=kind),self.assertRaises(ValueError):rc.verify(path)

    def test_rehashed_but_forged_readiness_does_not_override_gate_failures(self):
        original=self.package(acceptance=False);path=self.root/'forged.zip'
        with zipfile.ZipFile(original) as z:files={n:z.read(n) for n in z.namelist()}
        candidate=json.loads(files['candidate.json']);candidate['releaseReady']=True;candidate['releaseBlockers']=[]
        files['candidate.json']=json.dumps(candidate).encode()
        index=json.loads(files['FILE_MANIFEST.json']);index['candidate.json']=hashlib.sha256(files['candidate.json']).hexdigest();files['FILE_MANIFEST.json']=json.dumps(index).encode()
        with zipfile.ZipFile(path,'w') as z:
            for n,data in files.items():z.writestr(n,data)
        with self.assertRaises(ValueError):rc.verify(path)

    def test_existing_output_is_never_overwritten(self):
        path=self.package();before=path.read_bytes()
        with self.assertRaises(FileExistsError):self.package()
        self.assertEqual(before,path.read_bytes())

    def test_wrong_image_source_remains_blocked_even_with_complete_gate_reports(self):
        self.candidate['images'][0]['sourceRevision']='e'*40
        result=rc.verify(self.package())
        self.assertFalse(result['releaseReady'])
        self.assertIn('Image source mismatch: api-gateway',result['releaseBlockers'])

    def test_unbuilt_candidate_can_be_reviewed_as_draft_but_not_deployed(self):
        self.candidate['images'][0]={'component':'api-gateway','status':'NOT_BUILT','imageId':None}
        result=rc.verify(self.package(acceptance=False))
        self.assertFalse(result['releaseReady'])
        self.assertIn('Image unavailable: api-gateway',result['releaseBlockers'])
        with zipfile.ZipFile(self.root/'candidate.zip') as z:
            self.assertNotIn('api-gateway',json.loads(z.read('compose.images.json'))['services'])

    def test_racing_archive_creation_does_not_delete_someone_elses_file(self):
        output=self.root/'candidate.zip'
        def race(*args,**kwargs):
            output.write_bytes(b'OTHER_PROCESS_EVIDENCE');raise FileExistsError()
        with patch.object(rc.zipfile,'ZipFile',side_effect=race),self.assertRaises(FileExistsError):self.package()
        self.assertEqual(b'OTHER_PROCESS_EVIDENCE',output.read_bytes())

    def test_extra_failed_check_is_not_silently_ignored(self):
        self.candidate['checks']['extra-regression']=copy.deepcopy(self.candidate['checks']['dotnet-build'])
        self.candidate['checks']['extra-regression']['status']='FAIL'
        self.assertFalse(rc.verify(self.package())['releaseReady'])


if __name__=='__main__':unittest.main()
