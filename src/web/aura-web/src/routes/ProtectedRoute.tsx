import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'

export default function ProtectedRoute({ children }: { children: ReactNode }) {
  const { state } = useBackendSession()
  const { pathname, search, hash } = useLocation()
  if (state.status === 'anonymous') {
    return <Navigate to="/login" replace state={{ returnTo: pathname + search + hash }} />
  }
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <>{children}</>
}
