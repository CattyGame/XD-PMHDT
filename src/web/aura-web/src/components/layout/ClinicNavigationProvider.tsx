import { useCallback, useState, type ReactNode } from 'react'
import { useBackendSession } from '../../auth/backendSession'
import { ClinicNavigationContext } from './clinicNavigation'

export default function ClinicNavigationProvider({ children }: { children: ReactNode }) {
  const { state } = useBackendSession()
  const session = state.status === 'ready'
    ? [state.context.firebaseUid, state.context.accountId, state.context.profileVersion].join(':')
    : 'signed-out'
  const [snapshot, setSnapshot] = useState<{ session: string; hasAccess?: boolean }>({ session })
  if (snapshot.session !== session) setSnapshot({ session })

  const setAccess = useCallback((hasAccess: boolean) => {
    setSnapshot(previous => previous.session === session && previous.hasAccess !== hasAccess
      ? { session, hasAccess }
      : previous)
  }, [session])

  return <ClinicNavigationContext.Provider value={{ hasAccess: snapshot.session === session ? snapshot.hasAccess : undefined, setAccess }}>
    {children}
  </ClinicNavigationContext.Provider>
}
