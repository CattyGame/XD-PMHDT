import { afterEach, expect, it, vi } from 'vitest'
import { cleanup, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import type { BackendContext } from '../api/backendContext'
import NotificationInboxPage from './NotificationInboxPage'

const context: BackendContext = {
  accountId: '10000000-0000-4000-8000-000000000001', firebaseUid: 'decision-recipient', roles: ['PATIENT'],
  patientId: '20000000-0000-4000-8000-000000000002', personalTenantId: '30000000-0000-4000-8000-000000000003',
  displayName: 'Synthetic recipient', profileVersion: 1,
}
vi.mock('../auth/backendSession', () => ({ useBackendSession: () => ({ state: { status: 'ready', context } }) }))
vi.mock('../api/notificationInbox', async (original) => ({
  ...await original<typeof import('../api/notificationInbox')>(),
  getUnreadCount: vi.fn(async () => 1),
  getInboxPage: vi.fn(async () => ({ items: [{
    notificationId: '40000000-0000-4000-8000-000000000004', eventId: '50000000-0000-4000-8000-000000000005',
    analysisId: null, type: 'ADMIN_DECISION', title: 'Trạng thái tài khoản đã được cập nhật',
    isRead: false, createdAt: '2026-11-29T00:00:00Z', readAt: null, targetPath: '/notifications',
  }], nextCursor: null })),
}))
afterEach(cleanup)

it('renders a generic admin decision as an own-inbox notification rather than an AI result', async () => {
  render(<MemoryRouter><NotificationInboxPage /></MemoryRouter>)
  expect(await screen.findByText('Quyết định quản trị')).toBeTruthy()
  expect(screen.getByRole('link', { name: 'Xem thông báo' }).getAttribute('href')).toBe('/notifications')
  expect(screen.queryByRole('link', { name: 'Xem kết quả' })).toBeNull()
})
