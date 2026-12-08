"""Pinned RET-Amrita V2 per-image evidence for physician review."""
import hashlib
import os
from functools import lru_cache

from PIL import Image, ImageOps

MODEL_SHA256 = 'e7939b279403461200d456e36c97fdc2dea8ff464edf40e661c7dbe1797654f5'
THRESHOLD = 0.4040531516075134


def cad_v2_enabled():
    return os.getenv('AURA_CAD_V2_ENABLED', 'false').lower() == 'true'


@lru_cache(maxsize=1)
def load_model(path):
    import torch
    from torchvision.models import resnet34
    # Load exactly the bytes verified, including when an operator replaces the file.
    import io
    with open(path, 'rb') as stream:
        content = stream.read()
    if hashlib.sha256(content).hexdigest() != MODEL_SHA256:
        raise ValueError('CAD V2 checkpoint mismatch')
    model = resnet34(weights=None)
    model.fc = torch.nn.Sequential(torch.nn.Dropout(.25), torch.nn.Linear(512, 3))
    model.load_state_dict(torch.load(io.BytesIO(content), map_location='cpu', weights_only=True))
    return model.eval()


def analyze_cad_v2(image_base64):
    import torch
    from torchvision import transforms
    result = dict(status='UNAVAILABLE', score=None, model_sha256=None,
                  geometry='RET_FULL_FRAME_PAD384_V2')
    try:
        model = load_model(os.environ['AURA_CAD_V2_MODEL'])
        import base64, io
        with Image.open(io.BytesIO(base64.b64decode(image_base64))) as original:
            rgb = ImageOps.exif_transpose(original).convert('RGB')
        image = ImageOps.pad(rgb, (384, 384),
                             method=Image.Resampling.BILINEAR, color=0)
        tensor = transforms.functional.to_tensor(image)
        tensor = transforms.functional.normalize(tensor, [.485, .456, .406], [.229, .224, .225])
        with torch.inference_mode():
            score = torch.sigmoid(model(tensor[None])[0, 1]).item()
        if not 0 <= score <= 1:
            raise ValueError('Invalid CAD score')
        result.update(status='AVAILABLE', score=score, model_sha256=MODEL_SHA256)
    except (ImportError, OSError, KeyError, ValueError, RuntimeError, TypeError, EOFError):
        pass
    return result
