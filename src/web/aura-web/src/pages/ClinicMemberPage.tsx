import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import {
  getActorClinics,
  getClinicMembers,
  inviteClinicMember,
  revokeClinicMember,
  type ClinicInfo,
  type ClinicMember,
  type ClinicInvitationResult,
} from '../api/clinicManagement'
import { AnalysisResultError } from '../api/analysisResult'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './ClinicMemberPage.css'

function ClinicMemberContent({ context }: { context: BackendContext }) {
  const [clinics, setClinics] = useState<readonly ClinicInfo[]>([])
  const [clinicAccess, setClinicAccess] = useState<boolean | null>(null)
  const [selectedClinicId, setSelectedClinicId] = useState<string>('')
  const [members, setMembers] = useState<readonly ClinicMember[]>([])
  const [statusFilter, setStatusFilter] = useState<string>('ALL')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string>('')
  const [successMsg, setSuccessMsg] = useState<string>('')
  const [reloadTrigger, setReloadTrigger] = useState(0)

  const [showInviteModal, setShowInviteModal] = useState(false)
  const [inviteEmail, setInviteEmail] = useState('')
  const [inviteRole, setInviteRole] = useState<'DOCTOR' | 'STAFF'>('DOCTOR')
  const [inviting, setInviting] = useState(false)
  const [lastInvitation, setLastInvitation] = useState<ClinicInvitationResult | null>(null)
  const scope = useRef(new AbortController())

  function selectClinic(clinicId: string) {
    scope.current.abort()
    scope.current = new AbortController()
    setSelectedClinicId(clinicId)
    setMembers([])
    setLastInvitation(null)
    setShowInviteModal(false)
    setInviteEmail('')
    setInviteRole('DOCTOR')
    setInviting(false)
    setError('')
    setSuccessMsg('')
    setLoading(true)
  }
  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => controller.abort()
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    getActorClinics(context, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return
        setClinics(items)
        setClinicAccess(items.some(clinic => clinic.status === 'ACTIVE'))
        if (items.length > 0) {
          selectClinic(items[0].clinicId)
        } else {
          setLoading(false)
        }
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          setClinicAccess(false)
          setError(
            err instanceof AnalysisResultError && err.status === 403
              ? 'Bạn không có quyền truy cập quản lý phòng khám này.'
              : 'Không thể tải danh sách phòng khám.',
          )
          setLoading(false)
        }
      })

    return () => controller.abort()
  }, [context])

  useEffect(() => {
    if (!selectedClinicId) return
    const controller = new AbortController()
    const apiStatus = statusFilter === 'ALL' ? undefined : statusFilter

    getClinicMembers(context, selectedClinicId, controller.signal, apiStatus)
      .then((items) => {
        if (!controller.signal.aborted) {
          setMembers(items)
          setError('')
        }
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          setMembers([])
          setError(
            err instanceof AnalysisResultError && err.status === 403
              ? 'Bạn không có quyền xem thành viên của phòng khám này.'
              : 'Không thể tải danh sách thành viên.',
          )
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [context, selectedClinicId, statusFilter, reloadTrigger])

  const handleInvite = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!inviteEmail.trim() || !selectedClinicId) return
    setInviting(true)
    setError('')
    setSuccessMsg('')
    const signal = scope.current.signal
    try {
      const result = await inviteClinicMember(
        context,
        selectedClinicId,
        inviteEmail.trim(),
        inviteRole,
        signal,
      )
      if (signal.aborted) return
      setLastInvitation(result)
      setSuccessMsg(`Đã gửi lời mời thành công đến ${result.email}!`)
      setInviteEmail('')
      setReloadTrigger((v) => v + 1)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError) {
        if (err.status === 409) {
          setError('Thành viên này đã tồn tại hoặc đã tham gia phòng khám.')
        } else if (err.status === 403) {
          setError('Bạn không có quyền mời thành viên cho phòng khám này.')
        } else {
          setError('Không thể gửi lời mời. Vui lòng kiểm tra lại email.')
        }
      } else {
        setError('Lỗi kết nối khi gửi lời mời.')
      }
    } finally {
      if (!signal.aborted) setInviting(false)
    }
  }

  const handleRevoke = async (member: ClinicMember) => {
    if (!selectedClinicId || !member.accountId) return
    if (member.accountId === context.accountId) {
      alert('Bạn không thể tự thu hồi quyền của chính mình.')
      return
    }
    const confirmed = window.confirm(
      `Bạn có chắc chắn muốn thu hồi quyền truy cập của ${member.displayName || member.invitedEmail || 'thành viên này'}?`,
    )
    if (!confirmed) return

    setLoading(true)
    setError('')
    setSuccessMsg('')
    const signal = scope.current.signal
    try {
      await revokeClinicMember(context, selectedClinicId, member.accountId, signal)
      if (signal.aborted) return
      setSuccessMsg('Đã thu hồi quyền truy cập thành công!')
      setReloadTrigger((v) => v + 1)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.status === 400) {
        setError('Không thể thu hồi quyền quản trị viên duy nhất của phòng khám.')
      } else {
        setError('Không thể thu hồi quyền thành viên.')
      }
    } finally {
      if (!signal.aborted) setLoading(false)
    }
  }

  const currentClinic = clinics.find((c) => c.clinicId === selectedClinicId)
  const isClinicAdmin = currentClinic?.role === 'CLINIC_ADMIN'

  return (
    <WorkspaceShell
      hasClinicAccess={clinicAccess}
      context={context}
      tone="clinic"
      wide
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Thành viên phòng khám' }]}
      title="Quản lý Thành viên Phòng khám"
      subtitle="Quản lý bác sĩ và nhân viên thuộc phạm vi phòng khám. Chỉ quản trị viên phòng khám được mời hoặc thu hồi thành viên."
      actions={
        isClinicAdmin ? (
          <button
            type="button"
            className="aura-btn aura-btn-primary"
            onClick={() => {
              setShowInviteModal(true)
              setLastInvitation(null)
            }}
          >
            + Mời Bác sĩ / Nhân viên
          </button>
        ) : undefined
      }
    >
      <div className="clinic-member-stack">
        {error && (
          <div className="aura-callout aura-callout-danger" role="alert">
            <AuraIcon name="alert" size={18} />
            <span>{error}</span>
          </div>
        )}
        {successMsg && (
          <div className="aura-callout aura-callout-success" role="status">
            <AuraIcon name="check" size={18} />
            <span>{successMsg}</span>
          </div>
        )}

        <section className="aura-card clinic-member-controls">
          <div className="clinic-selector-bar">
            <label htmlFor="clinic-select">Chọn Phòng khám:</label>
            <select
              id="clinic-select"
              value={selectedClinicId}
              onChange={(e) => selectClinic(e.target.value)}
              disabled={loading || clinics.length === 0}
            >
              {clinics.map((c) => (
                <option key={c.clinicId} value={c.clinicId}>
                  {c.clinicName} ({c.role})
                </option>
              ))}
            </select>
            {currentClinic && (
              <span className="aura-badge aura-badge-info">
                Vai trò của bạn: {currentClinic.role}
              </span>
            )}
          </div>

          <div className="clinic-filter-group" role="group" aria-label="Lọc trạng thái thành viên">
            {['ALL', 'ACTIVE', 'INVITED', 'REVOKED'].map((filter) => (
              <button
                key={filter}
                type="button"
                className={`filter-btn ${statusFilter === filter ? 'active' : ''}`}
                onClick={() => {
                  setLoading(true)
                  setStatusFilter(filter)
                }}
              >
                {filter === 'ALL'
                  ? 'Tất cả'
                  : filter === 'ACTIVE'
                    ? 'Hoạt động'
                    : filter === 'INVITED'
                      ? 'Đang mời'
                      : 'Đã thu hồi'}
              </button>
            ))}
          </div>
        </section>

        {lastInvitation && (
          <div className="token-copy-box">
            <p style={{ margin: '0 0 6px 0', fontWeight: 700, color: 'var(--color-success)' }}>
              Lời mời đã tạo cho <code>{lastInvitation.email}</code> (Vai trò: {lastInvitation.role}):
            </p>
            <p style={{ margin: '0 0 6px 0' }}>
              Mã Token kích hoạt: <code>{lastInvitation.token}</code>
            </p>
            <small style={{ color: 'var(--color-muted)' }}>
              <Link to={`/clinics/invitations/${lastInvitation.membershipId}`}>Mở trang chấp nhận lời mời</Link>. Bác sĩ đăng nhập bằng tài khoản Google có email trên và nhập token để kích hoạt ngữ cảnh phòng khám.
            </small>
          </div>
        )}

        {/* Never convert an API/403 error into an empty list */}
        {!error && (
          <section className="aura-card" style={{ padding: 0, overflow: 'hidden' }}>
            <div className="member-table-container">
              <table className="member-table" aria-label="Bảng thành viên phòng khám">
                <thead>
                  <tr>
                    <th>Họ và Tên / Email</th>
                    <th>Vai trò</th>
                    <th>Trạng thái</th>
                    <th>Ngày tham gia</th>
                    <th>Hành động</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && members.length === 0 ? (
                    <tr>
                      <td colSpan={5} style={{ textAlign: 'center', padding: '28px', color: 'var(--color-muted)' }}>
                        Đang tải danh sách thành viên...
                      </td>
                    </tr>
                  ) : members.length === 0 ? (
                    <tr>
                      <td colSpan={5} style={{ textAlign: 'center', padding: '28px', color: 'var(--color-muted)' }}>
                        Chưa có thành viên nào phù hợp với bộ lọc.
                      </td>
                    </tr>
                  ) : (
                    members.map((member) => (
                      <tr key={member.membershipId}>
                        <td>
                          <strong>{member.displayName || member.invitedEmail || 'Chưa cập nhật tên'}</strong>
                          {member.invitedEmail && member.displayName && (
                            <div style={{ fontSize: '0.78rem', color: 'var(--color-muted)' }}>
                              {member.invitedEmail}
                            </div>
                          )}
                        </td>
                        <td>
                          <span
                            className={`aura-badge ${
                              member.role === 'CLINIC_ADMIN'
                                ? 'aura-badge-info'
                                : member.role === 'DOCTOR'
                                  ? 'aura-badge-success'
                                  : 'aura-badge-neutral'
                            }`}
                          >
                            {member.role === 'CLINIC_ADMIN'
                              ? 'Quản trị phòng khám'
                              : member.role === 'DOCTOR'
                                ? 'Bác sĩ'
                                : 'Nhân viên'}
                          </span>
                        </td>
                        <td>
                          <span
                            className={`aura-badge ${
                              member.status === 'ACTIVE'
                                ? 'aura-badge-success'
                                : member.status === 'INVITED'
                                  ? 'aura-badge-warning'
                                  : 'aura-badge-danger'
                            }`}
                          >
                            {member.status === 'ACTIVE'
                              ? 'Hoạt động'
                              : member.status === 'INVITED'
                                ? 'Đã gửi lời mời'
                                : 'Đã thu hồi'}
                          </span>
                        </td>
                        <td>
                          {member.createdAt ? new Date(member.createdAt).toLocaleDateString('vi-VN') : '—'}
                        </td>
                        <td>
                          {isClinicAdmin && member.status === 'ACTIVE' && member.accountId !== context.accountId && (
                            <button
                              type="button"
                              className="aura-btn aura-btn-danger"
                              style={{ minHeight: 34, padding: '5px 12px', fontSize: '0.8rem' }}
                              onClick={() => handleRevoke(member)}
                            >
                              Thu hồi
                            </button>
                          )}
                          {member.status === 'INVITED' && member.invitationToken && (
                            <span style={{ fontSize: '0.78rem', color: 'var(--color-muted)' }}>
                              Token: <code>{member.invitationToken.slice(0, 8)}...</code>
                            </span>
                          )}
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
          </section>
        )}

        {showInviteModal && (
          <div className="invite-modal-overlay">
            <div className="invite-modal">
              <h2>Mời Bác sĩ / Nhân viên vào Phòng khám</h2>
              <form onSubmit={handleInvite}>
                <div className="form-group">
                  <label htmlFor="invite-email">Email tài khoản Google / Firebase:</label>
                  <input
                    id="invite-email"
                    type="email"
                    required
                    placeholder="bacsi@phongkham.vn"
                    value={inviteEmail}
                    onChange={(e) => setInviteEmail(e.target.value)}
                  />
                </div>

                <div className="form-group">
                  <label htmlFor="invite-role">Vai trò đảm nhiệm:</label>
                  <select
                    id="invite-role"
                    value={inviteRole}
                    onChange={(e) => setInviteRole(e.target.value as 'DOCTOR' | 'STAFF')}
                  >
                    <option value="DOCTOR">Bác sĩ chẩn đoán (Doctor)</option>
                    <option value="STAFF">Kỹ thuật viên / Nhân viên (Staff)</option>
                  </select>
                </div>

                <div className="modal-actions">
                  <button
                    type="button"
                    className="aura-btn aura-btn-secondary"
                    onClick={() => setShowInviteModal(false)}
                    disabled={inviting}
                  >
                    Đóng
                  </button>
                  <button type="submit" className="aura-btn aura-btn-primary" disabled={inviting}>
                    {inviting ? 'Đang gửi...' : 'Gửi lời mời'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}
      </div>
    </WorkspaceShell>
  )
}

export default function ClinicMemberPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <ClinicMemberContent
      key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`}
      context={state.context}
    />
  )
}
