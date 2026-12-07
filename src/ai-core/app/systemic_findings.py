"""Independent research findings: scores for source labels, never clinical risk."""
from __future__ import annotations

import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageOps

SCHEMA = 'AURA_SYSTEMIC_FINDINGS_V1'
GEOMETRY = 'FUNDUS_FULL_FRAME_PAD_224_V1'
ENCODER_SHA256 = 'b627a593bcbe140c234610266fe4f8ae95ea42fc881d091c9b6052e6b1d0590f'
LABELS = {
    'odir_h_label': 'nhãn H cấp bệnh nhân trong ODIR',
    'hypertension': 'nhãn chẩn đoán tăng huyết áp trong hồ sơ RET-Amrita',
    'coronary_artery_disease': 'nhãn bệnh mạch vành trong hồ sơ RET-Amrita',
    'stroke_history': 'nhãn tiền sử đột quỵ trong hồ sơ RET-Amrita',
}


def sha256_file(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def prepare_image(image):
    if min(image.size) < 16:
        raise ValueError('Image is too small for research inference.')
    image = ImageOps.exif_transpose(image).convert('RGB')
    image = ImageOps.pad(image, (224, 224), method=Image.Resampling.BILINEAR, color=0)
    if max(high for low, high in image.getextrema()) < 8:
        raise ValueError('Empty/dark image has no usable fundus evidence.')
    return image


def load_encoder(path, expected_sha256=ENCODER_SHA256, threads=2):
    import torch
    from torchvision.models import resnet34

    if expected_sha256 != ENCODER_SHA256 or sha256_file(path) != expected_sha256:
        raise ValueError('Encoder SHA-256 mismatch.')
    torch.set_num_threads(threads)
    model = resnet34(weights=None)
    model.load_state_dict(torch.load(path, map_location='cpu', weights_only=True), strict=True)
    model.fc = torch.nn.Identity()
    return model.requires_grad_(False).eval()


def encode_image(model, image):
    import torch
    image = prepare_image(image)
    values = np.asarray(image, dtype=np.float32).transpose(2, 0, 1).copy() / 255.
    values = (values - np.array([.485, .456, .406], dtype=np.float32)[:, None, None]) / np.array([.229, .224, .225], dtype=np.float32)[:, None, None]
    with torch.inference_mode():
        vector = model(torch.from_numpy(values)[None]).numpy()[0]
    if vector.shape != (512,) or not np.isfinite(vector).all():
        raise ValueError('Nonfinite or malformed encoder output.')
    return vector


def score_head(vector, head):
    vector = np.asarray(vector, dtype=np.float64)
    mean, scale, weights = (np.asarray(head[k], dtype=np.float64) for k in ['mean', 'scale', 'weights'])
    bias = float(head['bias'])
    if vector.ndim != 1 or any(v.shape != vector.shape for v in [mean, scale, weights]):
        raise ValueError('Head/embedding dimensions do not match.')
    if not all(np.isfinite(v).all() for v in [vector, mean, scale, weights]) or not np.isfinite(bias) or (scale <= 0).any():
        raise ValueError('Nonfinite head/embedding or invalid scale.')
    return float(1 / (1 + np.exp(-np.clip(((vector - mean) / scale) @ weights + bias, -700, 700))))


def research_evidence_available(evaluation):
    if not isinstance(evaluation, dict) or not evaluation: return False
    for value in evaluation.values():
        for result in [value, value.get('single_view', {})]:
            ci = result.get('roc_auc_record_bootstrap_95ci', [])
            points = [result.get('roc_auc') or 0, result.get('balanced_accuracy') or 0]
            if (not isinstance(ci, list) or len(ci) != 2 or not np.isfinite(ci).all()
                    or ci[0] <= .5 or not np.isfinite(points).all() or min(points) <= .5):
                return False
    return True


def describe_score(label, score, threshold, *, evidence_available=True):
    if label not in LABELS: raise ValueError('Invalid finding label.')
    if not evidence_available:
        return dict(label=label, target=LABELS[label], score=None, threshold=None,
                    status='INSUFFICIENT_EVIDENCE', physician_review_required=True,
                    clinical_risk_available=False, clinical_risk_level=None,
                    summary='Đã huấn luyện nhưng bằng chứng holdout chưa đủ để tạo nhận định cho ' + LABELS[label] + '. Bác sĩ đánh giá bằng dữ liệu lâm sàng.',
                    score_interpretation='WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE')
    if not np.isfinite([score, threshold]).all() or not 0 <= score <= 1 or not 0 < threshold < 1:
        raise ValueError('Invalid finding label/score/threshold.')
    positive = score >= threshold
    summary = ('Mô hình nghiên cứu có tín hiệu tương ứng với ' + LABELS[label] + '; cần bác sĩ đối chiếu trước khi kết luận.'
               if positive else 'Mô hình nghiên cứu chưa phát hiện tín hiệu vượt ngưỡng cho ' + LABELS[label] + '; kết quả không loại trừ bệnh.')
    return dict(label=label, target=LABELS[label], score=score, threshold=threshold,
                status='REVIEW_SIGNAL' if positive else 'NO_MODEL_SIGNAL', summary=summary,
                physician_review_required=True, clinical_risk_available=False, clinical_risk_level=None,
                score_interpretation='UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY')


def load_bundle(path, expected_sha256):
    path = Path(path)
    if sha256_file(path) != expected_sha256:
        raise ValueError('Model SHA-256 mismatch.')
    bundle = json.loads(path.read_text(encoding='utf-8'))
    if bundle.get('schema') != SCHEMA or bundle.get('geometry') != GEOMETRY or bundle.get('research_only') is not True or bundle.get('clinical_risk_available') is not False:
        raise ValueError('Unsupported model scope/schema/geometry.')
    if not isinstance(bundle.get('heads'), dict) or not bundle['heads']:
        raise ValueError('No trained findings in the bundle.')
    for label, head in bundle['heads'].items():
        score_head(np.zeros(512), head)
        describe_score(label, .5, head['threshold'])
    encoder = bundle.get('encoder', {})
    if encoder.get('sha256') != ENCODER_SHA256 or Path(encoder.get('file', '')).name != encoder.get('file'):
        raise ValueError('Unsupported encoder reference.')
    return bundle


def predict_images(model_path, expected_sha256, images):
    images = list(images)
    if not images:
        raise ValueError('At least one fundus view is required.')
    bundle = load_bundle(model_path, expected_sha256)
    model = load_encoder(Path(model_path).parent / bundle['encoder']['file'])
    vector = np.mean([encode_image(model, image) for image in images], axis=0)
    findings = [dict(describe_score(label, score_head(vector, head), head['threshold'],
                                   evidence_available=research_evidence_available(head['evaluation'])),
                     dataset=head['dataset'], single_view_selection=head['single_view_selection'],
                     evaluation=head['evaluation']) for label, head in bundle['heads'].items()]
    return dict(schema=SCHEMA, model_sha256=expected_sha256, model_version=bundle['model_version'],
                status='EXPERIMENTAL_FINDINGS_AWAITING_PHYSICIAN_REVIEW', research_only=True,
                clinical_risk_available=False, clinical_risk_level=None, physician_review_required=True,
                views_received=len(images), findings=findings,
                limitations=['Small/cohort-specific source labels; not a diagnosis or future-event risk estimate.',
                             'Single-view performance is reported separately; paired-eye or multiview information may be missing.',
                             'Negative model signal does not exclude disease; source label types are not interchangeable.'])
