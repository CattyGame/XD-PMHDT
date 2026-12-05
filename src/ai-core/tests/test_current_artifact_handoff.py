import json
import ast
import zipfile
from pathlib import Path

from scripts import manage_w8_artifact_registry as registry


def test_current_protocol_pin_matches_runtime_source():
    source = ast.parse((registry.REPO_ROOT / 'src/ai-core/app/services/avr_service.py').read_text(encoding='utf-8'))
    protocols = [node.value for node in ast.walk(source) if isinstance(node, ast.Constant)
                 and isinstance(node.value, str) and node.value.startswith('zone-b-six-native-edge-graph-v')]
    assert protocols == [registry.CURRENT_AVR_MEASUREMENT_PROTOCOL]


def virtual_registry(monkeypatch, data):
    target = Path('virtual_current_handoff.json')
    original_read, original_isfile = Path.read_text, Path.is_file
    monkeypatch.setattr(Path, 'read_text', lambda p, *a, **kw: json.dumps(data) if p == target else original_read(p, *a, **kw))
    monkeypatch.setattr(Path, 'is_file', lambda p: True if p == target else original_isfile(p))
    return target


def test_required_serving_binaries_cannot_be_made_optional(monkeypatch):
    data = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    for item in data['artifacts']:
        if not item['trackedInGit']:
            item['requiredForCurrentServing'] = False
    result = registry.verify_current_serving_registry(virtual_registry(monkeypatch, data), require_serving_binaries=True)
    assert result['ok'] is False
    assert result['servingReady'] is False
    assert result['cleanMachineReadinessSigned'] is False


def test_current_metadata_rejects_stale_postprocessing_version(monkeypatch):
    data = json.loads(registry.DEFAULT_CURRENT_SERVING_REGISTRY_PATH.read_text(encoding='utf-8'))
    data['servingProfile']['avrMeasurementProtocol'] = 'zone-b-six-native-edge-graph-v8'
    result = registry.verify_current_serving_registry(virtual_registry(monkeypatch, data))
    assert result['ok'] is False


def test_current_repro_pack_contains_both_verified_registries(tmp_path):
    output = tmp_path / 'current.zip'
    assert registry.main(['--profile', 'current', '--bundle-repro-pack', str(output)]) == 0
    with zipfile.ZipFile(output) as archive:
        assert 'docs/benchmarks/w8_current_serving_registry_v1.1.json' in archive.namelist()
        assert 'docs/benchmarks/w8_artifact_registry_v1.0.json' in archive.namelist()
        manifest = json.loads(archive.read('PACK_MANIFEST.json'))
        assert manifest['credentialsIncluded'] is False
        assert not any(p.endswith(('.pt', '.onnx', '.safetensors', '.pem')) for p in archive.namelist())


def test_current_repro_pack_api_resolves_profile_default(tmp_path):
    output = tmp_path / 'current-api.zip'
    registry.build_reproducibility_pack(output, profile='current')
    with zipfile.ZipFile(output) as archive:
        assert 'docs/benchmarks/w8_current_serving_registry_v1.1.json' in archive.namelist()
