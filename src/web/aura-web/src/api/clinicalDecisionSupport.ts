import { validCadV2Review, type CadV2Review } from './doctorReview'
import { validClinicalContext, validEncounterReview, type ClinicalContext, type EncounterReview } from './encounterReview'
import { validBatchId } from './batchProgress'
import { parseSystemicSupport, validSystemicReview, type SystemicResearch, type SystemicSupport, type SystemicReview } from './systemicFindings'

export type ClinicalMessage = Readonly<{ code: string; message: string }>
export type DecisionSupport = Readonly<{
  version: 'aura-cds-dr-v1'
  guidanceVersion?: 'aura-fr5-guidance-v1'
  scope: 'DR_SCREENING_RESEARCH'
  screeningStatus: 'POSITIVE' | 'NEGATIVE' | 'UNAVAILABLE'
  reviewPriority: 'PRIORITY_REVIEW' | 'REVIEW_REQUIRED'
  summary: string
  probabilityDr: number | null
  decisionThreshold: number | null
  drModelVersion: string | null
  drCheckpointSha256: string | null
  clinicalRiskAvailable: false
  clinicalRiskLevel: null
  clinicalRiskStatus?: 'NOT_VALIDATED'
  clinicalRiskReasons?: readonly ClinicalMessage[]
  findings: readonly ClinicalMessage[]
  warnings: readonly ClinicalMessage[]
  recommendations: readonly ClinicalMessage[]
  unsupportedConditions: readonly string[]
  systemic?: SystemicSupport
}>
export type DrFinding = 'DR' | 'NO_DR' | 'UNDETERMINED'
export type ClinicalReview = Readonly<{
  drFinding: DrFinding
  conclusion: string
  recommendation: string
  aiResultVersion: number
  cdsVersion: 'aura-cds-dr-v1'
  encounterReview?: EncounterReview | null
  clinicalContext?: ClinicalContext | null
  cadV2Review?: CadV2Review | null
  systemicReview?: SystemicReview | null
}>
export type SavedDoctorReview = Readonly<{
  reviewId: string
  analysisId: string
  version: number
  isApproved: boolean
  aiResultVersion?: number
  doctorNotes?: string | null
  clinicalReview?: ClinicalReview | null
}>

function record(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function text(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0
}
function positiveVersion(value: unknown): value is number {
  return Number.isSafeInteger(value) && (value as number) > 0
}
function score(value: unknown): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value >= 0 && value <= 1
}

export function validAutomatedGuidance(value: Record<string, unknown>): boolean {
  if (value.guidanceVersion === undefined) return true
  return value.guidanceVersion === 'aura-fr5-guidance-v1' && ['warnings', 'recommendations'].every(field =>
    Array.isArray(value[field]) && value[field].every(entry => record(entry) && text(entry.code) && text(entry.message)))
}

export function parseDecisionSupport(value: unknown, invalid: () => never,
  dr?: Readonly<{ probability_dr: number; model_version: string; checkpoint_sha256: string }>,
  systemic?: SystemicResearch): DecisionSupport | undefined {
  if (value == null) { if (systemic) invalid(); return undefined }
  if (!record(value) || !validAutomatedGuidance(value) || value.version !== 'aura-cds-dr-v1' || value.scope !== 'DR_SCREENING_RESEARCH' ||
    !['POSITIVE', 'NEGATIVE', 'UNAVAILABLE'].includes(String(value.screeningStatus)) || !text(value.summary) ||
    value.clinicalRiskAvailable !== false || value.clinicalRiskLevel !== null ||
    (value.probabilityDr !== null && !score(value.probabilityDr)) ||
    (value.decisionThreshold !== null && value.decisionThreshold !== 0.5) ||
    (value.drModelVersion !== null && !text(value.drModelVersion)) ||
    (value.drCheckpointSha256 !== null && (typeof value.drCheckpointSha256 !== 'string' ||
      !/^[a-f0-9]{64}$/i.test(value.drCheckpointSha256)))) invalid()
  if ((value.clinicalRiskStatus !== undefined || value.clinicalRiskReasons !== undefined) &&
    (value.clinicalRiskStatus !== 'NOT_VALIDATED' || !Array.isArray(value.clinicalRiskReasons) ||
      value.clinicalRiskReasons.length !== 4 || !value.clinicalRiskReasons.every(entry => record(entry) && text(entry.code) && text(entry.message)))) invalid()
  const available = value.screeningStatus !== 'UNAVAILABLE'
  if (!available && (value.probabilityDr !== null || value.decisionThreshold !== null ||
    value.drModelVersion !== null || value.drCheckpointSha256 !== null)) invalid()
  if (value.reviewPriority !== (value.screeningStatus === 'POSITIVE' ? 'PRIORITY_REVIEW' : 'REVIEW_REQUIRED') ||
    (available && (!score(value.probabilityDr) || value.decisionThreshold !== 0.5 ||
      !text(value.drModelVersion) || !text(value.drCheckpointSha256) ||
      !dr || value.probabilityDr !== dr.probability_dr || value.drModelVersion !== dr.model_version ||
      value.drCheckpointSha256 !== dr.checkpoint_sha256 ||
      (value.screeningStatus === 'POSITIVE') !== (value.probabilityDr >= 0.5)))) invalid()
  for (const field of ['findings', 'warnings', 'recommendations']) {
    const messages = value[field]
    if (!Array.isArray(messages) || !messages.every(entry => record(entry) && text(entry.code) && text(entry.message))) invalid()
  }
  if (!Array.isArray(value.unsupportedConditions) || !value.unsupportedConditions.every(text) ||
    !['HYPERTENSION', 'STROKE', 'CARDIOVASCULAR_RISK', 'ICDR_GRADING', 'OCT']
      .every(condition => (value.unsupportedConditions as unknown[]).includes(condition))) invalid()
  parseSystemicSupport(value.systemic, invalid, systemic)
  return value as unknown as DecisionSupport
}

export function validClinicalReview(value: unknown): value is ClinicalReview {
  return record(value) && ['DR', 'NO_DR', 'UNDETERMINED'].includes(String(value.drFinding)) &&
    text(value.conclusion) && value.conclusion.trim().length <= 2000 &&
    text(value.recommendation) && value.recommendation.trim().length <= 2000 &&
    positiveVersion(value.aiResultVersion) && value.cdsVersion === 'aura-cds-dr-v1' &&
    (value.encounterReview == null || validEncounterReview(value.encounterReview)) &&
    (value.clinicalContext == null || validClinicalContext(value.clinicalContext)) &&
    (value.cadV2Review == null || validCadV2Review(value.cadV2Review)) &&
    (value.systemicReview == null || validSystemicReview(value.systemicReview))
}

export function parseSavedReview(value: unknown, invalid: () => never): SavedDoctorReview {
  if (!record(value) || !text(value.reviewId) || !validBatchId(value.reviewId) ||
    !text(value.analysisId) || !validBatchId(value.analysisId) || !positiveVersion(value.version) ||
    typeof value.isApproved !== 'boolean' || (value.aiResultVersion !== undefined && !positiveVersion(value.aiResultVersion)) ||
    (value.doctorNotes != null && typeof value.doctorNotes !== 'string') ||
    (value.clinicalReview != null && !validClinicalReview(value.clinicalReview))) invalid()
  if (value.clinicalReview != null && value.aiResultVersion !== undefined &&
    (value.clinicalReview as ClinicalReview).aiResultVersion !== value.aiResultVersion) invalid()
  const systemic = (value.clinicalReview as ClinicalReview | undefined)?.systemicReview
  if (systemic && (systemic.findings.some(row => !row.aiStatus) ||
    (value.isApproved && systemic.findings.some(row => row.decision === 'ADJUSTED')))) invalid()
  return value as unknown as SavedDoctorReview
}

export function parseLatestReview(value: unknown, current: {
  analysisId: string; reviewVersion: number | undefined; aiResultVersion: number | undefined; cdsVersion: string | undefined
  systemicModelSha256?: string | null
}, invalid: () => never): SavedDoctorReview | null {
  if (value == null) return null
  const review = parseSavedReview(value, invalid)
  if (review.analysisId.toLowerCase() !== current.analysisId.toLowerCase() || review.version !== current.reviewVersion ||
    (review.aiResultVersion !== undefined && review.aiResultVersion !== current.aiResultVersion) ||
    (review.clinicalReview && (review.clinicalReview.aiResultVersion !== current.aiResultVersion ||
      review.clinicalReview.cdsVersion !== current.cdsVersion))) invalid()
  if (review.clinicalReview?.systemicReview &&
    review.clinicalReview.systemicReview.modelSha256 !== current.systemicModelSha256) invalid()
  return review
}
