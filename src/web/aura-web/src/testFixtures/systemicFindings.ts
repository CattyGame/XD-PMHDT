import { SYSTEMIC_MODEL_SHA256, SYSTEMIC_MODEL_VERSION, SYSTEMIC_SUPPORT_VERSION, systemicLabels,
  type SystemicLabel, type SystemicFinding, type SystemicResearch, type SystemicSupport } from '../api/systemicFindings'

// Synthetic contract/UI fixtures; these are not patient measurements or clinician approvals.
const rows = (Object.keys(systemicLabels) as SystemicLabel[]).map((label): SystemicFinding & { score_interpretation: string } => {
  const weak = label === 'coronary_artery_disease' || label === 'stroke_history'
  return { label, target: systemicLabels[label], dataset: label === 'odir_h_label' ? 'ODIR' : 'RET_AMRITA',
    status: weak ? 'INSUFFICIENT_EVIDENCE' : 'REVIEW_SIGNAL', score: weak ? null : .7,
    threshold: weak ? null : label === 'odir_h_label' ? .5035555166917055 : .3812116183078565,
    summary: weak ? 'Chưa đủ bằng chứng; cần bác sĩ đánh giá riêng.' : 'Có tín hiệu nguồn để bác sĩ đối chiếu.',
    score_interpretation: weak ? 'WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE'
      : 'UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY' }
})
export const systemicResearch: SystemicResearch = {
  status: 'AVAILABLE', model_version: SYSTEMIC_MODEL_VERSION, model_sha256: SYSTEMIC_MODEL_SHA256,
  views_received: 1, clinical_risk_available: false, clinical_risk_level: null, physician_review_required: true,
  unavailable_reason: null, findings: rows, limitations: ['Synthetic research fixture'],
}
export const systemicSupport: SystemicSupport = {
  version: SYSTEMIC_SUPPORT_VERSION, available: true, modelVersion: SYSTEMIC_MODEL_VERSION,
  modelSha256: SYSTEMIC_MODEL_SHA256, physicianReviewRequired: true, clinicalRiskAvailable: false,
  clinicalRiskLevel: null, findings: rows.map(row => ({ label: row.label, target: row.target,
    dataset: row.dataset, status: row.status, score: row.score, threshold: row.threshold, summary: row.summary })),
}
