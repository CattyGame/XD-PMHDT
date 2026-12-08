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

## FR-3 — results available, clinical-risk validation incomplete

The original project proposal requires viewing AI diagnostic results **and risk levels**. Displaying screening signals, morphology or a doctor's confirmation does not satisfy the clinical-risk evidence part. FR-3 remains PARTIAL for the full proposal; the software must explicitly expose the missing evidence.

Additive optional fields on `result.decisionSupport`:

- `clinicalRiskStatus`: `NOT_VALIDATED`. This is an evidence status, not a risk grade or workflow priority.
- `clinicalRiskReasons`: four server-authored `{code,message}` entries covering DR, hypertension, CAD and stroke. Missing/unverified DR or systemic outputs have explicit unavailable reasons. API, web, PDF and batch CSV use the same messages. Older clients/servers remain compatible when these optional fields are absent.

| Proposal scope | Existing model output | What remains missing |
|---|---|---|
| DR / diabetes complications | ResNet34 A binary DR/NO_DR and Grad-CAM | ICDR severity and validated complication-risk probability; DR score is not diabetes diagnosis or personal risk. |
| Hypertension | Systemic V1 source-label signal; ODIR H is shown separately | Blood-pressure-confirmed target, independent validation and probability calibration; an ODIR H label is not systemic hypertension diagnosis. |
| Coronary disease / cardiovascular risk | V1 withheld; CAD V2 band 0.03 suggests physician review | Independent CAD validation and a specified, calibrated risk endpoint/time horizon. Extra positive signals do not establish clinical risk. |
| Stroke | V1 stroke-history head withheld | Reliable outcome labels, independent validation; prior stroke history is not future-stroke risk. |
| AVR/CRAE/CRVE, density, tortuosity | Numeric morphology when measurable | These measurements alone do not supply disease-risk thresholds; missing measurements remain null. |

`AnalysisResultMapper` now withholds unvalidated legacy risk fields even when stored numeric scores look plausible or `riskAvailable` is true. No selected model has clinical-risk validation; raw JSONB remains unchanged and a `UNVALIDATED_STORED_RISK_WITHHELD` warning identifies affected historical data. Risk fields remain false/null. Batch, campaign/research exports, alerts and statistics no longer bypass this policy through direct JSON extraction. Explicit physician-authored corrected risk remains separate; approval alone cannot turn an old AI grade into a physician grade.

Web exposes a visible “Phạm vi mức nguy cơ lâm sàng” region and avoids duplicate generic warnings. PDF prints the four reasons next to the main AI findings, separate from physician conclusions. CSV adds `clinicalRiskStatus` and JSON `clinicalRiskReasons` at the end (28 columns; the prior 26 column positions are unchanged). No missing/negative result becomes LOW, no numeric score is presented as a calibrated patient probability, and no model/threshold is changed.

New FR-3 explanation fields are excluded **only from the encounter source evidence digest** to keep the preceding source-version digest stable. Report snapshots still include them so exported content is auditable. Existing stored reports remain immutable. A source result/version change still invalidates the encounter source as before.

To finish the remaining evidence portion, define each disease target and time horizon, collect trustworthy labels with patient-independent development/calibration/test splits, validate discrimination and calibration against a locked external test set, specify the accepted clinical thresholds and obtain physician review. Then release a separately versioned validated risk model/policy. These are model/evidence tasks; adding labels or mapping current scores to colors cannot complete them.

### Nghiệm thu FR-3 trên máy local — 08/12/2026

- Source triển khai: `b5cb0ce6329751bbbb6098414bfe988bba867c41`, nhánh `fix/fr3-risk-evidence`, demo `https://localhost:5320`. Chỉ thay image Analysis API và web; image AI, worker, cấu hình, ngưỡng, model mounts và các dịch vụ khác giữ nguyên. Bản API/web FR-5 trước đó được giữ để rollback tại `%USERPROFILE%\.aura\ops\fr3-evidence-20261208\Rollback-AuraDemo.ps1`.
- 570 kiểm thử Analysis API qua, 46 test tích hợp không bật trong lượt unit. Đã chạy riêng 8 kiểm thử PostgreSQL liên quan sau 55 migration trong container tạm: tất cả qua, container đã gỡ, DB demo không bị sửa bởi fixture. Kiểm tra cả 20 lượt đọc batch đồng thời, cảnh báo/phân quyền, export và trường hợp bác sĩ phê duyệt nguồn `LOW` cũ nhưng không ghi mức nguy cơ riêng.
- 57 kiểm thử web qua; TypeScript, build web, ba OpenAPI spec, kiểm tra route và 13 phản hồi .NET tuần tự hóa đều qua.
- Hồi quy trên các **ca ảnh thật đã có**: DR dương và âm, tín hiệu huyết áp có/chưa có, cùng RET211 với gợi ý CAD từ hai ảnh và AVR thiếu. Không huấn luyện, thay trọng số hay suy luận lại để tạo kết quả đẹp hơn. Các kết quả AI, phiên bản nguồn và đánh giá bác sĩ đã lưu giữ nguyên; digest lượt khám và CAD trước thay đổi vẫn khớp.
- Trên cổng chính: vùng giải thích FR-3 ở màn hình kết quả và workspace bác sĩ hiển thị đúng bốn thông điệp API. Desktop và mobile 390px qua, không lỗi JavaScript. Đổi lựa chọn ảnh CAD không tạo mức nguy cơ; bản nháp bác sĩ không tự lưu.
- Ba PDF thực tải qua web đều chứa đầy đủ lý do FR-3, nhận định/khuyến nghị hiện hành và kết luận bác sĩ riêng; mỗi tệp 4 trang, khoảng 229–232 KB, đã render và xem đủ 12 trang. Hai CSV tải thực đều có 28 cột, `aiRiskLevel=UNAVAILABLE`, `clinicalRiskStatus=NOT_VALIDATED` và đúng bốn lý do từ API.
- Receipt tại `.review-evidence/fr3/`: `tests/analysis-final.trx`, `tests/postgres.trx`, `postgres-check.json`, `candidate-live-verification.json`, `live-verification.json`, `doctor-live-verification.json`, `pdf-check.json`, `csv-check.json`, `build.json`, `deployment.json`. Các tệp `*.private.*` và session TEST không được chia sẻ.

**Phần vẫn thiếu để hoàn thành toàn FR-3:** phân độ/đích biến chứng DR phù hợp, bằng chứng tăng huyết áp được xác minh, kiểm định CAD độc lập, dữ liệu biến cố đột quỵ tương lai và hiệu chuẩn/xác lập ngưỡng nguy cơ được chấp thuận. Lượt này nghiệm thu phần mềm hiển thị và ranh giới bằng chứng, không nghiệm thu độ chính xác bệnh hoặc nguy cơ lâm sàng. Chưa kiểm định lâm sàng hay chạy kiểm tải dài hạn; không merge vào develop trong lượt triển khai này.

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
