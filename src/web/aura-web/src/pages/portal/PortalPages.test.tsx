import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { AnalysisResultError } from '../../api/analysisResult'
import type { BackendContext } from '../../api/backendContext'
import { BackendSessionContext } from '../../auth/backendSession'
import AdminPortalPage from './AdminPortalPage'
import OwnerViewsPage from './OwnerViewsPage'

const request = vi.hoisted(() => vi.fn())
vi.mock('../../api/analysisResult', async importOriginal => ({
  ...await importOriginal<typeof import('../../api/analysisResult')>(), authorizedApiResponse: request,
}))
const id = (n: number) => `10000000-0000-4000-8000-${String(n).padStart(12, '0')}`
const accountId = id(1), clinicId = id(2)
const context: BackendContext = { roles: ['SYSTEM_ADMIN'], accountId, firebaseUid: 'fixture', displayName: 'Fixture',
  profileVersion: 1, patientId: id(3), personalTenantId: id(4) }
const time = '2026-11-16T10:00:00Z'
const range = { from: time, to: '2026-11-18T10:00:00Z' }
const json = (data: unknown) => new Response(JSON.stringify(data), { status: 200 })
const price = { packageId: 42, priceVersionId: id(5), displayName: 'Gói kiểm thử', amountMinor: 25000,
  currency: 'VND', credits: 4, status: 'ACTIVE', version: 7 }

function open(path: string, roles = context.roles) {
  render(<BackendSessionContext.Provider value={{ state: { status: 'ready', context: { ...context, roles } },
    retry: vi.fn(), logout: vi.fn() }}>
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="/admin/:section" element={<AdminPortalPage />} />
        <Route path="/billing/history" element={<OwnerViewsPage />} />
        <Route path="/clinics/analytics" element={<OwnerViewsPage mode="clinic" />} />
        <Route path="/doctor/activity" element={<OwnerViewsPage mode="doctor" />} />
        <Route path="/403" element={<p>403 fixture</p>} />
      </Routes>
    </MemoryRouter>
  </BackendSessionContext.Provider>)
}

beforeEach(() => { request.mockReset() })
afterEach(cleanup)

describe('SCRUM-393 protected portal', () => {
  it('blocks non-admin accounts before reading an admin endpoint', async () => {
    open('/admin/catalog', ['PATIENT'])
    expect(await screen.findByText('403 fixture')).toBeTruthy()
    expect(request).not.toHaveBeenCalled()
  })

  it('reloads the active price version and restores the draft for confirmation after 409', async () => {
    const current = { ...price, version: 8, priceVersionId: id(15), amountMinor: 28000 }
    let conflicted = false
    request.mockImplementation(async (_path, _context, _signal, method) => {
      if (method === 'POST') {
        conflicted = true
        throw new AnalysisResultError(409, 'ERR_CONCURRENT_UPDATE')
      }
      return json({ nextCursor: null, items: [conflicted ? current : price] })
    })
    open('/admin/catalog')
    fireEvent.click(await screen.findByText('Quản lý giá'))
    const editor = screen.getByRole('group', { name: 'Tạo phiên bản giá' })
    fireEvent.change(within(editor).getByLabelText('Giá theo đơn vị nhỏ nhất'), { target: { value: '30000' } })
    fireEvent.change(within(editor).getByLabelText('Lý do'), { target: { value: 'Cập nhật giá thử nghiệm' } })
    fireEvent.click(within(editor).getByRole('button', { name: 'Lưu thay đổi' }))
    expect((await screen.findByRole('alert')).textContent).toMatch(/Phiên bản đã thay đổi/)
    const call = request.mock.calls.find(([path]) => path.includes('/price-versions'))!
    expect(call[0]).toBe('/api/v1/admin/billing/packages/42/price-versions')
    expect(JSON.parse(call[4])).toEqual({ expectedVersion: 7, displayName: price.displayName, amountMinor: 30000,
      currency: 'VND', credits: 4, reason: 'Cập nhật giá thử nghiệm' })
    expect(call[6]['Idempotency-Key']).toMatch(/^[0-9a-f-]{36}$/i)
    expect(screen.queryByRole('button', { name: 'Thử gửi lại' })).toBeNull()
    expect(screen.queryByText('Gói kiểm thử')).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Tải lại' }))
    await screen.findByText(current.priceVersionId)
    const restored = screen.getByRole('group', { name: 'Tạo phiên bản giá' })
    expect((within(restored).getByLabelText('Giá theo đơn vị nhỏ nhất') as HTMLInputElement).value).toBe('30000')
    expect((within(restored).getByLabelText('Lý do') as HTMLInputElement).value).toBe('Cập nhật giá thử nghiệm')
    expect(request.mock.calls.filter(([, , , method]) => method === 'POST')).toHaveLength(1)
    fireEvent.click(within(restored).getByRole('button', { name: 'Lưu thay đổi' }))
    await screen.findByRole('alert')
    const next = request.mock.calls.filter(([, , , method]) => method === 'POST')[1]
    expect(JSON.parse(next[4])).toEqual({ ...JSON.parse(call[4]), expectedVersion: current.version })
    expect(next[6]['Idempotency-Key']).not.toBe(call[6]['Idempotency-Key'])
  })

  it('retries the exact persisted price intent after a lost acknowledgement', async () => {
    const posted: { body: string; key: string }[] = []
    let current = price
    request.mockImplementation(async (_path, _context, _signal, method, body, _timeout, headers) => {
      if (method !== 'POST') return json({ items: [current], nextCursor: null })
      posted.push({ body, key: headers['Idempotency-Key'] })
      if (posted.length === 1) {
        current = { ...price, priceVersionId: id(15), amountMinor: 30000, version: 8 }
        throw new AnalysisResultError(0, 'ERR_TIMEOUT', true)
      }
      if (posted[1].key !== posted[0].key || posted[1].body !== posted[0].body)
        throw new AnalysisResultError(409, 'ERR_VERSION_CONFLICT')
      return json({ ...current, price: 30000 })
    })
    open('/admin/catalog')
    fireEvent.click(await screen.findByText('Quản lý giá'))
    const editor = screen.getByRole('group', { name: 'Tạo phiên bản giá' })
    fireEvent.change(within(editor).getByLabelText('Giá theo đơn vị nhỏ nhất'), { target: { value: '30000' } })
    fireEvent.change(within(editor).getByLabelText('Lý do'), { target: { value: 'Cập nhật sau kiểm thử' } })
    fireEvent.click(within(editor).getByRole('button', { name: 'Lưu thay đổi' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Thử gửi lại' }))
    await screen.findByText(id(15))
    expect(posted).toHaveLength(2)
    expect(posted[0].key).toMatch(/^[0-9a-f-]{36}$/i)
    expect(posted[1]).toEqual(posted[0])
  })

  it('replays the same retirement command after the backend commits but the response is lost', async () => {
    const writes: { body: string; key: string }[] = []
    let current = price
    request.mockImplementation(async (_path, _context, _signal, method, body, _timeout, headers) => {
      if (method !== 'PATCH') return json({ items: [current], nextCursor: null })
      writes.push({ body, key: headers['Idempotency-Key'] })
      if (writes.length === 1) {
        current = { ...price, status: 'RETIRED' }
        throw new AnalysisResultError(503, 'ERR_DEPENDENCY_UNAVAILABLE')
      }
      if (writes[0].key !== writes[1].key || writes[0].body !== writes[1].body)
        throw new AnalysisResultError(409, 'ERR_VERSION_CONFLICT')
      const { packageId, priceVersionId, version, status } = current
      return json({ packageId, priceVersionId, version, status })
    })
    open('/admin/catalog')
    fireEvent.click(await screen.findByText('Quản lý giá'))
    const editor = screen.getByRole('group', { name: 'Ngừng bán gói' })
    fireEvent.change(within(editor).getByLabelText('Lý do'), { target: { value: 'Ngừng bán thử nghiệm' } })
    fireEvent.click(within(editor).getByRole('button', { name: 'Lưu thay đổi' }))
    fireEvent.click(await screen.findByRole('button', { name: 'Thử gửi lại' }))
    await screen.findByText('RETIRED')
    expect(writes).toHaveLength(2)
    expect(writes[0].key).toMatch(/^[0-9a-f-]{36}$/i)
    expect(writes[1]).toEqual(writes[0])
    expect(screen.getByText(price.priceVersionId)).toBeTruthy()
    expect(screen.queryByText('Quản lý giá')).toBeNull()
  })

  it('activates an AI manifest with its current version and reloads after a valid response', async () => {
    const manifest = id(6), sha = 'a'.repeat(64)
    const active = { artifactManifestId: manifest, thresholdConfigSha256: sha, version: 2, activatedAt: time }
    let version = 2
    request.mockImplementation(async (_path, _context, _signal, method) => {
      if (method === 'PUT') version++
      return json({ ...active, version })
    })
    open('/admin/ai')
    fireEvent.change(await screen.findByLabelText('Lý do'), { target: { value: 'Activate verified artifact' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    await screen.findByText(/Phiên bản 3/)
    const call = request.mock.calls.find(([, , , method]) => method === 'PUT')!
    expect(JSON.parse(call[4])).toEqual({ expectedVersion: 2, artifactManifestId: manifest,
      thresholdConfigSha256: sha, reason: 'Activate verified artifact' })
  })

  it('shows missing values separately from zero and keeps review risk separate from processing totals', async () => {
    request.mockImplementation(async (path: string) => path.includes('/analytics/') ? json({
      ...range, asOf: time, unit: 'UNIQUE_ANALYSIS', total: 3,
      processing: { active: 1, completed: 1, failed: 1, lowQuality: 0, rejected: 0, duplicate: 2 },
      riskSource: 'LATEST_CLINICIAN_REVIEW', reviewRisk: { low: 0, moderate: 0, high: 1, unavailable: 0, unreviewed: 2 },
      measurementAvailable: 0, measurementUnavailable: null,
    }) : json({ ...range, groups: [] }))
    open('/admin/dashboard')
    const panel = await screen.findByRole('region', { name: 'Tổng quan phân tích' })
    expect((await within(panel).findByText('Tổng ca phân tích duy nhất')).nextElementSibling?.textContent).toBe('3')
    expect(within(panel).getByText('Có số đo').nextElementSibling?.textContent).toBe('0')
    expect(within(panel).getByText('Ảnh trùng (ngoài tổng ca duy nhất)').nextElementSibling?.textContent).toBe('2')
    expect(within(panel).getByText('Thiếu số đo').nextElementSibling?.textContent).toBe('Chưa có dữ liệu')
    expect(await screen.findByText('Chưa có dữ liệu trong phạm vi đã chọn.')).toBeTruthy()
  })

  it('clears prior owner data before loading a clinic and renders denial without the old order', async () => {
    const orderId = id(7), lateOrderId = id(10)
    const order = { id: orderId, packageName: 'Gói TEST', status: 'COMPLETED', priceVersionId: id(8),
      amount: 200, currency: 'VND', credits: 2, createdAt: time, updatedAt: time }
    let lateSignal: AbortSignal | undefined
    let resolveLate!: (response: Response) => void
    const late = new Promise<Response>(resolve => { resolveLate = resolve })
    request.mockImplementation(async (path: string, _context, signal: AbortSignal) => {
      if (path === '/api/v1/clinics') return json({ items: [{ clinicId, clinicName: 'Phòng khám thử',
        role: 'CLINIC_ADMIN', status: 'ACTIVE' }] })
      if (path.includes('ownerType=CLINIC')) throw new AnalysisResultError(403, 'ERR_FORBIDDEN')
      if (path.includes('/orders?') && path.includes('cursor=older')) {
        lateSignal = signal
        return late
      }
      if (path.includes('/orders?')) return json({ nextCursor: 'older', items: [order], environment: 'TEST' })
      return json({ items: [], nextCursor: null, environment: 'TEST' })
    })
    open('/billing/history', ['PATIENT'])
    expect(await screen.findByRole('link', { name: orderId })).toBeTruthy()
    await screen.findByRole('option', { name: 'Phòng khám thử' })
    fireEvent.click(within(screen.getByRole('region', { name: 'Lịch sử đơn hàng' })).getByRole('button', { name: 'Trang tiếp theo' }))
    await waitFor(() => expect(lateSignal).toBeDefined())
    fireEvent.change(screen.getByLabelText('Chủ ví'), { target: { value: clinicId } })
    expect(screen.queryByText(orderId)).toBeNull()
    expect(lateSignal?.aborted).toBe(true)
    resolveLate(json({ items: [{ ...order, id: lateOrderId }], nextCursor: null, environment: 'TEST' }))
    const clinicOrders = screen.getByRole('region', { name: 'Lịch sử đơn hàng' })
    expect((await within(clinicOrders).findByRole('alert')).textContent).toMatch(/không có quyền/)
    expect(screen.queryByText(lateOrderId)).toBeNull()
    await waitFor(() => expect(request.mock.calls.some(([path]) => path.includes('ownerId=' + clinicId))).toBe(true))
  })

  it('uses the doctor clinic context from current membership for analytics', async () => {
    request.mockImplementation(async (path: string) => {
      if (path === '/api/v1/clinics') return json({ items: [{ clinicId, clinicName: 'Phòng khám bác sĩ',
        role: 'DOCTOR', status: 'ACTIVE' }] })
      return json({ ...range, asOf: time, unit: 'UNIQUE_ANALYSIS', total: 1,
        processing: { active: 0, completed: 1, failed: 0, lowQuality: 0, rejected: 0, duplicate: 0 },
        riskSource: 'LATEST_CLINICIAN_REVIEW', reviewRisk: { low: 0, moderate: 0, high: 0, unavailable: 0, unreviewed: 1 },
        measurementAvailable: 0, measurementUnavailable: 0, measurementUnknown: 1 })
    })
    open('/doctor/activity', ['DOCTOR'])
    await screen.findByRole('option', { name: 'Phòng khám bác sĩ' })
    expect(request).toHaveBeenCalledTimes(1)
    fireEvent.change(screen.getByLabelText('Phòng khám được cấp quyền'), { target: { value: clinicId } })
    const unknown = await screen.findByText('Chưa rõ trạng thái đo')
    expect(unknown.nextElementSibling?.textContent).toBe('1')
    expect(request.mock.calls[1][0]).toMatch(new RegExp('^/api/v1/doctors/me/summary\\?.*clinicContextId=' + clinicId))
  })

  it('uses assignment analytics for doctor memberships and clinic analytics for clinic admins', async () => {
    const adminClinic = id(9)
    request.mockImplementation(async (path: string) => {
      if (path === '/api/v1/clinics') return json({ items: [
        { clinicId, clinicName: 'Clinic phân công', role: 'DOCTOR', status: 'ACTIVE' },
        { clinicId: adminClinic, clinicName: 'Clinic quản trị', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
        { clinicId: id(10), clinicName: 'Clinic nhân viên', role: 'STAFF', status: 'ACTIVE' },
      ] })
      return json({ ...range, asOf: time, unit: 'UNIQUE_ANALYSIS', total: 1,
        processing: { active: 0, completed: 1, failed: 0, lowQuality: 0, rejected: 0, duplicate: 0 },
        riskSource: 'LATEST_CLINICIAN_REVIEW', reviewRisk: { low: 0, moderate: 0, high: 0, unavailable: 0, unreviewed: 1 },
        measurementAvailable: 0, measurementUnavailable: 0, measurementUnknown: 1 })
    })
    open('/clinics/analytics', ['DOCTOR', 'PATIENT'])
    await screen.findByRole('option', { name: 'Clinic phân công' })
    expect(screen.queryByRole('option', { name: 'Clinic nhân viên' })).toBeNull()
    fireEvent.change(screen.getByLabelText('Phòng khám được cấp quyền'), { target: { value: clinicId } })
    const assigned = await screen.findByRole('region', { name: 'Thống kê ca được phân công' })
    await within(assigned).findByText('Tổng ca phân tích duy nhất')
    expect(request.mock.calls[1][0]).toMatch(new RegExp('^/api/v1/doctors/me/summary\\?.*clinicContextId=' + clinicId))
    expect(request.mock.calls.some(([path]) => path.startsWith('/api/v1/analytics/clinics/' + clinicId))).toBe(false)
    fireEvent.change(screen.getByLabelText('Phòng khám được cấp quyền'), { target: { value: adminClinic } })
    const clinic = await screen.findByRole('region', { name: 'Tổng quan phòng khám' })
    await within(clinic).findByText('Tổng ca phân tích duy nhất')
    expect(request.mock.calls[2][0]).toMatch(new RegExp('^/api/v1/analytics/clinics/' + adminClinic + '/summary\\?'))
  })

  it('offers only clinic-admin memberships as clinic wallets', async () => {
    request.mockImplementation(async (path: string) => path === '/api/v1/clinics' ? json({ items: [
      { clinicId, clinicName: 'Clinic phân công', role: 'DOCTOR', status: 'ACTIVE' },
      { clinicId: id(9), clinicName: 'Clinic quản trị', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
      { clinicId: id(10), clinicName: 'Clinic nhân viên', role: 'STAFF', status: 'ACTIVE' },
    ] }) : json({ items: [], nextCursor: null, environment: 'TEST' }))
    open('/billing/history', ['DOCTOR', 'PATIENT'])
    await screen.findByRole('option', { name: 'Clinic quản trị' })
    expect(screen.queryByRole('option', { name: 'Clinic phân công' })).toBeNull()
    expect(screen.queryByRole('option', { name: 'Clinic nhân viên' })).toBeNull()
    expect(request.mock.calls.some(([path]) => path.includes('ownerType=CLINIC'))).toBe(false)
  })
})

it('uses the merged clinic contract, sends expectedVersion and removes stale data on 409', async () => {
  request.mockImplementation(async (_path, _context, _signal, method) => {
    if (method === 'PATCH') throw new AnalysisResultError(409, 'ERR_CONFLICT')
    return json({ items: [{ clinicId, tenantId: id(4), name: 'Clinic lifecycle fixture',
      status: 'PENDING', version: 4 }], nextCursor: null })
  })
  open('/admin/clinics')
  await screen.findByText('Clinic lifecycle fixture')
  fireEvent.click(screen.getByText('Đổi trạng thái'))
  fireEvent.change(screen.getByLabelText('Trạng thái'), { target: { value: 'ACTIVE' } })
  fireEvent.change(screen.getByLabelText('Lý do'), { target: { value: 'Synthetic clinic test' } })
  fireEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
  expect((await screen.findByRole('alert')).textContent).toMatch(/Phiên bản đã thay đổi/)
  expect(screen.queryByText('Clinic lifecycle fixture')).toBeNull()
  const call = request.mock.calls.find(([, , , method]) => method === 'PATCH')!
  expect(call[0]).toBe('/api/v1/admin/clinics/' + clinicId + '/status')
  expect(JSON.parse(call[4])).toEqual({ status: 'ACTIVE', expectedVersion: 4, reason: 'Synthetic clinic test' })
})

it('renders the canonical Profile audit DTO with only hashed resource identifiers', async () => {
  request.mockResolvedValue(json({ items: [{ eventId: id(9), sourceService: 'profile-api',
    action: 'CLINIC_STATUS_CHANGED', resourceType: 'CLINIC', resourceIdHash: 'a'.repeat(64),
    correlationId: 'synthetic-correlation', occurredAt: time, outcome: 'ALLOW' }], nextCursor: null }))
  open('/admin/audit')
  expect(await screen.findByText('CLINIC_STATUS_CHANGED')).toBeTruthy()
  expect(screen.getByText('a'.repeat(64))).toBeTruthy()
  expect(screen.getByText('ALLOW')).toBeTruthy()
  expect(screen.queryByText(clinicId)).toBeNull()
})

it('uses canonical account roles and clears current account data after revoked access', async () => {
  request.mockImplementation(async (_path, _context, _signal, method) => {
    if (method === 'PATCH') throw new AnalysisResultError(403, 'ERR_FORBIDDEN')
    return json({ items: [{ accountId, firebaseUid: 'synthetic-admin', displayName: 'Account fixture',
      roles: ['PATIENT', 'DOCTOR'], status: 'ACTIVE', version: 3 }], nextCursor: null })
  })
  open('/admin/accounts')
  expect(await screen.findByText('PATIENT, DOCTOR')).toBeTruthy()
  fireEvent.click(screen.getByText('Chỉnh sửa'))
  const editor = screen.getByRole('group', { name: 'Trạng thái tài khoản' })
  fireEvent.change(within(editor).getByLabelText('Lý do'), { target: { value: 'Synthetic status test' } })
  fireEvent.click(within(editor).getByRole('button', { name: 'Lưu thay đổi' }))
  expect((await screen.findByRole('alert')).textContent).toMatch(/không có quyền/)
  expect(screen.queryByText('Account fixture')).toBeNull()
})
