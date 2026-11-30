import sys
import os
import pytest

# Ensure src/ai-core is on sys.path for test discovery
AI_CORE_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if AI_CORE_DIR not in sys.path:
    sys.path.insert(0, AI_CORE_DIR)


@pytest.fixture(autouse=True)
def legacy_hrf_fixture_profile(monkeypatch):
    # Existing synthetic fixtures describe HRF224; default-selection tests explicitly remove this override.
    monkeypatch.setenv('AURA_INTEGRATED_DR_MODEL', 'hrf')
