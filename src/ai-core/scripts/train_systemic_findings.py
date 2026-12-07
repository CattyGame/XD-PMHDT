"""Extract once, fit source-specific research heads, export and run real images."""
from __future__ import annotations

import argparse
import collections
import hashlib
import io
import json
from pathlib import Path
import shutil
import sys
import time
import zipfile

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from app.systemic_findings import (ENCODER_SHA256, GEOMETRY, LABELS, SCHEMA,
                                   encode_image, load_encoder, predict_images, sha256_file)


def atomic_json(path, value):
    path = Path(path)
    temporary = path.with_suffix(path.suffix + '.tmp')
    temporary.write_text(json.dumps(value, indent=2, ensure_ascii=False, allow_nan=False), encoding='utf-8')
    temporary.replace(path)


def atomic_array(path, value):
    path = Path(path)
    temporary = path.with_suffix(path.suffix + '.tmp')
    with temporary.open('wb') as stream: np.save(stream, value, allow_pickle=False)
    temporary.replace(path)


def choose_threshold(labels, scores):
    from sklearn.metrics import roc_curve
    labels, scores = np.asarray(labels), np.asarray(scores)
    if len(set(labels.tolist())) != 2 or not np.isfinite(scores).all():
        raise ValueError('Threshold selection needs finite validation scores and both classes.')
    fpr, tpr, thresholds = roc_curve(labels, scores, drop_intermediate=False)
    valid = np.isfinite(thresholds) & (thresholds > 0) & (thresholds < 1)
    if not valid.any(): raise ValueError('No usable validation threshold.')
    positions = np.flatnonzero(valid)
    chosen = positions[np.argmax((tpr - fpr)[valid])]
    threshold = float(thresholds[chosen])
    lower = scores[scores < threshold]
    # An equivalent validation cut between scores avoids floating-point tie flips.
    return float((threshold + (lower.max() if len(lower) else 0.)) / 2)


def fit_head(x_train, y_train, x_validation, y_validation):
    from sklearn.linear_model import LogisticRegression
    from sklearn.preprocessing import StandardScaler
    # Match the portable float64 inference formula even for float32 feature caches.
    x_train, x_validation = np.asarray(x_train, dtype=np.float64), np.asarray(x_validation, dtype=np.float64)
    if set(y_train.tolist()) != {0, 1} or set(y_validation.tolist()) != {0, 1}:
        raise ValueError('Both training classes are required.')
    if not np.isfinite(x_train).all() or not np.isfinite(x_validation).all():
        raise ValueError('Nonfinite training/validation embedding.')
    scaler = StandardScaler().fit(x_train)
    classifier = LogisticRegression(C=.01, class_weight='balanced', solver='liblinear',
                                    random_state=42, max_iter=3000, tol=1e-7)
    classifier.fit(scaler.transform(x_train), y_train)
    if classifier.n_iter_.max() >= classifier.max_iter: raise ValueError('Classifier did not converge.')
    scores = classifier.predict_proba(scaler.transform(x_validation))[:, 1]
    head = dict(mean=scaler.mean_.tolist(), scale=scaler.scale_.tolist(),
                weights=classifier.coef_[0].tolist(), bias=float(classifier.intercept_[0]),
                threshold=choose_threshold(y_validation, scores), training_count=len(y_train),
                C=.01, class_weight='balanced', score_calibrated=False)
    return head, scores


def validate_training_inputs(rows, embeddings):
    if embeddings.shape != (len(rows), 512) or not np.isfinite(embeddings).all():
        raise ValueError('Malformed or nonfinite feature matrix.')
    seen, images = {}, {}
    for row in rows:
        key = (row['dataset'], row['record_id'])
        if key in seen and seen[key] != row['split']:
            raise ValueError('Clinical record leaks across splits.')
        seen[key] = row['split']
        digest = row.get('pixel_sha256')
        if digest:
            if digest in images and images[digest] != key:
                raise ValueError('Duplicate image shared by clinical records.')
            images[digest] = key


def metrics(labels, scores, threshold):
    from sklearn.metrics import average_precision_score, roc_auc_score
    labels, scores = np.asarray(labels, dtype=int), np.asarray(scores, dtype=float)
    if not len(labels) or not np.isfinite(scores).all(): raise ValueError('Missing/nonfinite evaluation data.')
    predicted = scores >= threshold
    tp = int(((labels == 1) & predicted).sum()); tn = int(((labels == 0) & ~predicted).sum())
    fp = int(((labels == 0) & predicted).sum()); fn = int(((labels == 1) & ~predicted).sum())
    both = len(set(labels.tolist())) == 2
    sensitivity = tp / (tp + fn) if tp + fn else None
    specificity = tn / (tn + fp) if tn + fp else None
    return dict(records=len(labels), positive=int(labels.sum()), negative=int((labels == 0).sum()),
                roc_auc=float(roc_auc_score(labels, scores)) if both else None,
                pr_auc=float(average_precision_score(labels, scores)) if both else None,
                positive_prevalence=float(labels.mean()), sensitivity=sensitivity, specificity=specificity,
                balanced_accuracy=(sensitivity + specificity) / 2 if both else None,
                accuracy=float((predicted == labels).mean()), tp=tp, tn=tn, fp=fp, fn=fn)


def bootstrap_auc(labels, scores):
    from sklearn.metrics import roc_auc_score
    labels, scores = np.asarray(labels), np.asarray(scores)
    positive, negative = np.flatnonzero(labels == 1), np.flatnonzero(labels == 0)
    if not len(positive) or not len(negative): return None
    rng = np.random.default_rng(42)
    values = []
    for _ in range(500):
        ids = np.r_[rng.choice(positive, len(positive)), rng.choice(negative, len(negative))]
        values.append(roc_auc_score(labels[ids], scores[ids]))
    return np.quantile(values, [.025, .975]).tolist()


def flattened(manifest):
    return [dict(image, dataset=r['dataset'], record_id=r['record_id'], split=r['split'], labels=r['labels'])
            for r in manifest['records'] for image in r['images']]


def extract(args):
    from PIL import Image
    manifest = json.loads(args.manifest.read_text(encoding='utf-8'))
    rows = flattened(manifest)
    args.cache.mkdir(parents=True, exist_ok=True)
    expected = dict(manifest_sha256=sha256_file(args.manifest), encoder_sha256=ENCODER_SHA256,
                    geometry=GEOMETRY, rows=len(rows), columns=512)
    meta = args.cache / 'CACHE.json'
    matrix_path = args.cache / 'features.npy'; done_path = args.cache / 'done.npy'
    if meta.exists():
        if json.loads(meta.read_text(encoding='utf-8')) != expected: raise ValueError('Stale feature cache: source/geometry/encoder changed.')
        matrix = np.load(matrix_path, mmap_mode='r+', allow_pickle=False)
        done = np.load(done_path, allow_pickle=False)
        if matrix.shape != (len(rows), 512) or done.shape != (len(rows),): raise ValueError('Malformed feature cache.')
    else:
        matrix = np.lib.format.open_memmap(matrix_path, mode='w+', dtype=np.float32, shape=(len(rows), 512))
        done = np.zeros(len(rows), dtype=bool); atomic_array(done_path, done)
        atomic_json(meta, expected)
    model = load_encoder(args.encoder, threads=args.threads)
    archives = {}
    started = time.monotonic(); completed = int(done.sum())
    print(json.dumps({'stage': 'FEATURE_START', 'images': len(rows), 'cached': completed, 'threads': args.threads}), flush=True)
    try:
        for index, row in enumerate(rows):
            if done[index]: continue
            if row['kind'] == 'zip':
                if row['path'] not in archives: archives[row['path']] = zipfile.ZipFile(row['path'])
                raw = archives[row['path']].read(row['member'])
            else: raw = Path(row['path']).read_bytes()
            if hashlib.sha256(raw).hexdigest() != row['sha256']: raise ValueError('Source image SHA-256 changed.')
            with Image.open(io.BytesIO(raw)) as image:
                matrix[index] = encode_image(model, image)
            done[index] = True; completed += 1
            if completed % 50 == 0 or completed == len(rows):
                matrix.flush(); atomic_array(done_path, done)
                print(json.dumps({'stage': 'FEATURE_PROGRESS', 'completed': completed, 'total': len(rows),
                                  'seconds': round(time.monotonic() - started, 1)}), flush=True)
    finally:
        matrix.flush(); atomic_array(done_path, done)
        for archive in archives.values(): archive.close()
    if not done.all(): raise ValueError('Incomplete feature extraction.')
    validate_training_inputs(rows, matrix)
    atomic_json(args.cache / 'FEATURE_COMPLETE.json', dict(expected, seconds=time.monotonic()-started,
                features_sha256=sha256_file(matrix_path), python=sys.version, numpy=np.__version__))
    print(json.dumps({'stage': 'FEATURE_COMPLETE', 'completed': completed}), flush=True)


def fit(args):
    from app.systemic_findings import score_head
    manifest = json.loads(args.manifest.read_text(encoding='utf-8'))
    rows = flattened(manifest)
    complete = json.loads((args.cache / 'FEATURE_COMPLETE.json').read_text(encoding='utf-8'))
    if complete['manifest_sha256'] != sha256_file(args.manifest) or complete['encoder_sha256'] != ENCODER_SHA256 or complete['geometry'] != GEOMETRY:
        raise ValueError('Feature evidence does not match source/encoder/geometry.')
    matrix_path = args.cache / 'features.npy'
    if sha256_file(matrix_path) != complete['features_sha256']: raise ValueError('Feature cache SHA-256 mismatch.')
    matrix = np.load(matrix_path, mmap_mode='r', allow_pickle=False)
    validate_training_inputs(rows, matrix)
    groups = collections.OrderedDict()
    for n, row in enumerate(rows): groups.setdefault((row['dataset'], row['record_id']), []).append(n)
    records = [dict(rows[indices[0]], vector=np.asarray(matrix[indices]).mean(axis=0), single=np.asarray(matrix[indices[0]])) for indices in groups.values()]
    args.output.mkdir(parents=True, exist_ok=True)
    heads, reports, predictions = {}, {}, []
    started = time.monotonic()
    for label in LABELS:
        selected = [r for r in records if r['labels'].get(label) is not None]
        if not selected: continue
        train = [r for r in selected if r['split'] == 'train']
        validation = [r for r in selected if r['split'] == 'validation']
        if not train or not validation: raise ValueError('Train/validation evidence is missing.')
        x, y = lambda data: np.asarray([r['vector'] for r in data]), lambda data: np.asarray([r['labels'][label] for r in data], dtype=int)
        head, _ = fit_head(x(train), y(train), x(validation), y(validation))
        report = dict(dataset=train[0]['dataset'], label=label, threshold_source='VALIDATION_ONLY', threshold=head['threshold'],
                      calibration='NOT_CALIBRATED', clinical_validation=False, evaluation_unit='RECORD_MEAN_OF_VIEWS',
                      single_view_selection='FIRST_MANIFEST_VIEW: ODIR left eye; RET lexicographically first filename. Not arbitrary-eye validation.', splits={})
        for split in sorted({r['split'] for r in selected}):
            split_rows = [r for r in selected if r['split'] == split]
            scores = np.asarray([score_head(r['vector'], head) for r in split_rows])
            single_scores = np.asarray([score_head(r['single'], head) for r in split_rows])
            values = metrics(y(split_rows), scores, head['threshold'])
            values['single_view'] = metrics(y(split_rows), single_scores, head['threshold'])
            if split.startswith('test'):
                values['roc_auc_record_bootstrap_95ci'] = bootstrap_auc(y(split_rows), scores)
                values['single_view']['roc_auc_record_bootstrap_95ci'] = bootstrap_auc(y(split_rows), single_scores)
                for row, score, single in zip(split_rows, scores, single_scores):
                    predictions.append(dict(dataset=row['dataset'], record_id=row['record_id'], split=split,
                                            label=label, truth=row['labels'][label], score=float(score), single_view_score=float(single)))
            report['splits'][split] = values
        head.update(dataset=report['dataset'], single_view_selection=report['single_view_selection'],
                    evaluation={k:v for k,v in report['splits'].items() if k.startswith('test')})
        heads[label] = head; reports[label] = report
        print(json.dumps({'stage': 'HEAD_TRAINED', 'label': label, 'splits': report['splits']}), flush=True)
    if not heads: raise ValueError('No source-supported heads were trained.')
    if sha256_file(args.encoder) != ENCODER_SHA256: raise ValueError('Encoder SHA-256 mismatch.')
    encoder_name = 'resnet34-imagenet-b627a593.pth'
    shutil.copyfile(args.encoder, args.output / encoder_name)
    bundle = dict(schema=SCHEMA, model_version='aura-systemic-findings-linear-v1', research_only=True,
                  clinical_risk_available=False, physician_review_required=True, geometry=GEOMETRY,
                  encoder=dict(file=encoder_name, sha256=ENCODER_SHA256, architecture='resnet34', feature_count=512),
                  heads=heads, training_manifest_sha256=complete['manifest_sha256'],
                  clinical_claim=False, runtime_promoted=False)
    atomic_json(args.output / 'model.json', bundle)
    atomic_json(args.output / 'training_report.json', dict(schema=SCHEMA, status='TRAINED_UNPROMOTED_RESEARCH_CANDIDATE',
                heads=reports, source_archives=manifest['sources'], excluded_records=manifest['excluded'],
                seed=42, selection='Fixed C=.01, train-only scaler; validation-only Youden threshold; test not used for fitting.',
                leakage_checks='No record shared by splits; exact-pixel duplicate records quarantined before splitting.',
                limitations=[manifest['independence_limit'], 'No clinical validation, prospective stroke outcome or calibrated disease probability.',
                             'One primary holdout evaluation; do not retune on this test. Small class counts need cautious interpretation.'],
                feature_extraction=complete, fitting_seconds=time.monotonic()-started))
    atomic_json(args.output / 'holdout_predictions.json', predictions)
    atomic_json(args.output / 'FILE_MANIFEST.json', {p.name: sha256_file(p) for p in args.output.iterdir() if p.is_file() and p.name != 'FILE_MANIFEST.json'})
    print(json.dumps({'stage': 'MODEL_COMPLETE', 'model': str(args.output / 'model.json'),
                      'sha256': sha256_file(args.output / 'model.json'), 'heads': list(heads)}), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest='command', required=True)
    for name in ['extract', 'fit']:
        command = sub.add_parser(name)
        command.add_argument('--manifest', type=Path, required=True)
        command.add_argument('--encoder', type=Path, required=True)
        command.add_argument('--cache', type=Path, required=True)
        if name == 'extract': command.add_argument('--threads', type=int, choices=range(1, 9), default=2)
        else: command.add_argument('--output', type=Path, required=True)
    command = sub.add_parser('predict')
    command.add_argument('--model', type=Path, required=True)
    command.add_argument('--sha256', required=True)
    command.add_argument('--images', type=Path, nargs='+', required=True)
    command.add_argument('--output', type=Path)
    args = parser.parse_args()
    if args.command == 'extract': extract(args)
    elif args.command == 'fit': fit(args)
    else:
        from PIL import Image
        images = []
        try:
            for path in args.images: images.append(Image.open(path))
            result = predict_images(args.model, args.sha256, images)
        finally:
            for image in images: image.close()
        if args.output: atomic_json(args.output, result)
        print(json.dumps(result, ensure_ascii=True, allow_nan=False), flush=True)


if __name__ == '__main__': main()
