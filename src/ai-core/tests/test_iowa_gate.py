"""Gate regressions use derived public metrics; external photos/GT stay outside Git."""
import copy
import hashlib
import json
import os
import shutil
import zipfile
from pathlib import Path

import pytest

from scripts import verify_iowa_gate as gate
from scripts import manage_w8_artifact_registry as registry


ROOT = Path(__file__).resolve().parents[3]
BASELINE = ROOT / 'docs/benchmarks/iowa40_baseline_20261207.json'


def policy(receipt, digest):
    return {
        'status': 'PASS_RESEARCH_WITH_LIMITATIONS', 'autoCloseAllowed': False,
        'iowaGatePassed': True, 'thresholdAbsBias': 0.02, 'clinicalValidation': False,
        'comparator': 'mean_observers',
        'evidence': {'path': 'docs/benchmarks/iowa40_baseline_20261207.json', 'sha256Raw': digest},
        'acceptance': {
            'decision': 'ACCEPTED_BY_PROJECT_OWNER',
            'source': 'EXPLICIT_USER_REPLY_IN_CURRENT_CHAT', 'date': '2026-12-07',
            'scope': 'COHORT_SPECIFIC_RESEARCH', 'retrospective': True,
            'totalCases': 40, 'measured': 35, 'unavailable': 5, 'coverage': 0.875,
            'receiptSha256': digest, 'reportSha256': receipt['private_full_report_sha256'],
            'outlierRetained': True, 'clinicalCertification': False,
        },
    }


@pytest.fixture
def inputs(tmp_path):
    raw = BASELINE.read_bytes()
    receipt = json.loads(raw)
    dest = tmp_path / BASELINE.relative_to(ROOT)
    dest.parent.mkdir(parents=True)
    dest.write_bytes(raw)
    for name in receipt['serving_core_source_files_verified']:
        relative = Path('src/ai-core/app/services') / name
        target = tmp_path / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / relative, target)
    decision = policy(receipt, hashlib.sha256(raw).hexdigest())
    current = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    binding = current['scientificGateScrum373'].get('sourceRevalidation')
    if binding is not None:
        shutil.copyfile(ROOT / binding['path'], tmp_path / binding['path'])
        decision['sourceRevalidation'] = copy.deepcopy(binding)
    return tmp_path, receipt, decision


def verify(inputs, **kwargs):
    root, receipt, decision = inputs
    return gate.verify_iowa_gate(decision, root=root,
                                 artifact_hashes=receipt['artifacts_sha256'], **kwargs)


def replace_receipt(inputs, change):
    root, receipt, decision = inputs
    change(receipt)
    raw = (json.dumps(receipt, indent=2) + '\n').encode()
    (root / decision['evidence']['path']).write_bytes(raw)
    digest = hashlib.sha256(raw).hexdigest()
    decision['evidence']['sha256Raw'] = digest
    decision['acceptance']['receiptSha256'] = digest


def test_accepted_frozen_receipt_is_not_a_fresh_private_benchmark(inputs):
    result = verify(inputs)
    assert result['ok'] is True, result
    assert result['status'] == 'PASS_RESEARCH_WITH_LIMITATIONS'
    assert result['evidenceVerification'] == 'FROZEN_PUBLIC_RECEIPT_ONLY'
    assert result['freshBenchmarkExecuted'] is False
    assert result['clinicalValidation'] is False
    assert result['measured'] == 35 and result['unavailable'] == 5
    assert result['coverage'] == .875


@pytest.mark.parametrize('change', [
    lambda p: p.update(thresholdAbsBias=.03),
    lambda p: p.update(comparator='observer_1'),
    lambda p: p.update(autoCloseAllowed=True),
    lambda p: p.update(clinicalValidation=True),
    lambda p: p['acceptance'].update(decision='PENDING'),
    lambda p: p['acceptance'].update(retrospective=False),
    lambda p: p['acceptance'].update(measured=40),
    lambda p: p['acceptance'].update(coverage=1),
    lambda p: p['acceptance'].update(outlierRetained=False),
    lambda p: p['acceptance'].update(clinicalCertification=True),
])
def test_cannot_relax_or_rewrite_accepted_scope(inputs, change):
    change(inputs[2])
    assert verify(inputs)['ok'] is False


@pytest.mark.parametrize('change', [
    lambda r: r.update(measured=40),
    lambda r: r.update(coverage=1),
    lambda r: r.update(outlier_removed=True),
    lambda r: r.update(calibration_on_iowa=True),
    lambda r: r.update(clinical_validation=True),
    lambda r: r.update(reference_or_images_redistributed=True),
    lambda r: r.update(serving_artifact_hashes_match=False),
    lambda r: r.update(source_files_changed_during_run=['avr_service.py']),
    lambda r: r['agreement']['versus_mean_observers'].update(bias=.021),
    lambda r: r['agreement']['versus_mean_observers'].update(bias=float('nan')),
    lambda r: r['agreement']['versus_mean_observers'].update(pairs=True),
    lambda r: r['agreement']['versus_mean_observers'].update(mae=0),
    lambda r: r['unavailable_cases'].append(copy.deepcopy(r['unavailable_cases'][0])),
    lambda r: r.update(records=[{'reference_observers': [0.6, 0.7]}]),
])
def test_semantic_forgery_fails_even_when_file_hash_is_updated(inputs, change):
    replace_receipt(inputs, change)
    assert verify(inputs)['ok'] is False


def test_receipt_changed_without_approval_fails(inputs):
    root, _, decision = inputs
    path = root / decision['evidence']['path']
    path.write_bytes(path.read_bytes() + b' ')
    assert verify(inputs)['ok'] is False


def test_public_evidence_cannot_escape_checkout(inputs):
    inputs[2]['evidence']['path'] = '../outside.json'
    assert verify(inputs)['ok'] is False


def test_wrong_active_model_or_changed_core_source_fails(inputs):
    root, receipt, decision = inputs
    hashes = dict(receipt['artifacts_sha256'], **{'runtime.json': '0' * 64})
    assert gate.verify_iowa_gate(decision, root=root, artifact_hashes=hashes)['ok'] is False
    with (root / 'src/ai-core/app/services/avr_service.py').open('ab') as stream:
        stream.write(b'\n# modified measurement\n')
    assert verify(inputs)['ok'] is False


def test_private_mode_cannot_silently_fall_back_to_metadata(inputs, tmp_path):
    result = verify(inputs, evidence_root=tmp_path / 'missing')
    assert result['ok'] is False


def test_synthetic_agreement_preserves_signed_bias_and_absolute_error():
    result = gate.agreement([.8, .4], [.6, .6])
    assert result['bias'] == pytest.approx(0)
    assert result['mae'] == pytest.approx(.2)
    assert result['rmse'] == pytest.approx(.2)
    with pytest.raises(ValueError):
        gate.agreement([float('nan'), .4], [.6, .6])


def test_observed_high_ratio_is_not_hidden_by_knudtson_clamping():
    from app.services.avr_service import compute_knudtson_crae, compute_knudtson_crve
    # Machine-derived calibers only; these are not expert labels or a clinical reference.
    crae = compute_knudtson_crae([34, 25, 24.75, 20.25, 19.75, 19.75])
    crve = compute_knudtson_crve([22.25, 19.75, 14.25, 12.125, 10, 8.25])
    assert crae == 42.458 and crve == 32.718
    assert crae / crve == pytest.approx(1.2976954581575888)


def test_private_report_tampering_is_checked_before_photo_replay(inputs, tmp_path):
    private = tmp_path / 'private'
    (private / 'baseline').mkdir(parents=True)
    (private / 'baseline/report.json').write_text('{}', encoding='utf-8')
    result = verify(inputs, evidence_root=private, artifact_root=tmp_path, archive_path=tmp_path / 'archive.zip')
    assert result['ok'] is False
    assert 'report SHA' in result['errors'][0]


def test_real_iowa_private_evidence_if_configured():
    evidence = os.environ.get('AURA_IOWA_EVIDENCE_ROOT')
    if not evidence:
        pytest.skip('External Iowa photos/GT not supplied; metadata tests are separate.')
    data = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    receipt = json.loads(BASELINE.read_bytes())
    result = gate.verify_iowa_gate(
        data['scientificGateScrum373'], root=ROOT, artifact_hashes=receipt['artifacts_sha256'],
        evidence_root=Path(evidence), artifact_root=Path(os.environ['AURA_IOWA_ARTIFACT_ROOT']),
        archive_path=Path(os.environ['AURA_IOWA_ARCHIVE']),
    )
    assert result['ok'] is True, result
    assert result['evidenceVerification'] == 'PRIVATE_EVIDENCE_VERIFIED'
    assert result['freshBenchmarkExecuted'] is False


def test_current_registry_resolves_new_gate_without_rewriting_history():
    result = registry.verify_current_serving_registry()
    assert result['ok'] is True, result
    assert result['scientificGateStatus'] == 'PASS_RESEARCH_WITH_LIMITATIONS'
    old = json.loads((ROOT / 'docs/benchmarks/w8_current_serving_registry_v1.1.json').read_bytes())
    assert old['scientificGateScrum373']['status'] == 'OPEN_NOT_PASSED'


def test_repro_pack_contains_only_verified_public_iowa_metadata(tmp_path):
    target = tmp_path / 'pack.zip'
    registry.build_reproducibility_pack(target, profile='current')
    with zipfile.ZipFile(target) as archive:
        names = archive.namelist()
        assert 'docs/benchmarks/w8_current_serving_registry_v1.2.json' in names
        assert 'docs/benchmarks/iowa40_baseline_20261207.json' in names
        assert 'docs/benchmarks/iowa40_source_revalidation_20261208.json' in names
        assert not any(name.endswith(('GT.txt', '.jpg', '.npz', '.safetensors')) for name in names)
    raw = tmp_path / 'raw'
    raw.mkdir()
    (raw / 'iowa40-reference.txt').write_text('not distributable', encoding='utf-8')
    with pytest.raises(registry.ArtifactVerificationError):
        registry.build_reproducibility_pack(tmp_path / 'bad.zip', profile='current', extra_source_dir=raw)


def test_current_registry_rejects_unapproved_gate_or_predecessor(monkeypatch):
    data = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    data['scientificGateScrum373']['acceptance']['decision'] = 'PENDING'
    from test_current_artifact_handoff import virtual_registry
    assert registry.verify_current_serving_registry(virtual_registry(monkeypatch, data))['ok'] is False
    data = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    data['previousServingRegistry']['path'] = '../outside.json'
    assert registry.verify_current_serving_registry(virtual_registry(monkeypatch, data))['ok'] is False


def add_source_revalidation(inputs):
    root, receipt, decision = inputs
    proof = {
        'schema': 'AURA_IOWA40_SOURCE_REVALIDATION_V1',
        'status': 'IDENTICAL_CASE_OUTPUTS',
        'baseline_receipt_sha256': decision['evidence']['sha256Raw'],
        'baseline_report_sha256': receipt['private_full_report_sha256'],
        'revalidated_report_sha256': '2' * 64,
        'artifacts_sha256': receipt['artifacts_sha256'],
        'reference_file_sha256': receipt['reference_file_sha256'],
        'agreement': receipt['agreement'],
        'clinical_validation': False,
        'calibration_on_iowa': False,
        'outlier_removed': False,
        'reference_or_images_redistributed': False,
        'serving_core_source_files_verified': {
            name: gate.digest(root / 'src/ai-core/app/services' / name)
            for name in receipt['serving_core_source_files_verified']
        },
        'case_fingerprints': [
            {'case_id': f'image{i}', 'baseline_sha256': '1' * 64, 'revalidated_sha256': '1' * 64}
            for i in range(1, 41)
        ],
    }
    binding = {'path': 'docs/benchmarks/iowa40_source_revalidation_20261208.json'}
    decision['sourceRevalidation'] = binding
    save_source_revalidation(inputs, proof)
    return proof


def save_source_revalidation(inputs, proof):
    root, _, decision = inputs
    binding = decision['sourceRevalidation']
    raw = (json.dumps(proof, indent=2) + '\n').encode()
    (root / binding['path']).write_bytes(raw)
    binding['sha256Raw'] = hashlib.sha256(raw).hexdigest()


def test_source_refresh_needs_identical_case_outputs_and_keeps_accepted_receipt(inputs):
    original_receipt = inputs[1].copy()
    proof = add_source_revalidation(inputs)
    result = verify(inputs)
    assert result['ok'], result
    assert result['sourceRevalidated'] is True
    assert result['freshBenchmarkExecuted'] is False
    assert inputs[1] == original_receipt


@pytest.mark.parametrize('change', [
    lambda p: p.update(status='PARTIAL'),
    lambda p: p.update(baseline_receipt_sha256='0' * 64),
    lambda p: p.update(baseline_report_sha256='0' * 64),
    lambda p: p.update(reference_file_sha256='0' * 64),
    lambda p: p.update(clinical_validation=True),
    lambda p: p.update(calibration_on_iowa=True),
    lambda p: p.update(outlier_removed=True),
    lambda p: p.update(reference_or_images_redistributed=True),
    lambda p: p['artifacts_sha256'].update(**{'runtime.json': '0' * 64}),
    lambda p: p['case_fingerprints'].pop(),
    lambda p: p['case_fingerprints'][0].update(case_id='image2'),
    lambda p: p['case_fingerprints'][0].update(revalidated_sha256='3' * 64),
    lambda p: p['serving_core_source_files_verified'].update(**{'frangi_service.py': '0' * 64}),
    lambda p: p.update(records=[{'raw_reference': .7}]),
    lambda p: p.update(unrelated_payload={'token': 'synthetic-only'}),
])
def test_source_refresh_cannot_rewrite_outcomes_or_weaken_provenance(inputs, change):
    proof = add_source_revalidation(inputs)
    change(proof)
    save_source_revalidation(inputs, proof)
    assert verify(inputs)['ok'] is False
