import { act, cleanup, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { AnalysisDetail } from '../api/analysisResult'
import type { BackendContext } from '../api/backendContext'
import { BackendSessionContext } from '../auth/backendSession'
import { positiveDecisionSupport, clinicalReview } from '../testFixtures/clinicalDecisionSupport'

const mocks = vi.hoisted(() => ({ get: vi.fn(), access: vi.fn(), content: vi.fn() }))
vi.mock('../api/analysisResult', async (actual) => ({
  ...await actual<typeof import('../api/analysisResult')>(), getAnalysisResult: mocks.get,
  getPrivateFileAccess: mocks.access, getProtectedContent: mocks.content,
}))
import AnalysisResultPage from './AnalysisResultPage'

const analysisId = '50000000-0000-4000-8000-000000000005'
const context: BackendContext = {
  firebaseUid: 'user-a', accountId: '10000000-0000-4000-8000-000000000001',
  patientId: '20000000-0000-4000-8000-000000000002', personalTenantId: '30000000-0000-4000-8000-000000000003',
  roles: ['PATIENT'], displayName: 'Patient A', profileVersion: 1,
}
const completed: AnalysisDetail = {
  analysisId, batchId: '40000000-0000-4000-8000-000000000004', processingStatus: 'COMPLETED',
  reviewStatus: 'PENDING', updatedAt: '2026-11-14T01:00:00Z', image: null,
  result: {
    version: 1, isMock: false, riskAvailable: false, riskLevel: null, riskScore: null, confidenceScore: null,
    modelVersion: 'frangi-v0.2', configVersion: 'v1.3', thresholdVersion: 'v1',
    disclaimer: 'Chỉ nghiên cứu', limitations: 'Không phải chẩn đoán',
    metrics: { vesselDensity: 0.2, avRatio: null }, indicators: [], annotations: [],
    warnings: [{ code: 'AVR_UNAVAILABLE', message: 'Chưa xác định đủ bộ mạch hợp lệ để tính AVR.' },
      { code: 'RISK_UNAVAILABLE', message: 'Chưa đánh giá nguy cơ.' }],
  },
}
function show() {
  return render(<BackendSessionContext.Provider value={{ state: { status: 'ready', context }, retry: vi.fn(), logout: vi.fn() }}>
    <MemoryRouter initialEntries={[`/analyses/${analysisId}`]}><Routes>
      <Route path="/analyses/:analysisId" element={<AnalysisResultPage />} />
    </Routes></MemoryRouter>
  </BackendSessionContext.Provider>)
}
beforeEach(() => {
  vi.resetAllMocks()
  vi.useFakeTimers()
  mocks.get.mockResolvedValue(completed)
})
afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.useRealTimers() })
async function settle() { await act(async () => { await Promise.resolve(); await Promise.resolve() }) }

describe('Kết quả AVR chưa khả dụng', () => {
  it('shows measured geometry independently of clinical risk and preserves missing tortuosity', async () => {
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!,
      decisionSupport: positiveDecisionSupport, metrics: { ...completed.result!.metrics,
        vesselDensity: 0.037194, tortuosityIndex: 1.0866 } } })
    const view = show(); await settle()
    const geometry = screen.getByRole('region', { name: 'Chỉ số hình thái mạch máu' })
    expect(geometry.textContent).toContain('1.0866')
    expect(geometry.textContent).toContain('0.037194')
    view.unmount()
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!,
      decisionSupport: positiveDecisionSupport, metrics: { ...completed.result!.metrics, tortuosityIndex: null } } })
    show(); await settle()
    const missing = screen.getByRole('region', { name: 'Chỉ số hình thái mạch máu' })
    expect(missing.textContent).toContain('Chưa đo được')
    expect(missing.textContent).not.toContain('1.0000')
  })

  it('shows server screening and the physician conclusion in separate accessible regions', async () => {
    mocks.get.mockResolvedValue({ ...completed, reviewVersion: 1, result: { ...completed.result!, version: 2, decisionSupport: positiveDecisionSupport },
      latestReview: { reviewId: analysisId, analysisId, version: 1, isApproved: false, clinicalReview } })
    show(); await settle()
    const support = screen.getByRole('region', { name: 'Hỗ trợ quyết định lâm sàng' })
    expect(support.textContent).toContain('Có tín hiệu DR cần đối chiếu')
    expect(support.textContent).toContain('0.610')
    expect(screen.getByText('Điểm nghiên cứu, phiên bản và giới hạn').closest('details')?.open).toBe(false)
    expect(support.textContent).toContain('chưa được hiệu chỉnh')
    expect(support.textContent).toContain('Ưu tiên bác sĩ xem xét')
    expect(support.textContent).toContain('aura-cds-dr-v1')
    expect(support.textContent).toContain(positiveDecisionSupport.drCheckpointSha256)
    expect(support.textContent).toContain(positiveDecisionSupport.recommendations[0].message)
    expect(support.textContent).not.toContain('Cần đánh giá thêm.')
    const conclusion = screen.getByRole('region', { name: 'Kết luận bác sĩ đã lưu' })
    expect(conclusion.textContent).toContain('Cần đánh giá thêm.')
    expect(conclusion.textContent).toContain('Đối chiếu khám và ảnh trước khi kết luận.')
  })

  it('shows unavailable screening without a negative finding or a guessed score', async () => {
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!, decisionSupport: {
      ...positiveDecisionSupport, screeningStatus: 'UNAVAILABLE', reviewPriority: 'REVIEW_REQUIRED',
      probabilityDr: null, decisionThreshold: null, drModelVersion: null, drCheckpointSha256: null,
      summary: 'Chưa có bằng chứng sàng lọc đã xác minh.',
      findings: [{ code: 'DR_UNAVAILABLE', message: 'Chưa xác minh bằng chứng DR.' }],
    } } })
    show(); await settle()
    const support = screen.getByRole('region', { name: 'Hỗ trợ quyết định lâm sàng' })
    expect(support.textContent).toContain('Chưa có kết quả DR khả dụng')
    expect(support.textContent).not.toContain('âm tính')
    expect(support.textContent).not.toContain('0.0%')
  })

  it('labels negative DR screening without treating it as low clinical risk', async () => {
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!, decisionSupport: {
      ...positiveDecisionSupport, screeningStatus: 'NEGATIVE', reviewPriority: 'REVIEW_REQUIRED', probabilityDr: 0.2,
      summary: 'Mô hình không ghi nhận dấu hiệu DR ở ngưỡng sàng lọc.',
      findings: [{ code: 'DR_NEGATIVE', message: 'Mô hình không ghi nhận dấu hiệu DR.' }],
    } } })
    show(); await settle()
    const support = screen.getByRole('region', { name: 'Hỗ trợ quyết định lâm sàng' })
    expect(support.textContent).toContain('Chưa có tín hiệu DR vượt ngưỡng')
    expect(support.textContent).toContain('0.200')
    expect(support.textContent).toContain('Nguy cơ lâm sàng chưa được đánh giá')
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
  })

  it('does not create a clinical suggestion when an older server omits decision support', async () => {
    show(); await settle()
    expect(screen.queryByRole('region', { name: 'Hỗ trợ quyết định lâm sàng' })).toBeNull()
  })

  it('finishes without AVR, explains why and never displays zero or low risk', async () => {
    show(); await settle()
    const avr = screen.getByRole('region', { name: 'Tỷ số động/tĩnh mạch (AVR)' })
    expect(avr.textContent).toContain('Chưa có kết quả AVR')
    expect(avr.textContent).toContain('Chưa xác định đủ bộ mạch hợp lệ')
    expect(avr.textContent).not.toMatch(/AVR:\s*0/)
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
    expect(screen.getByText('AI đã xử lý xong')).toBeTruthy()
    await act(async () => { await vi.advanceTimersByTimeAsync(360_000) })
    expect(mocks.get).toHaveBeenCalledTimes(1)
    expect(screen.queryByRole('alert')).toBeNull()
  })

  it('displays a measured AVR even when clinical risk is unavailable', async () => {
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!, metrics: { avRatio: 0.672 }, warnings: [] } })
    show(); await settle()
    expect(screen.getByRole('region', { name: 'Tỷ số động/tĩnh mạch (AVR)' }).textContent).toContain('0.672')
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
  })

  it.each(['IMAGENET_CENTER_CROP_224', 'FUNDUS_FOV_PAD_384_V1'])('shows DR output with correct %s provenance while AVR is unavailable', async (geometry) => {
    mocks.get.mockResolvedValue({ ...completed, result: { ...completed.result!, research: {
      avr: { measurement_available: false, avr: null, crae_px: null, crve_px: null,
        unavailable_reason: 'INCOMPLETE_ZONE_B', model_version: 'avr-v8', model_sha256: 'a'.repeat(64) },
      dr: { probability_dr: 0.61, model_version: 'resnet34', checkpoint_sha256: 'b'.repeat(64),
        gradcam_method: 'GRAD_CAM', gradcam_geometry: geometry },
    } } })
    show(); await settle()
    const research = screen.getByRole('region', { name: 'Kết quả AI nghiên cứu' })
    expect(research.textContent).toContain('0.610')
    expect(research.textContent).toContain('resnet34')
    expect(research.textContent).toContain(geometry === 'FUNDUS_FOV_PAD_384_V1' ? '384×384' : '224×224')
    if (geometry === 'FUNDUS_FOV_PAD_384_V1') expect(research.textContent).not.toContain('224×224')
    expect(research.textContent).toContain('INCOMPLETE_ZONE_B')
    expect(research.textContent).toContain('GRAD_CAM')
    expect(research.textContent).toContain(geometry)
    expect(research.textContent).toContain('a'.repeat(64))
    expect(research.textContent).toContain('b'.repeat(64))
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
  })

  it('stops polling when PROCESSING becomes COMPLETED with AVR null', async () => {
    mocks.get.mockResolvedValueOnce({ ...completed, processingStatus: 'PROCESSING', result: null })
    show(); await settle()
    await act(async () => { await vi.advanceTimersByTimeAsync(5_000) })
    expect(screen.getByText('AI đã xử lý xong')).toBeTruthy()
    await act(async () => { await vi.advanceTimersByTimeAsync(360_000) })
    expect(mocks.get).toHaveBeenCalledTimes(2)
  })

  it.each(['PROCESSING', 'QUEUED'])('bounds monitoring of %s and allows a fresh GET', async (status) => {
    mocks.get.mockResolvedValue({ ...completed, processingStatus: status, result: null })
    show(); await settle()
    await act(async () => { await vi.advanceTimersByTimeAsync(300_000) })
    expect(screen.getByRole('alert').textContent).toContain('Tạm dừng theo dõi tự động')
    expect(screen.getByRole('alert').textContent).toContain('không có nghĩa phân tích thất bại')
    const calls = mocks.get.mock.calls.length
    await act(async () => { await vi.advanceTimersByTimeAsync(60_000) })
    expect(mocks.get).toHaveBeenCalledTimes(calls)
    mocks.get.mockResolvedValue(completed)
    fireEvent.click(screen.getByRole('button', { name: 'Thử đọc lại (GET)' })); await settle()
    expect(screen.getByText('AI đã xử lý xong')).toBeTruthy()
    expect(mocks.get).toHaveBeenCalledTimes(calls + 1)
  })

  it('leaves loading on a hanging request and ignores a late response after timeout', async () => {
    let resolve!: (value: AnalysisDetail) => void
    mocks.get.mockReturnValue(new Promise<AnalysisDetail>((done) => { resolve = done }))
    show()
    const signal = mocks.get.mock.calls[0][2] as AbortSignal
    await act(async () => { await vi.advanceTimersByTimeAsync(300_000) })
    expect(signal.aborted).toBe(true)
    expect(screen.queryByText('Đang tải kết quả từ Analysis API...')).toBeNull()
    expect(screen.getByRole('alert')).toBeTruthy()
    await act(async () => { resolve(completed) })
    expect(screen.queryByText('AI đã xử lý xong')).toBeNull()
  })

  it('treats low quality as terminal without an AVR or a guessed risk and surfaces API error reason', async () => {
    mocks.get.mockResolvedValue({
      ...completed, processingStatus: 'LOW_QUALITY', result: null,
      error: { code: 'LOW_QUALITY_IMAGE', message: 'Ảnh bị lóa hoặc mờ không đạt ngưỡng kỹ thuật.', retryable: false },
    })
    show(); await settle()
    expect(screen.getByText(/Ảnh không đạt chất lượng/)).toBeTruthy()
    const stopRegion = screen.getByRole('region', { name: 'Lý do dừng phân tích' })
    expect(stopRegion.textContent).toContain('LOW_QUALITY_IMAGE')
    expect(stopRegion.textContent).toContain('Ảnh bị lóa hoặc mờ')
    expect(stopRegion.textContent).not.toMatch(/AVR:\s*0/)
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
    await act(async () => { await vi.advanceTimersByTimeAsync(360_000) })
    expect(mocks.get).toHaveBeenCalledTimes(1)
  })

  it('shows terminal FAILED error code cleanly without guessing risk or AVR', async () => {
    mocks.get.mockResolvedValue({
      ...completed, processingStatus: 'FAILED', result: null,
      error: { code: 'UNSUPPORTED_MODALITY', message: 'OCT chưa được hỗ trợ; chỉ chấp nhận FUNDUS.', retryable: false },
    })
    show(); await settle()
    const stopRegion = screen.getByRole('region', { name: 'Lý do dừng phân tích' })
    expect(stopRegion.textContent).toContain('UNSUPPORTED_MODALITY')
    expect(stopRegion.textContent).toContain('chỉ chấp nhận FUNDUS')
    expect(screen.queryByRole('region', { name: 'Đánh giá nguy cơ từ API' })).toBeNull()
    expect(screen.queryByRole('region', { name: 'Tỷ số động/tĩnh mạch (AVR)' })).toBeNull()
  })
})

it('defers secondary image bytes and releases each Blob URL at its authorization expiry', async () => {
  const original = '50000000-0000-4000-8000-000000000006'
  const overlay = '50000000-0000-4000-8000-000000000007'
  mocks.get.mockResolvedValue({
    ...completed, image: { fileId: original, kind: 'original' },
    result: { ...completed.result!, annotations: [{ fileId: overlay, kind: 'overlay' }] },
  })
  const expiresAt = new Date(Date.now() + 1000).toISOString()
  mocks.access.mockImplementation(async (_analysisId, fileId) => ({ url: fileId, expiresAt }))
  mocks.content.mockImplementation((fileId) => fileId === original
    ? new Promise(resolve => setTimeout(() => resolve(new Blob(['original'], { type: 'image/png' })), 600))
    : Promise.resolve(new Blob(['overlay'], { type: 'image/png' })))
  let onIntersect!: (entries: Array<{ isIntersecting: boolean }>) => void
  vi.stubGlobal('IntersectionObserver', class {
    constructor(callback: typeof onIntersect) { onIntersect = callback }
    observe() {}
    disconnect() {}
  })
  const release = vi.fn()
  vi.stubGlobal('URL', class extends URL {
    static createObjectURL = vi.fn().mockReturnValueOnce('blob:original').mockReturnValueOnce('blob:overlay')
    static revokeObjectURL = release
  })
  show()
  await settle()
  expect(mocks.access.mock.calls.map(([, fileId]) => fileId)).toEqual([original])
  await act(async () => { await vi.advanceTimersByTimeAsync(600) })
  expect(screen.getByRole('img', { name: 'Ảnh võng mạc gốc' }).getAttribute('src')).toBe('blob:original')
  await act(async () => { onIntersect([{ isIntersecting: true }]) })
  expect(mocks.content.mock.calls.map(([path]) => path)).toEqual([original, overlay])
  expect(screen.getByRole('img', { name: 'Ảnh phủ overlay' }).getAttribute('src')).toBe('blob:overlay')
  await act(async () => { await vi.advanceTimersByTimeAsync(400) })
  expect(release.mock.calls.map(([url]) => url).sort()).toEqual(['blob:original', 'blob:overlay'])
  expect(screen.queryByRole('img')).toBeNull()
  expect(screen.getAllByRole('alert')).toHaveLength(2)
})
