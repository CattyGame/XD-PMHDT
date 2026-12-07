import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import BackendSessionProvider from '../../auth/BackendSessionProvider'
import type { BackendContext } from '../../api/backendContext'
import WorkspaceShell, { type WorkspaceTone } from './WorkspaceShell'

const auth = vi.hoisted(() => ({ currentUser: { uid: 'clinic-owner', getIdToken: async () => 'fixture-token' } }))
vi.mock('../../firebase/config', () => ({ getFirebaseAuth: () => auth }))
const store = vi.hoisted(() => ({
  getSnapshot: vi.fn(), subscribe: () => () => {}, start: () => () => {},
  suspendForNavigation: vi.fn(), retry: vi.fn(), logout: vi.fn(),
}))
vi.mock('../../auth/backendSessionStore', () => ({ createBackendSessionStore: () => store }))

const context: BackendContext = {
  accountId: '10000000-0000-4000-8000-000000000001', firebaseUid: 'clinic-owner', roles: ['PATIENT'],
  patientId: '10000000-0000-4000-8000-000000000002', personalTenantId: '10000000-0000-4000-8000-000000000003',
  displayName: 'Fixture clinic owner', profileVersion: 1,
}
const membership = { clinicId: '10000000-0000-4000-8000-000000000004', clinicName: 'Fixture clinic',
  role: 'CLINIC_ADMIN', status: 'ACTIVE' }
const response = (items: unknown[] = [membership]) => new Response(JSON.stringify({ items }))
const fetchMock = vi.fn()
const clinicLink = () => within(screen.getByRole('navigation', { name: 'Menu chính' }))
  .queryByRole('link', { name: 'Thành viên phòng khám' })

function view(current = context, tone?: WorkspaceTone) {
  return <BackendSessionProvider>
    <MemoryRouter><WorkspaceShell context={current} tone={tone}><p>Workspace content</p></WorkspaceShell></MemoryRouter>
  </BackendSessionProvider>
}

beforeEach(() => {
  auth.currentUser = { uid: context.firebaseUid, getIdToken: async () => 'fixture-token' }
  store.getSnapshot.mockReturnValue({ status: 'ready', context })
  fetchMock.mockReset().mockImplementation(() => Promise.resolve(response()))
  vi.stubGlobal('fetch', fetchMock)
})
afterEach(() => { cleanup(); vi.unstubAllGlobals() })

it('discovers clinic membership without a page-specific access flag', async () => {
  render(view())
  expect(clinicLink()).toBeNull()
  await waitFor(() => expect(clinicLink()?.getAttribute('href')).toBe('/clinics/members'))
  expect(fetchMock.mock.calls[0][0]).toBe('/api/v1/clinics')
  expect(fetchMock.mock.calls[0][1].headers.Authorization).toBe('Bearer fixture-token')
})

it.each(['patient', 'clinic'] as const)('keeps the doctor workspace theme on a %s page', async tone => {
  const doctor = { ...context, roles: ['DOCTOR'] as BackendContext['roles'] }
  store.getSnapshot.mockReturnValue({ status: 'ready', context: doctor })
  const { container } = render(view(doctor, tone))
  await waitFor(() => expect(clinicLink()).not.toBeNull())
  expect(container.querySelector('.ws-shell')?.classList.contains('ws-tone-doctor')).toBe(true)
  expect(fetchMock).toHaveBeenCalledTimes(1)
})

it('preserves an explicitly selected admin workspace for a doctor with both roles', async () => {
  const adminDoctor = { ...context, roles: ['DOCTOR', 'SYSTEM_ADMIN'] as BackendContext['roles'] }
  store.getSnapshot.mockReturnValue({ status: 'ready', context: adminDoctor })
  const { container } = render(view(adminDoctor, 'admin'))
  await waitFor(() => expect(clinicLink()).not.toBeNull())
  expect(container.querySelector('.ws-shell')?.classList.contains('ws-tone-admin')).toBe(true)
})

it.each(['empty', 'forbidden', 'unavailable', 'malformed'] as const)(
  'hides clinic links after focus revalidation returns %s and recovers when membership returns', async result => {
    render(view())
    await waitFor(() => expect(clinicLink()).not.toBeNull())
    fetchMock.mockImplementation(() => Promise.resolve(result === 'empty' ? response([])
      : result === 'malformed' ? response([{ ...membership, status: 'REVOKED' }])
        : new Response(JSON.stringify({ error: { code: 'ERR_FORBIDDEN' } }), { status: result === 'forbidden' ? 403 : 503 })))
    fireEvent.focus(window)
    await waitFor(() => expect(clinicLink()).toBeNull())
    fetchMock.mockImplementation(() => Promise.resolve(response()))
    fireEvent.online(window)
    await waitFor(() => expect(clinicLink()).not.toBeNull())
  },
)

it.each(['account', 'profile'] as const)('clears clinic access on %s change and ignores a superseded response', async change => {
  const { rerender } = render(view())
  await waitFor(() => expect(clinicLink()).not.toBeNull())
  let finishOld!: (value: Response) => void
  fetchMock.mockImplementationOnce(() => new Promise<Response>(resolve => { finishOld = resolve }))
  fireEvent.focus(window)
  await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
  const oldSignal = fetchMock.mock.calls[1][1].signal as AbortSignal
  fetchMock.mockImplementation(() => Promise.resolve(response([])))
  const next = change === 'account'
    ? { ...context, firebaseUid: 'another-account', accountId: '10000000-0000-4000-8000-000000000005' }
    : { ...context, profileVersion: 2 }
  if (change === 'account') auth.currentUser = { uid: next.firebaseUid, getIdToken: async () => 'other-token' }
  store.getSnapshot.mockReturnValue({ status: 'ready', context: next })
  rerender(view(next))
  expect(clinicLink()).toBeNull()
  expect(oldSignal.aborted).toBe(true)
  await act(async () => { finishOld(response()) })
  expect(clinicLink()).toBeNull()
})
