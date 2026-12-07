"""RET-Amrita three-label research fine-tuning, nested CV and frozen V1 comparison."""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import random
import shutil
import sys
import time
import zipfile

import numpy as np
import torch
from PIL import Image, ImageOps

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
sys.path.insert(0, str(Path(__file__).resolve().parent))
from app.systemic_findings import ENCODER_SHA256, score_head, sha256_file
from prepare_systemic_findings import safe_target
from train_systemic_findings import atomic_json, bootstrap_auc, choose_threshold, fit_head, metrics

TARGETS = ('hypertension', 'coronary_artery_disease', 'stroke_history')
V1_SHA256 = '867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d'
CONFIG = dict(seed=42, size=384, batch_size=16, epochs=40, patience=8,
              backbone_lr=1e-5, head_lr=1e-4, weight_decay=1e-3, workers=2,
              trainable='layer4_and_fc', batchnorm='FROZEN', precision='FP32')


class Paused(Exception):
    pass


def training_plan(records):
    from sklearn.model_selection import StratifiedKFold, train_test_split
    lookup = {r['record_id']: r for r in records}
    if len(lookup) != len(records): raise ValueError('Duplicate clinical record ID.')
    if any(r['split'] not in ('train', 'validation', 'test') for r in records):
        raise ValueError('Unknown source split.')
    development = sorted(r['record_id'] for r in records if r['split'] != 'test')
    y = [lookup[n]['labels']['stroke_history'] for n in development]
    if set(y) != {0, 1} or min(y.count(0), y.count(1)) < 5:
        raise ValueError('Too few positive/negative records for stratification.')
    result = []
    for number, (a, b) in enumerate(StratifiedKFold(5, shuffle=True, random_state=42).split(development, y), 1):
        outer_train = [development[i] for i in a]
        inner_train, inner_val = train_test_split(outer_train, test_size=.2, random_state=42+number,
            stratify=[lookup[n]['labels']['stroke_history'] for n in outer_train])
        result.append(dict(name=f'fold{number}', train=sorted(inner_train), validation=sorted(inner_val),
                           evaluation=[development[i] for i in b], role='NESTED_OUTER_CV'))
    result.append(dict(name='final', role='HISTORICAL_COMPARISON', **{
        key: sorted(r['record_id'] for r in records if r['split'] == split)
        for key, split in [('train', 'train'), ('validation', 'validation'), ('evaluation', 'test')]}))
    for stage in result:
        for part in ['train', 'validation', 'evaluation']:
            if not stage[part]: raise ValueError('Empty training/evaluation partition.')
            for label in TARGETS:
                values = {lookup[n]['labels'].get(label) for n in stage[part]} - {None}
                if values != {0, 1}: raise ValueError('Each class is required in each partition.')
    return result


def weighted_bce(logits, truth, pos_weight):
    mask = torch.isfinite(truth)
    if not mask.any(): raise ValueError('Batch has no observed label.')
    if not torch.isfinite(logits).all() or not torch.isfinite(pos_weight).all():
        raise ValueError('Nonfinite logits/class weights.')
    valid = truth[mask]
    if ((valid != 0) & (valid != 1)).any(): raise ValueError('Labels must be binary or missing.')
    loss = torch.nn.functional.binary_cross_entropy_with_logits(logits, torch.nan_to_num(truth),
                                                               pos_weight=pos_weight, reduction='none')
    return loss[mask].mean()


def group_logits(values, image_record_ids, record_ids):
    values = np.asarray(values)
    if values.shape != (len(image_record_ids), 3) or not np.isfinite(values).all():
        raise ValueError('Malformed view predictions.')
    groups = {}
    for n, rid in enumerate(image_record_ids): groups.setdefault(rid, []).append(n)
    if set(groups) != set(record_ids): raise ValueError('Missing/unexpected record views.')
    return (np.array([values[groups[n]].mean(axis=0) for n in record_ids]),
            np.array([values[groups[n][0]] for n in record_ids]))


def paired_auc(truth, baseline, candidate):
    from sklearn.metrics import roc_auc_score
    truth, baseline, candidate = (np.asarray(v) for v in [truth, baseline, candidate])
    if not (truth.shape == baseline.shape == candidate.shape) or not np.isfinite([baseline, candidate]).all():
        raise ValueError('Unpaired/nonfinite comparison.')
    a, b = np.flatnonzero(truth == 0), np.flatnonzero(truth == 1)
    if not len(a) or not len(b): return dict(delta_auc=None, delta_auc_record_bootstrap_95ci=None)
    rng = np.random.default_rng(42)
    deltas = []
    for _ in range(500):
        ids = np.r_[rng.choice(a, len(a)), rng.choice(b, len(b))]
        deltas.append(roc_auc_score(truth[ids], candidate[ids])-roc_auc_score(truth[ids], baseline[ids]))
    return dict(delta_auc=float(roc_auc_score(truth, candidate)-roc_auc_score(truth, baseline)),
                delta_auc_record_bootstrap_95ci=np.quantile(deltas, [.025, .975]).tolist())


def save_checkpoint(path, value):
    path = Path(path); temporary = path.with_suffix('.tmp')
    torch.save(value, temporary); temporary.replace(path)


def load_checkpoint(path, signature):
    value = torch.load(path, map_location='cpu', weights_only=True)
    if value.get('signature') != signature: raise ValueError('Checkpoint signature differs from code/input/protocol.')
    return value


def safe_extract(path, target):
    with zipfile.ZipFile(path) as archive:
        entries = archive.infolist()
        if len(entries) > 20000 or sum(i.file_size for i in entries) > 8_000_000_000:
            raise ValueError('Unexpected archive size.')
        seen = set()
        for info in entries:
            output = safe_target(target, info.filename)
            key = str(output).casefold()
            if key in seen or ((info.external_attr >> 16) & 0o170000) == 0o120000:
                raise ValueError('Duplicate archive entry or link.')
            seen.add(key)
        for info in entries:
            if info.is_dir(): continue
            output = safe_target(target, info.filename); output.parent.mkdir(parents=True, exist_ok=True)
            with archive.open(info) as source, output.open('wb') as dest: shutil.copyfileobj(source, dest)


def verify_files(root, expected_manifest_sha=None):
    root = Path(root); path = root / 'FILE_MANIFEST.json'
    if expected_manifest_sha and sha256_file(path) != expected_manifest_sha:
        raise ValueError('Input FILE_MANIFEST SHA-256 mismatch.')
    values = json.loads(path.read_text(encoding='utf-8'))
    for name, expected in values.items():
        if sha256_file(safe_target(root, name)) != expected: raise ValueError('File SHA-256 mismatch: ' + name)
    return values


def restore_recovery(source, work):
    work = Path(work)
    if work.exists() and any(work.iterdir()): raise ValueError('Refusing to overwrite existing run with recovery.')
    source = Path(source)
    if source.is_file(): safe_extract(source, work)
    else: shutil.copytree(source, work, dirs_exist_ok=True)
    verify_files(work)
    if json.loads((work / 'RECOVERY_MANIFEST.json').read_text())['schema'] != 'AURA_RET_V2_RECOVERY_V1':
        raise ValueError('Not a RET-Amrita V2 recovery.')


def export_run(work, output, status, error):
    work, output = Path(work), Path(output)
    output.mkdir(parents=True, exist_ok=True)
    state = dict(schema='AURA_RET_AMRITA_V2', training_status=status, campaign_complete=status == 'COMPLETE',
                 runtime_promoted=False, export_succeeded=False, error=error,
                 clinical_validation=False, physician_review_required=True)
    atomic_json(output / 'AURA_RET_AMRITA_V2_STATUS.json', state)
    for kind in ['RECOVERY', 'RESULTS']:
        target = output / f'AURA_RET_AMRITA_V2_{kind}.zip'; temporary = target.with_suffix('.tmp')
        files = [p for p in work.rglob('*') if p.is_file() and p.name not in ('FILE_MANIFEST.json', 'RECOVERY_MANIFEST.json') and p.suffix != '.tmp']
        if kind == 'RESULTS':
            files = [p for p in files if p.suffix in ('.json', '.csv', '.py', '.md') or p.relative_to(work).as_posix() == 'final/model.pt']
        hashes = {p.relative_to(work).as_posix(): sha256_file(p) for p in files}
        marker = json.dumps(dict(schema='AURA_RET_V2_RECOVERY_V1', training_status=status)).encode()
        if kind == 'RECOVERY': hashes['RECOVERY_MANIFEST.json'] = hashlib.sha256(marker).hexdigest()
        with zipfile.ZipFile(temporary, 'w', compression=zipfile.ZIP_DEFLATED, compresslevel=1) as archive:
            for path in files: archive.write(path, path.relative_to(work).as_posix())
            if kind == 'RECOVERY': archive.writestr('RECOVERY_MANIFEST.json', marker)
            archive.writestr('FILE_MANIFEST.json', json.dumps(hashes, indent=2))
        temporary.replace(target)
        target.with_suffix('.zip.sha256').write_text(sha256_file(target) + '  ' + target.name + '\n')
    state['export_succeeded'] = True
    atomic_json(output / 'AURA_RET_AMRITA_V2_STATUS.json', state)
    print(json.dumps({'stage': 'EXPORTED', **state}), flush=True)


def seed_all(seed):
    random.seed(seed); np.random.seed(seed); torch.manual_seed(seed)
    if torch.cuda.is_available(): torch.cuda.manual_seed_all(seed)


def build_model(encoder, config=CONFIG):
    from torchvision.models import resnet34
    if sha256_file(encoder) != ENCODER_SHA256: raise ValueError('Encoder SHA-256 mismatch.')
    model = resnet34(weights=None)
    model.load_state_dict(torch.load(encoder, map_location='cpu', weights_only=True), strict=True)
    model.fc = torch.nn.Sequential(torch.nn.Dropout(.25), torch.nn.Linear(512, 3))
    for name, parameter in model.named_parameters():
        parameter.requires_grad_(name.startswith(('layer4.', 'fc.')))
    for layer in model.modules():
        if isinstance(layer, torch.nn.modules.batchnorm._BatchNorm):
            layer.requires_grad_(False)
    return model


class RecordImages(torch.utils.data.Dataset):
    def __init__(self, root, records, training, size):
        from torchvision import transforms as T
        self.root, self.training, self.size = Path(root), training, size
        self.items = [(r, None) for r in records] if training else [(r, image) for r in records for image in r['images']]
        self.augment = T.Compose([T.RandomHorizontalFlip(), T.RandomAffine(10, translate=(.03, .03)),
                                  T.ColorJitter(brightness=.1, contrast=.1, saturation=.05)])
        self.tensor = T.Compose([T.ToTensor(), T.Normalize([.485, .456, .406], [.229, .224, .225])])

    def __len__(self): return len(self.items)

    def __getitem__(self, index):
        row, view = self.items[index]
        if view is None: view = random.choice(row['images'])
        with Image.open(safe_target(self.root, view['path'])) as source:
            image = ImageOps.pad(ImageOps.exif_transpose(source).convert('RGB'), (self.size, self.size),
                                 method=Image.Resampling.BILINEAR, color=0)
        if self.training: image = self.augment(image)
        truth = torch.tensor([float('nan') if row['labels'].get(k) is None else row['labels'][k] for k in TARGETS], dtype=torch.float32)
        return self.tensor(image), truth, row['record_id']


def loader(root, records, training, config):
    return torch.utils.data.DataLoader(RecordImages(root, records, training, config['size']),
        batch_size=config['batch_size'], shuffle=training, num_workers=config['workers'],
        pin_memory=torch.cuda.is_available(), generator=torch.Generator().manual_seed(torch.initial_seed()))


def predict(model, root, records, device, config, deadline=float('inf')):
    model.eval(); values, ids = [], []
    with torch.inference_mode():
        for images, _, rid in loader(root, records, False, config):
            if time.monotonic() > deadline: raise Paused('Time budget reached during inference.')
            values.extend(model(images.to(device)).cpu().numpy()); ids.extend(rid)
    mean, single = group_logits(np.asarray(values), ids, [r['record_id'] for r in records])
    return [1 / (1 + np.exp(-np.clip(v, -80, 80))) for v in (mean, single)]


def truth_array(records):
    return np.asarray([[np.nan if r['labels'].get(k) is None else r['labels'][k] for k in TARGETS] for r in records])


def class_weights(records):
    values = truth_array(records)
    positive, negative = np.nansum(values, axis=0), np.nansum(1-values, axis=0)
    if min(positive.min(), negative.min()) <= 0: raise ValueError('Both training classes are required.')
    return torch.tensor(negative / positive, dtype=torch.float32)


def metric_columns(truth, scores, thresholds, intervals=False):
    results = {}
    for n, label in enumerate(TARGETS):
        keep = np.isfinite(truth[:, n]); cutoff = np.asarray(thresholds)
        threshold = cutoff[n] if cutoff.ndim == 1 else cutoff[keep, n]
        result = metrics(truth[keep, n], scores[keep, n], threshold)
        if intervals: result['roc_auc_record_bootstrap_95ci'] = bootstrap_auc(truth[keep, n], scores[keep, n])
        results[label] = result
    return results


def selection_score(truth, scores):
    from sklearn.metrics import roc_auc_score
    values = []
    for n in range(3):
        keep = np.isfinite(truth[:, n])
        if set(truth[keep, n]) != {0, 1}: raise ValueError('Inner validation requires both classes.')
        values.append(roc_auc_score(truth[keep, n], scores[keep, n]))
    return float(np.mean(values))


def threshold_array(truth, scores):
    return np.asarray([choose_threshold(truth[np.isfinite(truth[:, n]), n], scores[np.isfinite(truth[:, n]), n]) for n in range(3)])


def train_stage(bundle, records, stage, directory, signature, device, config, deadline):
    directory.mkdir(parents=True, exist_ok=True)
    by_id = {r['record_id']: r for r in records}
    train, validation = [[by_id[n] for n in stage[k]] for k in ['train', 'validation']]
    seed_all(config['seed'])
    base = build_model(bundle / 'baseline_v1/resnet34-imagenet-b627a593.pth', config).to(device)
    optimizer = torch.optim.AdamW([
        dict(params=[p for name, p in base.named_parameters() if name.startswith('layer4.') and p.requires_grad], lr=config['backbone_lr']),
        dict(params=[p for name, p in base.named_parameters() if name.startswith('fc.') and p.requires_grad], lr=config['head_lr'])],
        weight_decay=config['weight_decay'])
    scheduler = torch.optim.lr_scheduler.CosineAnnealingLR(optimizer, config['epochs'])
    last = directory / 'last.pt'
    state = dict(signature=signature, epoch=0, best_score=-1., best_epoch=0, stale=0, history=[], best_model=None)
    if last.is_file():
        state = load_checkpoint(last, signature); base.load_state_dict(state['model'], strict=True)
        optimizer.load_state_dict(state['optimizer']); scheduler.load_state_dict(state['scheduler'])
        print(json.dumps({'stage': 'RESUMED', 'run': stage['name'], 'epoch': state['epoch']}), flush=True)
    model = torch.nn.DataParallel(base) if device.type == 'cuda' and torch.cuda.device_count() > 1 else base
    weights = class_weights(train).to(device)
    for epoch in range(state['epoch'] + 1, config['epochs'] + 1):
        if state['stale'] >= config['patience']: break
        needed = max(300., state['history'][-1]['seconds'] * 1.3) if state['history'] else 300.
        if deadline - time.monotonic() < needed: raise Paused('Saving before next epoch exceeds session budget.')
        started = time.monotonic(); seed_all(config['seed'] + epoch)
        model.train()
        for layer in base.modules():
            if isinstance(layer, torch.nn.modules.batchnorm._BatchNorm): layer.eval()
        losses = []
        for step, (images, truth, _) in enumerate(loader(bundle, train, True, config), 1):
            if time.monotonic() > deadline: raise Paused('Budget reached; incomplete epoch will repeat.')
            optimizer.zero_grad(set_to_none=True)
            loss = weighted_bce(model(images.to(device)), truth.to(device), weights)
            if not torch.isfinite(loss): raise ValueError('Nonfinite training loss.')
            loss.backward(); torch.nn.utils.clip_grad_norm_([p for p in base.parameters() if p.requires_grad], 5., error_if_nonfinite=True)
            optimizer.step(); losses.append(float(loss.detach()))
            if step == 1 or step % 10 == 0:
                print(json.dumps({'stage': 'TRAIN_PROGRESS', 'run': stage['name'], 'epoch': epoch, 'step': step,
                                  'loss': losses[-1]}), flush=True)
        scores, _ = predict(model, bundle, validation, device, config, deadline)
        score = selection_score(truth_array(validation), scores)
        if score > state['best_score'] + 1e-8:
            state.update(best_score=score, best_epoch=epoch, stale=0,
                         best_model={k: v.detach().cpu().clone() for k, v in base.state_dict().items()})
        else: state['stale'] += 1
        scheduler.step()
        event = dict(epoch=epoch, loss=float(np.mean(losses)), inner_validation_macro_auc=score,
                     best_epoch=state['best_epoch'], seconds=time.monotonic()-started)
        state['history'].append(event)
        state.update(epoch=epoch, model=base.state_dict(), optimizer=optimizer.state_dict(), scheduler=scheduler.state_dict())
        save_checkpoint(last, state)
        atomic_json(directory / 'history.json', state['history'])
        print(json.dumps({'stage': 'EPOCH_SAVED', 'run': stage['name'], **event}), flush=True)
    base.load_state_dict(state['best_model'], strict=True)
    save_checkpoint(directory / 'model.pt', state['best_model'])
    scores, _ = predict(model, bundle, validation, device, config, deadline)
    cutoffs = threshold_array(truth_array(validation), scores)
    return model, state['best_epoch'], cutoffs


def baseline_vectors(bundle, records):
    values = np.load(bundle / 'baseline_v1/features.npy', allow_pickle=False)
    if values.shape != (sum(len(r['images']) for r in records), 512) or not np.isfinite(values).all():
        raise ValueError('V1 feature matrix does not match images.')
    means, singles, offset = {}, {}, 0
    for row in records:
        size = len(row['images']); means[row['record_id']] = values[offset:offset+size].mean(axis=0)
        singles[row['record_id']] = values[offset]; offset += size
    return means, singles


def baseline_stage(bundle, records, stage, vectors):
    means, singles = vectors; by_id = {r['record_id']: r for r in records}
    source = json.loads((bundle / 'baseline_v1/model.json').read_text())
    scores, single_scores, cutoffs = [], [], []
    for label in TARGETS:
        if stage['name'] == 'final': head = source['heads'][label]
        else:
            train, validation = [[by_id[n] for n in stage[k] if by_id[n]['labels'].get(label) is not None] for k in ['train', 'validation']]
            head, _ = fit_head(np.array([means[r['record_id']] for r in train]), np.array([r['labels'][label] for r in train]),
                              np.array([means[r['record_id']] for r in validation]), np.array([r['labels'][label] for r in validation]))
        scores.append([score_head(means[n], head) for n in stage['evaluation']])
        single_scores.append([score_head(singles[n], head) for n in stage['evaluation']]); cutoffs.append(head['threshold'])
    return np.array(scores).T, np.array(single_scores).T, np.array(cutoffs)


def comparison_report(truth, baseline, candidate, baseline_cutoffs, candidate_cutoffs):
    result = dict(baseline=metric_columns(truth, baseline, baseline_cutoffs, True),
                  candidate=metric_columns(truth, candidate, candidate_cutoffs, True), paired={})
    for n, label in enumerate(TARGETS):
        keep = np.isfinite(truth[:, n])
        result['paired'][label] = paired_auc(truth[keep, n], baseline[keep, n], candidate[keep, n])
    return result


def aggregate_oof(rows):
    truth = np.asarray([[r['truth'].get(k) for k in TARGETS] for r in rows], dtype=float)
    return {view: comparison_report(truth, np.array([r['baseline_'+view] for r in rows]),
        np.array([r['candidate_'+view] for r in rows]), np.array([r['baseline_thresholds'] for r in rows]),
        np.array([r['candidate_thresholds'] for r in rows])) for view in ['mean', 'single']}


def copy_run_source(bundle, work):
    for relative in ['scripts/train_ret_amrita_kaggle.py', 'scripts/train_systemic_findings.py',
                     'scripts/prepare_systemic_findings.py', 'app/systemic_findings.py', 'app/__init__.py']:
        target = Path(work) / 'source' / relative
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(Path(bundle) / relative, target)


def run(bundle, work, output, input_sha, hours=10.5):
    bundle, work, output = Path(bundle), Path(work), Path(output)
    started = time.monotonic(); work.mkdir(parents=True, exist_ok=True)
    status, error = 'FAILED', None
    try:
        verify_files(bundle, input_sha)
        if sha256_file(bundle / 'baseline_v1/model.json') != V1_SHA256: raise ValueError('Frozen V1 differs.')
        protocol = json.loads((bundle / 'PROTOCOL.json').read_text())
        if protocol['config'] != CONFIG: raise ValueError('Unsupported/mutated training configuration.')
        if hours <= 0 or hours > 10.5: raise ValueError('Session budget must be in (0, 10.5] hours.')
        if not torch.cuda.is_available(): raise ValueError('Select a Kaggle GPU accelerator before training.')
        records = json.loads((bundle / 'records.json').read_text())
        plan = training_plan(records)
        if plan != protocol['plan']: raise ValueError('Training split plan changed.')
        signature = hashlib.sha256((input_sha+json.dumps(plan, sort_keys=True)).encode()).hexdigest()
        config_path = work / 'RUN_CONFIG.json'
        if config_path.is_file() and json.loads(config_path.read_text())['signature'] != signature:
            raise ValueError('Existing work/recovery has a different input signature.')
        atomic_json(config_path, dict(signature=signature, config=CONFIG, input_manifest_sha256=input_sha,
            torch=torch.__version__, numpy=np.__version__, python=sys.version,
            gpu=[torch.cuda.get_device_name(n) for n in range(torch.cuda.device_count())], research_only=True,
            historical_test_already_seen=True, runtime_promoted=False))
        copy_run_source(bundle, work)
        atomic_json(work / 'PROTOCOL.json', protocol)
        vectors = baseline_vectors(bundle, records); by_id = {r['record_id']: r for r in records}
        all_predictions = []
        deadline = started + hours*3600 - 180
        for stage in plan:
            directory = work / stage['name']; done = directory / 'COMPLETE.json'
            stage_sig = signature + ':' + stage['name']
            if done.is_file():
                receipt = json.loads(done.read_text())
                if receipt['signature'] != stage_sig: raise ValueError('Completed fold signature mismatch.')
                for name, digest in receipt['files'].items():
                    if sha256_file(safe_target(directory, name)) != digest: raise ValueError('Completed fold file changed.')
                print(json.dumps({'stage': 'SKIP_VERIFIED_COMPLETE', 'run': stage['name']}), flush=True)
            else:
                model, epoch, cutoffs = train_stage(bundle, records, stage, directory, stage_sig,
                                                   torch.device('cuda'), CONFIG, deadline)
                evaluation = [by_id[n] for n in stage['evaluation']]; truth = truth_array(evaluation)
                mean, single = predict(model, bundle, evaluation, torch.device('cuda'), CONFIG, deadline)
                old_mean, old_single, old_cutoffs = baseline_stage(bundle, records, stage, vectors)
                report = dict(role=stage['role'], selected_epoch=epoch, thresholds=cutoffs.tolist(),
                    baseline_kind='FROZEN_V1' if stage['name']=='final' else 'V1_METHOD_REFIT_INNER_TRAIN_ONLY',
                    multiview=comparison_report(truth, old_mean, mean, old_cutoffs, cutoffs),
                    single_view=comparison_report(truth, old_single, single, old_cutoffs, cutoffs),
                    single_view_rule='LEXICOGRAPHICALLY_FIRST_FILENAME', clinical_validation=False,
                    baseline_raw_scores_may_be_withheld_by_V1_serving=True)
                rows = [dict(record_id=row['record_id'], truth=row['labels'], candidate_mean=mean[n].tolist(),
                             candidate_single=single[n].tolist(), baseline_mean=old_mean[n].tolist(),
                             baseline_single=old_single[n].tolist(), baseline_thresholds=old_cutoffs.tolist(),
                             candidate_thresholds=cutoffs.tolist()) for n, row in enumerate(evaluation)]
                atomic_json(directory / 'comparison.json', report); atomic_json(directory / 'predictions.json', rows)
                files = {name:sha256_file(directory / name) for name in ['model.pt', 'comparison.json', 'predictions.json', 'history.json']}
                atomic_json(done, dict(signature=stage_sig, files=files))
                (directory / 'last.pt').unlink(missing_ok=True)
                del model
                torch.cuda.empty_cache()
            all_predictions.extend(json.loads((directory / 'predictions.json').read_text()) if stage['name']!='final' else [])
        # OOF thresholds come from each fold's inner-validation, never the OOF outcomes.
        atomic_json(work / 'OOF_COMPARISON.json', aggregate_oof(all_predictions))
        atomic_json(work / 'FINAL_CANDIDATE.json', dict(schema='AURA_RET_AMRITA_CNN_V2', targets=TARGETS,
            model='final/model.pt', model_sha256=sha256_file(work / 'final/model.pt'), config=CONFIG,
            thresholds=json.loads((work / 'final/comparison.json').read_text())['thresholds'],
            research_only=True, clinical_validation=False, physician_review_required=True, runtime_promoted=False,
            scope='SOURCE_LABELS_NOT_FUTURE_EVENT_RISK', historical_test_already_seen=True,
            independence_limit='RECORD_ID grouping; independence of multiple records per person not established.',
            outputs_are_uncalibrated=True))
        status = 'COMPLETE'
    except Paused as exc:
        status, error = 'PARTIAL', str(exc)
        print(json.dumps({'stage': 'PAUSED', 'reason': error}), flush=True)
    except BaseException as exc:
        error = type(exc).__name__ + ': ' + str(exc)
        raise
    finally:
        atomic_json(work / 'SESSION.json', dict(training_status=status, error=error, seconds=time.monotonic()-started))
        export_run(work, output, status, error)
    return status


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--bundle', type=Path, required=True)
    parser.add_argument('--work', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--input-sha256', required=True)
    parser.add_argument('--hours', type=float, default=10.5)
    args = parser.parse_args()
    run(args.bundle, args.work, args.output, args.input_sha256, args.hours)
