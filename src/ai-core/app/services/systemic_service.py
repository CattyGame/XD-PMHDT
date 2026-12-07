"""Selected V1 source-label findings; unavailable evidence never becomes low risk."""
import os
import pickle

from PIL import Image

from ..systemic_findings import predict_images

MODEL_SHA256 = '867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d'
MODEL_VERSION = 'aura-systemic-findings-linear-v1'
FINDING_FIELDS = ('label', 'target', 'dataset', 'status', 'score', 'threshold', 'summary', 'score_interpretation')


def systemic_enabled():
    return os.getenv('AURA_SYSTEMIC_V1_ENABLED', 'false').lower() == 'true'


def analyze_systemic(rgb):
    from ..schemas.analysis import SystemicResearchResult

    result = dict(status='UNAVAILABLE', model_version=None, model_sha256=None,
                  findings=[], views_received=1, clinical_risk_available=False,
                  clinical_risk_level=None, physician_review_required=True,
                  unavailable_reason='SYSTEMIC_MODEL_UNAVAILABLE', limitations=[])
    try:
        path = os.getenv('AURA_SYSTEMIC_V1_MODEL', '')
        if not path or os.getenv('AURA_SYSTEMIC_V1_SHA256') != MODEL_SHA256:
            raise ValueError('The selected systemic V1 artifact is not configured.')
        import torch
        previous_threads = torch.get_num_threads()
        try:
            raw = predict_images(path, MODEL_SHA256, [Image.fromarray(rgb)])
        finally:
            # The offline encoder has its own budget; preserve the shared serving process budget.
            torch.set_num_threads(previous_threads)
        if (raw['model_version'] != MODEL_VERSION or raw['model_sha256'] != MODEL_SHA256
                or raw['clinical_risk_available'] is not False or raw['clinical_risk_level'] is not None
                or raw['physician_review_required'] is not True or raw['views_received'] != 1):
            raise ValueError('Unexpected systemic model provenance.')
        result.update(status='AVAILABLE', model_version=MODEL_VERSION, model_sha256=MODEL_SHA256,
                      unavailable_reason=None,
                      findings=[{key: row[key] for key in FINDING_FIELDS} for row in raw['findings']],
                      limitations=raw['limitations'])
        return SystemicResearchResult.model_validate(result).model_dump(mode='json')
    except (ImportError, OSError, ValueError, RuntimeError, KeyError, TypeError, EOFError, pickle.UnpicklingError):
        # Preserve independent DR/AVR results while exposing the failed capability explicitly.
        result.update(status='UNAVAILABLE', model_version=None, model_sha256=None, findings=[],
                      unavailable_reason='SYSTEMIC_MODEL_UNAVAILABLE',
                      limitations=['Chưa có suy luận systemic V1 hợp lệ; không suy ra kết quả âm tính hoặc nguy cơ thấp.'])
        return SystemicResearchResult.model_validate(result).model_dump(mode='json')
