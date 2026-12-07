import { getFirebaseAuth } from '../firebase/config'
import { isMockEnabled } from './client'
import type { BackendContext } from './backendContext'
import { PROCESSING_STATUSES, validBatchId, type ProcessingStatus } from './batchProgress'
import { parseDecisionSupport, parseLatestReview, type DecisionSupport, type SavedDoctorReview } from './clinicalDecisionSupport'
import { parseSystemicResearch, type SystemicResearch } from './systemicFindings'

/** SCRUM-333: GET Analysis REST v0.7. Không dùng HTTP 202 như kết quả AI. */
export type FileKind = 'original' | 'mask' | 'overlay' | 'heatmap' | 'annotated'
export type FileRef = Readonly<{ fileId: string; kind: FileKind }>
export type Warning = Readonly<{ code: string; message: string }>
export type ResearchResults = Readonly<{
  systemic?: SystemicResearch
  avr: Readonly<{ measurement_available: boolean; avr: number | null; crae_px: number | null; crve_px: number | null;
    unavailable_reason: string | null; model_version: string; model_sha256: string }>
  dr: Readonly<{ probability_dr: number; model_version: string; checkpoint_sha256: string;
    gradcam_method: 'GRAD_CAM'; gradcam_geometry: 'IMAGENET_CENTER_CROP_224' | 'FUNDUS_FOV_PAD_384_V1' }>
}>
export type AnalysisResult = Readonly<{
  version: number
  isMock: boolean
  riskAvailable: boolean
  riskLevel: 'LOW' | 'MODERATE' | 'HIGH' | null
  riskScore: number | null
  confidenceScore: number | null
  modelVersion: string
  configVersion: string
  thresholdVersion: string
  disclaimer: string
  limitations: string
  metrics: Readonly<Record<string, number | null>>
  indicators: readonly string[]
  annotations: readonly FileRef[]
  warnings: readonly Warning[]
  research?: ResearchResults
  decisionSupport?: DecisionSupport
}>
export type AnalysisFailureDetail = Readonly<{
  code: string
  message: string
  correlationId?: string | null
  retryable?: boolean
}>
export type AnalysisDetail = Readonly<{
  analysisId: string
  batchId: string
  processingStatus: string
  reviewStatus: string
  reviewVersion?: number
  updatedAt: string
  image: FileRef | null
  result: AnalysisResult | null
  latestReview?: SavedDoctorReview | null
  error?: AnalysisFailureDetail | null
}>
export type PrivateFileAccess = Readonly<{ url: string; expiresAt: string }>

export class AnalysisResultError extends Error {
  readonly status: number
  readonly code: string
  readonly retryable: boolean

  constructor(status: number, code: string, retryable = false) {
    super(code)
    this.name = 'AnalysisResultError'
    this.status = status
    this.code = code
    this.retryable = retryable
  }
}

function record(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
function invalid(): never { throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE') }
function string(value: unknown): value is string {
  return typeof value === 'string' && value.trim().length > 0
}
function date(value: unknown): value is string {
  return string(value) && Number.isFinite(Date.parse(value))
}
function fileRef(value: unknown): FileRef {
  if (!record(value) || !string(value.fileId) || !validBatchId(value.fileId) ||
    !['original', 'mask', 'overlay', 'heatmap', 'annotated'].includes(String(value.kind))) invalid()
  return { fileId: value.fileId, kind: value.kind as FileKind }
}
function riskValue(value: unknown): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value >= 0 && value <= 1
}
export function parseResearch(value: unknown): ResearchResults | undefined {
  if (value == null) return undefined
  if (!record(value) || !record(value.avr) || !record(value.dr)) invalid()
  const a = value.avr, d = value.dr
  const hash = (v: unknown) => typeof v === 'string' && /^[a-f0-9]{64}$/i.test(v)
  const positive = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v) && v > 0
  if (typeof a.measurement_available !== 'boolean' || !string(a.model_version) || !hash(a.model_sha256) ||
    !riskValue(d.probability_dr) || !string(d.model_version) || !hash(d.checkpoint_sha256) ||
    d.gradcam_method !== 'GRAD_CAM' || !['IMAGENET_CENTER_CROP_224', 'FUNDUS_FOV_PAD_384_V1'].includes(String(d.gradcam_geometry))) invalid()
  if (a.measurement_available) {
    if (!positive(a.avr) || !positive(a.crae_px) || !positive(a.crve_px) ||
      Math.abs(a.avr - a.crae_px / a.crve_px) > 1e-6 || a.unavailable_reason !== null) invalid()
  } else if (a.avr !== null || a.crae_px !== null || a.crve_px !== null || !string(a.unavailable_reason)) invalid()
  parseSystemicResearch(value.systemic, invalid)
  return value as unknown as ResearchResults
}
function parseResult(value: unknown): AnalysisResult {
  if (!record(value) || !Number.isSafeInteger(value.version) || (value.version as number) < 1 ||
    typeof value.isMock !== 'boolean' || typeof value.riskAvailable !== 'boolean' ||
    !string(value.modelVersion) || !string(value.configVersion) ||
    !string(value.thresholdVersion) || typeof value.disclaimer !== 'string' ||
    typeof value.limitations !== 'string' || !record(value.metrics) ||
    !Array.isArray(value.indicators) || !value.indicators.every(string) ||
    !Array.isArray(value.annotations) || !Array.isArray(value.warnings)) invalid()

  // Risk không hỗ trợ => giữ null, không tạo điểm hoặc khuyến nghị giả.
  if (value.riskAvailable) {
    if (!['LOW', 'MODERATE', 'HIGH'].includes(String(value.riskLevel)) ||
      !riskValue(value.riskScore) || !riskValue(value.confidenceScore)) invalid()
  } else if (value.riskLevel !== null || value.riskScore !== null ||
    value.confidenceScore !== null || value.indicators.length !== 0) invalid()
  if (Object.values(value.metrics).some((v) => v !== null &&
    (typeof v !== 'number' || !Number.isFinite(v)))) invalid()
  const research = parseResearch(value.research)
  const decisionSupport = parseDecisionSupport(value.decisionSupport, invalid, research?.dr, research?.systemic)
  if (decisionSupport && (value.riskAvailable || (value.isMock && decisionSupport.screeningStatus !== 'UNAVAILABLE'))) invalid()
  if (research && (value.riskAvailable || (value.metrics.avRatio ?? null) !== research.avr.avr)) invalid()
  const warnings: Warning[] = value.warnings.map((entry: unknown) => {
    if (!record(entry) || !string(entry.code) || !string(entry.message)) invalid()
    return { code: entry.code, message: entry.message }
  })
  return {
    version: value.version as number,
    isMock: value.isMock,
    riskAvailable: value.riskAvailable,
    riskLevel: value.riskLevel as AnalysisResult['riskLevel'],
    riskScore: value.riskScore as number | null,
    confidenceScore: value.confidenceScore as number | null,
    modelVersion: value.modelVersion,
    configVersion: value.configVersion,
    thresholdVersion: value.thresholdVersion,
    disclaimer: value.disclaimer,
    limitations: value.limitations,
    metrics: value.metrics as Record<string, number | null>,
    indicators: value.indicators as string[],
    annotations: value.annotations.map(fileRef),
    warnings,
    research,
    ...(decisionSupport ? { decisionSupport } : {}),
  }
}

function parseFailure(value: unknown): AnalysisFailureDetail | null {
  if (value == null) return null
  if (!record(value) || !string(value.code) || !string(value.message)) invalid()
  if (value.correlationId != null && !string(value.correlationId)) invalid()
  if (value.retryable != null && typeof value.retryable !== 'boolean') invalid()
  return {
    code: value.code,
    message: value.message,
    ...(value.correlationId !== undefined ? { correlationId: value.correlationId as string | null } : {}),
    ...(value.retryable !== undefined ? { retryable: value.retryable as boolean } : {}),
  }
}

export function parseAnalysis(value: unknown, requestedId: string): AnalysisDetail {
  if (!record(value) || !validBatchId(requestedId) ||
    !string(value.analysisId) || value.analysisId.toLowerCase() !== requestedId.toLowerCase() ||
    !string(value.batchId) || !validBatchId(value.batchId) ||
    !string(value.processingStatus) || !PROCESSING_STATUSES.includes(value.processingStatus as ProcessingStatus) ||
    !string(value.reviewStatus) || !date(value.updatedAt)) invalid()
  const completed = value.processingStatus === 'COMPLETED'
  if (completed && !record(value.result)) invalid()
  if (!completed && value.result != null) invalid()
  const image = value.image == null ? null : fileRef(value.image)
  if (image && image.kind !== 'original') invalid()
  const error = parseFailure(value.error)
  const result = completed ? parseResult(value.result) : null
  const latestReview = parseLatestReview(value.latestReview, { analysisId: value.analysisId,
    reviewVersion: value.reviewVersion as number | undefined, aiResultVersion: result?.version,
    cdsVersion: result?.decisionSupport?.version,
    systemicModelSha256: result?.decisionSupport?.systemic?.modelSha256 }, invalid)
  return {
    analysisId: value.analysisId,
    batchId: value.batchId,
    processingStatus: value.processingStatus,
    reviewStatus: value.reviewStatus,
    ...(typeof value.reviewVersion === 'number' && Number.isSafeInteger(value.reviewVersion) &&
      value.reviewVersion >= 0 ? { reviewVersion: value.reviewVersion } : {}),
    updatedAt: value.updatedAt,
    image,
    result,
    ...(value.latestReview !== undefined ? { latestReview } : {}),
    ...(error ? { error } : {}),
  }
}

/** Từng GET cần token của phiên hiện tại, không cache và không ghi thông tin quyền vào URL. */
export async function authorizedApiResponse(path: string, context: BackendContext, signal?: AbortSignal,
  method: 'GET' | 'POST' | 'PUT' | 'DELETE' | 'PATCH' = 'GET', body?: string, timeoutMs = 15_000,
  extraHeaders?: Record<string, string>): Promise<Response> {
  if (!path.startsWith('/api/v1/') || new URL(path, window.location.origin).origin !== window.location.origin)
    throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
  if (isMockEnabled) throw new AnalysisResultError(0, 'ERR_MOCK_ENABLED')
  const auth = getFirebaseAuth()
  const user = auth?.currentUser
  if (!user || user.uid !== context.firebaseUid) throw new AnalysisResultError(401, 'ERR_SESSION_CHANGED')
  const current = () => {
    if (signal?.aborted) throw signal.reason
    if (auth.currentUser !== user || user.uid !== context.firebaseUid)
      throw new AnalysisResultError(401, 'ERR_SESSION_CHANGED')
  }
  const deadline = AbortSignal.timeout(timeoutMs)
  const abort = signal ? AbortSignal.any([signal, deadline]) : deadline
  try {
    current()
    const token = await user.getIdToken()
    current()
    if (!string(token) || /\s/.test(token)) throw new AnalysisResultError(401, 'ERR_TOKEN_UNAVAILABLE')
    const response = await fetch(path, {
      method, body,
      headers: {
        Authorization: `Bearer ${token}`,
        ...(body ? { 'Content-Type': 'application/json' } : {}),
        ...(extraHeaders ?? {}),
      },
      credentials: 'omit', cache: 'no-store', redirect: 'error', signal: abort,
    })
    current()
    if (!response.ok) {
      const payload: unknown = await response.json().catch(() => null)
      current()
      const error = record(payload) && record(payload.error) ? payload.error : null
      const code = string(error?.code) && /^ERR_[A-Z0-9_]+$/.test(error.code)
        ? error.code : 'ERR_REQUEST_FAILED'
      throw new AnalysisResultError(response.status, code, response.status >= 500)
    }
    return response
  } catch (cause) {
    if (cause instanceof AnalysisResultError) throw cause
    if (signal?.aborted) throw cause
    if (abort.aborted) throw new AnalysisResultError(0, 'ERR_TIMEOUT', true)
    throw new AnalysisResultError(0, 'ERR_NETWORK', true)
  }
}

async function authorizedGet(path: string, context: BackendContext, signal?: AbortSignal): Promise<unknown> {
  const response = await authorizedApiResponse(path, context, signal)
  if (response.status !== 200) invalid()
  return response.json().catch(() => null)
}

export function clinicSelector(context: BackendContext): string {
  if (!context.clinicContextId) return ''
  if (!validBatchId(context.clinicContextId)) throw new AnalysisResultError(400, 'ERR_INVALID_CLINIC_ID')
  return `?clinicContextId=${encodeURIComponent(context.clinicContextId)}`
}

export function protectedContentPath(value: string): string {
  if (!value.startsWith('/api/v1/')) invalid()
  const url = new URL(value, window.location.origin)
  if (url.origin !== window.location.origin || url.hash ||
    !/^\/api\/v1\/(?:analyses\/[0-9a-f-]{36}\/files\/[0-9a-f-]{36}|reports\/[0-9a-f-]{36})\/content$/i.test(url.pathname) ||
    [...url.searchParams.keys()].some(key => key !== 'clinicContextId') ||
    url.searchParams.getAll('clinicContextId').length > 1 ||
    (url.searchParams.has('clinicContextId') && !validBatchId(url.searchParams.get('clinicContextId')!))) invalid()
  return url.pathname + url.search
}

/** Download bytes with a fresh Firebase bearer; never put a protected URL directly in img/window.open. */
export async function getProtectedContent(path: string, context: BackendContext, signal?: AbortSignal, timeoutMs?: number): Promise<Blob> {
  const response = await authorizedApiResponse(protectedContentPath(path), context, signal, 'GET', undefined, timeoutMs)
  if (response.status !== 200) invalid()
  const blob = await response.blob()
  const user = getFirebaseAuth()?.currentUser
  if (!user || user.uid !== context.firebaseUid || signal?.aborted) throw new AnalysisResultError(401, 'ERR_SESSION_CHANGED')
  return blob
}

export async function getAnalysisResult(
  analysisId: string, context: BackendContext, signal?: AbortSignal,
): Promise<AnalysisDetail> {
  if (!validBatchId(analysisId)) throw new AnalysisResultError(400, 'ERR_INVALID_ANALYSIS_ID')
  const payload = await authorizedGet(`/api/v1/analyses/${analysisId}${clinicSelector(context)}`, context, signal)
  return parseAnalysis(payload, analysisId)
}

export async function getPrivateFileAccess(
  analysisId: string, fileId: string, context: BackendContext, signal?: AbortSignal,
): Promise<PrivateFileAccess> {
  if (!validBatchId(analysisId) || !validBatchId(fileId))
    throw new AnalysisResultError(400, 'ERR_INVALID_FILE_ID')
  const payload = await authorizedGet(
    `/api/v1/analyses/${analysisId}/files/${fileId}/access${clinicSelector(context)}`, context, signal,
  )
  if (!record(payload) || !string(payload.url) || !date(payload.expiresAt)) invalid()
  const path = protectedContentPath(payload.url)
  if (new URL(path, window.location.origin).pathname.toLowerCase() !==
    `/api/v1/analyses/${analysisId}/files/${fileId}/content`.toLowerCase() ||
    (new URL(path, window.location.origin).searchParams.get('clinicContextId') ?? '').toLowerCase() !==
      (context.clinicContextId ?? '').toLowerCase() ||
    Date.parse(payload.expiresAt) <= Date.now() + 5000) invalid()
  return { url: path, expiresAt: payload.expiresAt }
}

export function analysisErrorMessage(error: AnalysisResultError): string {
  if (error.status === 429) return 'Máy chủ đang giới hạn số yêu cầu. Vui lòng chờ rồi thử lại.'
  if (error.status === 401) return 'Phiên đăng nhập đã hết hạn hoặc thay đổi. Hãy đăng nhập lại.'
  if (error.status === 403) return 'Vai trò hiện tại không được truy cập kết quả hoặc tệp ảnh này.'
  if (error.status === 404) return 'Không tìm thấy dữ liệu trong phạm vi được cấp quyền.'
  if (error.code === 'ERR_MOCK_ENABLED') return 'Đang bật mock. Tắt mock để dùng Analysis API thật.'
  if (error.code === 'ERR_INVALID_RESPONSE') return 'Phản hồi từ Analysis API không đúng hợp đồng.'
  if (error.code === 'ERR_STATUS_POLL_TIMEOUT') return 'Tạm dừng theo dõi tự động sau 5 phút. Điều này không có nghĩa phân tích thất bại; hãy đọc lại trạng thái bằng GET.'
  if (error.code === 'ERR_TIMEOUT') return 'Yêu cầu quá thời gian. Có thể thử lại.'
  return 'Không tải được dữ liệu Analysis API. Vui lòng thử lại.'
}
