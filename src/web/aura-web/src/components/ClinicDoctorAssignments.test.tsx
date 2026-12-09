import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import ClinicDoctorAssignments from './ClinicDoctorAssignments'
import { assignPatientDoctor, getPatientAssignments } from '../api/clinicAssignments'
import type { BackendContext } from '../api/backendContext'
const auth = vi.hoisted(() => vi.fn())
vi.mock('../firebase/config', () => ({ getFirebaseAuth: auth }))
vi.mock('../api/client', () => ({ isMockEnabled: false }))
const clinic = '11111111-1111-4111-8111-200000000001'
const patient = '11111111-1111-4111-8111-300000000001'
const otherPatient = '11111111-1111-4111-8111-300000000002'
const doctorA = '11111111-1111-4111-8111-400000000001'
const doctorB = '11111111-1111-4111-8111-400000000002'
const id = '11111111-1111-4111-8111-500000000001'
const context: BackendContext = { accountId: id, firebaseUid: 'fixture-admin', patientId: patient,
  personalTenantId: clinic, roles: ['PATIENT'], displayName: 'Clinic admin', profileVersion: 1 }
const json = (value: unknown, status = 200) => new Response(JSON.stringify(value), { status, headers: { 'Content-Type': 'application/json' } })
const assignment = (doctor = doctorA) => ({ assignmentId: id, clinicId: clinic, patientId: patient, doctorId: doctor,
  doctorName: doctor === doctorA ? 'Bác sĩ A' : 'Bác sĩ B', status: 'ACTIVE', analysisId: null })
const members = [
  { accountId: doctorA, displayName: 'Bác sĩ A', role: 'DOCTOR', status: 'ACTIVE' },
  { accountId: doctorB, displayName: 'Bác sĩ B', role: 'DOCTOR', status: 'ACTIVE' },
  { accountId: null, displayName: 'Chưa nhận lời mời', role: 'DOCTOR', status: 'INVITED' },
  { accountId: id, displayName: 'Nhân viên', role: 'STAFF', status: 'ACTIVE' },
].map((row, index) => ({ ...row, membershipId: `11111111-1111-4111-8111-60000000000${index}`, clinicId: clinic }))
const fetchMock = vi.fn<typeof fetch>()
let rows: ReturnType<typeof assignment>[]
let writes: { method: string; path: string; body: unknown }[]
beforeEach(() => {
  rows = []; writes = []; vi.clearAllMocks()
  auth.mockReturnValue({ currentUser: { uid: context.firebaseUid, getIdToken: async () => 'synthetic-jwt' } })
  vi.stubGlobal('fetch', fetchMock)
  vi.spyOn(window, 'confirm').mockReturnValue(true)
  fetchMock.mockImplementation(async (url, init) => {
    const path = new URL(String(url), 'http://localhost').pathname
    if (path.endsWith('/memberships')) return json({ clinicId: clinic, items: members })
    if (!init?.method || init.method === 'GET') return json({ clinicId: clinic, items: rows })
    const body = init.body ? JSON.parse(String(init.body)) : null
    writes.push({ method: init.method, path, body })
    if (init.method === 'DELETE') { rows = []; return new Response(null, { status: 204 }) }
    rows = [assignment(body.newDoctorId ?? body.doctorId)]
    return json(rows[0])
  })
})
afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.restoreAllMocks() })
const panel = (patientId = patient) => <ClinicDoctorAssignments context={context} clinicId={clinic} patientId={patientId} />
const choose = async (doctor = doctorA) => {
  await screen.findByText('Hồ sơ chưa có phân công bác sĩ.')
  fireEvent.change(screen.getByRole('combobox', { name: 'Bác sĩ phụ trách' }), { target: { value: doctor } })
}
it('assigns only an active doctor and reloads the authoritative assignment list', async () => {
  render(panel()); await choose()
  expect(screen.queryByRole('option', { name: 'Nhân viên' })).toBeNull()
  expect(screen.queryByRole('option', { name: 'Chưa nhận lời mời' })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Phân công bác sĩ' }))
  await screen.findByText('Đã phân công bác sĩ.')
  expect(writes).toEqual([{ method: 'POST', path: `/api/v1/clinics/${clinic}/assignments`, body: { patientId: patient, doctorId: doctorA } }])
  await screen.findByText('Bác sĩ A · Toàn bộ hồ sơ')
})
it('transfers atomically through the transfer route, then revokes and reloads', async () => {
  rows = [assignment()]; render(panel())
  await screen.findByText('Bác sĩ A · Toàn bộ hồ sơ')
  fireEvent.change(screen.getByRole('combobox', { name: 'Bác sĩ phụ trách' }), { target: { value: doctorB } })
  fireEvent.click(screen.getByRole('button', { name: 'Chuyển phân công Bác sĩ A' }))
  await screen.findByText('Bác sĩ B · Toàn bộ hồ sơ')
  expect(writes[0]).toEqual({ method: 'POST', path: `/api/v1/clinics/${clinic}/assignments/${id}/transfer`, body: { newDoctorId: doctorB } })
  fireEvent.click(screen.getByRole('button', { name: 'Thu hồi phân công Bác sĩ B' }))
  await screen.findByText('Hồ sơ chưa có phân công bác sĩ.')
  expect(writes[1].method).toBe('DELETE')
})
it('does not revoke when the operator cancels', async () => {
  rows = [assignment()]; vi.mocked(window.confirm).mockReturnValue(false); render(panel())
  fireEvent.click(await screen.findByRole('button', { name: 'Thu hồi phân công Bác sĩ A' }))
  expect(writes).toEqual([])
})
it('clears authority data after a denied mutation and requires reloading', async () => {
  render(panel()); await choose()
  fetchMock.mockResolvedValueOnce(json({ error: { code: 'ERR_FORBIDDEN' } }, 403))
  fireEvent.click(screen.getByRole('button', { name: 'Phân công bác sĩ' }))
  await screen.findByRole('alert')
  expect((screen.getByRole('button', { name: 'Phân công bác sĩ' }) as HTMLButtonElement).disabled).toBe(true)
  expect(screen.queryByRole('option', { name: 'Bác sĩ A' })).toBeNull()
  fireEvent.click(screen.getByRole('button', { name: 'Tải lại phân công' }))
  await screen.findByText('Hồ sơ chưa có phân công bác sĩ.')
})
it('ignores an old response after the selected patient changes', async () => {
  let resolveOld!: (value: Response) => void
  let oldSignal: AbortSignal | null | undefined
  fetchMock.mockImplementation(async (url, init) => {
    if (String(url).includes('/memberships')) return json({ clinicId: clinic, items: members })
    if (String(url).includes(patient)) { oldSignal = init?.signal; return new Promise<Response>(resolve => { resolveOld = resolve }) }
    return json({ clinicId: clinic, items: [] })
  })
  const view = render(panel())
  await waitFor(() => expect(resolveOld).toBeDefined())
  view.rerender(panel(otherPatient))
  await screen.findByText('Hồ sơ chưa có phân công bác sĩ.')
  expect(oldSignal?.aborted).toBe(true)
  await act(async () => resolveOld(json({ clinicId: clinic, items: [assignment()] })))
  expect(screen.queryByText('Bác sĩ A · Toàn bộ hồ sơ')).toBeNull()
})
it('rejects assignment data bound to another patient and validates IDs before sending', async () => {
  fetchMock.mockResolvedValueOnce(json({ clinicId: clinic, items: [{ ...assignment(), patientId: otherPatient }] }))
  await expect(getPatientAssignments(context, clinic, patient)).rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
  const count = fetchMock.mock.calls.length
  await expect(assignPatientDoctor(context, clinic, patient, 'bad-id')).rejects.toMatchObject({ status: 400 })
  expect(fetchMock.mock.calls.length).toBe(count)
})
it('rejects a create response for a different doctor', async () => {
  fetchMock.mockResolvedValueOnce(json(assignment(doctorB)))
  await expect(assignPatientDoctor(context, clinic, patient, doctorA)).rejects.toMatchObject({ code: 'ERR_INVALID_RESPONSE' })
})
