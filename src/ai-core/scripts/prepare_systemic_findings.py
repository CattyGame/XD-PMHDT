"""Build a record-level research manifest from untouched ODIR/RET-Amrita sources."""
from __future__ import annotations

import argparse
import collections
import hashlib
import io
import json
from pathlib import Path, PurePosixPath
import random
import re
import tarfile
import zipfile

RET_METADATA_SHA256 = '7446900bdce278e4d73e012eea80174866dd8a12b58e2495fd1b14967e26b850'


def binary_label(value):
    if value is None or str(value).strip().upper() in ('', 'N/A', 'NA'):
        return None
    value = str(value).strip().casefold()
    if value in ('yes', '1'): return 1
    if value in ('no', '0'): return 0
    raise ValueError('Unknown clinical label value.')


def safe_target(root, name):
    pure = PurePosixPath(name.replace('\\', '/'))
    if pure.is_absolute() or '..' in pure.parts or re.match(r'^[A-Za-z]:', name):
        raise ValueError('Unsafe archive path.')
    root = Path(root).resolve()
    target = root.joinpath(*pure.parts).resolve()
    if not target.is_relative_to(root): raise ValueError('Archive path escapes target.')
    return target


def split_records(records, stratify, train_fraction=.7):
    groups = collections.defaultdict(list)
    for row in records: groups[row['labels'].get(stratify)].append(row['id'])
    result = {}
    rng = random.Random(42)
    for label in sorted(groups, key=str):
        ids = sorted(groups[label]); rng.shuffle(ids)
        if len(ids) < 7: raise ValueError('Too few records for stratified train/validation/test.')
        a = int(len(ids) * train_fraction); b = a + max(1, (len(ids) - a) // 2)
        result.update({pid: 'train' if n < a else 'validation' if n < b else 'test' for n, pid in enumerate(ids)})
    if len(result) != len(records): raise ValueError('Duplicate record IDs.')
    return result


def sha(path):
    with Path(path).open('rb') as stream: return hashlib.file_digest(stream, 'sha256').hexdigest()


def workbook(raw):
    from openpyxl import load_workbook
    wb = load_workbook(io.BytesIO(raw), read_only=True, data_only=False)
    rows = list(wb.active.iter_rows())
    if any(c.data_type == 'f' for row in rows for c in row): raise ValueError('Formulas are not accepted as source labels.')
    values = [[c.value for c in row] for row in rows]
    wb.close()
    return values[0], [r for r in values[1:] if r[0] is not None]


def image_ref(raw, kind, path, member, verified):
    digest = hashlib.sha256(raw).hexdigest()
    cached = verified.get(digest)
    if cached:
        pixel = cached['pixelSha256']; width, height = cached['width'], cached['height']
    else:
        from PIL import Image
        with Image.open(io.BytesIO(raw)) as image:
            image.load(); rgb = image.convert('RGB'); width, height = rgb.size
            pixel = hashlib.sha256(f'{width}x{height}:RGB:'.encode() + rgb.tobytes()).hexdigest()
    return dict(kind=kind, path=str(Path(path).resolve()), member=member,
                sha256=digest, pixel_sha256=pixel, width=width, height=height)


def prepare_odir(path, verified):
    records, excluded = [], []
    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()
        if len(names) != len(set(names)): raise ValueError('Duplicate ZIP entry names.')
        for folder, split in [('Training Set', 'train'), ('Off-site Test Set', 'test_off_site'), ('On-site Test Set', 'test_on_site')]:
            name = next(n for n in names if n.startswith(folder + '/') and n.endswith('(English).xlsx'))
            _, rows = workbook(archive.read(name))
            _, translated = workbook(archive.read(name.replace('(English)', '(Chinese)')))
            translated = {str(r[0]): r for r in translated}
            for row in rows:
                pid = str(row[0]); other = translated.get(pid)
                if other is None or row[7:15] != other[7:15]:
                    excluded.append(dict(dataset='ODIR', record_id=pid, reason='BILINGUAL_LABEL_DISAGREEMENT')); continue
                if any(str(value) in {'1706_left.jpg', '1710_right.jpg', '4580_left.jpg'} for value in row[3:5]):
                    excluded.append(dict(dataset='ODIR', record_id=pid, reason='AUTHOR_IDENTIFIED_INVALID_VIEW')); continue
                if row[12] not in (0, 1): raise ValueError('ODIR H must be binary.')
                images = []
                for filename in row[3:5]:
                    member = folder + '/Images/' + str(filename)
                    if member not in names: raise ValueError('ODIR image reference is missing.')
                    images.append(image_ref(archive.read(member), 'zip', path, member, verified))
                records.append(dict(dataset='ODIR', id=pid, record_id=pid, split=split,
                                    labels={'odir_h_label': int(row[12])}, images=images))
                if len(records) % 500 == 0: print(json.dumps({'stage': 'ODIR_MANIFEST', 'records': len(records)}), flush=True)
    return records, excluded


def prepare_ret(path, metadata, root, verified):
    if sha(metadata) != RET_METADATA_SHA256:
        raise ValueError('RET-Amrita metadata SHA-256 differs from the inspected release.')
    root = Path(root).resolve(); root.mkdir(parents=True, exist_ok=True)
    images = collections.defaultdict(list)
    embedded_metadata = None
    seen_files = set()
    with tarfile.open(path) as archive:
        for member in archive:
            safe_target(root, member.name)
            if member.issym() or member.islnk(): raise ValueError('Archive links are not allowed.')
            if member.isfile():
                key = str(safe_target(root, member.name)).casefold()
                if key in seen_files: raise ValueError('Duplicate archive file path.')
                seen_files.add(key)
            if member.isfile() and Path(member.name).name.casefold() == 'metadata.xlsx':
                if member.size > 2_000_000: raise ValueError('Unexpected metadata size.')
                with archive.extractfile(member) as stream: embedded_metadata = workbook(stream.read())
            if not member.isfile() or not re.search(r'/FUNDUS/[^/]+\.(jpg|jpeg)$', member.name, re.I): continue
            if member.size > 50_000_000: raise ValueError('Unexpected image size.')
            match = re.search(r'opth_(\d+)_(\d+)_([LR])_FUNDUS\.(?:jpg|jpeg)$', member.name, re.I)
            if not match: raise ValueError('Unrecognized RET-Amrita image naming.')
            target = safe_target(root, member.name)
            with archive.extractfile(member) as stream: raw = stream.read()
            target.parent.mkdir(parents=True, exist_ok=True); target.write_bytes(raw)
            images[str(int(match[2]))].append(image_ref(raw, 'file', target, target.name, verified))
    with zipfile.ZipFile(metadata) as archive:
        headers, rows = workbook(archive.read('METADATA.xlsx'))
    expected = ['RECORD ID', 'AGE', 'GENDER', 'DIABETES MELLITUS (DM)', 'HYPERTENSION', 'CORONARY ARTERY DISEASE', 'STROKE']
    if headers != expected: raise ValueError('Unexpected RET-Amrita label schema.')
    if embedded_metadata:
        def canonical(values):
            return {str(int(r[0])): (float(r[1]), str(r[2]).strip().casefold(),
                    *(binary_label(r[n]) for n in range(3, 7))) for r in values}
        if embedded_metadata[0] != headers or canonical(embedded_metadata[1]) != canonical(rows):
            raise ValueError('Embedded and supplied RET-Amrita labels disagree.')
    result = []
    for row in rows:
        pid = str(int(row[0]))
        if pid not in images: raise ValueError('RET-Amrita clinical record has no matched image.')
        labels = {key: binary_label(row[n]) for n, key in [(4, 'hypertension'), (5, 'coronary_artery_disease'), (6, 'stroke_history')]}
        result.append(dict(dataset='RET_AMRITA', id=pid, record_id=pid, labels=labels,
                           images=sorted(images[pid], key=lambda r: r['member'])))
    if set(images) != {r['id'] for r in result}: raise ValueError('RET-Amrita images have unmatched clinical IDs.')
    if len(result) != 230 or sum(len(r['images']) for r in result) != 500:
        raise ValueError('RET-Amrita release count differs from the inspected 230-record/500-image source.')
    return result


def quarantine_duplicates(records):
    groups, excluded = collections.defaultdict(list), []
    parent = list(range(len(records)))
    def find(n):
        while parent[n] != n:
            parent[n] = parent[parent[n]]; n = parent[n]
        return n
    for n, record in enumerate(records):
        for digest in set(image['pixel_sha256'] for image in record['images']): groups[digest].append(n)
    for indices in groups.values():
        for n in indices[1:]: parent[find(n)] = find(indices[0])
    components = collections.defaultdict(list)
    for n in range(len(records)): components[find(n)].append(n)
    removed = set()
    for indices in components.values():
        if len(indices) < 2: continue
        members = [records[n] for n in indices]
        # No cross-split image can become training evidence through preferred remapping.
        keys = {(r['dataset'], r.get('split'), json.dumps(r['labels'], sort_keys=True)) for r in members}
        targets = indices if len(keys) != 1 else sorted(indices, key=lambda n: records[n]['id'])[1:]
        removed.update(targets)
    for n in sorted(removed):
        row = records[n]; excluded.append(dict(dataset=row['dataset'], record_id=row['id'], reason='EXACT_PIXEL_DUPLICATE_RECORD'))
    return [r for n, r in enumerate(records) if n not in removed], excluded


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--odir', type=Path)
    parser.add_argument('--ret-amrita', type=Path)
    parser.add_argument('--ret-metadata', type=Path)
    parser.add_argument('--verified-inventory', type=Path)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    verified = {}
    if args.verified_inventory:
        verified = {r['sha256']: r for r in json.loads(args.verified_inventory.read_text(encoding='utf-8'))}
    records, excluded, sources = [], [], []
    if args.odir:
        sources.append(dict(dataset='ODIR', sha256=sha(args.odir)))
        rows, errors = prepare_odir(args.odir, verified); records.extend(rows); excluded.extend(errors)
    if args.ret_amrita:
        if not args.ret_metadata: parser.error('--ret-metadata is required with --ret-amrita')
        sources.extend([dict(dataset='RET_AMRITA', sha256=sha(args.ret_amrita)), dict(dataset='RET_AMRITA_METADATA', sha256=sha(args.ret_metadata))])
        records.extend(prepare_ret(args.ret_amrita, args.ret_metadata, args.output / 'ret-images', verified))
    if not records: parser.error('Supply at least one inspected source archive.')
    records, errors = quarantine_duplicates(records); excluded.extend(errors)
    for dataset, label, fraction in [('ODIR', 'odir_h_label', .8), ('RET_AMRITA', 'stroke_history', .7)]:
        group = [r for r in records if r['dataset'] == dataset and r.get('split', 'train') == 'train']
        if not group: continue
        mapping = split_records(group, label, fraction)
        for row in group: row['split'] = mapping[row['id']]
    # Both non-train slices of the original ODIR training cohort form validation.
    for row in records:
        if row['dataset'] == 'ODIR' and row['split'] == 'test': row['split'] = 'validation'
    manifest = dict(schema='AURA_SYSTEMIC_RECORD_MANIFEST_V1', records=records, excluded=excluded,
                    sources=sources, seed=42, source_label_scope='PATIENT_OR_RECORD_NOT_PER_EYE_LESION',
                    independence_limit='RET RECORD ID is a clinical-record key; a patient-level identity audit is still needed. Rotated/cropped/recompressed duplicates are not fully excluded.')
    path = args.output / 'manifest.json'; path.write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    counts = collections.Counter((r['dataset'], r['split']) for r in records)
    print(json.dumps({'stage': 'MANIFEST_COMPLETE', 'path': str(path), 'sha256': sha(path),
                      'records': len(records), 'images': sum(len(r['images']) for r in records),
                      'split_records': {':'.join(k): v for k, v in counts.items()}, 'excluded': len(excluded)}), flush=True)


if __name__ == '__main__': main()
