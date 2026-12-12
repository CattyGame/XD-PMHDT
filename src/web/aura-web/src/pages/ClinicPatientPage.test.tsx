/// <reference types="node" />
import { describe, it, expect, vi, beforeAll, afterAll, beforeEach, afterEach } from 'vitest'
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import ClinicPatientPage from './ClinicPatientPage'
import { BackendSessionContext } from '../auth/backendSession'
import type { BackendContext } from '../api/backendContext'

const m = vi.hoisted(() => ({ auth: vi.fn() }))
vi.mock('../firebase/config', () => ({ getFirebaseAuth: m.auth }))
vi.mock('../api/client', () => ({ isMockEnabled: false }))

const clinicAlphaId = '11111111-1111-4111-8111-200000000001'
const clinicBetaId = '11111111-1111-4111-8111-200000000002'

const doctorAccountId = '11111111-1111-4111-8111-400000000001'
const patientAlphaId = '11111111-1111-4111-8111-300000000001'
const patientBetaId = '11111111-1111-4111-8111-300000000002'

const doctorContext: BackendContext = {
  accountId: doctorAccountId,
  patientId: '11111111-1111-4111-8111-300000000099',
  personalTenantId: '11111111-1111-4111-8111-100000000001',
  firebaseUid: 'doctor-firebase-uid',
  roles: ['DOCTOR'],
  displayName: 'BS. Trần Văn B',
  profileVersion: 1,
}

const json = (data: unknown, status = 200) =>
  new Response(JSON.stringify(data), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })

const dialogPrototype = HTMLDialogElement.prototype
const needsDialogStub = typeof dialogPrototype.showModal !== 'function'
const scrollIntoViewDescriptor = Object.getOwnPropertyDescriptor(HTMLElement.prototype, 'scrollIntoView')
const scrollIntoView = vi.fn()
beforeAll(() => {
  Object.defineProperty(HTMLElement.prototype, 'scrollIntoView', { configurable: true, value: scrollIntoView })
  if (!needsDialogStub) return
  Object.defineProperties(dialogPrototype, {
    showModal: { configurable: true, value(this: HTMLDialogElement) { this.open = true } },
    close: { configurable: true, value(this: HTMLDialogElement) { this.open = false } },
  })
})
afterAll(() => {
  if (scrollIntoViewDescriptor) Object.defineProperty(HTMLElement.prototype, 'scrollIntoView', scrollIntoViewDescriptor)
  else Reflect.deleteProperty(HTMLElement.prototype, 'scrollIntoView')
  if (!needsDialogStub) return
  Reflect.deleteProperty(dialogPrototype, 'showModal')
  Reflect.deleteProperty(dialogPrototype, 'close')
})

describe('ClinicPatientPage Component (W5-M6-01 / AC2)', () => {
  const fetchMock = vi.fn<typeof fetch>()

  beforeEach(() => {
    vi.resetAllMocks()
    m.auth.mockReturnValue({
      currentUser: {
        uid: doctorContext.firebaseUid,
        getIdToken: async () => 'doctor-jwt-token',
      },
    })
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    cleanup()
    vi.unstubAllGlobals()
    vi.restoreAllMocks()
  })

  const page = (context: BackendContext) => (
      <MemoryRouter>
        <BackendSessionContext.Provider
          value={{
            state: { status: 'ready', context },
            retry: vi.fn(),
            logout: vi.fn(),
          }}
        >
          <ClinicPatientPage />
        </BackendSessionContext.Provider>
      </MemoryRouter>
  )
  const renderPage = (context: BackendContext = doctorContext) => render(page(context))

  it('brings the loaded patient detail into view and focuses it on each selection', async () => {
    const patients = [
      { patientId: patientAlphaId, clinicId: clinicAlphaId, fullName: 'Bệnh nhân Alpha', status: 'ACTIVE' },
      { patientId: patientBetaId, clinicId: clinicAlphaId, fullName: 'Bệnh nhân Beta', status: 'ACTIVE' },
    ]
    let resolveDetail: ((response: Response) => void) | undefined
    fetchMock.mockImplementation(async (url) => {
      const path = new URL(String(url), 'http://localhost').pathname
      if (path === '/api/v1/clinics') return json({ items: [
        { clinicId: clinicAlphaId, clinicName: 'Alpha', role: 'DOCTOR', status: 'ACTIVE' },
      ] })
      if (path.endsWith('/patients')) return json({ clinicId: clinicAlphaId, totalCount: 2, items: patients })
      return new Promise<Response>(resolve => { resolveDetail = resolve })
    })
    renderPage()
    const buttons = await screen.findAllByRole('button', { name: 'Chi tiết' })
    for (const [index, patient] of patients.entries()) {
      resolveDetail = undefined
      scrollIntoView.mockClear()
      fireEvent.click(buttons[index])
      expect(screen.queryByRole('region', { name: /Hồ Sơ Bệnh Án/ })).toBeNull()
      expect(scrollIntoView).not.toHaveBeenCalled()
      await waitFor(() => expect(resolveDetail).toBeDefined())
      await act(async () => resolveDetail!(json(patient)))
      const heading = await screen.findByRole('heading', { name: `Hồ Sơ Bệnh Án: ${patient.fullName}` })
      expect(document.activeElement).toBe(heading)
      expect(scrollIntoView).toHaveBeenCalledExactlyOnceWith({ block: 'start' })
      expect(scrollIntoView.mock.instances[0]).toBe(heading)
      expect(screen.getByRole('link', { name: '+ Chụp / Gửi ảnh phân tích' }).getAttribute('href'))
        .toBe(`/clinic-upload?clinicContextId=${clinicAlphaId}&patientId=${patient.patientId}`)
    }
  })

  it.each(['CLINIC_ADMIN', 'DOCTOR', 'STAFF'])('limits assignment administration to clinic admins (%s)', async (role) => {
    const patient = { patientId: patientAlphaId, clinicId: clinicAlphaId, tenantId: clinicAlphaId,
      patientType: 'CLINIC_MANAGED', fullName: 'Bệnh nhân kiểm thử phân công', status: 'ACTIVE' }
    fetchMock.mockImplementation(async (url) => {
      const path = new URL(String(url), 'http://localhost').pathname
      if (path === '/api/v1/clinics') return json({ items: [{ clinicId: clinicAlphaId, clinicName: 'Alpha', role, status: 'ACTIVE' }] })
      if (path.endsWith('/patients')) return json({ clinicId: clinicAlphaId, totalCount: 1, items: [patient] })
      if (path.endsWith('/memberships') || path.endsWith('/assignments')) return json({ clinicId: clinicAlphaId, items: [] })
      return json(patient)
    })
    renderPage()
    fireEvent.click(await screen.findByRole('button', { name: 'Chi tiết' }))
    await screen.findByRole('heading', { name: 'Hồ Sơ Bệnh Án: Bệnh nhân kiểm thử phân công' })
    if (role === 'CLINIC_ADMIN') await screen.findByRole('region', { name: 'Phân công bác sĩ' })
    else expect(screen.queryByRole('region', { name: 'Phân công bác sĩ' })).toBeNull()
  })

  it('pages beyond 100 patients and resets the offset when search or clinic changes', async () => {
    const queries: URL[] = []
    fetchMock.mockImplementation(async (url) => {
      const request = new URL(String(url), 'http://localhost')
      if (request.pathname === '/api/v1/clinics') return json({ items: [
        { clinicId: clinicAlphaId, clinicName: 'Alpha', role: 'DOCTOR', status: 'ACTIVE' },
        { clinicId: clinicBetaId, clinicName: 'Beta', role: 'DOCTOR', status: 'ACTIVE' },
      ] })
      if (request.pathname.endsWith('/patients')) {
        queries.push(request)
        const offset = Number(request.searchParams.get('offset'))
        const searched = request.searchParams.has('search')
        const firstPage = Array.from({ length: searched ? 1 : 100 }, (_, index) => ({
          patientId: `11111111-1111-4111-8111-${300000000001 + index}`,
          fullName: index === 0 ? 'Bệnh nhân đầu trang' : `Bệnh nhân ${index + 1}`,
        }))
        return json({ clinicId: request.pathname.split('/')[4], totalCount: searched ? 1 : 101,
          items: offset ? [{ patientId: '11111111-1111-4111-8111-300000000101', fullName: 'Bệnh nhân thứ 101' }] : firstPage })
      }
      return json({})
    })
    renderPage()
    await screen.findByText('Bệnh nhân đầu trang')
    fireEvent.click(screen.getByRole('button', { name: 'Trang tiếp' }))
    await screen.findByText('Bệnh nhân thứ 101')
    expect(queries.at(-1)?.searchParams.get('offset')).toBe('100')
    expect((screen.getByRole('button', { name: 'Trang tiếp' }) as HTMLButtonElement).disabled).toBe(true)
    fireEvent.change(screen.getByRole('searchbox', { name: 'Tìm kiếm bệnh nhân' }), { target: { value: 'Tên' } })
    await waitFor(() => expect(queries.at(-1)?.searchParams.get('search')).toBe('Tên'))
    expect(queries.at(-1)?.searchParams.get('offset')).toBe('0')
    fireEvent.change(screen.getByRole('combobox', { name: /Phòng khám/ }), { target: { value: clinicBetaId } })
    await waitFor(() => expect(queries.at(-1)?.pathname).toContain(clinicBetaId))
    expect(queries.at(-1)?.searchParams.get('offset')).toBe('0')
  })

  it('clears the open patient detail when paging discovers revoked access', async () => {
    const patient={patientId:patientAlphaId,fullName:'Hồ sơ đang mở'}
    fetchMock.mockImplementation(async (url) => {
      const request=new URL(String(url),'http://localhost')
      if(request.pathname==='/api/v1/clinics') return json({items:[
        {clinicId:clinicAlphaId,clinicName:'Alpha',role:'DOCTOR',status:'ACTIVE'},
      ]})
      if(request.pathname.endsWith('/patients')) return request.searchParams.get('offset')==='100'
        ? json({error:{code:'ERR_FORBIDDEN',message:'Revoked',retryable:false}},403)
        : json({clinicId:clinicAlphaId,totalCount:101,items:[patient]})
      return json(patient)
    })
    renderPage()
    fireEvent.click(await screen.findByRole('button',{name:'Chi tiết'}))
    await screen.findByRole('heading',{name:'Hồ Sơ Bệnh Án: Hồ sơ đang mở'})
    fireEvent.click(screen.getByRole('button',{name:'Trang tiếp'}))
    await waitFor(()=>expect(screen.queryByRole('heading',{name:'Hồ Sơ Bệnh Án: Hồ sơ đang mở'})).toBeNull())
    expect(screen.queryByRole('button',{name:'Chi tiết'})).toBeNull()
  })

  it('keeps the registration draft through a same-scope clinic refresh and clears it on clinic change', async () => {
    const clinics = [
      { clinicId: clinicAlphaId, clinicName: 'Alpha', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
      { clinicId: clinicBetaId, clinicName: 'Beta', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
    ]
    let resolveInitial!: (response: Response) => void
    let resolveRefresh!: (response: Response) => void
    const initial = new Promise<Response>(resolve => { resolveInitial = resolve })
    const refresh = new Promise<Response>(resolve => { resolveRefresh = resolve })
    let clinicReads = 0
    fetchMock.mockImplementation(async url => {
      const path = String(url).split('?')[0]
      if (path === '/api/v1/clinics') {
        clinicReads++
        if (clinicReads === 1) return initial
        if (clinicReads === 2) return refresh
        return json({ error: { code: 'ERR_FORBIDDEN' } }, 403)
      }
      const clinicId = path.includes(clinicBetaId) ? clinicBetaId : clinicAlphaId
      return json({ clinicId, totalCount: 0, items: [] })
    })
    const context: BackendContext = { ...doctorContext, roles: ['PATIENT'] }
    const view = renderPage(context)
    const registrationButton = () => screen.getByRole('button', { name: '+ Đăng ký Bệnh nhân mới' })
    expect(screen.queryByRole('button', { name: '+ Đăng ký Bệnh nhân mới' })).toBeNull()
    await act(async () => resolveInitial(json({ items: clinics })))
    fireEvent.click(registrationButton())
    fireEvent.change(screen.getByLabelText('Họ và tên bệnh nhân (*):'), { target: { value: 'Hồ sơ thử Alpha' } })

    view.rerender(page({ ...context }))
    await act(async () => resolveRefresh(json({ items: [...clinics].reverse() })))
    expect(screen.getByLabelText('Phòng khám:')).toHaveProperty('value', clinicAlphaId)
    expect(screen.getByLabelText('Họ và tên bệnh nhân (*):')).toHaveProperty('value', 'Hồ sơ thử Alpha')

    fireEvent.change(screen.getByLabelText('Phòng khám:'), { target: { value: clinicBetaId } })
    expect(screen.queryByLabelText('Họ và tên bệnh nhân (*):')).toBeNull()
    fireEvent.click(registrationButton())
    expect(screen.getByLabelText('Họ và tên bệnh nhân (*):')).toHaveProperty('value', '')
    view.rerender(page({ ...context }))
    expect((await screen.findByRole('alert')).textContent).toContain('không có quyền truy cập')
    expect(screen.queryByRole('button', { name: '+ Đăng ký Bệnh nhân mới' })).toBeNull()
    expect(screen.queryByLabelText('Họ và tên bệnh nhân (*):')).toBeNull()
  })

  it('aborts a late clinic refresh and discards an open draft when switching accounts', async () => {
    const alpha = { clinicId: clinicAlphaId, clinicName: 'Alpha', role: 'CLINIC_ADMIN', status: 'ACTIVE' }
    const beta = { clinicId: clinicBetaId, clinicName: 'Beta', role: 'CLINIC_ADMIN', status: 'ACTIVE' }
    let resolveOld!: (response: Response) => void
    const late = new Promise<Response>(resolve => { resolveOld = resolve })
    let oldSignal: AbortSignal | undefined
    let clinicReads = 0
    fetchMock.mockImplementation(async (url, init) => {
      const path = String(url).split('?')[0]
      if (path === '/api/v1/clinics') {
        clinicReads++
        if (clinicReads === 1) return json({ items: [alpha] })
        if (clinicReads === 2) {
          oldSignal = init?.signal ?? undefined
          return late
        }
        return json({ items: [beta] })
      }
      const clinicId = path.includes(clinicBetaId) ? clinicBetaId : clinicAlphaId
      return json({ clinicId, totalCount: 0, items: [] })
    })
    const context: BackendContext = { ...doctorContext, roles: ['PATIENT'] }
    const view = renderPage(context)
    const open = () => screen.getByRole('button', { name: '+ Đăng ký Bệnh nhân mới' })
    await screen.findByRole('option', { name: 'Alpha' })
    fireEvent.click(open())
    fireEvent.change(screen.getByLabelText('Họ và tên bệnh nhân (*):'), { target: { value: 'Bản nháp Alpha' } })
    view.rerender(page({ ...context }))
    await waitFor(() => expect(oldSignal).toBeDefined())

    const next = { ...context, accountId: '11111111-1111-4111-8111-400000000002', firebaseUid: 'next-test-user' }
    m.auth.mockReturnValue({ currentUser: { uid: next.firebaseUid, getIdToken: async () => 'next-test-token' } })
    view.rerender(page(next))
    await screen.findByRole('option', { name: 'Beta' })
    expect(oldSignal?.aborted).toBe(true)
    await act(async () => resolveOld(json({ items: [alpha] })))
    expect(screen.queryByRole('option', { name: 'Alpha' })).toBeNull()
    expect(screen.queryByLabelText('Họ và tên bệnh nhân (*):')).toBeNull()
    fireEvent.click(open())
    expect(screen.getByLabelText('Họ và tên bệnh nhân (*):')).toHaveProperty('value', '')
  })

  it('AC2: Bác sĩ chỉ nhìn thấy danh sách bệnh nhân thuộc phòng khám của mình, tuyệt đối không thấy bệnh nhân của clinic khác', async () => {
    fetchMock.mockImplementation(async (url) => {
      const urlStr = String(url)
      const path = urlStr.split('?')[0]
      if (path === '/api/v1/clinics') {
        return json({
          items: [
            { clinicId: clinicAlphaId, clinicName: 'Phòng khám Alpha', role: 'DOCTOR', status: 'ACTIVE' },
          ],
        })
      }
      if (path === `/api/v1/clinics/${clinicAlphaId}/patients`) {
        return json({
          clinicId: clinicAlphaId,
          totalCount: 1,
          items: [
            {
              patientId: patientAlphaId,
              clinicId: clinicAlphaId,
              tenantId: '11111111-1111-4111-8111-200000000001',
              patientType: 'CLINIC_MANAGED',
              fullName: 'Bệnh Nhân Alpha',
              dateOfBirth: '1980-01-01',
              gender: 'MALE',
              phone: '0911223344',
              healthInsuranceNumber: 'DN4012345678',
              medicalHistory: { hasDiabetes: true, hasHypertension: false, notes: 'Theo dõi võng mạc tiểu đường' },
              status: 'ACTIVE',
              createdAt: '2026-11-01T00:00:00Z',
              updatedAt: '2026-11-01T00:00:00Z',
            },
          ],
        })
      }
      if (path === `/api/v1/clinics/${clinicBetaId}/patients`) {
        return json({
          clinicId: clinicBetaId,
          totalCount: 1,
          items: [
            {
              patientId: patientBetaId,
              clinicId: clinicBetaId,
              tenantId: '11111111-1111-4111-8111-200000000002',
              patientType: 'CLINIC_MANAGED',
              fullName: 'Bệnh Nhân Ngoại Lai Beta',
              dateOfBirth: '1975-02-02',
              gender: 'FEMALE',
              status: 'ACTIVE',
            },
          ],
        })
      }
      return json({})
    })

    renderPage()

    // Bác sĩ thấy Bệnh Nhân Alpha
    expect(await screen.findByText('Bệnh Nhân Alpha')).toBeTruthy()
    expect(screen.getByText('Đái tháo đường')).toBeTruthy()

    // Tuyệt đối KHÔNG thấy bệnh nhân của Clinic Beta
    expect(screen.queryByText('Bệnh Nhân Ngoại Lai Beta')).toBeNull()
  })

  it('Cho phép tìm kiếm bệnh nhân và xem chi tiết hồ sơ bệnh án', async () => {
    fetchMock.mockImplementation(async (url) => {
      const urlStr = String(url)
      const path = urlStr.split('?')[0]
      if (path === '/api/v1/clinics') {
        return json({
          items: [
            { clinicId: clinicAlphaId, clinicName: 'Phòng khám Alpha', role: 'DOCTOR', status: 'ACTIVE' },
          ],
        })
      }
      if (path === `/api/v1/clinics/${clinicAlphaId}/patients`) {
        return json({
          clinicId: clinicAlphaId,
          totalCount: 1,
          items: [
            {
              patientId: patientAlphaId,
              clinicId: clinicAlphaId,
              tenantId: '11111111-1111-4111-8111-200000000001',
              patientType: 'CLINIC_MANAGED',
              fullName: 'Nguyễn Thị Hoa',
              dateOfBirth: '1992-06-15',
              gender: 'FEMALE',
              phone: '0987654321',
              healthInsuranceNumber: 'DN479998877',
              medicalHistory: { hasDiabetes: false, hasHypertension: true, notes: 'Mạch máu co thắt do huyết áp' },
              status: 'ACTIVE',
              createdAt: '2026-11-01T00:00:00Z',
              updatedAt: '2026-11-01T00:00:00Z',
            },
          ],
        })
      }
      if (path === `/api/v1/clinics/${clinicAlphaId}/patients/${patientAlphaId}`) {
        return json({
          patientId: patientAlphaId,
          clinicId: clinicAlphaId,
          tenantId: '11111111-1111-4111-8111-200000000001',
          patientType: 'CLINIC_MANAGED',
          fullName: 'Nguyễn Thị Hoa',
          dateOfBirth: '1992-06-15',
          gender: 'FEMALE',
          phone: '0987654321',
          healthInsuranceNumber: 'DN479998877',
          medicalHistory: { hasDiabetes: false, hasHypertension: true, notes: 'Mạch máu co thắt do huyết áp' },
          status: 'ACTIVE',
        })
      }
      return json({})
    })

    renderPage()

    expect(await screen.findByText('Nguyễn Thị Hoa')).toBeTruthy()

    // Bấm xem chi tiết
    const detailBtn = screen.getByRole('button', { name: 'Chi tiết' })
    fireEvent.click(detailBtn)

    // Xác nhận mở card chi tiết
    expect(await screen.findByRole('heading', { name: 'Hồ Sơ Bệnh Án: Nguyễn Thị Hoa' })).toBeTruthy()
    expect(screen.getByText('Mạch máu co thắt do huyết áp')).toBeTruthy()
  })

  it('Cho phép ClinicAdmin / Staff đăng ký tiếp nhận hồ sơ bệnh nhân mới', async () => {
    const adminContext: BackendContext = {
      ...doctorContext,
      roles: ['CLINIC'],
    }

    fetchMock.mockImplementation(async (url, init) => {
      const urlStr = String(url)
      const path = urlStr.split('?')[0]
      if (path === '/api/v1/clinics') {
        return json({
          items: [
            { clinicId: clinicAlphaId, clinicName: 'Phòng khám Alpha', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
          ],
        })
      }
      if (path === `/api/v1/clinics/${clinicAlphaId}/patients` && init?.method === 'POST') {
        const body = JSON.parse(String(init.body))
        return json(
          {
            patientId: '11111111-1111-4111-8111-300000000099',
            clinicId: clinicAlphaId,
            tenantId: '11111111-1111-4111-8111-200000000001',
            patientType: 'CLINIC_MANAGED',
            fullName: body.fullName,
            dateOfBirth: body.dateOfBirth,
            gender: body.gender,
            phone: body.phone,
            healthInsuranceNumber: body.healthInsuranceNumber,
            medicalHistory: body.medicalHistory,
            status: 'ACTIVE',
            createdAt: '2026-11-05T00:00:00Z',
            updatedAt: '2026-11-05T00:00:00Z',
          },
          201,
        )
      }
      if (path === `/api/v1/clinics/${clinicAlphaId}/patients`) {
        return json({ clinicId: clinicAlphaId, totalCount: 0, items: [] })
      }
      return json({})
    })

    renderPage(adminContext)

    // Mở modal tiếp nhận
    const openBtn = await screen.findByRole('button', { name: '+ Đăng ký Bệnh nhân mới' })
    fireEvent.click(openBtn)

    // Điền form
    fireEvent.change(screen.getByLabelText('Họ và tên bệnh nhân (*):'), { target: { value: 'Phạm Văn Nam' } })
    fireEvent.change(screen.getByLabelText('Số điện thoại:'), { target: { value: '0933221100' } })

    // Submit
    fireEvent.click(screen.getByRole('button', { name: 'Lưu hồ sơ' }))

    // Kiểm tra thông báo tiếp nhận thành công
    expect(await screen.findByText('Đã tiếp nhận hồ sơ bệnh nhân "Phạm Văn Nam" thành công!')).toBeTruthy()
  })
})

