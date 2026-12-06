import { createContext, useContext, useEffect } from 'react'
import type { BackendContext } from '../../api/backendContext'
import { getUploadClinics } from '../../api/clinicUpload'

export const ClinicNavigationContext = createContext<{
  hasAccess: boolean | undefined
  setAccess: (hasAccess: boolean) => void
} | null>(null)

// Pages that already read clinic membership pass null while waiting for that read.
export function useClinicNavigation(context: BackendContext, pageAccess?: boolean | null) {
  const navigation = useContext(ClinicNavigationContext)
  const knownAccess = navigation?.hasAccess
  const setAccess = navigation?.setAccess
  const adminOnly = context.roles.includes('SYSTEM_ADMIN') &&
    !context.roles.includes('DOCTOR') && !context.roles.includes('CLINIC')

  useEffect(() => {
    if (!setAccess || adminOnly || pageAccess === null) return
    if (pageAccess !== undefined) {
      setAccess(pageAccess)
      return
    }
    if (knownAccess !== undefined) return
    const controller = new AbortController()
    void getUploadClinics(context, controller.signal)
      .then(clinics => {
        if (!controller.signal.aborted) setAccess(clinics.length > 0)
      })
      .catch(() => {
        if (!controller.signal.aborted) setAccess(false)
      })
    return () => controller.abort()
  }, [adminOnly, context, pageAccess, knownAccess, setAccess])

  return pageAccess ?? knownAccess ?? false
}
