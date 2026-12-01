# SCRUM-420 — Demo manifest and failure/recovery runbook

**Jira:** W8-M2-03 / SCRUM-420  
**Manifest:** [`SCRUM-420-demo-manifest.json`](SCRUM-420-demo-manifest.json)  
**Candidate commit when prepared:** `c1fbf5310380fa5bbaacb10df7d3d0cf3f0d9550`  
**Evidence state:** `PREPARED_NOT_EXECUTED`

## Scope and data handling

The manifest pins 100 research inputs without copying image bytes into this repository: all 45 HRF rows and the first 55 INSPIRE-AVR rows in stable manifest order. Each row carries the source path and SHA-256 recorded by its dataset manifest. HRF is marked academic research use; INSPIRE-AVR is marked CC BY 4.0. Keep raw images in the locally extracted, Git-ignored `datasets/` tree, retain the source attributions, and do not create a ZIP/repro pack containing the images.

`expectedCategory` records only the source cohort/category (HRF DR, healthy, glaucoma OOD, or INSPIRE AVR reference input). It is not an expected AI diagnosis or clinical ground truth. Runtime outcomes are intentionally `null` until measured on a pinned candidate. Do not change those fields to `MEASURED`, `UNAVAILABLE`, `LOW_QUALITY`, or `INVALID` by assumption. This source inventory is not yet the live runner's JSON manifest: that harness also requires the approved demo patient's GUID and per-file `SUCCEEDED`/`FAILED` expectation, which must be set for an isolated demo environment after the operator confirms the run plan.

The checkout used to prepare this artifact did not contain extracted `datasets/HRF` or `datasets/INSPIRE_AVR`; no AURA containers were running and `AURA_TEST_FIREBASE_TOKEN` was unset. Therefore no upload, inference, recovery, or timing result is claimed here. SCRUM-401 is still In Progress, so its live resilience evidence is also not assumed complete.

## Before running the live demo

1. Confirm the operator is permitted to use the HRF academic research set and preserve its attribution. The INSPIRE-AVR source attribution/license is documented in `data-assets/INSPIRE_AVR/README.md` and `docs/data_cards/w8_artifact_reproducibility_guide.md`.
2. Extract the two source archives locally using the commands in each dataset README. Keep extracted files under Git-ignored `datasets/`; do not commit or package them.
3. Verify each manifest SHA-256 against the extracted image bytes. Stop if a file is missing or a hash differs. Use the manifest's 100 rows as the denominator; do not drop a failed item.
4. Prepare the live runner manifest from these 100 rows, mapping each filename to the approved demo patient GUID and an asserted `SUCCEEDED` or `FAILED` outcome. Keep the richer item-level expected/observed categories (`MEASURED`, `UNAVAILABLE`, `LOW_QUALITY`, `INVALID`) in the evidence report. Never use a real patient's GUID.
5. Pin the Git SHA, compose image IDs, AI/model/config hashes, database migration state, host/worker settings, and input-manifest hash in the evidence report.
6. Use a dedicated demo patient/account and isolated demo storage/database. Do not use real patient data or credentials from shared environments. Obtain a fresh short-lived Firebase test token through the normal approved login flow; never save it in the manifest or evidence.

## Required scenario matrix

Run these scenarios against the same pinned candidate, retaining all 100 declared IDs in every ledger/count reconciliation:

| Scenario | Expected behavior to assert | Recorded outcome |
|---|---|---|
| Valid measurable fundus input | Terminal success with a measurement payload and matching input SHA | Not run |
| Measurement unavailable | Terminal result keeps value `null` and a non-empty reason; item remains in denominator | Not run |
| `LOW_QUALITY` input | Explicit quality outcome; no fabricated measurement; item remains in denominator | Not run |
| Invalid/unsupported bytes | Explicit item failure; no silent omission or replacement | Not run |
| Partial failure | Successful and failed items reconcile to 100; batch is not reported as 100% success | Not run |
| Interrupted upload / recovery | Stop after a declared subset, resume by batch ID, and verify idempotent inventory without duplicates | Not run |

For the existing live harness, `scripts/dev/test_real_batch.py` accepts only per-file `expectedStatus` values `SUCCEEDED` and `FAILED`. It does not encode `UNAVAILABLE` or `LOW_QUALITY` as distinct expected outcomes. Record those distinctions from the item-level API/ledger response in the evidence report; do not weaken the harness assertions or collapse them into success. Use `--stop-after-uploads N` and `--resume-batch-id` for the interruption/recovery path.

## Evidence to fill after execution

Create a separate run artifact (do not overwrite this plan) containing:

- candidate SHA/tree, runtime image IDs, model/config/migration hashes and manifest SHA;
- total declared = 100; measured, unavailable, LOW_QUALITY, invalid, succeeded, failed, and unknown counts;
- reconciliation proving the outcome counts cover all 100 entries, including failures;
- wall-clock duration and per-item/queue latency summaries measured from the run;
- interruption point, resumed batch ID, duplicate/ledger assertions, and recovery result;
- resource samples and exact command/exit code; missing or skipped gates remain `BLOCKED`/`SKIP`, never `PASS`.

Do not promise completion under three minutes unless the measured run actually meets it. This functional demo does not validate clinical accuracy and does not close SCRUM-373.
