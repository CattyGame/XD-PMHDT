import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ProfilePage from './ProfilePage'
import { BackendSessionContext } from '../auth/backendSession'
import type { BackendContext } from '../api/backendContext'

const mocks = vi.hoisted(() => ({ auth: vi.fn() }))
vi.mock('../firebase/config', () => ({ getFirebaseAuth: mocks.auth }))
vi.mock('../api/client', () => ({ isMockEnabled: false }))

const accountId = '11111111-1111-4111-8111-100000000001'
const patientId = '22222222-2222-4222-8222-200000000002'
const tenantId = '33333333-3333-4333-8333-300000000003'

const context: BackendContext = {
  accountId,
  firebaseUid: 'uid-profile-page',
  roles: ['PATIENT'],
  patientId,
  personalTenantId: tenantId,
  displayName: 'Nguyễn Văn A',
  profileVersion: 1,
}

const fetchMock = vi.fn<typeof fetch>()

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })

function renderPage(ctx: BackendContext = context) {
  return render(
    <MemoryRouter>
      <BackendSessionContext.Provider
        value={{ state: { status: 'ready', context: ctx }, retry: vi.fn(), logout: vi.fn() }}
      >
        <ProfilePage />
      </BackendSessionContext.Provider>
    </MemoryRouter>,
  )
}

beforeEach(() => {
  vi.resetAllMocks()
  mocks.auth.mockReturnValue({
    currentUser: { uid: context.firebaseUid, getIdToken: async () => 'profile-jwt' },
  })
  vi.stubGlobal('fetch', fetchMock)
})

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

describe('ProfilePage (TC-W6-M6-02)', () => {
  it('shows unknown self-reported disease history distinctly from no disease', async () => {
    fetchMock.mockResolvedValue(json({ accountId, displayName: 'Patient', phone: null, patientId, personalTenantId: tenantId,
      profileVersion: 2, medicalDetails: { dateOfBirth: null, gender: null,
        medicalHistory: { hasDiabetes: null, hasHypertension: false, notes: null, otherConditions: null } } }))
    renderPage()
    expect(await screen.findByLabelText('Đái tháo đường (tự khai)')).toHaveProperty('value', 'unknown')
    expect(screen.getByLabelText('Tăng huyết áp (tự khai)')).toHaveProperty('value', 'no')
  })
  it('edits self-reported medical information with version control and no authority fields', async () => {
    const medicalDetails = { dateOfBirth: '1990-01-02', gender: 'UNKNOWN', medicalHistory: null }
    const profile = { accountId, displayName: 'Patient', phone: null, patientId, personalTenantId: tenantId,
      profileVersion: 2, email: 'a@example.test', medicalDetails }
    fetchMock.mockResolvedValueOnce(json(profile)).mockResolvedValueOnce(json({ ...profile, profileVersion: 3,
      medicalDetails: { ...medicalDetails, gender: 'FEMALE' } }))
    renderPage()
    const dob = await screen.findByLabelText('Ngày sinh (tự khai)')
    expect(dob).toHaveProperty('value', '1990-01-02')
    fireEvent.change(screen.getByLabelText('Giới tính (tự khai)'), { target: { value: 'FEMALE' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    await screen.findByText('Đã cập nhật hồ sơ (phiên bản v3).')
    const patch = fetchMock.mock.calls.find(([, init]) => init?.method === 'PATCH')
    expect(JSON.parse(String(patch?.[1]?.body))).toEqual({ displayName: 'Patient', phone: null,
      medicalDetails: { ...medicalDetails, gender: 'FEMALE' } })
  })
  it('displays accountId separately from patientId and updates only displayName/phone with If-Match', async () => {
    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn A',
        phone: '0901234567',
        patientId,
        personalTenantId: tenantId,
        profileVersion: 2,
        email: 'a@example.test',
      }),
    )

    renderPage()
    await screen.findByText(accountId)
    expect(screen.getByText(patientId)).toBeTruthy()
    expect(screen.getByText('v2')).toBeTruthy()

    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn B',
        phone: '+84 912345678',
        patientId,
        personalTenantId: tenantId,
        profileVersion: 3,
        email: 'a@example.test',
      }),
    )

    fireEvent.change(screen.getByLabelText('Tên hiển thị *'), {
      target: { value: 'Nguyễn Văn B' },
    })
    fireEvent.change(screen.getByLabelText('Số điện thoại'), {
      target: { value: '+84 912345678' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))

    await screen.findByText('Đã cập nhật hồ sơ (phiên bản v3).')
    const patchCall = fetchMock.mock.calls.find(([, init]) => init?.method === 'PATCH')
    expect(patchCall).toBeDefined()
    expect(patchCall?.[1]?.headers).toEqual(
      expect.objectContaining({
        'If-Match': '"2"',
      }),
    )
    const sent = JSON.parse(String(patchCall?.[1]?.body)) as Record<string, unknown>
    expect(sent).toEqual({ displayName: 'Nguyễn Văn B', phone: '+84 912345678' })
    expect(sent.roles).toBeUndefined()
    expect(sent.personalTenantId).toBeUndefined()
  })

  it('validates invalid phone and handles 409 conflict with reload recovery', async () => {
    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn A',
        phone: null,
        patientId: null,
        personalTenantId: tenantId,
        profileVersion: 1,
        email: 'a@example.test',
      }),
    )

    renderPage()
    await screen.findByText('Chưa cấp')

    fireEvent.change(screen.getByLabelText('Số điện thoại'), {
      target: { value: 'invalid-phone!' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    await screen.findByText(/Số điện thoại không hợp lệ/i)

    fireEvent.change(screen.getByLabelText('Số điện thoại'), {
      target: { value: '0901234567' },
    })
    fetchMock.mockResolvedValueOnce(
      json(
        {
          error: {
            code: 'ERR_PROFILE_VERSION_CONFLICT',
            message: 'Conflict',
            correlationId: 'c1',
            retryable: false,
          },
        },
        409,
      ),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    await screen.findByText(/409/i)

    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn Mới',
        phone: '0901234567',
        patientId,
        personalTenantId: tenantId,
        profileVersion: 5,
        email: 'a@example.test',
      }),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Tải lại hồ sơ mới nhất' }))
    await waitFor(() => expect(screen.getByText('v5')).toBeTruthy())
  })

  it('TC-W7-M6-03: submits self privacy export/erase request and renders retentionReasons', async () => {
    const requestId = '55555555-5555-4555-8555-555555555555'
    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn A',
        phone: null,
        patientId,
        personalTenantId: tenantId,
        profileVersion: 1,
        email: 'a@example.test',
      }),
    )

    renderPage()

    await screen.findByText(/không phải chứng nhận tuân thủ pháp lý HIPAA\/GDPR/i)

    fireEvent.change(screen.getByLabelText('Loại yêu cầu'), {
      target: { value: 'ERASE' },
    })
    fireEvent.change(screen.getByLabelText('Lý do yêu cầu *'), {
      target: { value: 'Xóa dữ liệu cá nhân' },
    })
    expect((screen.getByRole('button', { name: 'Gửi yêu cầu quyền riêng tư' }) as HTMLButtonElement).disabled).toBe(true)
    fireEvent.click(screen.getByRole('checkbox', { name: /Tôi xác nhận yêu cầu xóa dữ liệu/ }))
    fetchMock.mockResolvedValueOnce(
      json(
        {
          requestId,
          status: 'PENDING',
          retentionReasons: [],
          statusUrl: `/api/v1/privacy/requests/${requestId}`,
        },
        202,
      ),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Gửi yêu cầu quyền riêng tư' }))
    await screen.findByText('PENDING')

    fetchMock.mockResolvedValueOnce(
      json({
        requestId,
        status: 'PARTIAL',
        retentionReasons: ['BILLING_LEDGER_RETENTION', 'AUDIT_LOG_RETENTION'],
        statusUrl: `/api/v1/privacy/requests/${requestId}`,
      }),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Kiểm tra trạng thái' }))
    await screen.findByText('PARTIAL')
    expect(screen.getByText(/BILLING_LEDGER_RETENTION, AUDIT_LOG_RETENTION/)).toBeTruthy()
  })

  it('cho phép tải xuống gói dữ liệu khi ACCESS_EXPORT hoàn tất', async () => {
    const requestId = '66666666-6666-4666-8666-666666666666'
    fetchMock.mockResolvedValueOnce(
      json({
        accountId,
        displayName: 'Nguyễn Văn A',
        phone: null,
        patientId,
        personalTenantId: tenantId,
        profileVersion: 1,
        email: 'a@example.test',
      }),
    )

    renderPage()
    await screen.findByText(/không phải chứng nhận tuân thủ pháp lý HIPAA\/GDPR/i)

    fireEvent.change(screen.getByLabelText('Lý do yêu cầu *'), {
      target: { value: 'Xuất dữ liệu cá nhân' },
    })
    fetchMock.mockResolvedValueOnce(
      json(
        {
          requestId,
          status: 'COMPLETED',
          retentionReasons: [],
          statusUrl: `/api/v1/privacy/requests/${requestId}`,
        },
        202,
      ),
    )
    fireEvent.click(screen.getByRole('button', { name: 'Gửi yêu cầu quyền riêng tư' }))
    await screen.findByText('COMPLETED')

    const originalCreateObjectUrl = URL.createObjectURL
    const originalRevokeObjectUrl = URL.revokeObjectURL
    const createObjectUrl = vi.fn(() => 'blob:mock-export')
    const revokeObjectUrl = vi.fn()
    Object.defineProperty(URL, 'createObjectURL', { value: createObjectUrl, configurable: true })
    Object.defineProperty(URL, 'revokeObjectURL', { value: revokeObjectUrl, configurable: true })
    const clickSpy = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})

    try {
      fetchMock.mockResolvedValueOnce(
        new Response('{"profile":{"accountId":"11111111-1111-4111-8111-111111111111"}}', {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        }),
      )
      fireEvent.click(screen.getByRole('button', { name: 'Tải gói dữ liệu (.json)' }))

      await waitFor(() => {
        expect(createObjectUrl).toHaveBeenCalledTimes(1)
        expect(clickSpy).toHaveBeenCalledTimes(1)
        expect(revokeObjectUrl).toHaveBeenCalledWith('blob:mock-export')
      })
    } finally {
      clickSpy.mockRestore()
      Object.defineProperty(URL, 'createObjectURL', { value: originalCreateObjectUrl, configurable: true })
      Object.defineProperty(URL, 'revokeObjectURL', { value: originalRevokeObjectUrl, configurable: true })
    }
  })
})
