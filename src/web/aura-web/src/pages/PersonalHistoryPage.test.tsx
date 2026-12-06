import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, expect, it, vi } from 'vitest'
import PersonalHistoryPage from './PersonalHistoryPage'
const initialContext = vi.hoisted(() => ({
  accountId: 'first-account', firebaseUid: 'first-user', patientId: 'fixture-patient',
  personalTenantId: 'fixture-tenant', displayName: 'Fixture patient', profileVersion: 1, roles: ['PATIENT'],
}))
const mocks = vi.hoisted(() => ({ request: vi.fn(), context: { ...initialContext } }))
vi.mock('../api/analysisResult', async original => ({ ...await original<typeof import('../api/analysisResult')>(), authorizedApiResponse: mocks.request }))
vi.mock('../auth/backendSession', () => ({ useBackendSession: () => ({ state: { status: 'ready', context: mocks.context } }) }))
const id = '10000000-0000-4000-8000-000000000001'
const item = { analysisId: id, batchId: '20000000-0000-4000-8000-000000000002',
  processingStatus: 'COMPLETED', reviewStatus: 'PENDING', createdAt: '2026-12-05T00:00:00Z' }
const response = (items = [item], nextCursor: string | null = null) => new Response(JSON.stringify({ items, nextCursor }))
const page = () => <MemoryRouter><PersonalHistoryPage /></MemoryRouter>
afterEach(() => { cleanup(); vi.resetAllMocks(); mocks.context = { ...initialContext } })
it('continues personal history without clinic scope and links to the authorized result route', async () => {
  mocks.request.mockResolvedValueOnce(response([item], 'page2')).mockResolvedValueOnce(response([]))
  render(page())
  expect((await screen.findByRole('link', { name: 'Xem kết quả' })).getAttribute('href')).toBe(`/analyses/${id}`)
  fireEvent.click(screen.getByRole('button', { name: 'Các lượt cũ hơn' }))
  expect(await screen.findByText('Lượt này chưa có kết quả để hiển thị.')).toBeTruthy()
  expect(mocks.request.mock.calls[1][0]).toBe('/api/v1/analyses/me/history?limit=20&cursor=page2')
  expect(screen.queryByRole('button', { name: 'Các lượt cũ hơn' })).toBeNull()
})
it('aborts and discards a previous account response when the session changes', async () => {
  let resolve!: (value: Response) => void
  mocks.request.mockImplementationOnce(() => new Promise<Response>(yes => { resolve = yes }))
    .mockResolvedValueOnce(response([]))
  const view = render(page())
  await waitFor(() => expect(mocks.request).toHaveBeenCalledTimes(1))
  const signal = mocks.request.mock.calls[0][2] as AbortSignal
  mocks.context = { ...mocks.context, accountId: 'second-account', firebaseUid: 'second-user' }
  view.rerender(page())
  expect(await screen.findByText('Chưa có lượt phân tích cá nhân.')).toBeTruthy()
  expect(signal.aborted).toBe(true)
  await act(async () => resolve(response()))
  expect(screen.queryByRole('link', { name: 'Xem kết quả' })).toBeNull()
})
