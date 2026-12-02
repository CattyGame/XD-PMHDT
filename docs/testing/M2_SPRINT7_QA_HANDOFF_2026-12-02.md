# M2 Sprint 7 — QA handoff after 2026-12-02 review

**Owner:** Võ Hữu Duy (M2)  
**Source snapshot reviewed:** `develop` / `origin/develop` at `dcfe5667ec3de3591b8f989b804b1a8897109981`, tree `e3eb8430ea0eaba425a776ad21d7ec123c8dc788`.  
**Jira:** [SCRUM-402](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-402), [SCRUM-403](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-403), [SCRUM-404](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-404) — all were `In Review` when checked on 2026-12-02.  
**This update:** documentation only. The code paths below already exist on this source snapshot; no new code was needed from the M2 review. No test was run in this local update, so it makes no new claim that live DB, broker, browser, post-snapshot privacy-journal, or performance gates passed on this snapshot.

## SCRUM-402 — Query, pagination, and authorization

- The current source review found scoped SQL before aggregation, bounded results, stable timestamp/ID cursor ordering, and current authorization before cached analytics reads. `Scrum402AnalyticsPerformanceTests` seeds synthetic PostgreSQL data, captures EXPLAIN plans, checks pagination and measures query/service p95. These implementation and regression paths are already in `develop`; the remaining issue is candidate-bound evidence, not a demonstrated missing query feature.
- `docs/testing/scrum402-performance-profile.md` contains the previously measured synthetic PostgreSQL profile. It uses an in-process Profile authority fixture, so it is **not** network-to-Profile or browser E2E evidence. Keep those numbers historical; do not attribute M5's 2026-11-25 Result-readiness p95 of 5.207 ms to the Analysis query without hop-level evidence.
- Per the shared M2 review, another performance run is deferred to the agreed project-completion pass. At that point, report query-only, service with real current authority, Gateway, and browser timing separately. Preserve samples, EXPLAIN plans, environment, warm/cold settings, errors, and candidate SHA.
- Current acceptance evidence is incomplete for the final candidate: isolate the disposable PostgreSQL authority fixture from real Profile/network checks; prove positive access before cross-tenant, assignment-revoke, and authority-outage denies; check cursor boundaries and bounded count/search/export on the same candidate. No query rewrite or index addition is justified by the supplied audit.

## SCRUM-403 — Review concurrency, report versioning, replay

- Source and regression checks already describe row locking/version conflict (`409`), immutable report snapshots, replay/idempotency, and billing reconciliation. Do not infer that these guarantees were re-exercised live on the current snapshot.
- The 2026-11-25 worklist/PDF 503 observations are historical. The later 2026-11-29 TEST acceptance report records doctor worklist access and PDF creation/download, but the remaining M2 evidence should still bind the review version, result version, report bytes/hash, and current authorization to one candidate.
- Retest the integrated path: worklist → review at a base version → report snapshot → protected PDF/image bytes. Include two-clinician conflict (one winner, one `409` with draft preserved), AI v1/review v1 followed by AI v2 without review, current/revoked/expired/cross-tenant downloads, and replay with same and conflicting payloads. Keep AI v1 and v2 reviews separate.
- The privacy hardening is now present in `develop`: `analysis.erase_personal_account_data` commits a tombstone, metadata purge, and durable blob-deletion plan; `AnalysisPrivacyService` records each delete success/failure for retry. `AnalysisPrivacyPostgresTests` covers the failure/retry path, and `scripts/backup/Reconcile-PrivacyTombstones.ps1` can export/apply tombstone journals across restores. The M1 2026-12-02 report still says there is no independent verification that post-snapshot deletion journals were preserved and replayed on a live restore. M1/M6 own that operational proof; M2 supports Analysis correlation and object/hash verification. Keep metadata erase distinct from confirmed physical byte deletion.
- M1 owns restore/replay infrastructure evidence; M6 owns current authority/privacy contract; M5 owns browser waterfall and live UI flow. M2 supplies Analysis/Billing correlation and version-binding evidence. M4 aligns AI contract v1.4 and retained v1.3 compatibility/history. Do not bypass tenant filters or grant cross-schema deletion rights.

## SCRUM-404 — Defect disposition and OOP design

- The previous design document's claim that the entry-gate `defects` array was empty was stale. The current manifest lists M2's `S6-WORKLIST-404` as `CLOSED` and M1's `S6-REDIS-PROGRESS-WARNING` as `OPEN` P2. These are separate ownership records.
- The M2-supplied 2026-12-02 report says the older privacy SQL/DTO mismatch is fixed and CI-verified at `e97241c` ([run 46832319013](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013)). Do not reopen it based only on an old diff. The restore follow-up remains separate and unverified.
- The current migration initializer has 50 ordered entries and 49 distinct migration SQL files because `002_service_database_roles.sql` is repeated. The 42-step PostgreSQL run from 2026-11-24 and 45-step run recorded on 2026-11-29 are historical snapshots. The current 50-step plan has not been freshly applied or upgrade-tested in this local review.
- The checked-in `scripts/release/sprint7-entry-gate.json` still names `contracts/ai-response-1.3.schema.json` as a required contract while the current AI schemas are 1.4. This is an M4/release-gate consistency item; M2 should not silently change the contract manifest or treat the mismatch as a passing gate.
- The OOP/ERD design remains tied to real source ownership: Analysis Worker writes Analysis-owned records; IDs crossing Profile/Billing are logical references, not foreign keys; patterns must point to current code/tests. No new P0/P1 backend defect was reproduced in the supplied M2 audit, which is not a claim that every live path is defect-free.

## Evidence package still needed for QA closure

1. One clean source SHA/tree plus the matching deployment image IDs and model/config/contract/migration manifest. A source SHA alone does not establish which image was tested.
2. Raw TRX/logs that preserve executed/pass/fail/skip counts. Required PostgreSQL/broker suites skipped for a missing fixture remain `BLOCKED`/`NOT_TESTED`, not `PASS`.
3. Integrated browser and protected-byte evidence for the SCRUM-403 workflow, including correlation IDs and per-request outcomes.
4. The privacy restore/reconciliation owner, exact procedure, and evidence that metadata, blob bytes, and caches agree after replay; do not report physical erasure from a DB-only assertion.
5. Query/service/Gateway/UI timing at separate boundaries when the deferred performance pass is authorized; retain the old profile as historical evidence.
6. Updated defect/OOP references and a candidate-specific regression manifest. Keep the SCRUM-373 scientific gate open and clinical claims out of these Sprint 7 statuses.

The issue statuses remain `In Review` until QA accepts candidate-bound evidence and the Jira owners make the workflow transition. This document does not update Jira or mark any issue Done.
