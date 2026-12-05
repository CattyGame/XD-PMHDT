import { useEffect, useRef, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { acceptClinicInvitation, getActorClinics, type ClinicInfo } from '../api/clinicManagement'
import type { BackendContext } from '../api/backendContext'
import { AnalysisResultError } from '../api/analysisResult'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'

function InvitationForm({ context, membershipId }: { context: BackendContext; membershipId: string }) {
  const [id, setId] = useState(membershipId)
  const [token, setToken] = useState('')
  const [busy, setBusy] = useState(false)
  const [accepted, setAccepted] = useState(false)
  const [error, setError] = useState('')
  const [clinics, setClinics] = useState<readonly ClinicInfo[]>([])
  const request = useRef<AbortController | null>(null)
  useEffect(() => () => request.current?.abort(), [])

  async function accept(event: React.FormEvent) {
    event.preventDefault()
    request.current?.abort()
    const controller = new AbortController()
    request.current = controller
    setBusy(true)
    setError('')
    try {
      await acceptClinicInvitation(context, id.trim(), token, controller.signal)
      if (controller.signal.aborted) return
      setAccepted(true)
      setToken('')
      const items = await getActorClinics(context, controller.signal)
      if (!controller.signal.aborted) setClinics(items)
    } catch (cause) {
      if (!controller.signal.aborted) {
        setError(
          cause instanceof AnalysisResultError
            ? `Không thể hoàn tất: ${cause.code}. Kiểm tra email đã xác minh, mã lời mời và hạn 72 giờ.`
            : 'Không thể tải dữ liệu. Vui lòng thử lại.',
        )
      }
    } finally {
      if (!controller.signal.aborted) setBusy(false)
    }
  }

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Chấp nhận lời mời phòng khám' }]}
      title="Chấp nhận lời mời phòng khám"
      subtitle="Đăng nhập bằng đúng email đã được mời và đã xác minh. Lời mời dùng một lần, có hiệu lực 72 giờ."
    >
      <section className="aura-card" style={{ maxWidth: 580 }}>
        {error && (
          <p role="alert" className="aura-callout aura-callout-danger" style={{ marginBottom: 16 }}>
            <AuraIcon name="alert" size={18} />
            <span>{error}</span>
          </p>
        )}

        {accepted ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            <p role="status" className="aura-callout aura-callout-success">
              <AuraIcon name="check" size={18} />
              <span>Đã chấp nhận lời mời.</span>
            </p>
            {clinics.length > 0 && (
              <div>
                <h2 style={{ margin: '0 0 8px', fontSize: '1rem' }}>Phòng khám được cấp quyền</h2>
                <ul style={{ margin: 0, paddingLeft: 20 }}>
                  {clinics.map((clinic) => (
                    <li key={clinic.clinicId}>{clinic.clinicName}</li>
                  ))}
                </ul>
              </div>
            )}
            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
              <Link to="/clinics/patients" className="aura-btn aura-btn-primary">
                Mở danh bạ phòng khám
              </Link>
              <Link to="/" className="aura-btn aura-btn-secondary">
                Về trang chủ
              </Link>
            </div>
          </div>
        ) : (
          <form onSubmit={accept} style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
            <div>
              <label
                htmlFor="invitation-membership-id"
                style={{ display: 'block', marginBottom: 6, fontSize: '0.86rem', fontWeight: 650 }}
              >
                Mã thành viên lời mời
              </label>
              <input
                id="invitation-membership-id"
                required
                value={id}
                onChange={(event) => setId(event.target.value)}
                disabled={busy}
                placeholder="UUID mã thành viên lời mời"
                style={{
                  width: '100%',
                  minHeight: 44,
                  padding: '9px 12px',
                  border: '1px solid var(--color-border-strong)',
                  borderRadius: 'var(--radius-control)',
                }}
              />
            </div>

            <div>
              <label
                htmlFor="invitation-token"
                style={{ display: 'block', marginBottom: 6, fontSize: '0.86rem', fontWeight: 650 }}
              >
                Token lời mời
              </label>
              <input
                id="invitation-token"
                required
                type="password"
                autoComplete="off"
                value={token}
                onChange={(event) => setToken(event.target.value)}
                disabled={busy}
                placeholder="Nhập mã token một lần"
                style={{
                  width: '100%',
                  minHeight: 44,
                  padding: '9px 12px',
                  border: '1px solid var(--color-border-strong)',
                  borderRadius: 'var(--radius-control)',
                }}
              />
            </div>

            <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap' }}>
              <button type="submit" className="aura-btn aura-btn-primary" disabled={busy}>
                {busy ? 'Đang xác nhận…' : 'Chấp nhận lời mời'}
              </button>
              <Link to="/" className="aura-btn aura-btn-ghost">
                Về trang chủ
              </Link>
            </div>
          </form>
        )}
      </section>
    </WorkspaceShell>
  )
}

export default function ClinicInvitationPage() {
  const { state } = useBackendSession()
  const { membershipId = '' } = useParams()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <InvitationForm
      key={`${state.context.accountId}:${state.context.firebaseUid}:${membershipId}`}
      context={state.context}
      membershipId={membershipId}
    />
  )
}
