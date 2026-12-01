"""Selected ResNet34 A inference with verified APTOS preprocessing and Grad-CAM."""
from functools import lru_cache
from copy import deepcopy
import hashlib
import io
from pathlib import Path

import numpy as np
from PIL import Image

from .dr_screening_service import render_saliency_overlay_b64

GEOMETRY = 'FUNDUS_FOV_PAD_384_V1'


def gradient_cam(model, tensor):
    import torch

    activations = []
    hook = model.layer4.register_forward_hook(lambda _m, _i, output: activations.append(output))
    try:
        with torch.enable_grad():
            logits = model(tensor.requires_grad_(True))
            gradients = torch.autograd.grad(logits[0, 0], activations[0])[0]
            cam = (gradients.mean(dim=(2, 3), keepdim=True) * activations[0]).sum(dim=1).relu()[0]
            cam = cam / cam.max().clamp_min(1e-12)
        return float(torch.sigmoid(logits[0, 0]).detach()), cam.detach().cpu().numpy()
    finally:
        hook.remove()


def prepare_aptos_image(rgb):
    if rgb.ndim != 3 or rgb.shape[2] != 3 or rgb.dtype != np.uint8 or not rgb.size:
        raise ValueError('Expected nonempty uint8 RGB image.')
    # Keep the frozen trainer byte-identical; parity tests pin this serving transform.
    yy, xx = np.where(rgb.max(axis=2) > 0)
    fallback = len(xx) < .05 * rgb.shape[0] * rgb.shape[1]
    bbox = (0, 0, rgb.shape[1], rgb.shape[0]) if fallback else (int(xx.min()), int(yy.min()), int(xx.max()) + 1, int(yy.max()) + 1)
    if min(bbox[2] - bbox[0], bbox[3] - bbox[1]) < 16:
        fallback, bbox = True, (0, 0, rgb.shape[1], rgb.shape[0])
    crop = Image.fromarray(rgb).crop(bbox)
    edge = max(crop.size)
    square = Image.new('RGB', (edge, edge))
    square.paste(crop, ((edge - crop.width) // 2, (edge - crop.height) // 2))
    return square.resize((384, 384), Image.Resampling.BILINEAR), dict(bbox=list(bbox), fallback_full_frame=fallback)


@lru_cache(maxsize=1)
def _load_verified_aptos_model(path, digest):
    import torch
    from torchvision.models import resnet34

    raw = Path(path).read_bytes()
    if hashlib.sha256(raw).hexdigest() != digest:
        raise ValueError('Candidate checkpoint SHA-256 mismatch.')
    checkpoint = torch.load(io.BytesIO(raw), map_location='cpu', weights_only=True)
    if not isinstance(checkpoint, dict):
        raise ValueError('Unsupported candidate checkpoint container.')
    metadata = checkpoint.get('metadata', {})
    required = dict(architecture='resnet34', task='dr_vs_no_dr', input_geometry=GEOMETRY,
                    variant='A', research_only=True, clinical_claim=False, cpu_smoke=False)
    if not isinstance(metadata, dict) or any(metadata.get(k) != value for k, value in required.items()):
        raise ValueError('Unsupported APTOS candidate metadata or geometry.')
    state = checkpoint.get('state_dict', {})
    if not isinstance(state, dict) or not state or any(not isinstance(t, torch.Tensor) or not torch.isfinite(t).all() for t in state.values()):
        raise ValueError('Unsupported/nonfinite candidate tensors.')
    model = resnet34(weights=None)
    model.fc = torch.nn.Linear(model.fc.in_features, 1)
    model.load_state_dict(state, strict=True)
    model.requires_grad_(False).eval()
    return model, metadata


def screen_dr_aptos(rgb, checkpoint_path, expected_sha256):
    from torchvision import transforms

    image, geometry = prepare_aptos_image(rgb)
    path = Path(checkpoint_path).resolve()
    with path.open('rb') as stream:
        digest = hashlib.file_digest(stream, 'sha256').hexdigest()
    if digest != expected_sha256:
        raise ValueError('Candidate checkpoint SHA-256 does not match the configured artifact.')
    model, metadata = _load_verified_aptos_model(str(path), digest)
    tensor = transforms.Compose([transforms.ToTensor(), transforms.Normalize([.485, .456, .406], [.229, .224, .225])])(image)[None]
    probability, heatmap = gradient_cam(model, tensor)
    if not np.isfinite(probability) or not np.isfinite(heatmap).all():
        raise ValueError('Candidate produced nonfinite prediction or gradient map.')
    heatmap = np.asarray(Image.fromarray(heatmap).resize((384, 384), Image.Resampling.BILINEAR))
    return dict(status='RESEARCH_ONLY', risk_available=False, task='dr_vs_no_dr', probability_dr=probability,
        model_version=f'resnet34-aptos-{digest[:16]}', checkpoint_sha256=digest, model_metadata=deepcopy(metadata),
        explainability=dict(method='GRAD_CAM', target='DR_LOGIT', geometry=GEOMETRY,
            preprocessing=geometry, heatmap=heatmap.tolist(),
            overlay_base64_png=render_saliency_overlay_b64(np.asarray(image), heatmap)),
        limitations='APTOS binary research candidate; NO_DR is not healthy or low clinical risk. '
                    'Uncalibrated score, not ICDR grading or a clinical diagnosis; Grad-CAM uses padded384 coordinates.')
