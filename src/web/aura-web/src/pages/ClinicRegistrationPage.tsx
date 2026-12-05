import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { registerClinic, type RegisterClinicInput } from '../api/clinicManagement'
import { AnalysisResultError, analysisErrorMessage } from '../api/analysisResult'
import './ProfilePage.css'

function Registration({ context }: { context: BackendContext }) {
  const [draft, setDraft] = useState({ name: '', taxId: '', address: '', representativeName: '', phone: '' })
  const [receipt, setReceipt] = useState<Awaited<ReturnType<typeof registerClinic>> | null>(null)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const scope = useRef(new AbortController())
  const submitting = useRef(false)
  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => controller.abort()
  }, [context])
  async function submit(event: React.FormEvent) {
    event.preventDefault()
    if (submitting.current || receipt) return
    submitting.current = true; setSaving(true); setError('')
    const signal = scope.current.signal
    const input: RegisterClinicInput = { name: draft.name.trim(), taxId: draft.taxId.trim() || null,
      address: draft.address.trim() || null, representativeName: draft.representativeName.trim() || null, phone: draft.phone.trim() || null }
    try {
      const value = await registerClinic(context, input, signal)
      if (!signal.aborted) setReceipt(value)
    } catch (cause) {
      if (!signal.aborted) setError(cause instanceof AnalysisResultError ? analysisErrorMessage(cause) : 'Không thể gửi đăng ký phòng khám.')
    } finally {
      submitting.current = false
      if (!signal.aborted) setSaving(false)
    }
  }
  return <main className="profile-page">
    <Link to="/">Trang chủ</Link><h1>Đăng ký phòng khám</h1>
    <p>Hồ sơ được gửi để quản trị viên phê duyệt trước khi sử dụng nghiệp vụ phòng khám.</p>
    {error && <p role="alert">{error}</p>}
    {receipt ? <section role="status" className="profile-card"><h2>{receipt.name}</h2>
      <p>{receipt.status === 'PENDING' ? 'Chờ phê duyệt' : receipt.status}</p><p>Mã phòng khám: {receipt.clinicId}</p>
      <Link to="/clinics/members">Xem phòng khám và thành viên</Link>
    </section> : <form className="profile-card profile-form" onSubmit={event => void submit(event)}>
      {([['name', 'Tên phòng khám'], ['taxId', 'Mã số thuế'], ['address', 'Địa chỉ'],
        ['representativeName', 'Người đại diện'], ['phone', 'Điện thoại']] as const).map(([field, label]) => <div className="profile-field" key={field}>
        <label htmlFor={`clinic-${field}`}>{label}</label>{' '}
        <input id={`clinic-${field}`} required={field === 'name'} type={field === 'phone' ? 'tel' : 'text'}
          value={draft[field]} disabled={saving} onChange={event => setDraft({ ...draft, [field]: event.target.value })} />
      </div>)}
      <button className="profile-save-btn" type="submit" disabled={saving}>{saving ? 'Đang gửi…' : 'Gửi đăng ký'}</button>
    </form>}
  </main>
}
export default function ClinicRegistrationPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <Registration key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`} context={state.context} />
}
