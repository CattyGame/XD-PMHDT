import { afterEach, expect, it, vi } from 'vitest'
import { getPersonalHistory } from './personalHistory'
import type { BackendContext } from './backendContext'
const boundary = vi.hoisted(() => vi.fn())
vi.mock('./analysisResult', async original => ({ ...await original<typeof import('./analysisResult')>(), authorizedApiResponse: boundary }))
const context: BackendContext = { accountId: 'account', firebaseUid: 'user', roles: ['PATIENT'],
  patientId: 'patient', personalTenantId: 'personal', displayName: 'Synthetic', profileVersion: 1 }
const item = { analysisId: '10000000-0000-4000-8000-000000000001', batchId: '20000000-0000-4000-8000-000000000002',
  processingStatus: 'COMPLETED', reviewStatus: 'PENDING', createdAt: '2026-12-05T00:00:00Z' }
afterEach(() => vi.resetAllMocks())
it('uses personal scope, preserves paging and validates identifiers', async () => {
  boundary.mockResolvedValueOnce(new Response(JSON.stringify({ items: [item], nextCursor: 'next' })))
  expect(await getPersonalHistory(context, 'cursor +')).toEqual({ items: [item], nextCursor: 'next' })
  expect(boundary.mock.calls[0][0]).toBe('/api/v1/analyses/me/history?limit=20&cursor=cursor+%2B')
  boundary.mockResolvedValueOnce(new Response(JSON.stringify({ items: [{ ...item, analysisId: 'unsafe' }], nextCursor: null })))
  await expect(getPersonalHistory(context)).rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
})
