import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { registerClinic, type RegisterClinicInput } from '../api/clinicManagement'
import { AnalysisResultError, analysisErrorMessage } from '../api/analysisResult'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './ProfilePage.css'

function Registration({ context }: { context: BackendContext }) {
  const [draft, setDraft] = useState({ name: '', taxId: '', address: '', representativeName: '', phone: '' })
  const [receipt, setReceipt] = useState<Awaited<ReturnType<typeof registerClinic>> | null>(null)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [nameError, setNameError] = useState('')
  const [unconfirmed, setUnconfirmed] = useState(false)
  const nameInput = useRef<HTMLInputElement>(null)
  const receiptHeading = useRef<HTMLHeadingElement>(null)
  const scope = useRef(new AbortController())
  const submitting = useRef(false)
  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => controller.abort()
  }, [context])
  useEffect(() => { if (receipt) receiptHeading.current?.focus() }, [receipt])
  async function submit(event: React.FormEvent) {
    event.preventDefault()
    if (submitting.current || receipt || unconfirmed) return
    if (!draft.name.trim()) {
      setNameError('Nhập tên phòng khám.')
      nameInput.current?.focus()
      return
    }
    submitting.current = true; setSaving(true); setError('')
    const signal = scope.current.signal
    const input: RegisterClinicInput = { name: draft.name.trim(), taxId: draft.taxId.trim() || null,
      address: draft.address.trim() || null, representativeName: draft.representativeName.trim() || null, phone: draft.phone.trim() || null }
    try {
      const value = await registerClinic(context, input, signal)
      if (!signal.aborted) setReceipt(value)
    } catch (cause) {
      if (!signal.aborted) {
        if (!(cause instanceof AnalysisResultError) || cause.status === 0 || cause.status === 408 || cause.status >= 500) {
          setUnconfirmed(true)
          setError('Chưa xác nhận được hồ sơ đã gửi hay chưa. Hãy kiểm tra với quản trị viên trước khi đăng ký lại.')
        } else setError(analysisErrorMessage(cause))
      }
    } finally {
      submitting.current = false
      if (!signal.aborted) setSaving(false)
    }
  }
  const groups = [
    { title: 'Thông tin cơ sở', fields: [['name', 'Tên phòng khám'], ['taxId', 'Mã số thuế'], ['address', 'Địa chỉ']] },
    { title: 'Thông tin liên hệ', fields: [['representativeName', 'Người đại diện'], ['phone', 'Điện thoại']] },
  ] as const
  const statuses: Record<string, string> = { PENDING: 'Chờ phê duyệt', ACTIVE: 'Đang hoạt động', REJECTED: 'Đã từ chối', SUSPENDED: 'Đã đình chỉ' }
  return <WorkspaceShell context={context} tone="clinic" title="Đăng ký phòng khám"
    breadcrumb={[{ label: 'Tổng quan', to: '/' }, { label: 'Đăng ký phòng khám' }]}
    subtitle="Quản trị viên xét duyệt hồ sơ trước khi bạn có thể sử dụng các chức năng phòng khám."
    actions={<Link to="/" className="aura-btn aura-btn-secondary">Về trang chủ</Link>}>
    {receipt ? <section className="aura-card profile-card profile-registration" aria-labelledby="clinic-receipt-title">
      <div role="status" className="aura-callout aura-callout-info"><AuraIcon name="check" size={20} />Đã nhận hồ sơ · {statuses[receipt.status]}</div>
      <h2 id="clinic-receipt-title" ref={receiptHeading} tabIndex={-1}>{receipt.name}</h2>
      {receipt.status === 'PENDING' && <p>Hồ sơ đang chờ quản trị viên xét duyệt.</p>}
      <dl className="profile-dl"><div><dt>Mã phòng khám</dt><dd><code>{receipt.clinicId}</code></dd></div></dl>
    </section> : <form className="aura-card profile-card profile-form profile-registration" noValidate onSubmit={event => void submit(event)}>
      {groups.map(group => <fieldset className="profile-form-group" key={group.title} disabled={saving || unconfirmed}>
        <legend>{group.title}</legend>
        <div className="profile-field-grid">
          {group.fields.map(([field, label]) => <div className="profile-field" key={field}>
            <label htmlFor={`clinic-${field}`}>{label}{field === 'name' ? ' (bắt buộc)' : ''}</label>
            <input id={`clinic-${field}`} ref={field === 'name' ? nameInput : undefined} required={field === 'name'}
              aria-invalid={field === 'name' && nameError ? true : undefined}
              aria-describedby={field === 'name' && nameError ? 'clinic-name-error' : undefined}
              type={field === 'phone' ? 'tel' : 'text'} value={draft[field]} onChange={event => {
                setDraft({ ...draft, [field]: event.target.value })
                if (field === 'name') setNameError('')
              }} />
            {field === 'name' && nameError && <p id="clinic-name-error" className="profile-field-error" role="alert">{nameError}</p>}
          </div>)}
        </div>
      </fieldset>)}
      {error && <p className="aura-callout aura-callout-danger" role="alert">{error}</p>}
      <div className="profile-actions">
        <Link to="/" className="aura-btn aura-btn-secondary">Hủy</Link>
        <button className="aura-btn aura-btn-primary" type="submit" disabled={saving || unconfirmed}>{saving ? 'Đang gửi…' : 'Gửi đăng ký'}</button>
      </div>
    </form>}
  </WorkspaceShell>
}
export default function ClinicRegistrationPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <Registration key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`} context={state.context} />
}
