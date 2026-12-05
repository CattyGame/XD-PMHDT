"""Config preparation must leave readers and the HTTP event loop available."""
import asyncio
import json
import threading
from concurrent.futures import ThreadPoolExecutor

import pytest
from starlette.requests import Request

from app import main
from app.inference_admission import FairInferenceSlot
from app.services import runtime_registry
from app.services.runtime_registry import RuntimeManifestError, RuntimeManifestRegistry


@pytest.fixture
def registry(tmp_path, monkeypatch):
    monkeypatch.delenv("AURA_BOOTSTRAP_MANIFEST_ID", raising=False)
    monkeypatch.delenv("AURA_FRANGI_CONFIG_PATH", raising=False)
    monkeypatch.setenv("AURA_INTEGRATED_RESEARCH_ENABLED", "false")
    return RuntimeManifestRegistry(state_path=tmp_path / "runtime-state.json")


def activate(registry, **kwargs):
    entry = registry.list_manifests()[1]
    return registry.activate_manifest({
        "expectedVersion": registry.get_active_snapshot().version,
        "artifactManifestId": entry.artifact_manifest_id,
        "thresholdConfigSha256": entry.threshold_config_sha256,
        "reason": "Concurrency regression",
    }, **kwargs)


def command(registry, action, version, **kwargs):
    if action == "rollback":
        return registry.rollback_manifest(version, "Concurrency regression", **kwargs)
    entry = registry.list_manifests()[2]
    return registry.activate_manifest({
        "expectedVersion": version,
        "artifactManifestId": entry.artifact_manifest_id,
        "thresholdConfigSha256": entry.threshold_config_sha256,
        "reason": "Concurrency regression",
    }, **kwargs)


@pytest.mark.parametrize("action", ["activate", "rollback"])
@pytest.mark.parametrize("phase", ["prepare", "smoke"])
def test_readers_keep_previous_snapshot_during_candidate_work(registry, monkeypatch, action, phase):
    activate(registry, smoke_runner=lambda _: None)
    previous = registry.get_active_snapshot()
    entered, release = threading.Event(), threading.Event()

    def slow_work(*args):
        entered.set()
        assert release.wait(3)
        return resolve(*args) if phase == "prepare" else None

    resolve = registry._resolve_verified_config
    if phase == "prepare":
        monkeypatch.setattr(registry, "_resolve_verified_config", slow_work)
    with ThreadPoolExecutor(max_workers=2) as pool:
        update = pool.submit(command, registry, action, previous.version,
                             smoke_runner=slow_work if phase == "smoke" else lambda _: None)
        try:
            assert entered.wait(2)
            reader = pool.submit(registry.get_active_snapshot)
            assert reader.result(timeout=0.5) is previous
        finally:
            release.set()
        assert update.result(timeout=3).version == previous.version + 1


@pytest.mark.parametrize("action", ["activate", "rollback"])
def test_late_candidate_cannot_overwrite_concurrent_commit(registry, action):
    activate(registry, smoke_runner=lambda _: None)
    previous = registry.get_active_snapshot()
    entered, release = threading.Event(), threading.Event()

    def slow_smoke(_):
        entered.set()
        assert release.wait(3)

    with ThreadPoolExecutor(max_workers=2) as pool:
        late = pool.submit(command, registry, action, previous.version,
                           smoke_runner=slow_smoke, idempotency_key="late")
        try:
            assert entered.wait(2)
            winner = pool.submit(activate, registry, smoke_runner=lambda _: None, idempotency_key="winner")
            committed = winner.result(timeout=0.5)
        finally:
            release.set()
        with pytest.raises(RuntimeManifestError) as conflict:
            late.result(timeout=3)
    assert conflict.value.error_code == "ERR_VERSION_CONFLICT"
    assert registry.get_active_snapshot() is committed
    assert registry.get_idempotent_receipt("late") is None
    restored = RuntimeManifestRegistry(state_path=registry._state_path)
    assert restored.get_view() == registry.get_view()


@pytest.mark.parametrize("action", ["activate", "rollback"])
def test_failed_smoke_preserves_state_and_canonical_configs(registry, action):
    activate(registry, smoke_runner=lambda _: None)
    previous = registry.get_active_snapshot()
    paths = [registry._state_path, *registry._config_dir.glob("*.yaml"), registry._manifest_path]
    before = {path: path.read_bytes() for path in paths}

    def fail(_):
        raise ValueError("candidate rejected")

    with pytest.raises(RuntimeManifestError) as error:
        command(registry, action, previous.version, smoke_runner=fail, idempotency_key="failed")
    assert error.value.error_code == "ERR_SMOKE_CHECK_FAILED"
    assert registry.get_active_snapshot() is previous
    assert registry.get_idempotent_receipt("failed") is None
    assert {path: path.read_bytes() for path in paths} == before


@pytest.mark.parametrize("action", ["activate", "rollback"])
@pytest.mark.parametrize("same_payload", [True, False])
def test_concurrent_idempotency_rechecks_receipt_at_commit(registry, action, same_payload):
    activate(registry, smoke_runner=lambda _: None)
    entered, release = threading.Event(), threading.Event()

    def slow_smoke(_):
        entered.set()
        assert release.wait(3)

    with ThreadPoolExecutor(max_workers=2) as pool:
        late = pool.submit(command, registry, action, 2, smoke_runner=slow_smoke, idempotency_key="shared")
        try:
            assert entered.wait(2)
            if same_payload:
                winner = pool.submit(command, registry, action, 2,
                                     smoke_runner=lambda _: None, idempotency_key="shared")
            else:
                winner = pool.submit(activate, registry, smoke_runner=lambda _: None, idempotency_key="shared")
            receipt = winner.result(timeout=0.5)
        finally:
            release.set()
        if same_payload:
            assert late.result(timeout=3) is receipt
        else:
            with pytest.raises(RuntimeManifestError) as conflict:
                late.result(timeout=3)
            assert conflict.value.error_code == "ERR_IDEMPOTENCY_CONFLICT"
    assert registry.get_active_snapshot().version == 3
    assert registry.get_idempotent_receipt("shared") is receipt


@pytest.mark.parametrize("action", ["activate", "rollback"])
def test_late_smoke_failure_preserves_other_writers_commit(registry, action):
    activate(registry, smoke_runner=lambda _: None)
    entered, release = threading.Event(), threading.Event()

    def fail_late(_):
        entered.set()
        assert release.wait(3)
        raise ValueError("candidate rejected after another commit")

    with ThreadPoolExecutor(max_workers=2) as pool:
        failed = pool.submit(command, registry, action, 2, smoke_runner=fail_late, idempotency_key="failed")
        try:
            assert entered.wait(2)
            committed = pool.submit(activate, registry, smoke_runner=lambda _: None).result(timeout=0.5)
            persisted = registry._state_path.read_bytes()
        finally:
            release.set()
        with pytest.raises(RuntimeManifestError) as error:
            failed.result(timeout=3)
    assert error.value.error_code == "ERR_SMOKE_CHECK_FAILED"
    assert registry.get_active_snapshot() is committed
    assert registry._state_path.read_bytes() == persisted
    assert registry.get_idempotent_receipt("failed") is None


@pytest.mark.parametrize("action", ["activate", "rollback"])
def test_config_handlers_leave_event_loop_available(registry, monkeypatch, action):
    activate(registry, smoke_runner=lambda _: None)
    monkeypatch.setattr(main, "RUNTIME_REGISTRY", registry)
    entered, heartbeat = threading.Event(), threading.Event()

    def smoke(_):
        entered.set()
        assert heartbeat.wait(0.5), "HTTP event loop blocked during candidate smoke"

    monkeypatch.setattr(runtime_registry, "default_smoke_runner", smoke)
    entry = registry.list_manifests()[2]
    payload = {"expectedVersion": 2, "reason": "Event loop regression"}
    if action == "activate":
        payload.update(artifactManifestId=entry.artifact_manifest_id,
                       thresholdConfigSha256=entry.threshold_config_sha256)

    async def receive():
        return {"type": "http.request", "body": json.dumps(payload).encode()}

    async def run():
        async def tick():
            while not entered.is_set():
                await asyncio.sleep(0.001)
            heartbeat.set()

        tick_task = asyncio.create_task(tick())
        try:
            handler = main.put_internal_ai_config if action == "activate" else main.rollback_internal_ai_config
            return await handler(Request({"type": "http"}, receive), None, None)
        finally:
            tick_task.cancel()
            await asyncio.gather(tick_task, return_exceptions=True)

    assert asyncio.run(run())["version"] == 3


def test_cancelled_config_request_keeps_inference_slot_until_worker_finishes(registry, monkeypatch):
    monkeypatch.setenv("AURA_INTEGRATED_RESEARCH_ENABLED", "true")
    monkeypatch.setattr(main, "RUNTIME_REGISTRY", registry)
    slot = FairInferenceSlot()
    monkeypatch.setattr(main, "CNN_SLOT", slot)
    monkeypatch.setattr(main, "_mark_integrated_warm", lambda _: None)
    entered, release = threading.Event(), threading.Event()

    def smoke(_):
        entered.set()
        assert release.wait(3)

    monkeypatch.setattr(runtime_registry, "default_smoke_runner", smoke)
    entry = registry.list_manifests()[1]

    async def receive():
        return {"type": "http.request", "body": json.dumps({
            "expectedVersion": 1, "reason": "Cancellation regression",
            "artifactManifestId": entry.artifact_manifest_id,
            "thresholdConfigSha256": entry.threshold_config_sha256,
        }).encode()}

    async def run():
        task = asyncio.create_task(main.put_internal_ai_config(Request({"type": "http"}, receive), None, None))
        try:
            assert await asyncio.to_thread(entered.wait, 2)
            task.cancel()
            await asyncio.gather(task, return_exceptions=True)
            acquired = slot.acquire(blocking=False)
            if acquired:
                slot.release()
            assert not acquired, "Cancellation released the slot while candidate smoke is still running"
        finally:
            release.set()
            # Wait for the real worker to finish before restoring shared globals.
            for _ in range(200):
                if registry.get_active_snapshot().version == 2 and slot.acquire(blocking=False):
                    slot.release()
                    break
                await asyncio.sleep(0.01)
            else:
                pytest.fail("Config worker did not finish and release its inference slot")

    asyncio.run(run())
