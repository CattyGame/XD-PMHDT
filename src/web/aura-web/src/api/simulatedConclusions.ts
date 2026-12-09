import { AnalysisResultError, authorizedApiResponse, clinicSelector } from './analysisResult'
import { validBatchId } from './batchProgress'
import type { BackendContext } from './backendContext'

export const simulatedConclusionsEnabled = () => import.meta.env.VITE_ENABLE_SIMULATED_CONCLUSIONS === 'true'
export const simulatedLabel = 'Kết quả giả lập'
export type SimulatedFinding = { code: string; name: string; status: 'NOT_FLAGGED' | 'REVIEW_REQUIRED'; conclusion: string; warning: string; recommendation: string }
export type SimulatedReview = { reviewId: string; sourceResultId: string; version: number; doctorId: string; decision: 'CONFIRMED' | 'AMENDED'; conclusion: string; recommendation: string; createdAt: string }
export type SimulatedConclusion = { isSimulated: true; label: typeof simulatedLabel; scenarioCode: string; analysisId: string; sourceResultId: string; sourceResultVersion: number; findings: SimulatedFinding[]; review?: SimulatedReview | null }
export type SimulatedReviewRequest = { baseVersion: number; sourceResultId: string; decision: 'CONFIRMED' | 'AMENDED'; conclusion: string; recommendation: string }

const object = (value: unknown): value is Record<string, unknown> => !!value && typeof value === 'object' && !Array.isArray(value)
const text = (value: unknown): value is string => typeof value === 'string' && value.trim().length > 0 && value.length <= 2000
const uuid = (value: unknown): value is string => typeof value === 'string' && validBatchId(value)
const version = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value) && value >= 1

export function parseSimulatedConclusion(value: unknown, analysisId: string, resultVersion: number): SimulatedConclusion {
  const invalid = () => { throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE') }
  if (!object(value) || value.isSimulated !== true || value.label !== simulatedLabel || value.analysisId !== analysisId ||
    !uuid(value.sourceResultId) || value.sourceResultVersion !== resultVersion || !version(value.sourceResultVersion) ||
    !['SIM-01', 'SIM-02', 'SIM-03', 'SIM-04'].includes(String(value.scenarioCode)) || !Array.isArray(value.findings)) return invalid()
  const codes = ['HYPERTENSION', 'CORONARY_ARTERY_DISEASE', 'STROKE_HISTORY']
  if (value.findings.length !== 3 || value.findings.some((f: unknown, i: number) => !object(f) || f.code !== codes[i] ||
    !['NOT_FLAGGED', 'REVIEW_REQUIRED'].includes(String(f.status)) || ![f.name, f.conclusion, f.warning, f.recommendation].every(text))) return invalid()
  if (value.review != null) {
    const r = value.review
    if (!object(r) || !uuid(r.reviewId) || !uuid(r.doctorId) || r.sourceResultId !== value.sourceResultId || !version(r.version) ||
      !['CONFIRMED', 'AMENDED'].includes(String(r.decision)) || !text(r.conclusion) || !text(r.recommendation) ||
      typeof r.createdAt !== 'string' || !Number.isFinite(Date.parse(r.createdAt))) return invalid()
  }
  return value as unknown as SimulatedConclusion
}

export async function getSimulatedConclusion(id: string, resultVersion: number, context: BackendContext, signal: AbortSignal) {
  if (!validBatchId(id)) throw new AnalysisResultError(400, 'ERR_INVALID_REPORT')
  const response = await authorizedApiResponse('/api/v1/analyses/' + id + '/simulated-conclusion' + clinicSelector(context), context, signal)
  return parseSimulatedConclusion(await response.json(), id, resultVersion)
}
export async function saveSimulatedReview(id: string, resultVersion: number, request: SimulatedReviewRequest, context: BackendContext, signal: AbortSignal) {
  if (!validBatchId(id) || !context.roles.includes('DOCTOR') || !context.clinicContextId) throw new AnalysisResultError(403, 'ERR_FORBIDDEN')
  const response = await authorizedApiResponse('/api/v1/analyses/' + id + '/simulated-conclusion/review' + clinicSelector(context),
    context, signal, 'PUT', JSON.stringify(request))
  return parseSimulatedConclusion(await response.json(), id, resultVersion)
}
