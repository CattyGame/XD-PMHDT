# Sprint 6 repair and acceptance handoff — 29/11/2026

Branch: `fix/sprint6-completion`, based on `origin/develop@1e4846601bb259ae6b4ef4a738347f25f9ceaa86`. Scope: the 18 Sprint 6 issues SCRUM-380–397. No Jira transitions, merge, push or clinical-gate closure is implied by this report.

Update: the component-only boundaries below describe the initial repair pass. The subsequent common TEST deployment, additional worklist fix (508 Analysis tests), production browser smoke and candidate-image binding are documented in [SCRUM-397 TEST acceptance](scrum397_test_acceptance_20261129.md). The final external SHA-bound strict gate report determines acceptance; the earlier component-only manifest is historical.

## Implemented repairs

### SCRUM-395: durable admin decision inbox

Account status changes now append `AccountStatusChanged` in the same Identity transaction as the status and owner audit. Role/capability and clinic decisions reuse their existing source audit events. Profile's audit collector commits the projection and recipient notification obligation together; a failed outbox insert rolls back collector acceptance, so the producer retries instead of losing a decision.

`profile.admin_decision_notifications` belongs to Profile. Account decisions have no fabricated tenant; clinic decisions target current active clinic admins. Notification pulls at most 25 pending rows with a signed `aura-profile` / `profile:notify` credential restricted to `notification-api`, saves through its existing inbox dedup key `(account_id,event_id)`, then acknowledges Profile. Lost requests/ACKs do not create duplicate inbox items. Services do not write each other's databases.

`ADMIN_DECISION` is an in-app item with generic text, no raw reason, patient data, analysis/order ID, or push/email claim. It opens the user's own `/notifications` inbox. Current identity checks still apply when reading; a disabled account's decision remains stored for a later authorized login. The admin UI says delivery is queued, not already received. No FCM job is created for this new mandatory in-app notification.

Contracts: `contracts/admin-decisions-openapi.yaml`, Profile refs, Notification type/path schema and Audit action enum. Frontend parser rejects mixed analysis/order identities or arbitrary routes for admin decisions.

### SCRUM-396 / SCRUM-391: real cross-service test dependencies

The consultation fixture now registers `IConsultationDeliveryAuthorizer` and `ConsultationPushDispatcher` exactly as production does. It keeps the actual current-authority checks and FCM spy; no always-allow bypass was added. The previously failing suite completes repository, role/clinic, live socket revoke, dedup, generic push and cancellation-after-revoke assertions.

### SCRUM-397: evidence-bound gate

`verify_sprint7_entry_gate.py --candidate-manifest ...` requires a manifest for the clean current candidate SHA, explicit environment, evidence run identity, complete required checks, images, source migration/initializer/contracts and unchanged evidence/input hashes. Analysis, Billing, Worker and M1 checks must use actual TRX counters. Empty checks, missing manifest, operator PASS strings alone, stale SHA, skipped tests and modified artifacts cannot produce PASS. Extra FAIL/SKIP overrides also fail the gate.

`create_candidate_manifest.py` retains resolvable absolute paths for evidence outside the repository instead of discarding directories. Required checks include M1 regression, cross-service consultation and frontend journeys; the ADR-005 workflow now includes M1 TRX in its manifest. This workflow's partial candidate must still report remaining image/frontend/AI/full-deployment checks as incomplete unless those artifacts are actually supplied.

The unit-test positive candidate is explicitly a synthetic verifier fixture. It is not release evidence and is never used to close project blockers. `SCRUM-373` remains OPEN and OCT inference DEFERRED.

### Migration compatibility

Forward migration `023_admin_decision_notifications.sql` adds the Profile outbox and the narrow Notification inbox type/tenant extension. Runtime roles cannot change a recipient or access another service's table. The initializer has 45 ordered steps and still runs release audit hardening last.

Replaying the historical bootstrap against a populated inbox reproduced a constraint failure: 017/020 narrowed the allowed type set. Their bootstrap guards now preserve an already-installed wider contract. Existing decision rows survive replay; no stored decisions are relabeled or deleted. The regression also confirms non-admin notifications still cannot omit their tenant.

## Deploying this repair in TEST

1. Apply the reviewed initializer/migration plan with the database operator identity; preserve existing volumes. On an existing deployment, 023 is the forward schema change. Do not skip final runtime audit hardening. Review the populated replay regression before re-running bootstrap.
2. Use `scripts/dev/Grant-AuditScopes.py --registry <existing-private-registry>` for the preview, then `--apply` for the authorized TEST deployment. The registry must be outside Git. This preserves existing principals, secret hashes and grants, and adds `profile:notify` only to Notification. The example registry also declares the scope for fresh setup.
3. Restart Identity to load the registry; deploy Profile and Notification from the same candidate, then the other updated services. The audit publisher and notification collector retry temporary dependency failures.
4. Change a synthetic account/clinic status. Check its source audit/outbox, Profile recipient obligation and exactly one recipient inbox item. Test stale `expectedVersion`, an outbox outage, a lost ACK and unauthorized service tokens. No patient data or actual provider email is needed for these tests.
5. Generate the common candidate manifest using actual images, weights/configuration and test artifacts. Run the strict entry gate with `--candidate-manifest`. Resolve each blocker with evidence; do not delete blockers or substitute mock journeys for full-deployment acceptance.

## Evidence and task coverage

Local fixtures use disposable PostgreSQL, RabbitMQ and Azurite with generated credentials. Only owned fixtures are stopped; project databases/volumes and Kaggle training are untouched. Evidence directory: `.superpowers/sprint6-completion/` (ignored, contains private fixture state; never upload the whole directory).

| Tasks | Implemented scope and evidence | Remaining acceptance boundary |
|---|---|---|
| M1: 380,381,382,383 | Shared audit/redaction, camera grants/replay, TLS configuration, versioned catalog/history/usage/templates. M1 includes actual RabbitMQ and private Azurite tests; Billing PostgreSQL and source guardrails run separately. | NiFi/TLS live drill is inherited from the prior reviewed source, not newly rerun here. |
| M2: 384,385,386 | Nullable analytics, Billing response checks, clinician/research alerts, feedback, authorized export and PostgreSQL golden regressions. | Whole deployment still requires its common candidate and role/revoke checks. |
| M2:391 / M6:396 | Consultation persistence, lost-ACK dedup, pagination/catch-up, 4-role/2-clinic matrix, actual sockets and FCM transport spy now complete. | FCM accepted is not physical-device receipt. |
| M4:387,388,392 | Research contract, null/reason/provenance, model card/registry and durable versioned rollout/replay. Existing HTTP runtime/restart harness is run in Frangi mode. | Frangi HTTP proof does not claim full CNN/Worker/DB/Web/PDF acceptance or Iowa bias PASS. |
| M5:389,393,394 | Protected layers, geometry, versioned feedback, portal adapters, stable Chat retry/catch-up and revoke cleanup; frontend component and browser contract journeys. | Browser mock journeys are labeled mock, not a deployed-backend acceptance run. |
| M6:390,395 | Current authority/lifecycle/last-admin guards plus durable admin-decision delivery, current-scope JWT checks and own inbox parsing. | Real TEST must load the new service scope and deploy the updated services. |
| M6:397 | Missing/changed/skipped evidence now fails closed; candidate and required TRX binding are checked. | Keep the final gate unaccepted until a complete deployed candidate supplies all mandatory evidence. |

The final execution summary and selected logs/TRX are handed over separately with the exact repair commit. A clean component run establishes the listed scope; it does not automatically change all Jira issues to Done or declare the whole project clinically validated.

## Verified local results

| Check | Result |
|---|---|
| Solution build | PASS, 0 errors / 0 warnings |
| M1 PostgreSQL + RabbitMQ + Azurite | 53/53 PASS, 0 skipped |
| Billing / Analysis / Worker | 32/32, 504/504, 37/37 PASS, 0 skipped |
| Profile | HTTP 21/21, PostgreSQL 47/47; Identity and Profile last-admin races PASS |
| Notification inbox | 27/27 PASS |
| Cross-service consultation | All six groups PASS; assign/member/account socket closure 666/817/790 ms, below 5000 ms |
| Fresh and populated bootstrap replay | 45-step plan PASS, new inbox rows preserved |
| Frontend Vitest | 59 files / 574 tests PASS, including admin-decision parser and rendered inbox |
| Frontend build/lint | PASS; existing React lint warnings remain non-fatal |
| Chromium contract journeys | 16/16 PASS; HTTP/WebSocket mocks explicitly enabled in the test harness |
| AI Sprint 6 / registry | 15/15 PASS; 4-cohort registry checks PASS |
| AI HTTP runtime | Real Uvicorn Frangi activation, replay, restart, rollback and corrupt-state 503 PASS; not full CNN deployment |
| Release verifier regression | 12 tests PASS, including missing models and operator-log replacement of required DB TRX |
| Development config harness | 65 checks PASS; this script itself does not exercise Docker/HTTP |
| Serialized response contracts | 13 Analysis and 8 Billing/Notification samples PASS, plus 4 affected OpenAPI documents validated |

The first frontend build exposed the missing exhaustive label for ADMIN_DECISION; it was fixed with a failing-then-passing rendered-inbox test and the complete 574-test suite/build rerun. Initial audit fixture errors and intermediate failed runs are not counted as product acceptance evidence.

PR CI also exposed an inherited malformed flow-mapping description in the Analytics revenue OpenAPI (SCRUM-384): an unquoted comma became an unintended YAML key. The description is now quoted; response fields and runtime calculations are unchanged. Internal decision operations explicitly declare the same ServiceTokenAuth scheme as the parent Profile contract.
