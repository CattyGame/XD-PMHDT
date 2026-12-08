import { getFirebaseAuth } from '../firebase/config'
import { isMockEnabled } from './client'
import type { BackendContext } from './backendContext'
import { AnalysisResultError, getPrivateFileAccess, parseResearch, type ResearchResults } from './analysisResult'
import { parseDecisionSupport, parseLatestReview, parseSavedReview, validClinicalReview, validAutomatedGuidance,
  type ClinicalMessage, type ClinicalReview, type DecisionSupport, type SavedDoctorReview } from './clinicalDecisionSupport'

// Contract: contracts/doctor-review-openapi.yaml (M2). Không tự sinh dữ liệu y khoa.
export type RiskLevel = 'LOW' | 'MODERATE' | 'HIGH'
export type ReviewStatus = 'NOT_REQUIRED' | 'PENDING' | 'IN_REVIEW' | 'REVIEWED' | 'CORRECTION_REQUIRED'
export type DoctorFile = Readonly<{ fileId: string; kind: string }>
export type DoctorResult = Readonly<{
  resultId?: string
  version?: number
  modelVersion?: string
  configVersion?: string
  thresholdVersion?: string
  research?: ResearchResults
  metrics?: Readonly<Record<string, number | null>>
  decisionSupport?: DecisionSupport
  riskAvailable: boolean
  riskLevel: RiskLevel | null
  isMock: boolean
  annotations: readonly DoctorFile[]
  disclaimer: string
}>
export type DoctorAnalysis = Readonly<{
  analysisId: string
  batchId: string
  patientId: string
  createdAt: string | null
  processingStatus: string
  reviewStatus: ReviewStatus
  reviewVersion: number
  image: DoctorFile
  result: DoctorResult | null
  latestReview?: SavedDoctorReview | null
}>
export type ReviewRequest =
  | { isApproved: true; baseVersion: number; doctorNotes?: string; clinicalReview?: ClinicalReview }
  | { isApproved: false; baseVersion: number; correctedRiskLevel: RiskLevel; reason: string; doctorNotes?: string }
  | { isApproved: false; baseVersion: number; correctedRiskLevel?: RiskLevel; reason: string; doctorNotes?: string; clinicalReview: ClinicalReview }
export type DoctorReview = SavedDoctorReview
export type PrivateDoctorFile = Readonly<{ url: string; expiresAt: string }>
export const feedbackTypes = {
  SEGMENTATION: 'Phân vùng mạch máu',
  VESSEL_TYPE: 'Phân loại động mạch / tĩnh mạch',
  CALIBER: 'Đo đường kính mạch',
  QUALITY: 'Chất lượng ảnh',
  OTHER: 'Khác',
} as const
export type FeedbackType = keyof typeof feedbackTypes
type FeedbackRequest = Readonly<{
  resultId: string; modelVersion: string; reviewVersion: number; feedbackType: FeedbackType; comment: string
}>

export class DoctorApiError extends Error {
  readonly status: number
  readonly code: string
  constructor(status: number, code: string) {
    super(code)
    this.name = 'DoctorApiError'
    this.status = status
    this.code = code
  }
}

export const isGuid = (value: string): boolean =>
  /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(value) &&
  value !== '00000000-0000-0000-0000-000000000000'

function record(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function invalid(): never { throw new DoctorApiError(0, 'ERR_INVALID_RESPONSE') }
function text(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0
}
function parseFile(value: unknown): DoctorFile {
  if (!record(value) || !text(value.kind) || !text(value.fileId) || !isGuid(value.fileId)) invalid()
  return { kind: value.kind, fileId: value.fileId }
}
function parseResult(value: unknown): DoctorResult | null {
  if (value === null || value === undefined) return null
  if (!record(value)) invalid()
  const level = value.riskLevel
  const riskLevel = level === 'LOW' || level === 'MODERATE' || level === 'HIGH' ? level : null
  if (!Array.isArray(value.annotations)) invalid()
  if (value.metrics !== undefined && (!record(value.metrics) || Object.values(value.metrics).some(metric =>
    metric !== null && (typeof metric !== 'number' || !Number.isFinite(metric))))) invalid()
  const research = parseResearch(value.research)
  const decisionSupport = parseDecisionSupport(value.decisionSupport, invalid, research?.dr, research?.systemic)
  if (decisionSupport && (value.riskAvailable === true || (value.isMock === true && decisionSupport.screeningStatus !== 'UNAVAILABLE'))) invalid()
  return {
    ...(text(value.resultId) && isGuid(value.resultId) ? { resultId: value.resultId } : {}),
    ...(typeof value.version === 'number' && Number.isSafeInteger(value.version) && value.version > 0
      ? { version: value.version } : {}),
    ...(text(value.modelVersion) ? { modelVersion: value.modelVersion } : {}),
    ...(text(value.configVersion) ? { configVersion: value.configVersion } : {}),
    ...(text(value.thresholdVersion) ? { thresholdVersion: value.thresholdVersion } : {}),
    ...(research ? { research } : {}),
    ...(value.metrics !== undefined ? { metrics: value.metrics as Record<string, number | null> } : {}),
    ...(decisionSupport ? { decisionSupport } : {}),
    riskAvailable: value.riskAvailable === true && riskLevel !== null,
    riskLevel,
    isMock: value.isMock === true,
    annotations: value.annotations.map(parseFile),
    disclaimer: typeof value.disclaimer === 'string' ? value.disclaimer : '',
  }
}
export function parseDoctorAnalysis(value: unknown): DoctorAnalysis {
  if (!record(value) || !text(value.analysisId) || !isGuid(value.analysisId) ||
    !text(value.batchId) || !isGuid(value.batchId) ||
    !text(value.patientId) || !isGuid(value.patientId) ||
    !text(value.processingStatus) ||
    !['NOT_REQUIRED', 'PENDING', 'IN_REVIEW', 'REVIEWED', 'CORRECTION_REQUIRED'].includes(String(value.reviewStatus)) ||
    !Number.isSafeInteger(value.reviewVersion) || (value.reviewVersion as number) < 0) invalid()
  const image = parseFile(value.image)
  if (image.kind !== 'original') invalid()
  const result = parseResult(value.result)
  const latestReview = parseLatestReview(value.latestReview, { analysisId: value.analysisId,
    reviewVersion: value.reviewVersion as number, aiResultVersion: result?.version,
    cdsVersion: result?.decisionSupport?.version,
    systemicModelSha256: result?.decisionSupport?.systemic?.modelSha256 }, invalid)
  return {
    analysisId: value.analysisId,
    batchId: value.batchId,
    patientId: value.patientId,
    processingStatus: value.processingStatus,
    reviewStatus: value.reviewStatus as ReviewStatus,
    reviewVersion: value.reviewVersion as number,
    createdAt: text(value.createdAt) && Number.isFinite(Date.parse(value.createdAt)) ? value.createdAt : null,
    image,
    result,
    ...(value.latestReview !== undefined ? { latestReview } : {}),
  }
}

async function request(
  path: string, method: 'GET' | 'POST', context: BackendContext,
  body?: ReviewRequest | FeedbackRequest | { sameEncounter: boolean }, signal?: AbortSignal,
): Promise<{ status: number; data: unknown }> {
  if (isMockEnabled) throw new DoctorApiError(0, 'ERR_MOCK_ENABLED')
  if (!context.roles.includes('DOCTOR')) throw new DoctorApiError(403, 'ERR_FORBIDDEN')
  const auth = getFirebaseAuth()
  const user = auth?.currentUser
  if (!user || user.uid !== context.firebaseUid) throw new DoctorApiError(401, 'ERR_SESSION_CHANGED')
  const abort = signal ? AbortSignal.any([signal, AbortSignal.timeout(15000)]) : AbortSignal.timeout(15000)
  const ensureCurrent = () => {
    if (abort.aborted) throw abort.reason
    if (auth.currentUser !== user || user.uid !== context.firebaseUid) {
      throw new DoctorApiError(401, 'ERR_SESSION_CHANGED')
    }
  }
  try {
    ensureCurrent()
    const token = await user.getIdToken()
    ensureCurrent()
    if (!text(token) || /\s/.test(token)) throw new DoctorApiError(401, 'ERR_TOKEN_UNAVAILABLE')
    const response = await fetch(path, {
      method,
      headers: {
        Authorization: 'Bearer ' + token,
        Accept: 'application/json',
        ...(body ? { 'Content-Type': 'application/json' } : {}),
      },
      ...(body ? { body: JSON.stringify(body) } : {}),
      cache: 'no-store', credentials: 'omit', redirect: 'error', signal: abort,
    })
    ensureCurrent()
    const data: unknown = await response.json().catch(() => null)
    ensureCurrent()
    if (!response.ok) {
      const err = record(data) && record(data.error) ? data.error : null
      const code = text(err?.code) && /^ERR_[A-Z0-9_]{1,60}$/.test(err.code)
        ? err.code : 'ERR_REQUEST_FAILED'
      throw new DoctorApiError(response.status, code)
    }
    return { status: response.status, data }
  } catch (error) {
    if (error instanceof DoctorApiError) throw error
    if (signal?.aborted) throw error
    throw new DoctorApiError(0, abort.aborted ? 'ERR_TIMEOUT' : 'ERR_NETWORK')
  }
}

function clinicPath(clinicContextId: string): string {
  if (!isGuid(clinicContextId)) throw new DoctorApiError(400, 'ERR_INVALID_CLINIC_ID')
  return '?clinicContextId=' + encodeURIComponent(clinicContextId)
}
export type DoctorWorklistPage = { items: DoctorAnalysis[]; nextCursor: string | null }
export async function getDoctorWorklist(context: BackendContext, clinicId: string, signal?: AbortSignal,
  cursor?: string, search?: string): Promise<DoctorWorklistPage> {
  if (cursor !== undefined && (!cursor || cursor.length > 4096)) throw new DoctorApiError(400, 'ERR_VALIDATION')
  if (search && search.trim().length > 200) throw new DoctorApiError(400, 'ERR_VALIDATION')
  const response = await request('/api/v1/doctor/worklist' + clinicPath(clinicId) +
    (cursor ? '&' + new URLSearchParams({ cursor }) : '') +
    (search?.trim() ? '&' + new URLSearchParams({ search: search.trim() }) : ''), 'GET', context, undefined, signal)
  if (response.status !== 200 || !record(response.data) || !Array.isArray(response.data.items) ||
    response.data.items.length > 200 || (response.data.nextCursor !== null &&
      (typeof response.data.nextCursor !== 'string' || !response.data.nextCursor || response.data.nextCursor.length > 4096))) invalid()
  const items: DoctorAnalysis[] = response.data.items.map(parseDoctorAnalysis)
  if (new Set(items.map((item) => item.analysisId.toLowerCase())).size !== items.length) invalid()
  return { items, nextCursor: response.data.nextCursor as string | null }
}
export async function getDoctorAnalysis(context: BackendContext, clinicId: string, analysisId: string, signal?: AbortSignal) {
  if (!isGuid(analysisId)) throw new DoctorApiError(400, 'ERR_INVALID_ANALYSIS_ID')
  const response = await request('/api/v1/doctor/analyses/' + analysisId + clinicPath(clinicId), 'GET', context, undefined, signal)
  if (response.status !== 200) invalid()
  const analysis = parseDoctorAnalysis(response.data)
  if (analysis.analysisId.toLowerCase() !== analysisId.toLowerCase()) invalid()
  return analysis
}
export type CadV2Support = Readonly<{
  version: string; status: 'DISABLED' | 'UNAVAILABLE' | 'NO_REVIEW_SIGNAL' | 'REVIEW_SUGGESTED'
  guidanceVersion?: 'aura-fr5-guidance-v1'
  warnings?: readonly ClinicalMessage[]; recommendations?: readonly ClinicalMessage[]
  sameEncounter: boolean; snapshotDigest: string; summary: string; triggerAnalysisId: string | null
  views: readonly { analysisId: string; fileId: string; fileName: string; resultVersion: number; sha256: string; score: number }[]
}>
export type CadV2Review = Readonly<{ sameEncounter: boolean; snapshotDigest: string
  decision: 'ACKNOWLEDGED' | 'EDITED' | 'NOT_ASSESSED'; conclusion?: string; source?: CadV2Support }>
export function validCadV2Review(value: unknown): value is CadV2Review {
  const unavailable=record(value) && value.decision==='NOT_ASSESSED' && value.snapshotDigest===''
    && value.conclusion==null && record(value.source) && value.source.version==='ret-cad-v2-band003-v1'
    && value.source.sameEncounter===value.sameEncounter && value.source.snapshotDigest===''
    && ['UNAVAILABLE','DISABLED'].includes(String(value.source.status)) && Array.isArray(value.source.views) && value.source.views.length===0
  return record(value) && typeof value.sameEncounter === 'boolean' && typeof value.snapshotDigest === 'string' &&
    (value.source == null || record(value.source) && validAutomatedGuidance(value.source)) &&
    (unavailable || /^[a-f0-9]{64}$/.test(value.snapshotDigest)) && ['ACKNOWLEDGED', 'EDITED', 'NOT_ASSESSED'].includes(String(value.decision)) &&
    (value.conclusion == null || typeof value.conclusion === 'string' && value.conclusion.length <= 2000) &&
    (value.decision !== 'EDITED' || text(value.conclusion))
}
export async function getCadV2Support(context: BackendContext, clinicId: string, analysisId: string,
  sameEncounter: boolean, signal?: AbortSignal): Promise<CadV2Support> {
  if (!isGuid(analysisId)) invalid()
  const response = await request('/api/v1/doctor/analyses/' + analysisId + '/cad-v2' + clinicPath(clinicId),
    'POST', context, { sameEncounter }, signal)
  const value = response.data
  if (response.status !== 200 || !record(value) || !validAutomatedGuidance(value) || value.version !== 'ret-cad-v2-band003-v1' ||
    !['DISABLED', 'UNAVAILABLE', 'NO_REVIEW_SIGNAL', 'REVIEW_SUGGESTED'].includes(String(value.status)) ||
    value.sameEncounter !== sameEncounter || typeof value.summary !== 'string' || typeof value.snapshotDigest !== 'string' ||
    !Array.isArray(value.views) || value.views.length > 10 || value.views.some(row => !record(row) ||
      !isGuid(String(row.analysisId)) || !isGuid(String(row.fileId)) || !text(row.fileName) ||
      typeof row.score !== 'number' || !Number.isFinite(row.score) || row.score < 0 || row.score > 1)) invalid()
  return value as unknown as CadV2Support
}
export async function submitDoctorReview(
  context: BackendContext, clinicId: string, analysisId: string, review: ReviewRequest,
): Promise<DoctorReview> {
  if (!isGuid(analysisId) || !Number.isSafeInteger(review.baseVersion) || review.baseVersion < 0) {
    throw new DoctorApiError(400, 'ERR_INVALID_REVIEW')
  }
  if ('clinicalReview' in review && review.clinicalReview !== undefined &&
    (!validClinicalReview(review.clinicalReview) || (!review.isApproved && !text(review.reason)) ||
      (review.isApproved && review.clinicalReview.systemicReview?.findings.some(row => row.decision === 'ADJUSTED')))) {
    throw new DoctorApiError(400, 'ERR_INVALID_REVIEW')
  }
  const response = await request('/api/v1/doctor/analyses/' + analysisId + '/reviews' + clinicPath(clinicId), 'POST', context, review)
  if (response.status !== 201 || !record(response.data) || !text(response.data.reviewId) ||
    !isGuid(response.data.reviewId) || response.data.analysisId !== analysisId ||
    !Number.isSafeInteger(response.data.version) || response.data.isApproved !== review.isApproved) invalid()
  const saved = parseSavedReview(response.data, invalid)
  if ('clinicalReview' in review && review.clinicalReview &&
    (!saved.clinicalReview || saved.clinicalReview.aiResultVersion !== review.clinicalReview.aiResultVersion ||
      saved.clinicalReview.cdsVersion !== review.clinicalReview.cdsVersion)) invalid()
  const sentSystemic = 'clinicalReview' in review ? review.clinicalReview?.systemicReview : undefined
  if (sentSystemic) {
    const actual = saved.clinicalReview?.systemicReview
    if (!actual || actual.modelSha256 !== sentSystemic.modelSha256 || actual.version !== sentSystemic.version ||
      sentSystemic.findings.some(row => {
        const item = actual.findings.find(value => value.label === row.label)
        return !item || item.decision !== row.decision || (item.conclusion ?? '') !== (row.conclusion?.trim() ?? '') ||
          (row.aiStatus !== undefined && row.aiStatus !== item.aiStatus)
      })) invalid()
  }
  return saved
}
export async function getDoctorFileAccess(
  context: BackendContext, clinicId: string, analysisId: string, fileId: string, signal?: AbortSignal,
): Promise<PrivateDoctorFile> {
  if (!context.roles.includes('DOCTOR')) throw new DoctorApiError(403, 'ERR_FORBIDDEN')
  clinicPath(clinicId)
  try {
    return await getPrivateFileAccess(analysisId, fileId, { ...context, clinicContextId: clinicId }, signal)
  } catch (error) {
    if (error instanceof AnalysisResultError) throw new DoctorApiError(error.status, error.code)
    throw error
  }
}

export async function submitDoctorFeedback(
  context: BackendContext, clinicId: string, analysis: DoctorAnalysis,
  feedbackType: FeedbackType, comment: string, signal?: AbortSignal,
): Promise<void> {
  const { analysisId, result, reviewVersion } = analysis
  if (!isGuid(analysisId) || !result?.resultId || !isGuid(result.resultId) || !text(result.modelVersion) ||
    analysis.processingStatus !== 'COMPLETED' ||
    !Number.isSafeInteger(reviewVersion) || reviewVersion < 0 ||
    !Object.hasOwn(feedbackTypes, feedbackType) || !comment.trim() || comment.trim().length > 4000) {
    throw new DoctorApiError(400, 'ERR_INVALID_FEEDBACK')
  }
  const response = await request('/api/v1/analyses/' + analysisId + '/feedback' + clinicPath(clinicId),
    'POST', context, { resultId: result.resultId, modelVersion: result.modelVersion, reviewVersion,
      feedbackType, comment: comment.trim() }, signal)
  if (response.status !== 201 || !record(response.data) || !text(response.data.feedbackId) ||
    !isGuid(response.data.feedbackId) || response.data.status !== 'ACCEPTED' ||
    typeof response.data.version !== 'number' ||
    !Number.isSafeInteger(response.data.version) || response.data.version !== reviewVersion) invalid()
}
export function doctorErrorMessage(error: unknown): string {
  if (!(error instanceof DoctorApiError || error instanceof AnalysisResultError)) return 'Không thể kết nối API. Vui lòng thử lại.'
  if (error.status === 401) return 'Phiên đăng nhập không hợp lệ. Hãy đăng nhập lại.'
  if (error.status === 403) return 'Bạn không có quyền truy cập ca bệnh này tại cơ sở đã chọn.'
  if (error.code === 'ERR_FEEDBACK_UNAVAILABLE') return 'Máy chủ chưa cung cấp chức năng gửi phản hồi AI.'
  if (error.status === 404) return 'Không tìm thấy ca chụp hoặc ảnh trong phạm vi được phân công.'
  if (error.code === 'ERR_MOCK_ENABLED') return 'Đang bật mock. Tắt VITE_ENABLE_MOCK để gọi API Doctor Review thật.'
  if (error.code === 'ERR_INVALID_RESPONSE') return 'Dữ liệu trả về không khớp hợp đồng Doctor Review API.'
  if (error.code === 'ERR_TIMEOUT') return 'API phản hồi quá thời gian; hãy thử lại.'
  return 'Không thực hiện được yêu cầu Doctor Review API. Vui lòng thử lại.'
}

export { parseResult as parseDoctorResult, request as requestDoctor }
