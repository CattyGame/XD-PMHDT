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

## Structured doctor review

Existing POST `/api/v1/doctor/analyses/{id}/reviews` gains optional `clinicalReview` object:

```json
{"isApproved":false,"baseVersion":0,"reason":"Đã đối chiếu ảnh và điều chỉnh nhận định.","clinicalReview":{"drFinding":"UNDETERMINED","conclusion":"Cần đánh giá thêm.","recommendation":"Đối chiếu khám và ảnh trước khi kết luận.","aiResultVersion":1,"cdsVersion":"aura-cds-dr-v1"}}
```

`drFinding`: `DR`, `NO_DR`, `UNDETERMINED`; conclusion required 1–2000 trimmed chars, recommendation required 1–2000; aiResultVersion positive, cdsVersion exact. Approval with clinicalReview must match valid model finding DR/NO_DR, cannot approve unavailable evidence or an opposite label. A correction requires reason, may set drFinding=UNDETERMINED, and does not force a LOW/MODERATE/HIGH risk. Optional correctedRiskLevel still validated if provided. Legacy review requests retain existing behavior.

Persist clinicalReview as nullable JSONB `analysis.doctor_reviews.clinical_review` (migration 019), alongside existing immutable result reference and audit. Recheck aiResultVersion under the existing locked transaction; stale evidence/rule version => 409. Review is append-only; source AI metrics are not overwritten. `DoctorReviewDto.clinicalReview` echoes saved data. `AnalysisDetailResponse.latestReview` is nullable and returns the latest review bound to current result and row_version, for both result and doctor detail. Reports include AI suggestion/version separately from physician conclusion/recommendation and bind both in snapshot.

Compatibility: additive fields, no rewrite of historical rows or old report snapshots. Scope/version/parser validation is required in Web; an old server without decisionSupport must not trigger a client-invented suggestion.
