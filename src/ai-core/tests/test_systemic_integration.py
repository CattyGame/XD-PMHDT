"""Synthetic wire fixtures only; model/doctor decisions are never manufactured for serving."""
import copy
import sys
from types import SimpleNamespace

import numpy as np
import pytest

from app.schemas.analysis import SystemicResearchResult
from app.services import systemic_service as service


def output():
    rows = []
    for label in ['odir_h_label', 'hypertension', 'coronary_artery_disease', 'stroke_history']:
        weak = label in ('coronary_artery_disease', 'stroke_history')
        rows.append(dict(label=label, target='Synthetic source label', dataset='ODIR' if label == 'odir_h_label' else 'RET_AMRITA',
                         status='INSUFFICIENT_EVIDENCE' if weak else 'REVIEW_SIGNAL', score=None if weak else .7,
                         threshold=None if weak else .5035555166917055 if label == 'odir_h_label' else .3812116183078565,
                         summary='Synthetic source finding',
                         score_interpretation='WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE' if weak else
                         'UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY'))
    return dict(model_version=service.MODEL_VERSION, model_sha256=service.MODEL_SHA256, findings=rows,
                limitations=['Synthetic fixture'], views_received=1, physician_review_required=True,
                clinical_risk_available=False, clinical_risk_level=None)


@pytest.fixture
def configured(monkeypatch):
    monkeypatch.setenv('AURA_SYSTEMIC_V1_ENABLED', 'true')
    monkeypatch.setenv('AURA_SYSTEMIC_V1_MODEL', 'synthetic/model.json')
    monkeypatch.setenv('AURA_SYSTEMIC_V1_SHA256', service.MODEL_SHA256)
    threads = []
    monkeypatch.setitem(sys.modules, 'torch', SimpleNamespace(get_num_threads=lambda: 1, set_num_threads=threads.append))
    monkeypatch.setattr(service, 'predict_images', lambda *args: output())
    return threads


def test_verified_result_preserves_insufficient_heads_and_thread_budget(configured):
    result = service.analyze_systemic(np.full((32, 32, 3), 80, np.uint8))
    assert result['status'] == 'AVAILABLE' and result['model_sha256'] == service.MODEL_SHA256
    assert result['clinical_risk_available'] is False and result['clinical_risk_level'] is None
    assert result['findings'][2]['score'] is None and result['findings'][3]['status'] == 'INSUFFICIENT_EVIDENCE'
    assert configured == [1]


def test_wrong_artifact_is_unavailable_not_negative(configured, monkeypatch):
    monkeypatch.setenv('AURA_SYSTEMIC_V1_SHA256', 'wrong')
    result = service.analyze_systemic(np.full((32, 32, 3), 80, np.uint8))
    assert result['status'] == 'UNAVAILABLE' and result['model_sha256'] is None and not result['findings']


@pytest.mark.parametrize('change', ['weak_score', 'clinical_risk', 'threshold', 'duplicate'])
def test_malformed_findings_fail_closed(configured, monkeypatch, change):
    raw = output()
    if change == 'weak_score': raw['findings'][2]['score'] = .8
    elif change == 'clinical_risk': raw['clinical_risk_available'] = True
    elif change == 'threshold': raw['findings'][0]['threshold'] = .5
    else: raw['findings'][1] = copy.deepcopy(raw['findings'][0])
    monkeypatch.setattr(service, 'predict_images', lambda *a: raw)
    result = service.analyze_systemic(np.full((32, 32, 3), 80, np.uint8))
    assert result['status'] == 'UNAVAILABLE' and result['findings'] == []


def test_unavailable_schema_cannot_carry_fabricated_findings():
    raw = output()
    raw.update(status='UNAVAILABLE', unavailable_reason='missing')
    with pytest.raises(ValueError): SystemicResearchResult.model_validate(raw)
