import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { AnalysisResultError } from '../api/analysisResult'
import { formatGlobalRole } from '../api/adminManagement'
import {
  createPrivacyRequest,
  downloadPrivacyExport,
  getMyProfile,
  getPrivacyRequest,
  updateMyProfile,
  validateProfileDraft,
  validateMedicalDetails,
  type MedicalDetails,
  type PrivacyReceipt,
  type PrivacyRequestKind,
  type UserProfile,
} from '../api/profile'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './ProfilePage.css'

const emptyMedical: MedicalDetails = { dateOfBirth: null, gender: null, medicalHistory: null }

function ProfileContent({ context }: { context: BackendContext }) {
  const [profile, setProfile] = useState<UserProfile | null>(null)
  const [displayName, setDisplayName] = useState('')
  const [phone, setPhone] = useState('')
  const [medical, setMedical] = useState<MedicalDetails>(emptyMedical)
  const [medicalDirty, setMedicalDirty] = useState(false)
  const [today] = useState(() => new Date().toISOString().slice(0, 10))
  const scope = useRef(new AbortController())
  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => controller.abort()
  }, [])
  function editMedical(value: MedicalDetails) { setMedical(value); setMedicalDirty(true) }
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [conflictError, setConflictError] = useState('')
  const [successMsg, setSuccessMsg] = useState('')
  const [reloadTick, setReloadTick] = useState(0)
  const [privacyKind, setPrivacyKind] = useState<PrivacyRequestKind>('ACCESS_EXPORT')
  const [privacyReason, setPrivacyReason] = useState('')
  const [privacySubmitting, setPrivacySubmitting] = useState(false)
  const [eraseConfirmed, setEraseConfirmed] = useState(false)
  const [privacyReceipt, setPrivacyReceipt] = useState<PrivacyReceipt | null>(null)
  const [privacyReceiptKind, setPrivacyReceiptKind] = useState<PrivacyRequestKind | null>(null)
  const [privacyError, setPrivacyError] = useState('')

  const triggerReload = useCallback(() => {
    setLoading(true)
    setError('')
    setConflictError('')
    setReloadTick((prev) => prev + 1)
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    getMyProfile(context, controller.signal)
      .then((loaded) => {
        if (controller.signal.aborted) return
        setProfile(loaded)
        setDisplayName(loaded.displayName)
        setPhone(loaded.phone ?? '')
        setMedical(loaded.medicalDetails ?? emptyMedical)
        setMedicalDirty(false)
        setError('')
        setConflictError('')
      })
      .catch((err) => {
        if (controller.signal.aborted) return
        if (err instanceof AnalysisResultError) {
          setError(
            err.status === 401
              ? 'Phiên đăng nhập đã hết hạn hoặc thay đổi. Vui lòng đăng nhập lại.'
              : `Không thể tải hồ sơ cá nhân (${err.code}).`,
          )
        } else {
          setError('Không thể tải hồ sơ cá nhân.')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [context, reloadTick])

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (!profile || saving) return

    setError('')
    setConflictError('')
    setSuccessMsg('')

    const validationError = validateProfileDraft(displayName, phone) || (medicalDirty ? validateMedicalDetails(medical) : null)
    if (validationError) {
      setError(validationError)
      return
    }

    setSaving(true)
    const signal = scope.current.signal
    try {
      const updated = await updateMyProfile(context, {
        displayName,
        phone: phone.trim() ? phone.trim() : null,
        expectedVersion: profile.profileVersion,
        ...(medicalDirty ? { medicalDetails: medical } : {}),
      }, signal)
      if (signal.aborted) return
      setProfile(updated)
      setDisplayName(updated.displayName)
      setPhone(updated.phone ?? '')
      setMedical(updated.medicalDetails ?? emptyMedical)
      setMedicalDirty(false)
      setSuccessMsg(`Đã cập nhật hồ sơ (phiên bản v${updated.profileVersion}).`)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.status === 409) {
        setConflictError(
          'Hồ sơ đã được cập nhật ở phiên khác (409). Vui lòng tải lại dữ liệu mới nhất trước khi lưu.',
        )
      } else if (err instanceof AnalysisResultError && err.status === 400) {
        setError('Thông tin hồ sơ không hợp lệ. Vui lòng kiểm tra lại tên hiển thị và số điện thoại.')
      } else if (err instanceof AnalysisResultError && err.status === 401) {
        setError('Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.')
      } else {
        setError('Không thể lưu thay đổi hồ sơ. Vui lòng thử lại.')
      }
    } finally {
      if (!signal.aborted) setSaving(false)
    }
  }

  async function handlePrivacySubmit(event: FormEvent) {
    event.preventDefault()
    if (privacySubmitting || (privacyKind === 'ERASE' && !eraseConfirmed)) return
    setPrivacyError('')
    const cleanReason = privacyReason.trim()
    if (!cleanReason || cleanReason.length > 1000) {
      setPrivacyError('Vui lòng nhập lý do từ 1 đến 1000 ký tự.')
      return
    }
    setPrivacySubmitting(true)
    const signal = scope.current.signal
    try {
      const receipt = await createPrivacyRequest(
        context,
        privacyKind,
        cleanReason,
        typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function' ? crypto.randomUUID() : undefined,
        signal,
      )
      if (signal.aborted) return
      setPrivacyReceipt(receipt)
      setPrivacyReceiptKind(privacyKind)
      setEraseConfirmed(false)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.status === 409) {
        setPrivacyError('Xung đột yêu cầu quyền riêng tư (409). Vui lòng thử lại với khóa mới.')
      } else {
        setPrivacyError('Không thể gửi yêu cầu quyền riêng tư.')
      }
    } finally {
      if (!signal.aborted) setPrivacySubmitting(false)
    }
  }

  async function handleRefreshPrivacyStatus() {
    if (!privacyReceipt || privacySubmitting) return
    setPrivacyError('')
    setPrivacySubmitting(true)
    const signal = scope.current.signal
    try {
      const updated = await getPrivacyRequest(context, privacyReceipt.requestId, signal)
      if (!signal.aborted) setPrivacyReceipt(updated)
    } catch {
      if (!signal.aborted) setPrivacyError('Không thể cập nhật trạng thái yêu cầu quyền riêng tư.')
    } finally {
      if (!signal.aborted) setPrivacySubmitting(false)
    }
  }

  async function handleDownloadPrivacyExport() {
    if (!privacyReceipt || privacySubmitting) return
    setPrivacyError('')
    setPrivacySubmitting(true)
    const signal = scope.current.signal
    try {
      const blob = await downloadPrivacyExport(context, privacyReceipt.requestId, signal)
      if (signal.aborted) return
      const url = URL.createObjectURL(blob)
      const link = document.createElement('a')
      link.href = url
      link.download = `aura-privacy-export-${privacyReceipt.requestId}.json`
      document.body.appendChild(link)
      link.click()
      link.remove()
      URL.revokeObjectURL(url)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.status === 404) {
        setPrivacyError('Gói xuất dữ liệu đã hết hạn lưu giữ hoặc đã bị xóa.')
      } else if (err instanceof AnalysisResultError && err.status === 409) {
        setPrivacyError('Gói xuất dữ liệu chưa sẵn sàng.')
      } else {
        setPrivacyError('Không thể tải xuống gói dữ liệu cá nhân.')
      }
    } finally {
      if (!signal.aborted) setPrivacySubmitting(false)
    }
  }

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Hồ sơ cá nhân' }]}
      title="Hồ sơ cá nhân"
      subtitle="Quản lý thông tin tự phục vụ. Vai trò và phạm vi tenant được quản trị viên hệ thống quản lý, không thể tự chỉnh sửa."
      actions={
        <button
          type="button"
          className="aura-btn aura-btn-secondary"
          onClick={triggerReload}
          disabled={loading || saving}
        >
          <AuraIcon name="refresh" size={15} /> Làm mới
        </button>
      }
    >
      <div className="profile-page-inner">
        {error && (
          <div role="alert" className="aura-callout aura-callout-danger">
            <AuraIcon name="alert" size={18} />
            <span>{error}</span>
          </div>
        )}

        {conflictError && (
          <div role="alert" className="aura-callout aura-callout-warning profile-conflict-bar">
            <span>{conflictError}</span>
            <button type="button" className="aura-btn aura-btn-secondary" onClick={triggerReload} disabled={loading}>
              Tải lại hồ sơ mới nhất
            </button>
          </div>
        )}

        {successMsg && (
          <div role="status" className="aura-callout aura-callout-success">
            <AuraIcon name="check" size={18} />
            <span>{successMsg}</span>
          </div>
        )}

        {loading && !profile ? (
          <p className="aura-callout aura-callout-info">Đang tải hồ sơ cá nhân...</p>
        ) : (
          profile && (
            <div className="profile-grid">
              <section className="aura-card profile-card" aria-labelledby="profile-edit-title">
                <h2 id="profile-edit-title">Cập nhật thông tin cá nhân</h2>
                <form onSubmit={(e) => void handleSubmit(e)} className="profile-form" noValidate>
                  <div className="profile-field">
                    <label htmlFor="profile-display-name">Tên hiển thị *</label>
                    <input
                      id="profile-display-name"
                      type="text"
                      maxLength={120}
                      required
                      value={displayName}
                      disabled={saving || Boolean(conflictError)}
                      onChange={(e) => setDisplayName(e.target.value)}
                    />
                  </div>
                  <div className="profile-field">
                    <label htmlFor="profile-phone">Số điện thoại</label>
                    <input
                      id="profile-phone"
                      type="tel"
                      maxLength={32}
                      placeholder="Ví dụ: +84 901234567"
                      value={phone}
                      disabled={saving || Boolean(conflictError)}
                      onChange={(e) => setPhone(e.target.value)}
                    />
                  </div>
                  {profile.patientId && profile.medicalDetails !== undefined && <fieldset className="profile-medical" disabled={saving || Boolean(conflictError)}>
                  <legend>Thông tin y tế tự khai</legend>
                  <p>Thông tin do bạn cung cấp, chưa được bác sĩ xác nhận. Không thay đổi hồ sơ bệnh án phòng khám.</p>
                  <div className="profile-field-grid">
                  <div className="profile-field"><label htmlFor="profile-dob">Ngày sinh (tự khai)</label>
                    <input id="profile-dob" type="date" min="1900-01-01" max={today}
                      value={medical.dateOfBirth ?? ''} onChange={event => editMedical({ ...medical, dateOfBirth: event.target.value || null })} /></div>
                  <div className="profile-field"><label htmlFor="profile-gender">Giới tính (tự khai)</label>
                    <select id="profile-gender" value={medical.gender ?? ''}
                      onChange={event => editMedical({ ...medical, gender: (event.target.value || null) as MedicalDetails['gender'] })}>
                      <option value="">Chưa khai báo</option><option value="MALE">Nam</option><option value="FEMALE">Nữ</option>
                      <option value="OTHER">Khác</option><option value="UNKNOWN">Không xác định</option>
                    </select></div>
                  </div>
                  <label><input type="checkbox" checked={medical.medicalHistory !== null} onChange={event => editMedical({ ...medical,
                    medicalHistory: event.target.checked ? { hasDiabetes: null, hasHypertension: null, notes: null, otherConditions: null } : null })} /> Khai báo tiền sử bệnh</label>
                  {medical.medicalHistory && <div className="profile-field-grid">
                    {([['hasDiabetes', 'Đái tháo đường (tự khai)'], ['hasHypertension', 'Tăng huyết áp (tự khai)']] as const).map(([field, label]) =>
                      <div className="profile-field" key={field}><label htmlFor={`profile-${field}`}>{label}</label>
                        <select id={`profile-${field}`} value={medical.medicalHistory![field] === null ? 'unknown' : medical.medicalHistory![field] ? 'yes' : 'no'}
                          onChange={event => editMedical({ ...medical, medicalHistory: { ...medical.medicalHistory!, [field]: event.target.value === 'unknown' ? null : event.target.value === 'yes' } })}>
                          <option value="unknown">Chưa rõ</option><option value="yes">Có</option><option value="no">Không</option>
                        </select></div>)}
                    {([['notes', 'Ghi chú (tự khai)'], ['otherConditions', 'Bệnh khác (tự khai)']] as const).map(([field, label]) => <div className="profile-field" key={field}>
                      <label htmlFor={`profile-${field}`}>{label}</label><textarea id={`profile-${field}`} maxLength={2000} value={medical.medicalHistory![field] ?? ''}
                        onChange={event => editMedical({ ...medical, medicalHistory: { ...medical.medicalHistory!, [field]: event.target.value || null } })} />
                    </div>)}
                  </div>}
                </fieldset>}
                {profile.patientId && profile.medicalDetails === undefined && <p className="profile-subtitle">
                  Môi trường hiện tại chưa hỗ trợ lưu thông tin y tế tự khai.
                </p>}
                <div className="profile-actions">
                    <button
                      type="submit"
                      className="aura-btn aura-btn-primary"
                      disabled={saving || Boolean(conflictError)}
                    >
                      {saving ? 'Đang lưu...' : 'Lưu thay đổi'}
                    </button>
                  </div>
                </form>
              </section>

              <details className="aura-card profile-card profile-identity">
                <summary>Định danh kỹ thuật và quyền hạn (chỉ đọc)</summary>
                <dl className="profile-dl">
                  <div><dt>Account ID (Tài khoản)</dt><dd><code>{profile.accountId}</code></dd></div>
                  <div><dt>Patient ID (Hồ sơ bệnh nhân)</dt><dd><code>{profile.patientId ?? 'Chưa cấp'}</code></dd></div>
                  <div><dt>Personal Tenant ID</dt><dd><code>{profile.personalTenantId ?? '—'}</code></dd></div>
                  <div><dt>Email xác thực</dt><dd>{profile.email ?? 'Chưa có email'}</dd></div>
                  <div><dt>Vai trò hiện tại</dt><dd>{context.roles.map(formatGlobalRole).join(', ')}</dd></div>
                  <div><dt>Phiên bản hồ sơ (ETag)</dt><dd>v{profile.profileVersion}</dd></div>
                </dl>
              </details>

              <section className="aura-card profile-card profile-privacy-card" aria-labelledby="profile-privacy-title">
                <h2 id="profile-privacy-title">Quyền riêng tư &amp; Dữ liệu cá nhân</h2>
                <p className="profile-subtitle">
                  Xuất dữ liệu hoặc yêu cầu xóa dữ liệu thuộc tài khoản của chính bạn. Lưu ý: tính năng này không phải chứng nhận tuân thủ pháp lý HIPAA/GDPR.
                </p>
                {privacyError && (
                  <div role="alert" className="aura-callout aura-callout-danger">
                    {privacyError}
                  </div>
                )}
                <form onSubmit={(e) => void handlePrivacySubmit(e)} className="profile-form" noValidate>
                  <div className="profile-privacy-row">
                    <div className="profile-field">
                      <label htmlFor="privacy-kind">Loại yêu cầu</label>
                      <select
                        id="privacy-kind"
                        value={privacyKind}
                        disabled={privacySubmitting}
                        onChange={(e) => { setPrivacyKind(e.target.value as PrivacyRequestKind); setEraseConfirmed(false) }}
                      >
                        <option value="ACCESS_EXPORT">Xuất dữ liệu cá nhân (ACCESS_EXPORT)</option>
                        <option value="ERASE">Yêu cầu xóa dữ liệu (ERASE)</option>
                      </select>
                    </div>
                    <div className="profile-field">
                      <label htmlFor="privacy-reason">Lý do yêu cầu *</label>
                      <input
                        id="privacy-reason"
                        type="text"
                        maxLength={1000}
                        placeholder="Ví dụ: Tải bản sao dữ liệu cá nhân"
                        value={privacyReason}
                        disabled={privacySubmitting}
                        onChange={(e) => setPrivacyReason(e.target.value)}
                      />
                    </div>
                  </div>
                  {privacyKind === 'ERASE' && <label className="aura-callout aura-callout-danger profile-erase-confirm">
                    <input type="checkbox" checked={eraseConfirmed} disabled={privacySubmitting}
                      onChange={event => setEraseConfirmed(event.target.checked)} />
                    <span>Tôi xác nhận yêu cầu xóa dữ liệu của tài khoản này. Dữ liệu đã xóa có thể không khôi phục được.</span>
                  </label>}
                  <div className="profile-actions">
                    <button type="submit" className={`aura-btn ${privacyKind === 'ERASE' ? 'aura-btn-danger' : 'aura-btn-secondary'}`}
                      disabled={privacySubmitting || (privacyKind === 'ERASE' && !eraseConfirmed)}>
                      {privacySubmitting ? 'Đang xử lý...' : 'Gửi yêu cầu quyền riêng tư'}
                    </button>
                  </div>
                </form>

                {privacyReceipt && (
                  <div role="status" className="aura-callout aura-callout-success profile-receipt">
                    <div>
                      Mã yêu cầu: <code>{privacyReceipt.requestId}</code> — Trạng thái:{' '}
                      <strong>{privacyReceipt.status}</strong>
                    </div>
                    {privacyReceipt.retentionReasons.length > 0 && (
                      <div>Lý do lưu giữ (retention): {privacyReceipt.retentionReasons.join(', ')}</div>
                    )}
                    <div className="profile-receipt-actions">
                      <button
                        type="button"
                        className="aura-btn aura-btn-secondary"
                        onClick={() => void handleRefreshPrivacyStatus()}
                        disabled={privacySubmitting}
                      >
                        Kiểm tra trạng thái
                      </button>
                      {privacyReceiptKind === 'ACCESS_EXPORT' &&
                        (privacyReceipt.status === 'COMPLETED' || privacyReceipt.status === 'PARTIAL') && (
                          <button
                            type="button"
                            className="aura-btn aura-btn-primary"
                            onClick={() => void handleDownloadPrivacyExport()}
                            disabled={privacySubmitting}
                          >
                            Tải gói dữ liệu (.json)
                          </button>
                        )}
                    </div>
                  </div>
                )}
              </section>
            </div>
          )
        )}
      </div>
    </WorkspaceShell>
  )
}

export default function ProfilePage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <ProfileContent key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`} context={state.context} />
}
