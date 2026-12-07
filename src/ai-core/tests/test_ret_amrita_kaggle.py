"""Leakage, missing labels, recovery and portable Kaggle artifacts."""
import importlib.util
import json
from pathlib import Path
import sys
import zipfile

import numpy as np
import pytest

SCRIPTS = Path(__file__).resolve().parents[1] / 'scripts'


def module(name):
    path = SCRIPTS / (name + '.py')
    assert path.is_file(), f'Missing Kaggle tool: {name}'
    sys.path.insert(0, str(SCRIPTS))
    spec = importlib.util.spec_from_file_location(name, path)
    value = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(value)
    return value


def records():
    return [dict(record_id=str(n), split='train' if n < 80 else 'validation' if n < 100 else 'test',
                 labels=dict(hypertension=n % 2, coronary_artery_disease=int(n % 3 == 0),
                             stroke_history=int(n % 5 == 0)), images=[])
            for n in range(120)]


def test_nested_folds_keep_historical_test_out_and_outer_not_used_for_selection():
    trainer = module('train_ret_amrita_kaggle')
    rows = records(); plan = trainer.training_plan(rows)
    assert len(plan) == 6
    seen = []
    for fold in plan[:5]:
        a, b, c = (set(fold[k]) for k in ['train', 'validation', 'evaluation'])
        assert a.isdisjoint(b) and a.isdisjoint(c) and b.isdisjoint(c)
        assert a | b | c == {str(n) for n in range(100)}
        seen.extend(fold['evaluation'])
    assert sorted(seen, key=int) == [str(n) for n in range(100)]
    assert set(plan[-1]['train']) == {str(n) for n in range(80)}
    assert set(plan[-1]['validation']) == {str(n) for n in range(80, 100)}
    assert set(plan[-1]['evaluation']) == {str(n) for n in range(100, 120)}
    assert plan == trainer.training_plan(rows)


def test_duplicate_record_or_insufficient_positive_class_is_rejected():
    trainer = module('train_ret_amrita_kaggle')
    rows = records()
    with pytest.raises(ValueError, match='Duplicate'):
        trainer.training_plan(rows + [rows[0]])
    for row in rows: row['labels']['stroke_history'] = 0
    with pytest.raises(ValueError, match='class|positive|stratif',):
        trainer.training_plan(rows)


def test_missing_label_has_no_loss_or_gradient_and_weights_use_records():
    trainer = module('train_ret_amrita_kaggle')
    import torch
    logits = torch.zeros((2, 3), requires_grad=True)
    truth = torch.tensor([[1., float('nan'), 0.], [0., float('nan'), 1.]])
    loss = trainer.weighted_bce(logits, truth, torch.tensor([1., 100., 1.]))
    assert float(loss.detach()) == pytest.approx(np.log(2))
    loss.backward()
    assert logits.grad[:, 1].abs().sum() == 0
    assert torch.isfinite(logits.grad).all()
    with pytest.raises(ValueError):
        trainer.weighted_bce(logits, torch.full((2, 3), float('nan')), torch.ones(3))


def test_multiview_averages_logits_per_record_and_single_view_is_first():
    trainer = module('train_ret_amrita_kaggle')
    means, singles = trainer.group_logits(np.array([[0., 2., 4.], [2., 4., 6.], [-2., 0., 2.]]),
                                         ['a', 'a', 'b'], ['b', 'a'])
    assert np.array_equal(means, [[-2, 0, 2], [1, 3, 5]])
    assert np.array_equal(singles, [[-2, 0, 2], [0, 2, 4]])
    with pytest.raises(ValueError):
        trainer.group_logits(np.zeros((1, 3)), ['a'], ['a', 'missing'])


def test_pairing_bootstrap_uses_same_records_and_does_not_hide_worse_auc():
    trainer = module('train_ret_amrita_kaggle')
    truth = np.array([0, 0, 0, 1, 1, 1])
    result = trainer.paired_auc(truth, np.array([.1, .2, .3, .7, .8, .9]),
                                np.array([.9, .8, .7, .3, .2, .1]))
    assert result['delta_auc'] == -1
    assert result['delta_auc_record_bootstrap_95ci'] == [-1, -1]


def test_recovery_signature_and_file_integrity_are_required(tmp_path):
    trainer = module('train_ret_amrita_kaggle')
    import torch
    path = tmp_path / 'last.pt'
    trainer.save_checkpoint(path, {'signature': 'input-code-A', 'epoch': 2, 'model': {'a': torch.ones(2)}})
    assert trainer.load_checkpoint(path, 'input-code-A')['epoch'] == 2
    with pytest.raises(ValueError, match='signature'):
        trainer.load_checkpoint(path, 'input-code-B')
    path.write_bytes(b'truncated checkpoint')
    with pytest.raises(Exception):
        trainer.load_checkpoint(path, 'input-code-A')


def test_archive_cannot_escape_and_recovery_hash_is_checked(tmp_path):
    trainer = module('train_ret_amrita_kaggle')
    path = tmp_path / 'bad.zip'
    with zipfile.ZipFile(path, 'w') as archive:
        archive.writestr('../outside.txt', 'bad')
    with pytest.raises(ValueError):
        trainer.safe_extract(path, tmp_path / 'out')
    assert not (tmp_path / 'outside.txt').exists()
    root = tmp_path / 'files'; root.mkdir()
    (root / 'data.txt').write_text('changed')
    (root / 'FILE_MANIFEST.json').write_text(json.dumps({'data.txt': '0' * 64}))
    with pytest.raises(ValueError, match='SHA'):
        trainer.verify_files(root)


def test_partial_and_failed_exports_never_claim_training_complete(tmp_path):
    trainer = module('train_ret_amrita_kaggle')
    work = tmp_path / 'work'; work.mkdir()
    (work / 'checkpoint.txt').write_text('progress')
    output = tmp_path / 'output'; output.mkdir()
    trainer.export_run(work, output, status='PARTIAL', error=None)
    result = json.loads((output / 'AURA_RET_AMRITA_V2_STATUS.json').read_text())
    assert result['training_status'] == 'PARTIAL' and result['export_succeeded'] is True
    assert result['runtime_promoted'] is False and result['campaign_complete'] is False
    with zipfile.ZipFile(output / 'AURA_RET_AMRITA_V2_RECOVERY.zip') as archive:
        assert archive.testzip() is None
        assert 'RECOVERY_MANIFEST.json' in archive.namelist()
        assert 'FILE_MANIFEST.json' in archive.namelist()
    trainer.export_run(work, output, status='FAILED', error='training exception')
    assert json.loads((output / 'AURA_RET_AMRITA_V2_STATUS.json').read_text())['training_status'] == 'FAILED'


def test_notebook_is_portable_and_has_executable_cells():
    builder = module('package_ret_amrita_kaggle')
    notebook = builder.make_notebook('a' * 64)
    assert notebook['nbformat'] == 4
    code = [c for c in notebook['cells'] if c['cell_type'] == 'code']
    assert code
    for cell in code: compile(''.join(cell['source']), '<notebook>', 'exec')


def test_exported_source_imports_without_original_input_or_repository(tmp_path):
    import subprocess
    trainer = module('train_ret_amrita_kaggle')
    bundle = tmp_path / 'bundle'
    import shutil
    (bundle / 'scripts').mkdir(parents=True); (bundle / 'app').mkdir()
    for name in ['train_ret_amrita_kaggle.py', 'train_systemic_findings.py', 'prepare_systemic_findings.py']:
        shutil.copyfile(SCRIPTS / name, bundle / 'scripts' / name)
    shutil.copyfile(SCRIPTS.parent / 'app/systemic_findings.py', bundle / 'app/systemic_findings.py')
    (bundle / 'app/__init__.py').write_text('')
    work = tmp_path / 'work'; work.mkdir()
    trainer.copy_run_source(bundle, work)
    output = tmp_path / 'export'
    trainer.export_run(work, output, 'PARTIAL', None)
    restored = tmp_path / 'restored'
    trainer.safe_extract(output / 'AURA_RET_AMRITA_V2_RESULTS.zip', restored)
    code = 'import sys; sys.path.insert(0,sys.argv[1]); import train_ret_amrita_kaggle; print("PORTABLE_IMPORT_OK")'
    result = subprocess.run([sys.executable, '-I', '-c', code, str(restored / 'source/scripts')],
                            cwd=tmp_path, capture_output=True, text=True, timeout=90)
    assert result.returncode == 0, result.stderr
    assert 'PORTABLE_IMPORT_OK' in result.stdout


def test_oof_missing_labels_remain_unknown_in_final_comparison():
    trainer = module('train_ret_amrita_kaggle')
    rows = [dict(truth={k: value for k in trainer.TARGETS},
                 baseline_mean=[.5]*3, baseline_single=[.5]*3,
                 candidate_mean=[score]*3, candidate_single=[score]*3,
                 baseline_thresholds=[.5]*3, candidate_thresholds=[.5]*3)
            for value, score in [(0, .1), (1, .9), (None, .1)]]
    result = trainer.aggregate_oof(rows)
    assert result['mean']['candidate']['stroke_history']['records'] == 2
    assert result['mean']['candidate']['stroke_history']['tp'] == 1
    assert result['single']['candidate']['hypertension']['tn'] == 1


def test_fully_observed_source_labels_train_as_float_without_missing_values(tmp_path):
    import torch
    from PIL import Image
    trainer = module('train_ret_amrita_kaggle')
    Image.new('RGB', (32, 32), (100, 50, 30)).save(tmp_path / 'image.png')
    row = dict(record_id='a', images=[dict(path='image.png')],
               labels=dict(hypertension=0, coronary_artery_disease=1, stroke_history=0))
    image, truth, _ = trainer.RecordImages(tmp_path, [row], True, 32)[0]
    assert truth.dtype == torch.float32
    logits = torch.zeros((1, 3), requires_grad=True)
    loss = trainer.weighted_bce(logits, truth[None], torch.ones(3))
    loss.backward()
    assert torch.isfinite(logits.grad).all()
    assert trainer.class_weights([dict(labels=dict(hypertension=1, coronary_artery_disease=0, stroke_history=1)),
                                  dict(labels=dict(hypertension=0, coronary_artery_disease=1, stroke_history=0)),
                                  dict(labels=dict(hypertension=0, coronary_artery_disease=1, stroke_history=0))]).tolist() == [2., .5, 2.]
