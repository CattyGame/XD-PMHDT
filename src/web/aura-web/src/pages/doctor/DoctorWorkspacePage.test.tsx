import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest'
import DoctorWorkspacePage from './DoctorWorkspacePage'
import { positiveDecisionSupport, clinicalReview } from '../../testFixtures/clinicalDecisionSupport'

const clinicId = '10000000-0000-4000-8000-000000000001'
const analysisId = '20000000-0000-4000-8000-000000000002'
const data = {
  analysisId, batchId: '30000000-0000-4000-8000-000000000003',
  patientId: '40000000-0000-4000-8000-000000000004',
  processingStatus: 'COMPLETED', reviewStatus: 'PENDING', reviewVersion: 1,
  createdAt: '2026-11-01T09:00:00Z',
  image: { fileId: '50000000-0000-4000-8000-000000000005', kind: 'original' },
  result: { riskAvailable: true, riskLevel: 'HIGH', isMock: false,
    annotations: [{ fileId: '60000000-0000-4000-8000-000000000006', kind: 'mask' }],
    disclaimer: 'Chỉ hỗ trợ' },
}
const mocks = vi.hoisted(() => ({
  worklist: vi.fn(), detail: vi.fn(), save: vi.fn(), file: vi.fn(), content: vi.fn(), decode: vi.fn(), closeBitmap: vi.fn(),
  context: { accountId: '70000000-0000-4000-8000-000000000007',
    firebaseUid: 'doctor', patientId: '80000000-0000-4000-8000-000000000008',
    personalTenantId: '90000000-0000-4000-8000-000000000009',
    roles: ['DOCTOR'] as const, displayName: 'Bác sĩ', profileVersion: 1 },
}))
vi.mock('../../auth/backendSession', () => ({ useBackendSession: () => ({
  state: { status: 'ready', context: mocks.context },
}) }))
vi.mock('../../api/doctorReview', async (importOriginal) => {
  const original = await importOriginal<typeof import('../../api/doctorReview')>()
  return { ...original, getDoctorWorklist: mocks.worklist, getDoctorAnalysis: mocks.detail,
    submitDoctorReview: mocks.save, getDoctorFileAccess: mocks.file }
})
vi.mock('../../api/analysisResult', async (importOriginal) => ({
  ...await importOriginal<typeof import('../../api/analysisResult')>(), getProtectedContent: mocks.content,
}))
function start() {
  render(<MemoryRouter><DoctorWorkspacePage /></MemoryRouter>)
  fireEvent.change(screen.getByRole('textbox', { name: 'Clinic Context ID' }), { target: { value: clinicId } })
  fireEvent.click(screen.getByRole('button', { name: 'Tải worklist' }))
}
async function openDetail() {
  await screen.findByRole('button', { name: 'Mở chi tiết' })
  fireEvent.click(screen.getByRole('button', { name: 'Mở chi tiết' }))
  await screen.findByRole('region', { name: 'Kết luận của bác sĩ', exact: true })
}
// jsdom has no native dialog lifecycle. Playwright exercises modal focus and Escape.
const dialogPrototype = HTMLDialogElement.prototype
const needsDialogStub = typeof dialogPrototype.showModal !== 'function'
beforeAll(() => {
  if (!needsDialogStub) return
  Object.defineProperties(dialogPrototype, {
    showModal: { configurable: true, value(this: HTMLDialogElement) { this.open = true } },
    close: { configurable: true, value(this: HTMLDialogElement) { this.open = false } },
  })
})
afterAll(() => {
  if (!needsDialogStub) return
  Reflect.deleteProperty(dialogPrototype, 'showModal')
  Reflect.deleteProperty(dialogPrototype, 'close')
})
beforeEach(() => {
  vi.clearAllMocks()
  vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:private-doctor-fixture')
  vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {})
  vi.stubGlobal('createImageBitmap', mocks.decode)
  mocks.decode.mockResolvedValue({ close: mocks.closeBitmap })
  mocks.content.mockResolvedValue(new Blob(['synthetic image'], { type: 'image/png' }))
  mocks.worklist.mockResolvedValue({ items: [data], nextCursor: null })
  mocks.detail.mockResolvedValue(data)
  mocks.file.mockResolvedValue({ url: 'https://storage.example.org/retina.png',
    expiresAt: new Date(Date.now() + 60000).toISOString() })
  mocks.save.mockResolvedValue({ reviewId: 'a0000000-0000-4000-8000-00000000000a', analysisId,
    version: 2, isApproved: true })
})
afterEach(() => { cleanup(); vi.restoreAllMocks(); vi.unstubAllGlobals() })

it('loads the APTOS384 heatmap and labels its separate coordinate frame', async () => {
  mocks.detail.mockResolvedValue({ ...data, result: { ...data.result,
    riskAvailable: false, riskLevel: null,
    annotations: [{ fileId: '60000000-0000-4000-8000-000000000007', kind: 'heatmap' }],
    research: {
      avr: { avr: null, unavailable_reason: 'INCOMPLETE_ZONE_B', model_version: 'avr-v8' },
      dr: { model_version: 'resnet34-aptos', gradcam_geometry: 'FUNDUS_FOV_PAD_384_V1' },
    },
  } })
  start(); await openDetail()
  expect(await screen.findByRole('img', { name: 'Grad-CAM · khung đệm 384 × 384' })).toBeTruthy()
  expect(mocks.file).toHaveBeenCalledWith(expect.anything(), clinicId, analysisId,
    '60000000-0000-4000-8000-000000000007', expect.anything())
})

describe('SCRUM-354: Doctor workspace', () => {
  it('presents the shared screening card and the saved doctor conclusion separately', async () => {
    mocks.detail.mockResolvedValue({ ...data, reviewStatus: 'REVIEWED',
      result: { ...data.result, version: 2, riskAvailable: false, riskLevel: null, decisionSupport: positiveDecisionSupport },
      latestReview: { reviewId: analysisId, analysisId, version: 1, isApproved: false, clinicalReview } })
    start(); await openDetail()
    expect(screen.getByRole('region', { name: 'Hỗ trợ quyết định lâm sàng' }).textContent).toContain('Có tín hiệu DR cần đối chiếu')
    expect(screen.getByRole('region', { name: 'Kết luận bác sĩ đã lưu' }).textContent).toContain('Cần đánh giá thêm.')
  })

  it('loads beyond the first page, deduplicates overlap and searches IDs across all pages', async () => {
    const first = Array.from({ length: 20 }, (_, i) => ({ ...data, analysisId: `20000000-0000-4000-8000-${String(i + 100).padStart(12, '0')}` }))
    const other = { ...data, analysisId: '20000000-0000-4000-8000-00000000000b', patientId: '40000000-0000-4000-8000-00000000000b' }
    mocks.worklist.mockResolvedValueOnce({ items: first, nextCursor: 'page2' })
      .mockResolvedValueOnce({ items: [first[0], other], nextCursor: null })
    start()
    await screen.findByRole('button', { name: 'Tải tất cả để lọc' })
    fireEvent.change(screen.getByLabelText('Tìm mã bệnh nhân hoặc ca'), { target: { value: other.patientId } })
    expect(screen.queryByRole('button', { name: 'Mở chi tiết' })).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Tải tất cả để lọc' }))
    expect(await screen.findByRole('button', { name: 'Mở chi tiết' })).toBeTruthy()
    expect(mocks.worklist).toHaveBeenLastCalledWith(mocks.context, clinicId, expect.any(AbortSignal), 'page2', '')
    expect(screen.queryByRole('button', { name: 'Tải thêm ca' })).toBeNull()
    fireEvent.change(screen.getByLabelText('Tìm mã bệnh nhân hoặc ca'), { target: { value: '' } })
    expect(screen.getAllByRole('button', { name: 'Mở chi tiết' })).toHaveLength(21)
  })

  it('searches names on the server and keeps the same query through continuation', async () => {
    mocks.worklist.mockResolvedValueOnce({ items: [data], nextCursor: null })
      .mockResolvedValueOnce({ items: [data], nextCursor: 'name-page-2' })
      .mockResolvedValueOnce({ items: [], nextCursor: null })
    start()
    await screen.findByRole('button', { name: 'Mở chi tiết' })
    fireEvent.change(screen.getByRole('textbox', { name: 'Tìm tên bệnh nhân' }), { target: { value: 'Nguyễn Hoa' } })
    fireEvent.click(screen.getByRole('button', { name: 'Tìm theo tên' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Tải thêm ca' }))
    await waitFor(() => expect(mocks.worklist).toHaveBeenLastCalledWith(
      mocks.context, clinicId, expect.any(AbortSignal), 'name-page-2', 'Nguyễn Hoa'))
  })

  it('clears already loaded PHI when continuation loses authority', async () => {
    const { DoctorApiError } = await import('../../api/doctorReview')
    mocks.worklist.mockResolvedValueOnce({ items: [data], nextCursor: 'page2' })
      .mockRejectedValueOnce(new DoctorApiError(403, 'ERR_FORBIDDEN'))
    start()
    fireEvent.click(await screen.findByRole('button', { name: 'Tải thêm ca' }))
    await screen.findByRole('alert')
    expect(screen.queryByRole('button', { name: 'Mở chi tiết' })).toBeNull()
  })

  it('aborts a pending continuation when the selected clinic changes', async () => {
    const { act } = await import('@testing-library/react')
    let resolve!: (value: unknown) => void
    mocks.worklist.mockResolvedValueOnce({ items: [data], nextCursor: 'page2' })
      .mockImplementationOnce(() => new Promise(yes => { resolve = yes }))
    start()
    fireEvent.click(await screen.findByRole('button', { name: 'Tải thêm ca' }))
    const signal = mocks.worklist.mock.calls[1][2] as AbortSignal
    fireEvent.change(screen.getByLabelText('Clinic Context ID'), { target: { value: '10000000-0000-4000-8000-000000000009' } })
    expect(signal.aborted).toBe(true)
    await act(async () => resolve({ items: [data], nextCursor: null }))
    expect(screen.queryByRole('button', { name: 'Mở chi tiết' })).toBeNull()
  })

  it('mở worklist qua clinicContextId, xác nhận kết quả và cập nhật ngay trạng thái', async () => {
    start(); await openDetail()
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    await waitFor(() => expect(mocks.save).toHaveBeenCalledWith(
      mocks.context, clinicId, analysisId, expect.objectContaining({ baseVersion: 1, isApproved: true })))
    expect(await screen.findByText(/Ca chụp đã được đánh giá/)).toBeTruthy()
    expect(screen.queryByRole('button', { name: 'Xác nhận và lưu đánh giá' })).toBeNull()
  })

  it('HTTP 409 mở modal, khóa bản cũ, reload kết quả mới nhất thay vì ghi đè', async () => {
    const { DoctorApiError } = await import('../../api/doctorReview')
    mocks.save.mockRejectedValue(new DoctorApiError(409, 'ERR_REVIEW_VERSION_CONFLICT'))
    mocks.detail.mockResolvedValueOnce(data).mockResolvedValueOnce({ ...data, reviewStatus: 'REVIEWED', reviewVersion: 2 })
    start(); await openDetail()
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(dialog.textContent).toContain('không được lưu')
    expect(mocks.save).toHaveBeenCalledTimes(1)
    fireEvent.click(screen.getByRole('button', { name: 'Tải phiên bản mới nhất' }))
    await waitFor(() => expect(screen.queryByRole('alertdialog')).toBeNull())
    expect(await screen.findByText(/Ca chụp đã được đánh giá/)).toBeTruthy()
    expect(mocks.save).toHaveBeenCalledTimes(1)
  })

  it('lệnh tìm theo mức nguy cơ không hiển thị ca sai bộ lọc', async () => {
    start()
    await screen.findByRole('button', { name: 'Mở chi tiết' })
    fireEvent.change(screen.getByRole('combobox', { name: 'Lọc mức nguy cơ' }), { target: { value: 'LOW' } })
    expect(screen.queryByRole('button', { name: 'Mở chi tiết' })).toBeNull()
  })
})


it('audit: revoked access on review must clear the old patient detail and images', async () => {
  const { DoctorApiError } = await import('../../api/doctorReview')
  mocks.save.mockRejectedValue(new DoctorApiError(403, 'ERR_FORBIDDEN'))
  start(); await openDetail()
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
  await screen.findByRole('alert')
  expect(screen.queryByRole('region', { name: 'Chi tiết ca chụp' }) === null).toBe(true)
})

it('audit: a late conflict for case A must not lock newly selected case B', async () => {
  const { DoctorApiError } = await import('../../api/doctorReview')
  const { act } = await import('@testing-library/react')
  const other = { ...data, analysisId: '20000000-0000-4000-8000-00000000000b' }
  mocks.worklist.mockResolvedValue({ items: [data, other], nextCursor: null })
  mocks.detail.mockResolvedValueOnce(data).mockResolvedValueOnce(other)
  let reject: (reason: unknown) => void = () => {}
  mocks.save.mockImplementation(() => new Promise((_resolve, no) => { reject = no }))
  start(); await screen.findAllByRole('button', { name: 'Mở chi tiết' })
  fireEvent.click(screen.getAllByRole('button', { name: 'Mở chi tiết' })[0])
  await screen.findByRole('region', { name: 'Kết luận của bác sĩ', exact: true })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
  await waitFor(() => expect(mocks.save).toHaveBeenCalledOnce())
  fireEvent.click(screen.getAllByRole('button', { name: 'Mở chi tiết' })[1])
  await screen.findByText(other.analysisId)
  await act(async () => reject(new DoctorApiError(409, 'ERR_CONCURRENT_REVIEW')))
  expect(screen.queryByRole('alertdialog') === null).toBe(true)
})

it('fetches protected bytes and revokes object URLs when the selected case changes', async () => {
  start(); await openDetail()
  await waitFor(() => expect(URL.createObjectURL).toHaveBeenCalledTimes(2))
  expect(mocks.content).toHaveBeenCalledWith(expect.any(String),
    { ...mocks.context, clinicContextId: clinicId }, expect.any(AbortSignal))
  fireEvent.click(screen.getByRole('button', { name: 'Làm mới chi tiết' }))
  expect(URL.revokeObjectURL).toHaveBeenCalledTimes(2)
})

it('checks decoding before exposing an original or overlay through an object URL', async () => {
  const original = new Blob(['original fixture'], { type: 'image/png' })
  const corrupt = new Blob(['corrupt layer fixture'], { type: 'image/png' })
  mocks.content.mockResolvedValueOnce(original).mockResolvedValueOnce(corrupt)
  mocks.decode.mockImplementation(async (blob: Blob) => {
    if (blob === corrupt) throw new DOMException('Image cannot be decoded', 'InvalidStateError')
    return { close: mocks.closeBitmap }
  })
  start(); await openDetail()
  expect((await screen.findByRole('alert')).textContent).toContain('Chưa tải được lớp ảnh')
  expect(mocks.decode).toHaveBeenCalledWith(corrupt)
  expect(mocks.closeBitmap).toHaveBeenCalledOnce()
  expect(URL.createObjectURL).toHaveBeenCalledExactlyOnceWith(original)
  expect(mocks.closeBitmap.mock.invocationCallOrder[0]).toBeLessThan(vi.mocked(URL.createObjectURL).mock.invocationCallOrder[0])
})

it('clears the detail loading state when a new worklist aborts the detail request', async () => {
  mocks.detail.mockImplementationOnce(() => new Promise(() => {}))
  start()
  fireEvent.click(await screen.findByRole('button', { name: 'Mở chi tiết' }))
  expect(screen.getByText('Đang tải chi tiết ca...')).toBeTruthy()
  const signal: AbortSignal = mocks.detail.mock.calls[0][3]

  fireEvent.click(screen.getByRole('button', { name: 'Tải worklist' }))
  await screen.findByRole('button', { name: 'Mở chi tiết' })

  expect(signal.aborted).toBe(true)
  expect(screen.queryByText('Đang tải chi tiết ca...')).toBeNull()
  expect(screen.queryByRole('region', { name: 'Chi tiết ca chụp' })).toBeNull()
})

it('keeps the current in-memory draft after a transient save failure', async () => {
  const { DoctorApiError } = await import('../../api/doctorReview')
  mocks.save.mockRejectedValue(new DoctorApiError(503, 'ERR_UNAVAILABLE'))
  start(); await openDetail()
  const notes = screen.getByRole('textbox', { name: 'Ghi chú / khuyến nghị điều trị' })
  fireEvent.change(notes, { target: { value: 'Synthetic draft' } })
  fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
  await screen.findByRole('alert')
  expect((notes as HTMLTextAreaElement).value).toBe('Synthetic draft')
  expect(screen.getByRole('region', { name: 'Chi tiết ca chụp' })).toBeTruthy()
})


it('keeps the mock label visible while allowing feedback for a versioned synthetic result', async () => {
  mocks.detail.mockResolvedValue({ ...data, result: { ...data.result, isMock: true,
    resultId: '50000000-0000-4000-8000-000000000005', modelVersion: 'synthetic-fixture-v1' } })
  start(); await openDetail()
  expect(screen.getByText('Kết quả AI được backend đánh dấu là mô phỏng.')).toBeTruthy()
  fireEvent.change(screen.getByRole('textbox', { name: 'Nhận xét về kết quả AI' }),
    { target: { value: 'Synthetic fixture only' } })
  expect((screen.getByRole('button', { name: 'Gửi phản hồi AI' }) as HTMLButtonElement).disabled).toBe(false)
})
