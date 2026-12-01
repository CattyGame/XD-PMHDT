"""Default selection must follow the user's A promotion, without retired inference."""
import pytest
import json
from pathlib import Path
from app.services import integrated_inference as integration
from app import main


def test_default_dr_profile_is_selected_aptos_a(monkeypatch):
    monkeypatch.delenv('AURA_INTEGRATED_DR_MODEL', raising=False)
    assert hasattr(integration, 'integrated_dr_profile'), 'APTOS A selection is not integrated'
    assert integration.integrated_dr_profile() == 'aptos_a'


def test_normal_dr_endpoint_contract_declares_selected_default():
    root = Path(__file__).resolve().parents[3]
    contract = json.loads((root / 'contracts/ai_service_openapi.json').read_text(encoding='utf-8'))
    path = '/api/v1/research/dr-screening'
    assert path in contract['paths'], 'Selected DR endpoint is missing from the active contract'
    assert 'APTOS A default' in contract['paths'][path]['post']['summary']
