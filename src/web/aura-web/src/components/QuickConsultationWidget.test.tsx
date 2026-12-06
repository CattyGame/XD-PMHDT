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
  thread: {
    messages: [] as Array<{
      messageId: string
      conversationId: string
      clientMessageId: string
      senderAccountId: string
      text: string
      sentAt: string
      deliveryState: 'PERSISTED' | 'READ'
    }>,
    draft: '',
    setDraft: vi.fn(),
    pending: null,
    stream: 'live' as const,
    loading: false,
    ready: true,
    olderAvailable: false,
    busy: false,
    error: '',
    refresh: vi.fn(),
    older: vi.fn(),
    send: vi.fn(),
    markRead: vi.fn(),
  },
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

vi.mock('../hooks/useConsultationThread', () => ({
  default: () => mocks.thread,
}))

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
      </Routes>
    </MemoryRouter>,
  )
}

afterEach(() => {
  cleanup()
  mocks.listConsultations.mockReset()
  mocks.thread.setDraft.mockReset()
  mocks.thread.send.mockReset()
  mocks.thread.markRead.mockReset()
  mocks.thread.messages = []
  mocks.thread.draft = ''
  mocks.session = { status: 'anonymous' }
})

describe('QuickConsultationWidget', () => {
  it('shows public guidance panel on homepage and stays hidden on /login', () => {
    renderAt('/')
    fireEvent.click(screen.getByRole('button', { name: 'Mở tư vấn nhanh' }))
    expect(screen.getByRole('dialog', { name: 'Tư vấn nhanh AURA' })).toBeTruthy()
    expect(screen.getByRole('link', { name: /Đăng nhập để mở tư vấn/ })).toBeTruthy()
    expect(mocks.listConsultations).not.toHaveBeenCalled()

    fireEvent.keyDown(screen.getByRole('button', { name: 'Đóng khung tư vấn nhanh' }), { key: 'Escape' })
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

  it('opens inline real-time chat inside popup for PATIENT without navigating away', async () => {
    mocks.session = { status: 'ready', context: patientContext }
    mocks.listConsultations.mockResolvedValue({
      items: [
        {
          conversationId: '20000000-0000-4000-8000-000000000010',
          analysisId: '30000000-0000-4000-8000-000000000020',
          clinicContextId: '40000000-0000-4000-8000-000000000030',
          status: 'OPEN',
          unreadCount: 1,
        },
      ],
      nextCursor: null,
    })
    mocks.thread.messages = [
      {
        messageId: '50000000-0000-4000-8000-000000000001',
        conversationId: '20000000-0000-4000-8000-000000000010',
        clientMessageId: '50000000-0000-4000-8000-000000000002',
        senderAccountId: '90000000-0000-4000-8000-000000000099',
        text: 'Bác sĩ đã xem ảnh võng mạc của bạn.',
        sentAt: '2026-11-20T10:00:00Z',
        deliveryState: 'PERSISTED',
      },
    ]
    mocks.thread.draft = 'Cảm ơn bác sĩ'

    renderAt('/')
    expect(mocks.listConsultations).not.toHaveBeenCalled()

    fireEvent.click(screen.getByRole('button', { name: 'Mở tư vấn nhanh' }))

    await waitFor(() => {
      expect(screen.getByText('Ca 30000000')).toBeTruthy()
    })

    // Click thread -> opens inline chat right inside the popup
    fireEvent.click(screen.getByRole('button', { name: /Ca 30000000/ }))

    expect(await screen.findByText('Bác sĩ đã xem ảnh võng mạc của bạn.')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Đánh dấu đã đọc' })).toBeTruthy()

    fireEvent.click(screen.getByRole('button', { name: 'Gửi' }))
    expect(mocks.thread.send).toHaveBeenCalledTimes(1)

    fireEvent.click(screen.getByRole('button', { name: '← Danh sách' }))
    expect(screen.getByRole('list', { name: 'Danh sách hội thoại nhanh' })).toBeTruthy()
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
