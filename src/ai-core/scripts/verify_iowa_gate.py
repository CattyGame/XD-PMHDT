"""Verify the owner's cohort-specific research acceptance; never rerun or invent inference."""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import re
import statistics
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CURRENT_REGISTRY = ROOT / 'docs/benchmarks/w8_current_serving_registry_v1.2.json'
STATUS = 'PASS_RESEARCH_WITH_LIMITATIONS'
MODEL_FILES = ('runtime.json', 'model.safetensors', 'lunetv2_odc.onnx')
CASE_IDS = {f'image{i}' for i in range(1, 41)}
PUBLIC_RECEIPT_PATH = 'docs/benchmarks/iowa40_baseline_20261207.json'


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def read_json(path):
    def reject(value):
        raise ValueError('Nonfinite JSON value: ' + value)
    return json.loads(Path(path).read_text(encoding='utf-8-sig'), parse_constant=reject)


def local_file(root, relative):
    require(isinstance(relative, str) and relative and '\\' not in relative, 'Invalid evidence path.')
    path = Path(relative)
    require(not path.is_absolute() and '..' not in path.parts, 'Evidence path must stay inside its root.')
    path = (root / path).resolve()
    require(path.is_relative_to(root.resolve()), 'Evidence symlink escapes its root.')
    return path


def finite(value):
    return type(value) in (int, float) and math.isfinite(value)


def close(left, right):
    return finite(left) and finite(right) and math.isclose(left, right, rel_tol=1e-10, abs_tol=1e-12)


def agreement(predictions, references):
    errors = [p - r for p, r in zip(predictions, references, strict=True)]
    require(len(errors) > 1 and all(finite(x) for x in errors), 'Invalid measurement pairs.')
    bias, sd = statistics.fmean(errors), statistics.stdev(errors)
    return dict(pairs=len(errors), bias=bias, mae=statistics.fmean(map(abs, errors)),
                rmse=math.sqrt(statistics.fmean(x * x for x in errors)),
                median_absolute_error=statistics.median(map(abs, errors)), difference_sd=sd,
                limits_of_agreement_95=[bias - 1.96 * sd, bias + 1.96 * sd])


def measurement_fingerprint(record):
    fields = ('case_id', 'image_sha256', 'native_size', 'quality_accepted', 'quality',
              'measurement_available', 'predicted_avr', 'crae_px', 'crve_px', 'reason',
              'optic_disc', 'measurement', 'reference')
    raw = json.dumps({key: record.get(key) for key in fields}, sort_keys=True,
                     separators=(',', ':'), allow_nan=False).encode()
    return hashlib.sha256(raw).hexdigest()


def verify_source_revalidation(binding, receipt, receipt_sha256, root):
    require(binding['path'] == 'docs/benchmarks/iowa40_source_revalidation_20261208.json',
            'Unexpected source revalidation metadata path.')
    path = local_file(root, binding['path'])
    require(digest(path) == binding['sha256Raw'], 'Source revalidation SHA mismatch.')
    proof = read_json(path)
    require(proof['schema'] == 'AURA_IOWA40_SOURCE_REVALIDATION_V1' and
            proof['status'] == 'IDENTICAL_CASE_OUTPUTS', 'Incomplete source revalidation.')
    allowed = {'schema', 'date', 'status', 'scope', 'baseline_receipt_sha256', 'baseline_report_sha256',
               'revalidated_report_sha256', 'artifacts_sha256', 'reference_file_sha256', 'agreement',
               'clinical_validation', 'calibration_on_iowa', 'outlier_removed', 'reference_or_images_redistributed',
               'serving_core_source_files_verified', 'case_fingerprints'}
    require(set(proof) <= allowed, 'Only derived metadata may enter public source revalidation.')
    require(proof['baseline_receipt_sha256'] == receipt_sha256 and
            proof['baseline_report_sha256'] == receipt['private_full_report_sha256'] and
            proof['reference_file_sha256'] == receipt['reference_file_sha256'] and
            proof['artifacts_sha256'] == receipt['artifacts_sha256'], 'Revalidation changed accepted provenance.')
    require(re.fullmatch(r'[0-9a-f]{64}', proof['revalidated_report_sha256']) is not None and
            proof['agreement'] == receipt['agreement'], 'Revalidation changed accepted metrics.')
    require(all(proof[key] is False for key in ('clinical_validation', 'calibration_on_iowa',
                'outlier_removed', 'reference_or_images_redistributed')), 'Revalidation weakened research limits.')
    pairs = proof['case_fingerprints']
    require(len(pairs) == 40 and {row['case_id'] for row in pairs} == CASE_IDS,
            'Source revalidation must cover all 40 original cases.')
    require(all(set(row) == {'case_id', 'baseline_sha256', 'revalidated_sha256'} and
                re.fullmatch(r'[0-9a-f]{64}', row['baseline_sha256']) is not None and
                row['baseline_sha256'] == row['revalidated_sha256'] for row in pairs),
            'Source revalidation changed a case output.')
    require(set(proof['serving_core_source_files_verified']) == set(receipt['serving_core_source_files_verified']),
            'Source revalidation omitted a measurement dependency.')
    return proof


def verify_private(receipt, root, evidence_root, artifact_root, archive_path, source_revalidation=None):
    require(artifact_root is not None and archive_path is not None,
            'Private verification requires artifact root and original archive.')
    report_path = evidence_root / 'baseline/report.json'
    require(digest(report_path) == receipt['private_full_report_sha256'], 'Private report SHA mismatch.')
    report = read_json(report_path)
    inventory = read_json(evidence_root / 'input-verification.json')
    require(digest(archive_path) == receipt['source_archive_sha256'], 'Original archive SHA mismatch.')
    require(inventory['archive_sha256'] == receipt['source_archive_sha256'] and
            inventory['reference_sha256'] == receipt['reference_file_sha256'], 'Inventory identity mismatch.')
    require(report['status'] == 'EVALUATION_COMPLETE_NOT_CLINICAL_CERTIFICATION' and
            report['changed_source_files'] == [] and report['clinical_validation'] is False,
            'Private benchmark did not complete with frozen inputs.')
    require(digest(evidence_root / 'protocol.json') == receipt['frozen_protocol_sha256'], 'Protocol SHA mismatch.')
    protocol = read_json(evidence_root / 'protocol.json')
    require(protocol['threshold_abs_bias'] == .02 and protocol['reference_comparator'] ==
            'mean of observer 1 and observer 2' and protocol['calibration_allowed'] is False,
            'Private benchmark protocol changed.')
    reference = evidence_root / 'dataset/INSPIRE-AVR/GT/GT.txt'
    require(digest(reference) == receipt['reference_file_sha256'] == report['reference_file_sha256'],
            'Observer reference SHA mismatch.')
    lines = reference.read_text(encoding='utf-8-sig').splitlines()
    require(lines[0].split() == ['AVR', 'obs', '1', 'AVR', 'obs', '2'], 'Wrong observer header.')
    refs = {}
    for line in lines[1:]:
        if not line.strip():
            continue
        parts = line.split()
        require(len(parts) == 3 and re.fullmatch(r'image(?:[1-9]|[1-3][0-9]|40)\.jpg', parts[0]),
                'Invalid observer row.')
        case = Path(parts[0]).stem
        values = [float(v) for v in parts[1:]]
        require(case not in refs and all(finite(v) and v > 0 for v in values), 'Invalid/duplicate observer case.')
        refs[case] = values
    records = report['records']
    require(len(records) == 40 and {r['case_id'] for r in records} == CASE_IDS == set(refs),
            'Private benchmark must account for every Iowa case exactly once.')
    manifest = inventory['manifest']
    require(len(manifest) == 40 and {x['case_id'] for x in manifest} == CASE_IDS, 'Incomplete inventory.')
    by_case = {x['case_id']: x for x in manifest}
    from PIL import Image
    pixels_seen, files_seen, measured, unavailable = set(), set(), [], []
    for record in records:
        case = record['case_id']
        item = by_case[case]
        photo = local_file(evidence_root, item['image_path'])
        image_sha = digest(photo)
        require(image_sha == item['sha256'] == record['image_sha256'], 'Photo SHA mismatch: ' + case)
        with Image.open(photo) as image:
            require(image.size == (2392, 2048) and image.mode == 'RGB', 'Wrong native geometry: ' + case)
            pixel_sha = hashlib.sha256(image.tobytes()).hexdigest()
        require(pixel_sha == item['pixels_sha256'], 'Photo pixel SHA mismatch: ' + case)
        files_seen.add(image_sha)
        pixels_seen.add(pixel_sha)
        a, b = refs[case]
        require(item['reference_observers'] == [a, b] and record['reference']['observer_1'] == a and
                record['reference']['observer_2'] == b and close(record['reference']['mean_avr'], (a + b) / 2),
                'Wrong observer pairing: ' + case)
        require(type(record['measurement_available']) is bool, 'Invalid measurement flag.')
        if record['measurement_available']:
            p, crae, crve = (record[k] for k in ('predicted_avr', 'crae_px', 'crve_px'))
            require(all(finite(v) and v > 0 for v in (p, crae, crve)) and close(p, crae / crve),
                    'Invalid AVR ratio: ' + case)
            require(record['reason'] is None, 'Measured case has an unavailable reason.')
            measured.append(record)
        else:
            require(all(record[k] is None for k in ('predicted_avr', 'crae_px', 'crve_px')) and
                    isinstance(record['reason'], str) and record['reason'], 'Unavailable case was imputed.')
            unavailable.append(case)
    require(len(files_seen) == len(pixels_seen) == 40, 'Duplicate Iowa photos.')
    require(len(measured) == receipt['measured'] and set(unavailable) ==
            {x['case_id'] for x in receipt['unavailable_cases']}, 'Private coverage mismatch.')
    predictions = [x['predicted_avr'] for x in measured]
    for key, field in (('versus_mean_observers', 'mean_avr'), ('versus_observer_1', 'observer_1'),
                       ('versus_observer_2', 'observer_2')):
        actual = agreement(predictions, [x['reference'][field] for x in measured])
        expected = receipt['agreement'][key]
        for name, value in actual.items():
            require(all(close(a, b) for a, b in zip(value, expected[name], strict=True))
                    if isinstance(value, list) else close(value, expected[name]), 'Private metric mismatch: ' + name)
    require(report['summary'] == receipt['agreement'], 'Private/public summary mismatch.')
    require(close(max(abs(x['predicted_avr'] - x['reference']['mean_avr']) for x in measured),
                  receipt['largest_absolute_error']), 'Largest error was hidden.')
    bound_report = report
    if source_revalidation is not None:
        fresh_path = local_file(evidence_root, 'source-revalidation-20261208/report.json')
        require(digest(fresh_path) == source_revalidation['revalidated_report_sha256'],
                'Private revalidation report SHA mismatch.')
        fresh = read_json(fresh_path)
        require(fresh['status'] == report['status'] and fresh['changed_source_files'] == [] and
                fresh['clinical_validation'] is False and fresh['summary'] == report['summary'] and
                fresh['model_sha256'] == report['model_sha256'] and
                fresh['segmentation_weights_sha256'] == report['segmentation_weights_sha256'] and
                fresh['od_weights_sha256'] == report['od_weights_sha256'] and
                fresh['reference_file_sha256'] == report['reference_file_sha256'], 'Private revalidation changed scope.')
        current = {row['case_id']: row for row in fresh['records']}
        require(len(fresh['records']) == 40 and set(current) == CASE_IDS, 'Incomplete private revalidation.')
        fingerprints = {row['case_id']: row for row in source_revalidation['case_fingerprints']}
        for old in records:
            before, after = measurement_fingerprint(old), measurement_fingerprint(current[old['case_id']])
            pair = fingerprints[old['case_id']]
            require(before == pair['baseline_sha256'] == after == pair['revalidated_sha256'],
                    'Private revalidation changed a case: ' + old['case_id'])
        bound_report = fresh
    for relative, sha in bound_report['runtime_source_sha256'].items():
        require(digest(local_file(root, relative)) == sha, 'Frozen source changed: ' + relative)
    for name, sha in receipt['artifacts_sha256'].items():
        require(digest(artifact_root / name) == sha, 'Model binary SHA mismatch: ' + name)
    require(report['model_sha256'] == receipt['artifacts_sha256']['runtime.json'] and
            report['segmentation_weights_sha256'] == receipt['artifacts_sha256']['model.safetensors'] and
            report['od_weights_sha256'] == receipt['artifacts_sha256']['lunetv2_odc.onnx'], 'Private model binding mismatch.')


def verify_iowa_gate(gate, *, root=ROOT, artifact_hashes, evidence_root=None, artifact_root=None, archive_path=None):
    result = dict(ok=False, status='FAIL', errors=[], clinicalValidation=False, freshBenchmarkExecuted=False,
                  evidenceVerification='FROZEN_PUBLIC_RECEIPT_ONLY')
    try:
        root = Path(root)
        require(isinstance(gate, dict) and gate['status'] == STATUS and gate['iowaGatePassed'] is True and
                gate['autoCloseAllowed'] is False and gate['clinicalValidation'] is False, 'Invalid research gate state.')
        require(type(gate['thresholdAbsBias']) is float and gate['thresholdAbsBias'] == .02 and
                gate['comparator'] == 'mean_observers', 'Bias threshold or comparator changed.')
        decision, binding = gate['acceptance'], gate['evidence']
        require(isinstance(decision, dict) and decision['decision'] == 'ACCEPTED_BY_PROJECT_OWNER' and
                decision['source'] == 'EXPLICIT_USER_REPLY_IN_CURRENT_CHAT' and
                decision['scope'] == 'COHORT_SPECIFIC_RESEARCH' and decision['retrospective'] is True and
                decision['outlierRetained'] is True and decision['clinicalCertification'] is False,
                'Explicit limited research acceptance is required.')
        require(binding['path'] == PUBLIC_RECEIPT_PATH, 'Only the approved derived metadata path may be published.')
        path = local_file(root, binding['path'])
        require(digest(path) == binding['sha256Raw'] == decision['receiptSha256'], 'Accepted receipt SHA mismatch.')
        receipt = read_json(path)
        require(receipt['schema'] == 'AURA_IOWA40_BASELINE_V1' and receipt['evaluation_status'] == 'COMPLETE',
                'Wrong/incomplete benchmark receipt.')
        require(not ({'records', 'manifest', 'photos', 'reference_observers', 'private_key', 'credentials'} &
                     set(receipt)), 'Raw dataset or secret fields cannot enter a public receipt.')
        require(receipt['threshold_abs_bias'] == .02 and receipt['numeric_bias_criterion'] == 'PASS',
                'Receipt must preserve the original numeric criterion.')
        for key, accepted in (('total_cases', 'totalCases'), ('measured', 'measured'), ('unavailable', 'unavailable')):
            require(type(receipt[key]) is int and type(decision[accepted]) is int and
                    receipt[key] == decision[accepted], 'Accepted cohort counts changed.')
        n = receipt['measured']
        require(receipt['total_cases'] == 40 and 1 < n <= 40 and receipt['unavailable'] == 40 - n and
                close(receipt['coverage'], n / 40) and close(decision['coverage'], n / 40), 'Incorrect coverage accounting.')
        require(receipt['private_full_report_sha256'] == decision['reportSha256'], 'Approved benchmark identity changed.')
        for field in ('source_archive_sha256', 'reference_file_sha256', 'private_full_report_sha256',
                      'frozen_protocol_sha256'):
            require(re.fullmatch(r'[0-9a-f]{64}', receipt[field]) is not None, 'Missing provenance SHA: ' + field)
        require(receipt['clinical_validation'] is False and receipt['outlier_removed'] is False and
                receipt['calibration_on_iowa'] is False and receipt['source_files_changed_during_run'] == [] and
                receipt['reference_or_images_redistributed'] is False and
                receipt['current_serving_changed'] is False and receipt['serving_artifact_hashes_match'] is True,
                'Calibration, removed outlier or clinical claim is forbidden.')
        require(set(artifact_hashes) == set(MODEL_FILES) and receipt['artifacts_sha256'] == artifact_hashes,
                'Benchmark does not match active model artifacts.')
        source_revalidation = None
        if gate.get('sourceRevalidation') is not None:
            source_revalidation = verify_source_revalidation(gate['sourceRevalidation'], receipt, binding['sha256Raw'], root)
        sources = (source_revalidation or receipt)['serving_core_source_files_verified']
        require(isinstance(sources, dict) and len(sources) == 7, 'Missing measurement source binding.')
        for name, sha in sources.items():
            require(Path(name).name == name and digest(root / 'src/ai-core/app/services' / name) == sha,
                    'Active measurement source differs from evaluated source: ' + name)
        pairs = receipt['agreement']['versus_mean_observers']
        require(type(pairs['pairs']) is int and pairs['pairs'] == n, 'Wrong metric denominator.')
        values = [pairs[x] for x in ('bias', 'mae', 'rmse', 'difference_sd', 'median_absolute_error')]
        require(all(finite(v) for v in values), 'Nonfinite agreement metric.')
        bias, mae, rmse, sd, median = values
        require(abs(bias) <= .02 and mae >= abs(bias) and rmse >= mae and sd >= 0 and median >= 0 and
                close(rmse ** 2, bias ** 2 + (n - 1) / n * sd ** 2), 'Bias condition or metric consistency failed.')
        require(finite(receipt['largest_absolute_error']) and receipt['largest_absolute_error'] >= rmse,
                'Largest error must remain visible.')
        unavailable = receipt['unavailable_cases']
        require(isinstance(unavailable, list) and len(unavailable) == 40 - n and
                len({x['case_id'] for x in unavailable}) == len(unavailable) and
                all(x['case_id'] in CASE_IDS and x['reason'] for x in unavailable), 'Invalid unavailable inventory.')
        if evidence_root is not None:
            verify_private(receipt, root, Path(evidence_root), Path(artifact_root) if artifact_root else None,
                           Path(archive_path) if archive_path else None, source_revalidation)
            result['evidenceVerification'] = 'PRIVATE_EVIDENCE_VERIFIED'
        result.update(ok=True, sourceRevalidated=source_revalidation is not None, status=STATUS, numericBiasGatePassed=True, measured=n,
                      unavailable=40 - n, coverage=n / 40, bias=bias, mae=mae,
                      totalCases=40, comparator='mean_observers',
                      acceptedResearchScope=decision['scope'], retrospectiveAcceptance=True,
                      unavailableCases=unavailable,
                      largestAbsoluteError=receipt['largest_absolute_error'], receiptSha256=binding['sha256Raw'],
                      limitations=['PARTIAL_MEASUREMENT_COVERAGE', 'LARGE_INDIVIDUAL_ERROR_RETAINED',
                                   'OD_TRAINING_INDEPENDENCE_NOT_ESTABLISHED', 'NO_CLINICAL_CERTIFICATION'])
    except (OSError, ValueError, TypeError, KeyError, AttributeError, IndexError) as error:
        result['errors'] = [str(error)]
    return result


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--registry', type=Path, default=CURRENT_REGISTRY)
    parser.add_argument('--evidence-root', type=Path)
    parser.add_argument('--artifact-root', type=Path)
    parser.add_argument('--archive', type=Path)
    parser.add_argument('--require-private-evidence', action='store_true')
    parser.add_argument('--output', type=Path)
    args = parser.parse_args(argv)
    data = read_json(args.registry)
    hashes = {Path(x['path']).name: x['sha256Raw'] for x in data['artifacts']
              if Path(x['path']).name in MODEL_FILES}
    result = verify_iowa_gate(data['scientificGateScrum373'], root=ROOT, artifact_hashes=hashes,
                             evidence_root=args.evidence_root, artifact_root=args.artifact_root, archive_path=args.archive)
    if args.require_private_evidence and result['evidenceVerification'] != 'PRIVATE_EVIDENCE_VERIFIED':
        result.update(ok=False, status='FAIL', errors=result['errors'] + ['Private evidence was required.'])
    raw = json.dumps(result, indent=2, allow_nan=False) + '\n'
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        encoded = raw.encode('utf-8')
        if args.output.exists():
            require(args.output.read_bytes() == encoded, 'Use a new output path; existing gate evidence is preserved.')
        else:
            args.output.write_bytes(encoded)
    print(raw, end='')
    return 0 if result['ok'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
