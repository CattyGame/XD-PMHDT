"""Retired inference paths cannot be re-enabled by old deployment settings."""
import importlib.util

import pytest
from fastapi.testclient import TestClient

from app.main import app
from app.services.integrated_inference import IntegratedModelUnavailable, integrated_dr_profile


@pytest.mark.parametrize('mode', ['TEST', 'DEMO', 'LIVE'])
def test_mock_settings_never_bypass_inference_auth(monkeypatch, mode):
    monkeypatch.setenv('AURA_AI_ENGINE', 'mock')
    monkeypatch.setenv('AURA_ALLOW_MOCK', 'true')
    monkeypatch.setenv('AURA_RUNTIME_MODE', mode)
    with TestClient(app) as client:
        assert client.get('/ready').status_code == 503
        assert client.post('/api/v1/analyze', json={}).status_code == 503


def test_retired_hrf_profile_fails_closed(monkeypatch):
    monkeypatch.setenv('AURA_INTEGRATED_DR_MODEL', 'hrf')
    with pytest.raises(IntegratedModelUnavailable):
        integrated_dr_profile()


@pytest.mark.parametrize('module', ['mock_service', 'dr_cnn_service'])
def test_retired_implementations_are_not_shipped(module):
    assert importlib.util.find_spec('app.services.' + module) is None
