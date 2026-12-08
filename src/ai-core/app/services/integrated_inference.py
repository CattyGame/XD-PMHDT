"""Opt-in application pipeline; research measurements never become clinical risk."""
import base64
import hashlib
import io
import os
import pickle
import re
import time
import uuid
from pathlib import Path
from dataclasses import replace

from PIL import Image, ImageDraw

from ..schemas.analysis import AnalysisRequest, AnalysisResponse
from .frangi_service import process_frangi_analysis, decode_and_validate_fundus_image


class IntegratedModelUnavailable(RuntimeError):
    pass


def integrated_dr_profile():
    profile = os.getenv('AURA_INTEGRATED_DR_MODEL', 'aptos_a').strip().lower()
    if profile != 'aptos_a':
        raise IntegratedModelUnavailable('Only the selected ResNet34 A profile aptos_a is supported.')
    return profile


def integrated_config_suffix():
    integrated_dr_profile()
    return '-integrated-research-aptos-a-v1'


def configured_artifacts():
    integrated_dr_profile()
    dr_keys = ('AURA_DR_APTOS_CHECKPOINT', 'AURA_DR_APTOS_SHA256')
    values = tuple(os.getenv(key, "").strip() for key in (
        'AURA_AVR_MODEL_PATH', 'AURA_AVR_MODEL_SHA256', *dr_keys))
    avr_path, avr_sha, dr_path, dr_sha = values
    if (not avr_path or not dr_path or not re.fullmatch(r"[a-f0-9]{64}", avr_sha)
            or not re.fullmatch(r"[a-f0-9]{64}", dr_sha)
            or not Path(avr_path).is_file() or not Path(dr_path).is_file()):
        raise IntegratedModelUnavailable("Both verified AVR and DR artifacts must be configured.")
    try:
        for path, expected in ((avr_path, avr_sha), (dr_path, dr_sha)):
            with open(path, "rb") as stream:
                if hashlib.file_digest(stream, "sha256").hexdigest() != expected:
                    raise IntegratedModelUnavailable("Integrated research artifact hash mismatch.")
    except OSError as error:
        raise IntegratedModelUnavailable("Integrated research artifacts cannot be read.") from error
    return values


def process_integrated_analysis(request, config):
    started = time.perf_counter()
    avr_path, avr_sha, dr_path, dr_sha = configured_artifacts()
    # Finish Frangi first so its large temporary arrays do not coexist with neural inference.
    research_config = replace(config, risk_available=False, measure_tortuosity=True,
        config_version=config.config_version + integrated_config_suffix())
    response = process_frangi_analysis(request, config=research_config)
    rgb, _, _ = decode_and_validate_fundus_image(request.image_base64, config)
    try:
        from .avr_model import load_avr_model
        from .avr_service import calculate_automatic_avr
        from .dr_aptos_service import screen_dr_aptos

        avr = calculate_automatic_avr(rgb, load_avr_model(avr_path, avr_sha),
                                      generate_visualization=True, include_masks=False)
        dr = screen_dr_aptos(rgb, dr_path, dr_sha)
        if avr["model_sha256"] != avr_sha or dr["checkpoint_sha256"] != dr_sha:
            raise ValueError("Research result does not match the configured artifact.")
        payload = response.model_dump()
        payload["metrics"]["av_ratio"] = avr["avr"]
        payload["research"] = {
            "avr": {key: avr.get(key) for key in ("measurement_available", "avr", "crae_px", "crve_px",
                                                    "unavailable_reason", "model_version", "model_sha256")},
            "dr": {"probability_dr": dr["probability_dr"], "model_version": dr["model_version"],
                   "checkpoint_sha256": dr["checkpoint_sha256"],
                   "gradcam_method": dr["explainability"]["method"],
                   "gradcam_geometry": dr["explainability"]["geometry"]},
        }
        from .systemic_service import systemic_enabled, analyze_systemic
        if systemic_enabled():
            payload['research']['systemic'] = analyze_systemic(rgb)
            if payload['research']['systemic']['status'] == 'UNAVAILABLE':
                payload['warnings'].append({'code': 'SYSTEMIC_UNAVAILABLE',
                    'message': 'Chưa có nhận định systemic V1 hợp lệ; bác sĩ đánh giá riêng, không mặc định âm tính.'})
        from .cad_review_v2 import cad_v2_enabled, analyze_cad_v2
        if cad_v2_enabled():
            payload['research']['cad_v2'] = analyze_cad_v2(request.image_base64)
        payload["segmentation"]["av_overlay_base64"] = avr.get("overlay_base64_png")
        payload["segmentation"]["gradcam_base64"] = dr["explainability"]["overlay_base64_png"]
        if not avr["measurement_available"]:
            payload["warnings"].append({"code": "AVR_UNAVAILABLE",
                "message": "Chưa đủ điều kiện tính AVR: " + avr["unavailable_reason"]})
        geometry = 'khung đệm 384×384 giữ toàn trường ảnh'
        payload["warnings"].append({"code": "RESEARCH_RESULTS", "message":
            f"AVR và DR là kết quả nghiên cứu. Grad-CAM dùng {geometry}, không phải mask tổn thương trên toàn ảnh."})
        if payload['metrics']['tortuosity_index'] is None:
            payload['warnings'].append({'code': 'TORTUOSITY_UNAVAILABLE',
                'message': 'Chưa có đoạn mạch với hai đầu và chiều dài hợp lệ để tính độ ngoằn ngoèo.'})
        payload["status"] = "WARNING"
        payload["limitations"] += (
            ' Native-pixel AVR and binary APTOS DR/Grad-CAM pad384 research; NO_DR is not healthy or low risk; no clinical validation or ICDR grading.')
        payload["processing_time_ms"] = round((time.perf_counter() - started) * 1000, 2)
        return AnalysisResponse.model_validate(payload)
    except (ImportError, OSError, ValueError, RuntimeError, KeyError, TypeError, IndexError, EOFError, pickle.UnpicklingError) as error:
        raise IntegratedModelUnavailable("Verified integrated research inference is unavailable.") from error


def _default_integrated_smoke_b64() -> str:
    image = Image.new("RGB", (128, 128), color=(0, 0, 0))
    draw = ImageDraw.Draw(image)
    draw.ellipse((14, 14, 114, 114), fill=(150, 95, 75))
    draw.line((32, 64, 96, 64), fill=(40, 22, 18), width=3)
    draw.line((64, 30, 64, 98), fill=(35, 20, 16), width=3)
    buf = io.BytesIO()
    image.save(buf, format="PNG")
    return base64.b64encode(buf.getvalue()).decode("ascii")


def verify_integrated_runtime(config, smoke_image_b64: str | None = None) -> AnalysisResponse:
    """Verify AVR/DR artifacts deserialize, validate architecture, and infer end-to-end."""
    configured_artifacts()
    request = AnalysisRequest(
        request_id=str(uuid.uuid4()),
        patient_id=None,
        image_base64=smoke_image_b64 or _default_integrated_smoke_b64(),
    )
    try:
        response = process_integrated_analysis(request, config)
    except IntegratedModelUnavailable:
        raise
    except Exception as error:
        raise IntegratedModelUnavailable(f"Integrated research smoke inference failed: {error}") from error

    if (
        response.research is None
        or response.research.avr is None
        or response.research.dr is None
        or response.risk_available is not False
        or response.risk_assessment is not None
        or response.segmentation is None
        or not response.segmentation.mask_base64
        or not response.segmentation.overlay_base64
        or not response.segmentation.gradcam_base64
    ):
        raise IntegratedModelUnavailable("Integrated smoke output is incomplete or violates clinical risk boundaries.")
    from .systemic_service import systemic_enabled
    if systemic_enabled() and (response.research.systemic is None or response.research.systemic.status != 'AVAILABLE'):
        raise IntegratedModelUnavailable('Selected systemic V1 failed the configured readiness check.')
    return response
