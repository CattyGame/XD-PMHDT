"""Default selection must follow the user's A promotion, with explicit HRF rollback."""
import pytest
import json
from pathlib import Path
from app.services import integrated_inference as integration
from app import main


def test_default_dr_profile_is_selected_aptos_a(monkeypatch):
    monkeypatch.delenv('AURA_INTEGRATED_DR_MODEL', raising=False)
    assert hasattr(integration, 'integrated_dr_profile'), 'APTOS A selection is not integrated'
    assert integration.integrated_dr_profile() == 'aptos_a'


def test_hrf_is_only_an_explicit_rollback_profile(monkeypatch):
    monkeypatch.setenv('AURA_INTEGRATED_DR_MODEL', 'hrf')
    assert hasattr(integration, 'integrated_dr_profile'), 'Explicit rollback selection is missing'
    assert integration.integrated_dr_profile() == 'hrf'
    monkeypatch.setenv('AURA_INTEGRATED_DR_MODEL', 'typo')
    with pytest.raises(integration.IntegratedModelUnavailable):
        integration.integrated_dr_profile()


def test_normal_dr_endpoint_uses_a_by_default_and_hrf_only_when_selected(monkeypatch):
    from app.services import dr_aptos_service, dr_cnn_service
    monkeypatch.delenv('AURA_INTEGRATED_DR_MODEL', raising=False)
    monkeypatch.setenv('AURA_DR_APTOS_CHECKPOINT', 'aptos.pt')
    monkeypatch.setenv('AURA_DR_APTOS_SHA256', 'a' * 64)
    monkeypatch.setenv('AURA_DR_CNN_CHECKPOINT', 'hrf.pt')
    monkeypatch.setenv('AURA_DR_CNN_SHA256', 'b' * 64)
    monkeypatch.setattr(dr_aptos_service, 'screen_dr_aptos', lambda *args: ('aptos', args[1:]))
    monkeypatch.setattr(dr_cnn_service, 'screen_dr_cnn', lambda *args: ('hrf', args[1:]))
    monkeypatch.setattr(main, 'run_research_inference', lambda request, config, path, digest, inference: inference(None, path, digest))
    assert main.research_dr_screening(None, None) == ('aptos', ('aptos.pt', 'a' * 64))
    monkeypatch.setenv('AURA_INTEGRATED_DR_MODEL', 'hrf')
    assert main.research_dr_screening(None, None) == ('hrf', ('hrf.pt', 'b' * 64))


def test_normal_dr_endpoint_contract_declares_selected_default():
    root = Path(__file__).resolve().parents[3]
    contract = json.loads((root / 'contracts/ai_service_openapi.json').read_text())
    path = '/api/v1/research/dr-screening'
    assert path in contract['paths'], 'Selected DR endpoint is missing from the active contract'
    assert 'APTOS A default' in contract['paths'][path]['post']['summary']
