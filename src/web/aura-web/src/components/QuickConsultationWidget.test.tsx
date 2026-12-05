import { afterEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import QuickConsultationWidget from './QuickConsultationWidget'
import type { BackendContext } from '../api/backendContext'

const mocks = vi.hoisted(() => ({
  session: { status: 'anonymous' } as
    | { status: 'anonymous' }
    | { status: 'ready'; context: BackendContext },
  listConsultations: vi.fn(),
}))

vi.mock('../auth/backendSession', () => ({
  useBackendSession: () => ({ state: mocks.session }),
}))

vi.mock('../api/consultations', async () => {
  const actual = await vi.importActual<typeof import('../api/consultations')>('../api/consultations')
  return {
    ...actual,
    listConsultations: (...args: unknown[]) => mocks.listConsultations(...args),
  }
})

const patientContext: BackendContext = {
  accountId: '10000000-0000-4000-8000-000000000001',
  firebaseUid: 'uid-patient',
  roles: ['PATIENT'],
  patientId: '10000000-0000-4000-8000-000000000002',
  personalTenantId: '10000000-0000-4000-8000-000000000003',
  displayName: 'Bệnh nhân kiểm thử',
  profileVersion: 1,
}

const adminContext: BackendContext = {
  ...patientContext,
  firebaseUid: 'uid-admin',
  roles: ['SYSTEM_ADMIN'],
}

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <Routes>
        <Route path="*" element={<QuickConsultationWidget />} />
        <Route path="/consultations/:id" element={<p>Đã mở hội thoại chi tiết</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

afterEach(() => {
  cleanup()
  mocks.listConsultations.mockReset()
  mocks.session = { status: 'anonymous' }
})

describe('QuickConsultationWidget', () => {
  it('shows public guidance panel on homepage and stays hidden on /login', () => {
    renderAt('/')
    const trigger = screen.getByRole('button', { name: 'Mở tư vấn nhanh' })
    fireEvent.click(trigger)
    expect(screen.getByRole('dialog', { name: 'Tư vấn nhanh AURA' })).toBeTruthy()
    expect(screen.getByRole('link', { name: /Đăng nhập để mở tư vấn/ })).toBeTruthy()
    expect(mocks.listConsultations).not.toHaveBeenCalled()

    fireEvent.keyDown(window, { key: 'Escape' })
    expect(screen.queryByRole('dialog')).toBeNull()

    cleanup()
    renderAt('/login')
    expect(screen.queryByRole('button', { name: /tư vấn nhanh/i })).toBeNull()
  })

  it('hides widget on /consultations and for SYSTEM_ADMIN-only sessions', () => {
    mocks.session = { status: 'ready', context: patientContext }
    renderAt('/consultations')
    expect(screen.queryByRole('button', { name: /tư vấn nhanh/i })).toBeNull()

    cleanup()
    mocks.session = { status: 'ready', context: adminContext }
    renderAt('/admin')
    expect(screen.queryByRole('button', { name: /tư vấn nhanh/i })).toBeNull()
  })

  it('does not fetch while closed, lazily loads real consultations when opened, and navigates on click', async () => {
    mocks.session = { status: 'ready', context: patientContext }
    mocks.listConsultations.mockResolvedValue({
      items: [
        {
          conversationId: '20000000-0000-4000-8000-000000000010',
          analysisId: '30000000-0000-4000-8000-000000000020',
          clinicContextId: '40000000-0000-4000-8000-000000000030',
          status: 'OPEN',
          unreadCount: 2,
        },
      ],
      nextCursor: null,
    })

    renderAt('/')
    expect(mocks.listConsultations).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Mở tư vấn nhanh' }))

    await waitFor(() => {
      expect(screen.getByText('Ca 30000000')).toBeTruthy()
    })
    expect(screen.getByText('2 mới')).toBeTruthy()
    expect(mocks.listConsultations).toHaveBeenCalledTimes(1)

    fireEvent.click(screen.getByRole('button', { name: /Ca 30000000/ }))
    await waitFor(() => {
      expect(screen.getByText('Đã mở hội thoại chi tiết')).toBeTruthy()
    })
  })

  it('shows honest error alert and retry button when API fails', async () => {
    mocks.session = { status: 'ready', context: patientContext }
    mocks.listConsultations.mockRejectedValueOnce(new Error('network'))
    mocks.listConsultations.mockResolvedValueOnce({ items: [], nextCursor: null })

    renderAt('/upload')
    fireEvent.click(screen.getByRole('button', { name: 'Mở tư vấn nhanh' }))

    await waitFor(() => {
      expect(screen.getByRole('alert')).toBeTruthy()
    })
    expect(screen.queryByText(/Chưa có hội thoại tư vấn nào/)).toBeNull()

    fireEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    await waitFor(() => {
      expect(screen.getByText(/Chưa có hội thoại tư vấn nào/)).toBeTruthy()
    })
  })
})
