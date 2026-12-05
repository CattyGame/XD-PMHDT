import type { BackendContext } from './backendContext'
import { AnalysisResultError, authorizedApiResponse } from './analysisResult'
import { validBatchId } from './batchProgress'
import type { PatientHistoryItem } from './clinicManagement'

export type PersonalHistoryPage = { items: PatientHistoryItem[]; nextCursor: string | null }

export async function getPersonalHistory(context: BackendContext, cursor?: string, signal?: AbortSignal): Promise<PersonalHistoryPage> {
  if (cursor !== undefined && (!cursor || cursor.length > 4096)) throw new AnalysisResultError(400, 'ERR_VALIDATION')
  const query = new URLSearchParams({ limit: '20', ...(cursor ? { cursor } : {}) })
  const response = await authorizedApiResponse(`/api/v1/analyses/me/history?${query}`, context, signal)
  const value = await response.json().catch(() => null)
  const invalid = () => { throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE') }
  if (response.status !== 200 || !value || !Array.isArray(value.items) || value.items.length > 20 ||
    (value.nextCursor !== null && (typeof value.nextCursor !== 'string' || !value.nextCursor || value.nextCursor.length > 4096))) invalid()
  const items: PatientHistoryItem[] = value.items.map((item: PatientHistoryItem) => {
    if (!item || typeof item.analysisId !== 'string' || !validBatchId(item.analysisId) ||
      typeof item.batchId !== 'string' || !validBatchId(item.batchId) ||
      typeof item.processingStatus !== 'string' || !item.processingStatus || typeof item.reviewStatus !== 'string' || !item.reviewStatus ||
      typeof item.createdAt !== 'string' || !Number.isFinite(Date.parse(item.createdAt))) invalid()
    return { analysisId: item.analysisId, batchId: item.batchId, processingStatus: item.processingStatus,
      reviewStatus: item.reviewStatus, createdAt: item.createdAt }
  })
  if (new Set(items.map(item => item.analysisId.toLowerCase())).size !== items.length) invalid()
  return { items, nextCursor: value.nextCursor }
}
