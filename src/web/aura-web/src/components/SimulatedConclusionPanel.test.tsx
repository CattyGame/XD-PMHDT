import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import SimulatedConclusionPanel from './SimulatedConclusionPanel'
const m = vi.hoisted(() => ({ get: vi.fn(), save: vi.fn() }))
vi.mock('../api/simulatedConclusions', async importOriginal => ({
  ...await importOriginal<typeof import('../api/simulatedConclusions')>(),
  getSimulatedConclusion: m.get, saveSimulatedReview: m.save,
}))
vi.mock('./ReportDownloadButton', () => ({ default: (props: { label: string; simulatedConclusion: boolean }) =>
  <button data-simulation={String(props.simulatedConclusion)}>{props.label}</button> }))
const id = '11111111-1111-4111-8111-000000000001'
const context = { accountId: id, patientId: id, personalTenantId: id, firebaseUid: 'test', roles: ['DOCTOR'] as const, displayName: 'Bác sĩ', profileVersion: 1, clinicContextId: id }
const view = { isSimulated: true, label: 'Kết quả giả lập', scenarioCode: 'SIM-03', analysisId: id, sourceResultId: id, sourceResultVersion: 2,
  findings: ['Tăng huyết áp', 'Bệnh mạch vành', 'Tiền sử đột quỵ'].map((name, i) => ({ code: String(i), name, status: 'REVIEW_REQUIRED', conclusion: name + ': cần đối chiếu', warning: 'Kết luận theo kịch bản', recommendation: 'Đối chiếu hồ sơ' })), review: null }
afterEach(() => { cleanup(); vi.unstubAllEnvs(); vi.resetAllMocks() })
it('does not contact the simulation endpoint when disabled', () => {
  vi.stubEnv('VITE_ENABLE_SIMULATED_CONCLUSIONS', '')
  const { container } = render(<SimulatedConclusionPanel analysisId={id} resultVersion={2} context={context} />)
  expect(container.innerHTML).toBe(''); expect(m.get).not.toHaveBeenCalled()
})
it('labels conclusions, saves through separate endpoint and offers a labeled PDF', async () => {
  vi.stubEnv('VITE_ENABLE_SIMULATED_CONCLUSIONS', 'true'); m.get.mockResolvedValue(view)
  m.save.mockImplementation(async (_id, _version, request) => ({ ...view, review: { ...request, version: 1 } }))
  render(<SimulatedConclusionPanel analysisId={id} resultVersion={2} context={context} />)
  expect(await screen.findByText('Kết quả giả lập')).toBeTruthy()
  expect(await screen.findByText('Bệnh mạch vành: cần đối chiếu')).toBeTruthy()
  fireEvent.change(screen.getByLabelText('Quyết định'), { target: { value: 'AMENDED' } })
  fireEvent.change(screen.getByLabelText('Kết luận'), { target: { value: 'Kịch bản được bác sĩ chỉnh sửa' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu xử lý kết luận giả lập' }))
  await waitFor(() => expect(m.save).toHaveBeenCalledTimes(1))
  expect(m.save.mock.calls[0][2]).toMatchObject({ decision: 'AMENDED', baseVersion: 0, sourceResultId: id, conclusion: 'Kịch bản được bác sĩ chỉnh sửa' })
  expect(screen.getByRole('button', { name: 'Tải PDF có kết luận giả lập' }).getAttribute('data-simulation')).toBe('true')
})
it('shows a failure without inventing a disease when the endpoint fails', async () => {
  vi.stubEnv('VITE_ENABLE_SIMULATED_CONCLUSIONS', 'true'); m.get.mockRejectedValue(new Error('denied'))
  render(<SimulatedConclusionPanel analysisId={id} resultVersion={2} context={context} />)
  expect((await screen.findByRole('alert')).textContent).toContain('Chưa tải được')
  expect(screen.queryByText('Bệnh mạch vành: cần đối chiếu')).toBeNull()
})
