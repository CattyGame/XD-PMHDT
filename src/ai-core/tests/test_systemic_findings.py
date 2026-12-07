"""Scientific boundaries and data integrity for the independent research model."""
import hashlib
import importlib.util
import json
from pathlib import Path
import sys

import numpy as np
import pytest
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]


def module(name):
    path = ROOT / 'scripts' / (name + '.py')
    assert path.is_file(), f'Missing systemic model tool: {name}'
    spec = importlib.util.spec_from_file_location(name, path)
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


def test_record_split_never_separates_two_views():
    prepare = module('prepare_systemic_findings')
    records = [dict(id=str(n), labels={'stroke_history': int(n % 5 == 0)}) for n in range(100)]
    result = prepare.split_records(records, stratify='stroke_history')
    assert set(result) == {r['id'] for r in records}
    assert set(result.values()) == {'train', 'validation', 'test'}
    assert result == prepare.split_records(records, stratify='stroke_history')
    for split in ['train', 'validation', 'test']:
        labels = [r['labels']['stroke_history'] for r in records if result[r['id']] == split]
        assert 0 < sum(labels) < len(labels)


def test_missing_clinical_label_is_not_negative():
    prepare = module('prepare_systemic_findings')
    assert prepare.binary_label('Yes') == 1
    assert prepare.binary_label('No') == 0
    for value in [None, '', 'N/A']:
        assert prepare.binary_label(value) is None
    with pytest.raises(ValueError):
        prepare.binary_label('maybe')


def test_archive_paths_cannot_escape_workspace(tmp_path):
    prepare = module('prepare_systemic_findings')
    with pytest.raises(ValueError):
        prepare.safe_target(tmp_path, '../../outside.jpg')
    with pytest.raises(ValueError):
        prepare.safe_target(tmp_path, 'C:/outside.jpg')
    assert prepare.safe_target(tmp_path, 'FUNDUS/view.JPG').is_relative_to(tmp_path)


def test_geometry_preserves_aspect_and_rejects_empty_fundus():
    from app.systemic_findings import prepare_image
    image = Image.new('RGB', (160, 80), (100, 50, 20))
    processed = np.asarray(prepare_image(image))
    assert processed.shape == (224, 224, 3)
    assert (processed[:50] == 0).all()
    assert processed[112, 112, 0] == 100
    with pytest.raises(ValueError):
        prepare_image(Image.new('RGB', (160, 80)))


def test_threshold_is_selected_from_validation_only():
    train = module('train_systemic_findings')
    threshold = train.choose_threshold(np.array([0, 0, 1, 1]), np.array([.1, .2, .7, .9]))
    assert .2 < threshold <= .7
    with pytest.raises(ValueError):
        train.choose_threshold(np.array([0, 0]), np.array([.1, .2]))


def test_exported_linear_head_matches_fit_predictions():
    train = module('train_systemic_findings')
    from app.systemic_findings import score_head
    rng = np.random.default_rng(42)
    x = rng.normal(size=(80, 8))
    y = (x[:, 0] - x[:, 1] > 0).astype(int)
    head, scores = train.fit_head(x[:60], y[:60], x[60:], y[60:])
    assert np.allclose([score_head(row, head) for row in x[60:]], scores, atol=1e-7)
    assert head['training_count'] == 60
    assert np.allclose(head['mean'], x[:60].mean(axis=0))


def test_float32_feature_cache_keeps_exported_scores_identical():
    train = module('train_systemic_findings')
    from app.systemic_findings import score_head
    x = np.random.default_rng(42).normal(size=(80, 8)).astype(np.float32)
    y = (x[:, 0] - x[:, 1] > 0).astype(int)
    head, expected = train.fit_head(x[:60], y[:60], x[60:], y[60:])
    actual = np.array([score_head(row, head) for row in x[60:]])
    assert np.allclose(actual, expected, atol=1e-12, rtol=1e-12)


def test_no_model_signal_does_not_mean_healthy():
    from app.systemic_findings import describe_score
    result = describe_score('stroke_history', .1, .7)
    assert result['status'] == 'NO_MODEL_SIGNAL'
    assert result['physician_review_required'] is True
    assert result['clinical_risk_level'] is None
    assert 'loại trừ' in result['summary']
    with pytest.raises(ValueError):
        describe_score('stroke_history', float('nan'), .7)


def test_failed_holdout_does_not_produce_a_disease_suggestion():
    from app.systemic_findings import describe_score, research_evidence_available
    good = dict(roc_auc=.8, balanced_accuracy=.7, roc_auc_record_bootstrap_95ci=[.6, .95])
    evidence = {'test': dict(good, single_view=dict(good))}
    assert research_evidence_available(evidence)
    evidence['test']['single_view']['roc_auc_record_bootstrap_95ci'] = [.3, .95]
    assert evidence['test']['roc_auc_record_bootstrap_95ci'] == [.6, .95]
    assert not research_evidence_available(evidence)
    assert not research_evidence_available({})
    result = describe_score('stroke_history', .9, .5, evidence_available=False)
    assert result['status'] == 'INSUFFICIENT_EVIDENCE'
    assert result['score'] is None and result['threshold'] is None
    assert result['clinical_risk_level'] is None
    assert result['physician_review_required']


def test_cross_split_record_or_nonfinite_embedding_is_rejected():
    train = module('train_systemic_findings')
    rows = [dict(dataset='a', record_id='1', split='train'), dict(dataset='a', record_id='1', split='test')]
    with pytest.raises(ValueError):
        train.validate_training_inputs(rows, np.ones((2, 512)))
    rows[1]['record_id'] = '2'
    values = np.ones((2, 512)); values[1, 0] = np.nan
    with pytest.raises(ValueError):
        train.validate_training_inputs(rows, values)


def test_duplicate_pixels_across_records_are_rejected_before_fit():
    train = module('train_systemic_findings')
    rows = [dict(dataset='a', record_id='1', split='train', pixel_sha256='same'),
            dict(dataset='a', record_id='2', split='test', pixel_sha256='same')]
    with pytest.raises(ValueError, match='image'):
        train.validate_training_inputs(rows, np.ones((2, 512)))


def test_entire_duplicate_connected_family_is_quarantined():
    prepare = module('prepare_systemic_findings')
    def record(pid, split, pixels):
        return dict(id=pid, dataset='a', split=split, labels={'h': 0},
                    images=[{'pixel_sha256': value} for value in pixels])
    rows = [record('1', 'train', ['p']), record('2', 'train', ['p', 'q']),
            record('4', 'test', ['q', 'r']), record('3', 'test', ['r'])]
    retained, excluded = prepare.quarantine_duplicates(rows)
    assert not retained
    assert len(excluded) == 4


def test_bundle_hash_mismatch_is_rejected(tmp_path):
    from app.systemic_findings import load_bundle
    path = tmp_path / 'model.json'
    path.write_text(json.dumps({'schema': 'AURA_SYSTEMIC_FINDINGS_V1'}), encoding='utf-8')
    with pytest.raises(ValueError, match='SHA'):
        load_bundle(path, '0' * 64)


def test_changed_ret_metadata_is_rejected_before_image_extraction(tmp_path):
    prepare = module('prepare_systemic_findings')
    labels = tmp_path / 'different-labels.zip'; labels.write_bytes(b'not-the-inspected-source')
    root = tmp_path / 'images'
    with pytest.raises(ValueError, match='metadata SHA'):
        prepare.prepare_ret(tmp_path / 'archive.tar.gz', labels, root, {})
    assert not root.exists()


def test_nonfinite_head_and_clinical_scope_are_rejected(tmp_path):
    from app.systemic_findings import ENCODER_SHA256, GEOMETRY, load_bundle
    head = dict(mean=[0.] * 512, scale=[1.] * 512, weights=[0.] * 512, bias=0., threshold=.5)
    bundle = dict(schema='AURA_SYSTEMIC_FINDINGS_V1', geometry=GEOMETRY, research_only=True,
                  clinical_risk_available=False, heads={'stroke_history': head},
                  encoder={'file': 'encoder.pth', 'sha256': ENCODER_SHA256})
    path = tmp_path / 'model.json'
    head['weights'][0] = float('nan')
    path.write_text(json.dumps(bundle), encoding='utf-8')
    with pytest.raises(ValueError, match='Nonfinite'):
        load_bundle(path, hashlib.sha256(path.read_bytes()).hexdigest())
    head['weights'][0] = 0.
    bundle['clinical_risk_available'] = True
    path.write_text(json.dumps(bundle), encoding='utf-8')
    with pytest.raises(ValueError, match='scope'):
        load_bundle(path, hashlib.sha256(path.read_bytes()).hexdigest())


def test_predict_cli_closes_first_image_when_second_image_is_missing(tmp_path, monkeypatch):
    train = module('train_systemic_findings')
    path = tmp_path / 'good.png'; Image.new('RGB', (32, 32), 'red').save(path)
    opened = []
    original = Image.open
    def tracked_open(*args, **kwargs):
        image = original(*args, **kwargs); opened.append(image); return image
    monkeypatch.setattr(Image, 'open', tracked_open)
    monkeypatch.setattr(sys, 'argv', ['train', 'predict', '--model', str(tmp_path/'model.json'),
                                     '--sha256', '0'*64, '--images', str(path), str(tmp_path/'missing.png')])
    with pytest.raises(FileNotFoundError): train.main()
    assert opened and opened[0].fp is None
