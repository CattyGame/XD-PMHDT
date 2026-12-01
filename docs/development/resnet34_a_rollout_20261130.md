> **Đã thay thế ngày 01/12/2026:** hồ sơ lịch sử; mock và ResNet34 HRF đã được gỡ khỏi runtime. Xem [cấu hình hiện hành](../ai/resnet34_a_only.md).

# ResNet34 A rollout — 30/11/2026

User decision: use the verified APTOS A checkpoint as the system DR default, retain HRF for explicit rollback. This extends the approved M4 integration (69a481d, efcc8b0, 143574f) into the M1 integration branch and deployment. It does not promote RRWNet V4 or claim clinical approval.

## Fixed artifact and compatibility

- A checkpoint SHA-256: `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`.
- A task: DR versus NO_DR; geometry `FUNDUS_FOV_PAD_384_V1`; threshold 0.5. NO_DR is not healthy/low risk.
- HRF rollback preserves its actual deployed SHA (`fa7a72d4...`) and 224 geometry. Historical 8c9114c5 registry evidence remains historical.
- Reuse existing verified A adapter and 1.4 consumers. Preserve M1 inference admission, warm-cache integrity, TLS, retry, security dependencies and resource controls.
- Fail closed for missing/corrupt artifacts or unsupported geometry; never fallback to mock/HRF implicitly. Preserve historical results and explicit rollback.
- Weights stay outside Git/images, mounted read-only. No dataset/test tuning or retraining.

## Implementation and evidence

1. RED: default selection and rollback behavior tests; confirm the old branch fails because A is unavailable/default HRF.
2. Integrate only M4 serving/contracts/worker/web/PDF changes and dependencies. Keep unrelated Kaggle training work out unless needed to reproduce preprocessing tests.
3. Make normal integrated/DR entry points select A by default; explicit `hrf` selects the old artifact. Update Compose, deployment/bootstrap scripts, artifact metadata and current handoff docs without rewriting historical benchmarks.
4. Verify Python suite, worker/API tests, relevant web tests/build and contract generation. Exercise actual A and HRF checkpoints, corrupt-hash failure and 384/224 compatibility.
5. Update the local TEST stack after consumers are upgraded; prove ready/inference returns A's SHA/geometry and null/risk semantics. Exercise rollback then restore A. Preserve volumes and existing data. Record actual resource/timing limits; do not reuse old latency/security attestations for changed images.

## Progress

- Branch: `feat/m4-resnet34-a-rollout`, base `b07f4eb`; existing linked workspace reused.
- Repository scan: M4 already selected A on its feature branch, but the M1 TEST deployment and artifact sidecar remain on the old state.
- Independent reviewer not requested; execution and review remain in this session.

- Integrated serving/contract1.4 + worker/API/PDF/web consumers ported. Normal DR endpoint and integrated pipeline default to A; HRF is explicit rollback. Main M1 fair admission and idempotent warm/config changes preserved.
- Verification: full Python 315 passed / 3 skipped after isolated rerun (first parallel performance attempt failed; unchanged isolated Frangi test passed). Four additional default/contract tests passed. Worker 54 passed / 6 integration skips; API/PDF 487 passed / 29 integration skips; web 577 passed / 3 optional wire replay skips; web production build and OpenAPI1.4 sync passed.
- Startup guard rejects missing deployment before starting any legacy container. Native demo launcher now uses the reviewed Compose deployment and supports explicit rollback.
- Remaining before rollout acceptance: build immutable images, source/hash verification, fresh source/image scan, real deployed A/HRF/A + queued analysis and persisted annotations; evidence and final commit/PR status.

## Completion — 01/12/2026

- Local TEST project `aura-resnet34-a` is running with A default, source678dc86. Actual TLS/Identity JWT A→HRF→A and corrupt-hash503 checks passed. Normal DR endpoint selects A.
- Fresh Firebase fixture and two public native images traversed upload/broker/worker/DB/private Blob: one completed A result, one quality rejection; credit capture/release reconciled. Old-patient duplicate uploads preserve historical provenance. No fabricated clinical labels.
- Actual protected REST/4 PNGs (heatmap384), legacy224 read compatibility,66 AI source-file hashes and deployed web parser asset verified. Two actual REST→TypeScript replay tests passed.
- Four changed images/source scan PASS with0 blockers/exceptions. See `docs/benchmarks/resnet34_a_rollout_20261201.json` for exact scope.
- TEST CA/leaves expired during rollout and were renewed only in the rollout copy; original PKI and Windows trust store unchanged. Browser may require trusting the supplied public TEST CA; no interactive browser session claimed.
- Start with `scripts/dev/Start-AuraDemo.ps1`; explicit `-DrModel hrf` is rollback, default returns A. Use only the reviewed current Compose and wait for in-flight work before changing profiles.
- Original volumes/checkpoints/history retained. RRWNet unchanged. Develop/cloud/load-p95/Iowa acceptance are not implied by this deployment.
