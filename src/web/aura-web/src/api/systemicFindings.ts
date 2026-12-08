export const SYSTEMIC_MODEL_VERSION = 'aura-systemic-findings-linear-v1' as const
export const SYSTEMIC_MODEL_SHA256 = '867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d' as const
export const SYSTEMIC_SUPPORT_VERSION = 'aura-cds-systemic-v1' as const
export const systemicLabels = {
  odir_h_label: 'Nhãn H trong ODIR',
  hypertension: 'Tăng huyết áp — nhãn RET-Amrita',
  coronary_artery_disease: 'Bệnh mạch vành — nhãn RET-Amrita',
  stroke_history: 'Tiền sử đột quỵ — nhãn RET-Amrita',
} as const
export const systemicDisplayLabels = {
  odir_h_label: 'Dấu hiệu trên ảnh theo nhãn H',
  hypertension: 'Tăng huyết áp',
  coronary_artery_disease: 'Bệnh mạch vành',
  stroke_history: 'Tiền sử đột quỵ',
} as const
export type SystemicLabel = keyof typeof systemicLabels
export type SystemicStatus = 'REVIEW_SIGNAL' | 'NO_MODEL_SIGNAL' | 'INSUFFICIENT_EVIDENCE'
export const systemicStatusLabels: Record<SystemicStatus, string> = {
  REVIEW_SIGNAL: 'Có tín hiệu cần bác sĩ đối chiếu',
  NO_MODEL_SIGNAL: 'Chưa có tín hiệu vượt ngưỡng',
  INSUFFICIENT_EVIDENCE: 'Chưa đủ bằng chứng của mô hình',
}
export type SystemicFinding = Readonly<{
  label: SystemicLabel; target: string; dataset: 'ODIR' | 'RET_AMRITA'; status: SystemicStatus
  score: number | null; threshold: number | null; summary: string
}>
export type SystemicResearch = Readonly<{
  status: 'AVAILABLE' | 'UNAVAILABLE'; model_version: string | null; model_sha256: string | null
  views_received: 1; physician_review_required: true; clinical_risk_available: false; clinical_risk_level: null
  unavailable_reason: string | null; findings: readonly SystemicFinding[]; limitations: readonly string[]
}>
export type SystemicSupport = Readonly<{
  version: typeof SYSTEMIC_SUPPORT_VERSION; available: boolean; modelVersion: string | null; modelSha256: string | null
  physicianReviewRequired: true; clinicalRiskAvailable: false; clinicalRiskLevel: null
  unavailableReason?: string | null; findings: readonly SystemicFinding[]
}>
export type SystemicReviewDecision = 'CONFIRMED' | 'ADJUSTED' | 'NOT_ASSESSED'
export type SystemicFindingReview = Readonly<{
  label: SystemicLabel; decision: SystemicReviewDecision; conclusion?: string | null; aiStatus?: SystemicStatus
}>
export type SystemicReview = Readonly<{
  version: typeof SYSTEMIC_SUPPORT_VERSION; modelVersion: typeof SYSTEMIC_MODEL_VERSION
  modelSha256: typeof SYSTEMIC_MODEL_SHA256; findings: readonly SystemicFindingReview[]
}>

function record(v: unknown): v is Record<string, unknown> { return typeof v === 'object' && v !== null && !Array.isArray(v) }
function text(v: unknown): v is string { return typeof v === 'string' && v.trim().length > 0 }
function label(v: unknown): v is SystemicLabel { return typeof v === 'string' && Object.hasOwn(systemicLabels, v) }
function status(v: unknown): v is SystemicStatus { return v === 'REVIEW_SIGNAL' || v === 'NO_MODEL_SIGNAL' || v === 'INSUFFICIENT_EVIDENCE' }
function score(v: unknown): v is number { return typeof v === 'number' && Number.isFinite(v) && v >= 0 && v <= 1 }
function findings(value: unknown, raw: boolean): value is readonly SystemicFinding[] {
  if (!Array.isArray(value) || value.length !== 4 || new Set(value.map(v => record(v) ? v.label : null)).size !== 4) return false
  return value.every(row => {
    if (!record(row) || !label(row.label) || !status(row.status) || !text(row.target) || !text(row.summary) ||
      row.dataset !== (row.label === 'odir_h_label' ? 'ODIR' : 'RET_AMRITA')) return false
    if (row.label === 'coronary_artery_disease' || row.label === 'stroke_history') {
      return row.status === 'INSUFFICIENT_EVIDENCE' && row.score === null && row.threshold === null &&
        (!raw || row.score_interpretation === 'WITHHELD_INSUFFICIENT_HOLDOUT_EVIDENCE')
    }
    const threshold = row.label === 'odir_h_label' ? .5035555166917055 : .3812116183078565
    return row.status !== 'INSUFFICIENT_EVIDENCE' && score(row.score) && typeof row.threshold === 'number' &&
      Math.abs(row.threshold - threshold) < 1e-12 && (row.status === 'REVIEW_SIGNAL') === (row.score >= row.threshold) &&
      (!raw || row.score_interpretation === 'UNCALIBRATED_SOURCE_LABEL_SCORE_NOT_PERSONAL_DISEASE_PROBABILITY')
  })
}

export function parseSystemicResearch(value: unknown, invalid: () => never): SystemicResearch | undefined {
  if (value === undefined) return undefined
  if (!record(value) || !['AVAILABLE', 'UNAVAILABLE'].includes(String(value.status)) ||
    value.views_received !== 1 || value.physician_review_required !== true ||
    value.clinical_risk_available !== false || value.clinical_risk_level !== null ||
    !Array.isArray(value.limitations) || !value.limitations.every(text)) invalid()
  if (value.status === 'AVAILABLE') {
    if (value.model_version !== SYSTEMIC_MODEL_VERSION || value.model_sha256 !== SYSTEMIC_MODEL_SHA256 ||
      value.unavailable_reason !== null || !findings(value.findings, true)) invalid()
  } else if (value.model_version !== null || value.model_sha256 !== null || !text(value.unavailable_reason) ||
    !Array.isArray(value.findings) || value.findings.length !== 0) invalid()
  return value as unknown as SystemicResearch
}

export function parseSystemicSupport(value: unknown, invalid: () => never, source?: SystemicResearch): SystemicSupport | undefined {
  if (value === undefined) {
    if (source !== undefined) invalid()
    return undefined
  }
  if (!record(value) || value.version !== SYSTEMIC_SUPPORT_VERSION || typeof value.available !== 'boolean' ||
    value.physicianReviewRequired !== true || value.clinicalRiskAvailable !== false || value.clinicalRiskLevel !== null) invalid()
  if (value.available) {
    if (value.modelVersion !== SYSTEMIC_MODEL_VERSION || value.modelSha256 !== SYSTEMIC_MODEL_SHA256 ||
      value.unavailableReason != null || !findings(value.findings, false) || source?.status !== 'AVAILABLE') invalid()
    for (const row of value.findings as readonly SystemicFinding[]) {
      const original = source!.findings.find(v => v.label === row.label)
      if (!original || row.score !== original.score || row.threshold !== original.threshold ||
        row.status !== original.status || row.dataset !== original.dataset) invalid()
    }
  } else if (value.modelVersion !== null || value.modelSha256 !== null || !text(value.unavailableReason) ||
    !Array.isArray(value.findings) || value.findings.length !== 0) invalid()
  return value as unknown as SystemicSupport
}

export function validSystemicReview(value: unknown): value is SystemicReview {
  if (!record(value) || value.version !== SYSTEMIC_SUPPORT_VERSION || value.modelVersion !== SYSTEMIC_MODEL_VERSION ||
    value.modelSha256 !== SYSTEMIC_MODEL_SHA256 || !Array.isArray(value.findings) || value.findings.length !== 4 ||
    new Set(value.findings.map(row => record(row) ? row.label : null)).size !== 4) return false
  return value.findings.every(row => record(row) && label(row.label) &&
    ['CONFIRMED', 'ADJUSTED', 'NOT_ASSESSED'].includes(String(row.decision)) &&
    (row.aiStatus === undefined || status(row.aiStatus)) &&
    (row.decision === 'ADJUSTED' ? text(row.conclusion) && row.conclusion.trim().length <= 2000 : row.conclusion == null))
}
