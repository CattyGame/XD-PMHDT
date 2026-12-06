import { useEffect, useState, useSyncExternalStore, type ReactNode } from 'react'
import { BackendSessionContext } from './backendSession'
import { createBackendSessionStore } from './backendSessionStore'
import { bindSessionPageLifecycle } from './sessionPageLifecycle'
import type { BackendContext } from '../api/backendContext'
import { getUploadClinics } from '../api/clinicUpload'
import { getFirebaseAuth } from '../firebase/config'

export default function BackendSessionProvider({ children }: { children: ReactNode }) {
  const [store] = useState(createBackendSessionStore)
  const state = useSyncExternalStore(store.subscribe, store.getSnapshot)
  const context = state.status === 'ready' ? state.context : undefined
  const [clinicAccess, setClinicAccess] = useState<{ context: BackendContext; allowed: boolean }>()
  useEffect(() => {
    if (!context) return
    const user = getFirebaseAuth()?.currentUser
    const adminOnly = context.roles.includes('SYSTEM_ADMIN') &&
      !context.roles.includes('DOCTOR') && !context.roles.includes('CLINIC')
    if (!user || user.uid !== context.firebaseUid || adminOnly) return
    let controller: AbortController
    const refresh = () => {
      controller?.abort()
      controller = new AbortController()
      const { signal } = controller
      void getUploadClinics(context, signal)
        .then(clinics => {
          if (!signal.aborted) setClinicAccess({ context, allowed: clinics.length > 0 })
        })
        .catch(() => {
          if (!signal.aborted) setClinicAccess({ context, allowed: false })
        })
    }
    refresh()
    window.addEventListener('focus', refresh)
    window.addEventListener('online', refresh)
    return () => {
      controller.abort()
      window.removeEventListener('focus', refresh)
      window.removeEventListener('online', refresh)
    }
  }, [context])
  const hasClinicAccess = Boolean(context && clinicAccess?.context === context && clinicAccess.allowed)
  useEffect(() => {
    const detachLifecycle = bindSessionPageLifecycle({
      suspend: store.suspendForNavigation,
      root: document.getElementById('root'),
    })
    const stop = store.start()
    return () => { detachLifecycle(); stop() }
  }, [store])

  return (
    <BackendSessionContext.Provider value={{ state, hasClinicAccess, retry: store.retry, logout: store.logout }}>
      {children}
    </BackendSessionContext.Provider>
  )
}
