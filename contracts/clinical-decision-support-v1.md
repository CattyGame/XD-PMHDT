# Clinical decision support v1 — additive Analysis API contract

Scope: software support for FR-3/FR-5/FR-14–16 from actual stored research output. No calibrated systemic risk model is present. Do not fabricate hypertension/stroke/ICDR or map missing AVR/NO_DR to LOW risk. Existing result.riskAvailable=false / riskLevel=null remain authoritative clinical-risk semantics.

## Result

`result.decisionSupport` (optional on older servers) is generated server-side from immutable result.research, isMock and configVersion by `ClinicalDecisionSupport.Create(JsonElement? research, bool isMock, string configVersion)`.

Fields (camelCase JSON):

- `version`: `aura-cds-dr-v1`.
- `scope`: `DR_SCREENING_RESEARCH`.
- `screeningStatus`: `POSITIVE`, `NEGATIVE`, `UNAVAILABLE`.
- `reviewPriority`: `PRIORITY_REVIEW` for positive screening, `REVIEW_REQUIRED` otherwise. This is workflow priority, not emergency triage or a clinical risk grade.
- `summary`: Vietnamese plain-language model finding.
- `probabilityDr`: number [0,1] or null; uncalibrated model score, not patient disease risk.
- `decisionThreshold`: 0.5 or null (binary decision rule, inclusive positive); separate from clinical thresholds.
- `drModelVersion`, `drCheckpointSha256`: string or null.
- `clinicalRiskAvailable`: false; `clinicalRiskLevel`: null.
- `findings`: array of `{code, message}` including DR, AVR available/unavailable and no unsupported disease inference.
- `warnings`, `recommendations`: arrays of `{code,message}`; actionable physician review/compare original/Grad-CAM and measurement checks, no prescription, diagnosis, severity or fabricated urgency.
- `unsupportedConditions`: array including `HYPERTENSION`, `STROKE`, `CARDIOVASCULAR_RISK`, `ICDR_GRADING`, `OCT`.

Available screening requires nonmock result, integrated APTOS-A config suffix, current selected checkpoint SHA `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`, matching model version `resnet34-aptos-25e2fb41f73539e9`, `FUNDUS_FOV_PAD_384_V1`, `GRAD_CAM`, finite probability [0,1]. Missing/unverified/legacy/malformed output yields UNAVAILABLE, not NEGATIVE. No AI weight change.

## FR-5 contextual guidance (`aura-fr5-guidance-v1`)

`guidanceVersion` is an additive field on decision support and CAD V2 support. `warnings` and `recommendations` are server-generated `{code,message}` arrays. Web displays these messages directly; newly generated PDFs include them separately from physician conclusions. Historical PDFs remain immutable. Model weights, thresholds, `aura-cds-dr-v1`, CAD V2 source digests, and risk fields are unchanged. A saved doctor CAD source is required for CAD guidance in a PDF; a live unsaved selection is not report evidence.

| Verified output | Automated action / warning |
|---|---|
| DR positive | Compare original and Grad-CAM, diabetes history and eye examination; no ICDR grade or treatment inferred. |
| DR negative | Compare symptoms/history and previous eye examinations; no disease exclusion or automatic end to follow-up. |
| DR unavailable | Check input quality/model verification and obtain suitable analysis; never convert to negative. |
| AVR available | Compare disc, measurement region and calipers; morphology alone does not diagnose systemic disease. |
| AVR unavailable | Ask for visible disc, full region or stable vessel sets according to the recorded failure; never force six vessels or fill missing values. |
| ODIR H signal | Review retinal image against the source H label; do not equate this label with systemic hypertension. |
| Hypertension signal / no signal | Verify blood pressure measurements and history / retain clinical evaluation despite a negative image signal. |
| V1 CAD or stroke insufficient evidence | Obtain clinical history/examination or documented stroke history; do not interpret as negative or future-event prediction. |
| CAD V2 review / no review / unavailable | Compare verified trigger and encounter sources / continue clinical context / complete valid source analysis. |
| Systemic unverified | Obtain history and measurements, check unavailable source; do not emit a disease-specific positive suggestion. |

No branch generates a personal disease probability, LOW/MODERATE/HIGH clinical risk, drug instruction, or fixed treatment/urgency schedule. All conclusions remain with the physician. General clinical context: [NEI diabetic retinopathy](https://www.nei.nih.gov/eye-health-information/eye-conditions-and-diseases/diabetic-retinopathy), [WHO hypertension](https://www.who.int/news-room/fact-sheets/detail/hypertension). These references are not validation of the models or thresholds.

### Local Docker acceptance — 2026-12-08

Implementation commit `f4f30f2f7639c851c75dc40fdc932678efbc09fc`, branch `fix/fr5-contextual-recommendations`. Enabled on `https://localhost:5320` after isolated HTTPS candidate checks on port 5324. Only Analysis API and web images changed; the AI image, worker, model mounts, environment, thresholds and all other service configurations remain unchanged. The prior images and deployment configuration remain available through `C:\Users\nguye\.aura\ops\fr5-guidance-20261208\Rollback-AuraDemo.ps1`. No merge to develop is implied by deploying this local candidate.

- Analysis suite: 562 passed, 46 integration tests skipped without their dedicated fixture; focused guidance/PDF/trust-boundary suite: 49 passed. Web: 52 tests passed across guidance, result page, review API and doctor workspace. TypeScript/build passed; lint had existing warnings and no errors.
- Three OpenAPI specifications, CDS schemas, route coverage and 13 serialized .NET response samples passed validation. New optional fields retain compatibility with old responses.
- Two fresh real-image uploads ran through gateway, storage, queue, worker and unchanged AI. `HRF 01_dr` returned positive DR and no hypertension signal; `HRF 03_h` returned negative DR and a hypertension model signal. The software emitted the correct distinct recommendations for these outputs. These examples do not establish systemic ground truth, model accuracy or personal clinical risk.
- Synthetic TEST physician confirmations and subsequent corrections persisted without changing AI results. Browser reload showed the saved conclusion separately. The older RET211 two-image CAD source retained its digest and physician review; missing AVR still requested measurement review, not forced values.
- Desktop and 390px mobile result views passed. The real doctor workspace showed server-authored CAD advice after selecting the encounter sources; the unsaved draft did not persist. An unauthorized user and a non-doctor remained denied CAD access.
- Three PDFs downloaded through the web (DR positive, DR negative, RET211) each contained all corresponding API recommendation/warning messages. All 12 pages were rendered and visually inspected; each PDF was about 226–228 KB, below the existing limit. Guidance occupies a separate page from the physician conclusion. Old stored PDFs were not rewritten.

Local evidence (ignored, no credentials in the public receipts): `.review-evidence/fr5/tests/analysis-all.trx`, `candidate-live-verification.json`, `live-verification.json`, `doctor-live-verification.json`, `pdf-check.json`, `build.json`, `deployment.json` under `.review-evidence/fr5/`. The private TEST session and source files must not be shared.

Two initial operational failures were observed: temporary Identity/DB connectivity during the first test and a connection closure immediately after container replacement. Rechecks on the main port passed without retries or browser errors. This is functional acceptance, not a sustained-load, clean-machine or clinical validation. FR-3 clinical-risk evidence remains partial; CAD/stroke V1 remain withheld as before.

## Structured doctor review payload

Existing POST `/api/v1/doctor/analyses/{id}/reviews` gains optional `clinicalReview` object:

```json
{"isApproved":false,"baseVersion":0,"reason":"Đã đối chiếu ảnh và điều chỉnh nhận định.","clinicalReview":{"drFinding":"UNDETERMINED","conclusion":"Cần đánh giá thêm.","recommendation":"Đối chiếu khám và ảnh trước khi kết luận.","aiResultVersion":1,"cdsVersion":"aura-cds-dr-v1"}}
```

`drFinding`: `DR`, `NO_DR`, `UNDETERMINED`; conclusion required 1–2000 trimmed chars, recommendation required 1–2000; aiResultVersion positive, cdsVersion exact. Approval with clinicalReview must match valid model finding DR/NO_DR, cannot approve unavailable evidence or an opposite label. A correction requires reason, may set drFinding=UNDETERMINED, and does not force a LOW/MODERATE/HIGH risk. Optional correctedRiskLevel still validated if provided. Legacy review requests retain existing behavior.

Persist clinicalReview as nullable JSONB `analysis.doctor_reviews.clinical_review` (migration 019), alongside existing immutable result reference and audit. Recheck aiResultVersion under the existing locked transaction; stale evidence/rule version => 409. Review is append-only; source AI metrics are not overwritten. `DoctorReviewDto.clinicalReview` echoes saved data. `AnalysisDetailResponse.latestReview` is nullable and returns the latest review bound to current result and row_version, for both result and doctor detail. Reports include AI suggestion/version separately from physician conclusion/recommendation and bind both in snapshot.

Compatibility: additive fields, no rewrite of historical rows or old report snapshots. Scope/version/parser validation is required in Web; an old server without decisionSupport must not trigger a client-invented suggestion.
