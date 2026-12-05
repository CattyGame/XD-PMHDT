import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, expect, it, vi } from 'vitest'
import ClinicRegistrationPage from './ClinicRegistrationPage'
const boundary = vi.hoisted(() => vi.fn())
vi.mock('../api/analysisResult', async original => ({ ...await original<typeof import('../api/analysisResult')>(), authorizedApiResponse: boundary }))
vi.mock('../auth/backendSession', () => ({ useBackendSession: () => ({ state: { status: 'ready', context: { accountId: 'synthetic-user' } } }) }))
afterEach(() => { cleanup(); vi.resetAllMocks() })
it('registers the signed-in user clinic and shows its pending approval state', async () => {
  boundary.mockResolvedValueOnce(new Response(JSON.stringify({ clinicId: '10000000-0000-4000-8000-000000000001', name: 'Clinic Test', status: 'PENDING' }), { status: 201 }))
  render(<MemoryRouter><ClinicRegistrationPage /></MemoryRouter>)
  fireEvent.change(screen.getByLabelText('Tên phòng khám'), { target: { value: '  Clinic Test  ' } })
  fireEvent.change(screen.getByLabelText('Địa chỉ'), { target: { value: 'Test address' } })
  fireEvent.click(screen.getByRole('button', { name: 'Gửi đăng ký' }))
  await waitFor(() => expect(boundary).toHaveBeenCalledTimes(1))
  expect(boundary.mock.calls[0][0]).toBe('/api/v1/clinics')
  expect(JSON.parse(boundary.mock.calls[0][4])).toEqual({ name: 'Clinic Test', taxId: null, address: 'Test address', representativeName: null, phone: null })
  expect(await screen.findByText(/Chờ phê duyệt/)).toBeTruthy()
  expect(screen.queryByRole('button', { name: 'Gửi đăng ký' })).toBeNull()
})
