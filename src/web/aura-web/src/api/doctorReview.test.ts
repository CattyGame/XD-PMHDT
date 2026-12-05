import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { BackendContext } from './backendContext'
import {
  DoctorApiError, getDoctorAnalysis, getDoctorFileAccess, getDoctorWorklist,
  parseDoctorAnalysis, submitDoctorFeedback, submitDoctorReview,
} from './doctorReview'

const mocks = vi.hoisted(() => ({ auth: vi.fn(), mock: false }))
vi.mock('../firebase/config', () => ({ getFirebaseAuth: mocks.auth }))
vi.mock('./client', () => ({ get isMockEnabled() { return mocks.mock } }))

const clinicId = '10000000-0000-4000-8000-000000000001'
const analysisId = '20000000-0000-4000-8000-000000000002'
const patientId = '30000000-0000-4000-8000-000000000003'
const fileId = '40000000-0000-4000-8000-000000000004'
const context: BackendContext = { accountId: '50000000-0000-4000-8000-000000000005',
  firebaseUid: 'doctor-uid', roles: ['DOCTOR'], patientId, personalTenantId: clinicId,
  displayName: 'Bác sĩ', profileVersion: 1 }
const item = { analysisId, batchId: '60000000-0000-4000-8000-000000000006',
  patientId, processingStatus: 'COMPLETED', reviewStatus: 'PENDING', reviewVersion: 2,
  createdAt: '2026-10-30T10:00:00Z', image: { fileId, kind: 'original' },
  result: { riskAvailable: true, riskLevel: 'HIGH', isMock: false, annotations: [], disclaimer: 'AI chỉ hỗ trợ' } }
const user = { uid: 'doctor-uid', getIdToken: vi.fn(async () => 'firebase-token') }
const auth: { currentUser: typeof user | null } = { currentUser: user }
const fetchMock = vi.fn<typeof fetch>()
function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
}
beforeEach(() => {
  vi.clearAllMocks(); mocks.mock = false; auth.currentUser = user
  mocks.auth.mockReturnValue(auth); user.getIdToken.mockResolvedValue('firebase-token')
  vi.stubGlobal('fetch', fetchMock)
})
afterEach(() => vi.unstubAllGlobals())

describe('SCRUM-354: Doctor Review API', () => {
  it('GET worklist dùng Bearer và clinicContextId, chỉ hiển thị dữ liệu thực', async () => {
    fetchMock.mockResolvedValueOnce(json({ items: [item], nextCursor: 'page_2' }))
    const list = await getDoctorWorklist(context, clinicId)
    expect(list.items).toHaveLength(1)
    expect(list.items[0]).toMatchObject({ patientId, reviewVersion: 2 })
    expect(list.nextCursor).toBe('page_2')
    expect(fetchMock.mock.calls[0][0]).toBe('/api/v1/doctor/worklist?clinicContextId=' + clinicId)
    expect(fetchMock.mock.calls[0][1]?.headers).toMatchObject({ Authorization: 'Bearer firebase-token' })
    expect(fetchMock.mock.calls[0][1]?.cache).toBe('no-store')
  })

  it('sends and validates the scoped paging cursor', async () => {
    fetchMock.mockResolvedValueOnce(json({ items: [], nextCursor: null }))
    await expect(getDoctorWorklist(context, clinicId, undefined, 'page + 2')).resolves.toEqual({ items: [], nextCursor: null })
    expect(String(fetchMock.mock.calls[0][0])).toContain('&cursor=page+%2B+2')
    fetchMock.mockResolvedValueOnce(json({ items: [], nextCursor: 42 }))
    await expect(getDoctorWorklist(context, clinicId)).rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
  })

  it('GET chi tiết không chấp nhận analysisId khác ca đã yêu cầu', async () => {
    fetchMock.mockResolvedValueOnce(json({ ...item, analysisId: patientId }))
    await expect(getDoctorAnalysis(context, clinicId, analysisId))
      .rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
  })

  it('POST review gửi baseVersion và body khớp hợp đồng, HTTP 201 thành công', async () => {
    fetchMock.mockResolvedValueOnce(json({ reviewId: '70000000-0000-4000-8000-000000000007',
      analysisId, version: 3, isApproved: false }, 201))
    const payload = { isApproved: false as const, baseVersion: 2,
      correctedRiskLevel: 'MODERATE' as const, reason: 'Đối chiếu lâm sàng', doctorNotes: 'Theo dõi' }
    const review = await submitDoctorReview(context, clinicId, analysisId, payload)
    expect(review.version).toBe(3)
    expect(fetchMock.mock.calls[0][0]).toBe('/api/v1/doctor/analyses/' + analysisId + '/reviews?clinicContextId=' + clinicId)
    expect(fetchMock.mock.calls[0][1]?.method).toBe('POST')
    expect(JSON.parse(fetchMock.mock.calls[0][1]?.body as string)).toEqual(payload)
  })

  it('HTTP 409 giữ nguyên xung đột để UI chặn ghi đè', async () => {
    fetchMock.mockResolvedValueOnce(json({ error: { code: 'ERR_REVIEW_VERSION_CONFLICT' } }, 409))
    await expect(submitDoctorReview(context, clinicId, analysisId, { isApproved: true, baseVersion: 2 }))
      .rejects.toMatchObject({ status: 409, code: 'ERR_REVIEW_VERSION_CONFLICT' })
  })

  it('binds append-only feedback to the result, model and review versions of the open case', async () => {
    const resultId = fileId
    const feedbackCase = parseDoctorAnalysis({ ...item, result: { ...item.result, resultId, modelVersion: 'frangi-v2' } })
    fetchMock.mockResolvedValueOnce(json({ feedbackId: patientId, status: 'ACCEPTED', version: 2 }, 201))
    await submitDoctorFeedback(context, clinicId, feedbackCase, 'SEGMENTATION', '  Synthetic note  ')
    expect(fetchMock.mock.calls[0][0]).toBe(`/api/v1/analyses/${analysisId}/feedback?clinicContextId=${clinicId}`)
    expect(JSON.parse(fetchMock.mock.calls[0][1]?.body as string)).toEqual({
      resultId, modelVersion: 'frangi-v2', reviewVersion: 2, feedbackType: 'SEGMENTATION', comment: 'Synthetic note',
    })
    fetchMock.mockResolvedValueOnce(json({ error: { code: 'ERR_CONCURRENT_REVIEW' } }, 409))
    await expect(submitDoctorFeedback(context, clinicId, feedbackCase, 'QUALITY', 'Synthetic note')).rejects.toMatchObject({ status: 409 })
  })

  it('accepts the backend feedback receipt before the first review and rejects a mismatched review version', async () => {
    const feedbackCase = parseDoctorAnalysis({ ...item, reviewVersion: 0,
      result: { ...item.result, resultId: fileId, modelVersion: 'frangi-v2' } })
    fetchMock.mockResolvedValueOnce(json({ feedbackId: patientId, status: 'ACCEPTED', version: 0 }, 201))
    await expect(submitDoctorFeedback(context, clinicId, feedbackCase, 'QUALITY', 'Synthetic note')).resolves.toBeUndefined()
    fetchMock.mockResolvedValueOnce(json({ feedbackId: patientId, status: 'ACCEPTED', version: 1 }, 201))
    await expect(submitDoctorFeedback(context, clinicId, feedbackCase, 'QUALITY', 'Synthetic note'))
      .rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
  })

  it('allows feedback on a server-labelled synthetic result without enabling mock transport', async () => {
    const feedbackCase = parseDoctorAnalysis({ ...item, reviewVersion: 0,
      result: { ...item.result, isMock: true, resultId: fileId, modelVersion: 'synthetic-fixture-v1' } })
    fetchMock.mockResolvedValueOnce(json({ feedbackId: patientId, status: 'ACCEPTED', version: 0 }, 201))
    await submitDoctorFeedback(context, clinicId, feedbackCase, 'QUALITY', 'Synthetic fixture only')
    expect(feedbackCase.result?.isMock).toBe(true)
    expect(JSON.parse(fetchMock.mock.calls[0][1]?.body as string)).toMatchObject({
      resultId: fileId, modelVersion: 'synthetic-fixture-v1', reviewVersion: 0,
    })
  })

  it('File Access kèm clinicContextId và không dùng ảnh không có quyền', async () => {
    fetchMock.mockResolvedValueOnce(json({ url: `/api/v1/analyses/${analysisId}/files/${fileId}/content?clinicContextId=${clinicId}`,
      expiresAt: new Date(Date.now() + 60000).toISOString() }))
    const file = await getDoctorFileAccess(context, clinicId, analysisId, fileId)
    expect(file.url).toContain('/content?clinicContextId=' + clinicId)
    expect(fetchMock.mock.calls[0][0]).toContain('/files/' + fileId + '/access?clinicContextId=' + clinicId)
  })

  it('chặn tài khoản không thuộc DOCTOR ngay tại API client', async () => {
    await expect(getDoctorWorklist({ ...context, roles: ['PATIENT'] }, clinicId))
      .rejects.toMatchObject({ status: 403 })
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('thông báo lỗi rõ ràng khi đang bật mock', async () => {
    mocks.mock = true
    await expect(getDoctorWorklist(context, clinicId)).rejects.toBeInstanceOf(DoctorApiError)
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
