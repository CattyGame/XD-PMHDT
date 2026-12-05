import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import { canUploadPersonal } from '../api/analysisUpload'
import type { BackendContext } from '../api/backendContext'
import { getBillingWallet, type BillingWallet } from '../api/billing'
import { getInboxPage, getUnreadCount, type InboxNotification } from '../api/notificationInbox'
import { listConsultations, type Consultation } from '../api/consultations'
import { getUploadClinics, type UploadClinic } from '../api/clinicUpload'
import { getFirebaseAuth } from '../firebase/config'
import { ROLE_LABELS } from '../routes/roles'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon, { type AuraIconName } from '../components/common/AuraIcons'
import './SessionHomePage.css'

type WorkspaceLink = {
  to: string
  title: string
  detail: string
  icon: AuraIconName
  tag?: string
}

type LiveMetric<T> =
  | { kind: 'idle' }
  | { kind: 'loading' }
  | { kind: 'ready'; value: T }
  | { kind: 'unavailable'; reason: string }

const clinicalLinks: WorkspaceLink[] = [
  { to: '/clinic-upload', title: 'Tải ảnh phòng khám', detail: 'Gửi nhiều ảnh và gắn ảnh với đúng hồ sơ bệnh nhân.', icon: 'upload' },
  { to: '/clinics/patients', title: 'Bệnh nhân phòng khám', detail: 'Mở danh bạ, lịch sử phân tích và báo cáo trong phạm vi được cấp.', icon: 'users' },
  { to: '/clinics/members', title: 'Thành viên phòng khám', detail: 'Xem và quản lý thành viên theo quyền.', icon: 'building' },
  { to: '/campaigns', title: 'Chiến dịch tầm soát', detail: 'Theo dõi hoạt động của các chiến dịch phòng khám.', icon: 'campaign' },
  { to: '/clinics/analytics', title: 'Tổng quan phòng khám', detail: 'Theo dõi số liệu tổng hợp trong phạm vi phòng khám.', icon: 'chart' },
]

const adminModuleLinks: WorkspaceLink[] = [
  { to: '/admin/dashboard', title: 'Tổng quan phân tích & tài chính', detail: 'Theo dõi tổng ca phân tích, kết luận bác sĩ và tổng hợp doanh thu theo khoảng ngày.', icon: 'chart', tag: 'Portal' },
  { to: '/admin', title: 'Duyệt cơ sở y tế & tài khoản', detail: 'Phê duyệt phòng khám mới, cấp quyền bác sĩ, khóa/mở tài khoản và xem kiểm toán.', icon: 'shield', tag: 'Core' },
  { to: '/admin/accounts', title: 'Quản lý tài khoản', detail: 'Cập nhật trạng thái, vai trò hệ thống và quyền chuyên môn bác sĩ.', icon: 'users' },
  { to: '/admin/clinics', title: 'Quản lý phòng khám', detail: 'Kiểm soát vòng đời cơ sở y tế: chờ duyệt, hoạt động, tạm ngưng hoặc từ chối.', icon: 'building' },
  { to: '/admin/catalog', title: 'Danh mục gói khám & giá', detail: 'Tạo gói credit, phát hành phiên bản giá mới và ngừng bán gói cũ.', icon: 'credit' },
  { to: '/admin/ai', title: 'Cấu hình mô hình AI', detail: 'Quản lý manifest mô hình và mã băm cấu hình ngưỡng đang kích hoạt.', icon: 'cpu' },
  { to: '/admin/templates', title: 'Mẫu thông báo đẩy', detail: 'Cấu hình tiêu đề, nội dung và bật/tắt mẫu thông báo theo sự kiện.', icon: 'mail' },
  { to: '/admin/audit', title: 'Nhật ký kiểm toán', detail: 'Truy vết thao tác quản trị, mã tài nguyên băm và mã đối chiếu.', icon: 'clipboard' },
]

const notificationTypeLabel: Record<InboxNotification['type'], string> = {
  ANALYSIS_COMPLETED: 'Phân tích hoàn tất',
  ANALYSIS_FAILED: 'Phân tích thất bại',
  PAYMENT_SUCCESS: 'Thanh toán thành công',
  CONSULTATION_MESSAGE: 'Tin nhắn tư vấn',
  ADMIN_DECISION: 'Quyết định quản trị',
}

function WorkspaceLinks({ items }: { items: WorkspaceLink[] }) {
  return (
    <ul className="session-card-grid">
      {items.map(({ to, title, detail, icon, tag }) => (
        <li key={to}>
          <Link to={to} className="session-action-card">
            <div className="session-card-top">
              <span className="session-card-icon">
                <AuraIcon name={icon} size={19} />
              </span>
              {tag && <span className="session-card-tag">{tag}</span>}
              <span className="session-card-arrow" aria-hidden="true">↗</span>
            </div>
            <strong>{title}</strong>
            <p>{detail}</p>
          </Link>
        </li>
      ))}
    </ul>
  )
}

function useLiveDashboardData(context: BackendContext) {
  const isAdminOnly =
    context.roles.includes('SYSTEM_ADMIN') &&
    !context.roles.includes('DOCTOR') &&
    !context.roles.includes('CLINIC')
  const isDoctorOrClinic = context.roles.includes('DOCTOR') || context.roles.includes('CLINIC')
  const canChat = context.roles.includes('PATIENT') || context.roles.includes('DOCTOR')

  // Only perform live dashboard requests when an active Firebase session is present.
  // Unit tests rendering SessionHomePage from context alone keep zero network traffic.
  const hasLiveFirebaseUser = (() => {
    try {
      const user = getFirebaseAuth()?.currentUser
      return Boolean(user && user.uid === context.firebaseUid)
    } catch {
      return false
    }
  })()

  const [wallet, setWallet] = useState<LiveMetric<BillingWallet>>({ kind: hasLiveFirebaseUser && !isAdminOnly ? 'loading' : 'idle' })
  const [unread, setUnread] = useState<LiveMetric<number>>({ kind: hasLiveFirebaseUser && !isAdminOnly ? 'loading' : 'idle' })
  const [recentNotifications, setRecentNotifications] = useState<LiveMetric<readonly InboxNotification[]>>({
    kind: hasLiveFirebaseUser && !isAdminOnly ? 'loading' : 'idle',
  })
  const [consultations, setConsultations] = useState<LiveMetric<readonly Consultation[]>>({
    kind: hasLiveFirebaseUser && canChat && !isAdminOnly ? 'loading' : 'idle',
  })
  const [clinics, setClinics] = useState<LiveMetric<readonly UploadClinic[]>>({
    kind: hasLiveFirebaseUser && isDoctorOrClinic ? 'loading' : 'idle',
  })

  useEffect(() => {
    if (!hasLiveFirebaseUser || isAdminOnly) return
    const controller = new AbortController()

    void getBillingWallet(context, { type: 'ACCOUNT', id: context.accountId }, controller.signal)
      .then((value) => {
        if (!controller.signal.aborted) setWallet({ kind: 'ready', value })
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setWallet({ kind: 'unavailable', reason: 'Chưa có ví hoặc dịch vụ số dư chưa khả dụng.' })
        }
      })

    void getUnreadCount(context, controller.signal)
      .then((value) => {
        if (!controller.signal.aborted) setUnread({ kind: 'ready', value })
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setUnread({ kind: 'unavailable', reason: 'Chưa đọc được số thông báo.' })
        }
      })

    void getInboxPage(context, { limit: 4, unreadOnly: false }, controller.signal)
      .then((page) => {
        if (!controller.signal.aborted) setRecentNotifications({ kind: 'ready', value: page.items })
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setRecentNotifications({ kind: 'unavailable', reason: 'Không tải được hoạt động gần đây.' })
        }
      })

    if (canChat) {
      void listConsultations(context, null, controller.signal)
        .then((page) => {
          if (!controller.signal.aborted) setConsultations({ kind: 'ready', value: page.items })
        })
        .catch(() => {
          if (!controller.signal.aborted) {
            setConsultations({ kind: 'unavailable', reason: 'Chưa đọc được hội thoại.' })
          }
        })
    }

    if (isDoctorOrClinic) {
      void getUploadClinics(context, controller.signal)
        .then((items) => {
          if (!controller.signal.aborted) setClinics({ kind: 'ready', value: items })
        })
        .catch(() => {
          if (!controller.signal.aborted) {
            setClinics({ kind: 'unavailable', reason: 'Chưa đọc được danh sách phòng khám.' })
          }
        })
    }

    return () => controller.abort()
  }, [context, hasLiveFirebaseUser, isAdminOnly, canChat, isDoctorOrClinic])

  return { hasLiveFirebaseUser, wallet, unread, recentNotifications, consultations, clinics }
}

export default function SessionHomePage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <SessionHomeContent key={`${state.context.firebaseUid}:${state.context.accountId}`} context={state.context} />
}

function SessionHomeContent({ context }: { context: BackendContext }) {
  const patient = context.roles.includes('PATIENT')
  const doctor = context.roles.includes('DOCTOR')
  const clinic = context.roles.includes('CLINIC')
  const admin = context.roles.includes('SYSTEM_ADMIN')
  const personalUpload = canUploadPersonal(context)
  const isAdminPrimary = admin && !doctor && !clinic

  const live = useLiveDashboardData(context)

  const items: WorkspaceLink[] = []
  if (personalUpload) {
    items.push({
      to: '/upload',
      title: 'Tải ảnh võng mạc',
      detail: 'Gửi ảnh đáy mắt từ hồ sơ cá nhân và nhận mã theo dõi lô ảnh.',
      icon: 'upload',
    })
  }
  if (patient && !admin) items.push({ to: '/analyses/history', title: 'Lịch sử phân tích cá nhân', detail: 'Mở các lượt phân tích đã gửi từ hồ sơ của bạn.', icon: 'layers' })
  if (doctor) {
    items.push({
      to: '/doctor/workspace',
      title: 'Không gian bác sĩ',
      detail: 'Mở danh sách ca chụp được phân công, xem ảnh đa lớp và cập nhật thẩm định.',
      icon: 'stethoscope',
    })
  }
  if (admin) {
    items.push({
      to: '/admin/dashboard',
      title: 'Cổng quản trị',
      detail: 'Theo dõi vận hành phân tích, tài chính, cấu hình AI và nhật ký truy cập.',
      icon: 'chart',
    })
  }
  if (!admin) {
    items.push({
      to: '/batches',
      title: 'Theo dõi lô ảnh',
      detail: 'Mở lượt gửi bằng mã lô để theo dõi tiến độ xử lý và tải báo cáo.',
      icon: 'layers',
    })
  }
  if (patient || doctor) {
    items.push({
      to: '/consultations',
      title: 'Tư vấn',
      detail: 'Trao đổi trực tiếp về ca phân tích trong phạm vi được cấp quyền.',
      icon: 'chat',
    })
  }
  if (doctor) {
    items.push({
      to: '/doctor/activity',
      title: 'Hoạt động bác sĩ',
      detail: 'Xem thống kê hoạt động và kết quả thẩm định của bạn theo phòng khám.',
      icon: 'activity',
    })
  }
  if (admin) {
    items.push({
      to: '/admin',
      title: 'Quản lý tài khoản hệ thống',
      detail: 'Duyệt phòng khám mới, cập nhật vai trò và kiểm tra nhật ký kiểm toán.',
      icon: 'shield',
    })
  }

  return (
    <WorkspaceShell
      context={context}
      tone={isAdminPrimary ? 'admin' : doctor ? 'doctor' : clinic ? 'clinic' : 'patient'}
      breadcrumb={[{ label: 'Trang chủ' }]}
    >
      <div className="session-home-inner">
        {/* Role-Differentiated Hero Banner */}
        <section
          className={`session-account ${isAdminPrimary ? 'session-account-admin' : doctor ? 'session-account-doctor' : 'session-account-patient'}`}
          aria-labelledby="session-account-title"
        >
          <div className="session-account-copy">
            <h1>Trang chủ AURA</h1>
            <h2 id="session-account-title">Xin chào, {context.displayName}</h2>
            <p className="session-account-desc">
              {isAdminPrimary
                ? 'Trung tâm điều hành hệ thống AURA · Quản trị tài khoản, cơ sở y tế, cấu hình AI và nhật ký kiểm toán.'
                : doctor
                  ? 'Không gian làm việc chuyên môn · Thẩm định ca chụp võng mạc, quản lý phòng khám và tư vấn bệnh nhân.'
                  : 'Hồ sơ sức khỏe võng mạc cá nhân · Gửi ảnh đáy mắt, theo dõi tiến trình phân tích và trao đổi với bác sĩ.'}
            </p>
            <ul className="session-role-list" aria-label="Vai trò đã xác nhận">
              {context.roles.map((role) => (
                <li key={role}>{ROLE_LABELS[role]}</li>
              ))}
            </ul>
          </div>

          <div className="session-account-ctas">
            {personalUpload && (
              <Link className="session-primary-link" to="/upload">
                Mở trang tải ảnh <span aria-hidden="true">→</span>
              </Link>
            )}
            {doctor && (
              <Link className="session-secondary-cta" to="/doctor/workspace">
                Mở thẩm định ca chụp <span aria-hidden="true">→</span>
              </Link>
            )}
            {isAdminPrimary && (
              <Link className="session-primary-link" to="/admin/dashboard">
                Mở cổng quản trị <span aria-hidden="true">→</span>
              </Link>
            )}
          </div>
        </section>

        {/* Live Telemetry Strip for Patient / Doctor / Clinic (only when Firebase user is active) */}
        {live.hasLiveFirebaseUser && !isAdminPrimary && (
          <section className="session-live-grid" aria-label="Tổng quan hoạt động thực tế">
            <article className="session-metric-card">
              <div className="session-metric-head">
                <span className="session-metric-label">Số dư Credit cá nhân</span>
                <AuraIcon name="credit" size={18} />
              </div>
              {live.wallet.kind === 'loading' && <p className="session-metric-muted">Đang đọc từ Billing API…</p>}
              {live.wallet.kind === 'ready' && (
                <>
                  <strong className="session-metric-value">
                    {live.wallet.value.balance.toLocaleString('vi-VN')}
                  </strong>
                  <small className="session-metric-sub">
                    Môi trường {live.wallet.value.environment} ·{' '}
                    <Link to="/billing/packages">Mua thêm gói</Link>
                  </small>
                </>
              )}
              {live.wallet.kind === 'unavailable' && (
                <>
                  <strong className="session-metric-na">Chưa khả dụng</strong>
                  <small className="session-metric-sub">
                    {live.wallet.reason} <Link to="/billing/packages">Xem gói khám</Link>
                  </small>
                </>
              )}
            </article>

            <article className="session-metric-card">
              <div className="session-metric-head">
                <span className="session-metric-label">Thông báo chưa đọc</span>
                <AuraIcon name="bell" size={18} />
              </div>
              {live.unread.kind === 'loading' && <p className="session-metric-muted">Đang tải thông báo…</p>}
              {live.unread.kind === 'ready' && (
                <>
                  <strong className="session-metric-value">
                    {live.unread.value.toLocaleString('vi-VN')}
                  </strong>
                  <small className="session-metric-sub">
                    <Link to="/notifications">Mở hộp thư thông báo</Link>
                  </small>
                </>
              )}
              {live.unread.kind === 'unavailable' && (
                <>
                  <strong className="session-metric-na">Chưa khả dụng</strong>
                  <small className="session-metric-sub">{live.unread.reason}</small>
                </>
              )}
            </article>

            {(patient || doctor) && (
              <article className="session-metric-card">
                <div className="session-metric-head">
                  <span className="session-metric-label">Hội thoại tư vấn</span>
                  <AuraIcon name="chat" size={18} />
                </div>
                {live.consultations.kind === 'loading' && <p className="session-metric-muted">Đang tải danh sách…</p>}
                {live.consultations.kind === 'ready' && (
                  <>
                    <strong className="session-metric-value">
                      {live.consultations.value.length.toLocaleString('vi-VN')}
                    </strong>
                    <small className="session-metric-sub">
                      {live.consultations.value.filter((c) => c.unreadCount > 0).length > 0
                        ? `${live.consultations.value.reduce((sum, c) => sum + c.unreadCount, 0)} tin nhắn chưa đọc · `
                        : ''}
                      <Link to="/consultations">Mở tư vấn</Link>
                    </small>
                  </>
                )}
                {live.consultations.kind === 'unavailable' && (
                  <>
                    <strong className="session-metric-na">Chưa khả dụng</strong>
                    <small className="session-metric-sub">{live.consultations.reason}</small>
                  </>
                )}
              </article>
            )}

            {(doctor || clinic) && (
              <article className="session-metric-card">
                <div className="session-metric-head">
                  <span className="session-metric-label">Phòng khám được cấp quyền</span>
                  <AuraIcon name="building" size={18} />
                </div>
                {live.clinics.kind === 'loading' && <p className="session-metric-muted">Đang tải phòng khám…</p>}
                {live.clinics.kind === 'ready' && (
                  <>
                    <strong className="session-metric-value">
                      {live.clinics.value.length.toLocaleString('vi-VN')}
                    </strong>
                    <small className="session-metric-sub">
                      {live.clinics.value[0]?.clinicName ?? 'Chưa gắn cơ sở y tế'}
                    </small>
                  </>
                )}
                {live.clinics.kind === 'unavailable' && (
                  <>
                    <strong className="session-metric-na">Chưa khả dụng</strong>
                    <small className="session-metric-sub">{live.clinics.reason}</small>
                  </>
                )}
              </article>
            )}
          </section>
        )}

        {/* Live Authorized Clinics Quick-Launch for Doctors */}
        {live.hasLiveFirebaseUser && (doctor || clinic) && live.clinics.kind === 'ready' && live.clinics.value.length > 0 && (
          <section className="session-group aura-card" aria-labelledby="session-clinics-live">
            <div className="aura-card-header">
              <div>
                <h2 id="session-clinics-live">Cơ sở y tế đang phụ trách</h2>
                <p>Mở nhanh danh sách ca thẩm định hoặc danh bạ bệnh nhân theo đúng cơ sở được phân quyền.</p>
              </div>
            </div>
            <div className="session-clinic-list">
              {live.clinics.value.map((item) => (
                <div key={item.clinicId} className="session-clinic-row">
                  <div>
                    <strong>{item.clinicName}</strong>
                    <span className="aura-badge aura-badge-info">{item.role}</span>
                  </div>
                  <div className="session-clinic-actions">
                    {doctor && (
                      <Link
                        className="aura-btn aura-btn-primary"
                        to={`/doctor/workspace?clinicContextId=${encodeURIComponent(item.clinicId)}`}
                      >
                        Mở worklist
                      </Link>
                    )}
                    <Link className="aura-btn aura-btn-secondary" to="/clinics/patients">
                      Danh bạ bệnh nhân
                    </Link>
                    <Link className="aura-btn aura-btn-secondary" to="/clinic-upload">
                      Tải ảnh
                    </Link>
                  </div>
                </div>
              ))}
            </div>
          </section>
        )}

        {/* Recent Real Activity from Notifications (Patient / Doctor) */}
        {live.hasLiveFirebaseUser && !isAdminPrimary && live.recentNotifications.kind === 'ready' && live.recentNotifications.value.length > 0 && (
          <section className="session-group aura-card" aria-labelledby="session-recent-title">
            <div className="aura-card-header">
              <div>
                <h2 id="session-recent-title">Hoạt động &amp; thông báo gần đây</h2>
                <p>Dữ liệu cập nhật trực tiếp từ hộp thư thông báo của tài khoản.</p>
              </div>
              <Link className="aura-btn aura-btn-secondary" to="/notifications">
                Xem tất cả
              </Link>
            </div>
            <ul className="session-activity-list">
              {live.recentNotifications.value.map((note) => (
                <li key={note.notificationId} className={note.isRead ? '' : 'is-unread'}>
                  <div className="session-activity-main">
                    <span className={`aura-badge ${note.isRead ? 'aura-badge-neutral' : 'aura-badge-info'}`}>
                      {notificationTypeLabel[note.type]}
                    </span>
                    <strong>{note.title}</strong>
                    <time dateTime={note.createdAt}>
                      {new Date(note.createdAt).toLocaleString('vi-VN')}
                    </time>
                  </div>
                  <Link to={note.targetPath} className="session-activity-link">
                    Mở chi tiết →
                  </Link>
                </li>
              ))}
            </ul>
          </section>
        )}

        {/* Enterprise Admin Module Matrix */}
        {isAdminPrimary ? (
          <section className="session-group" aria-labelledby="session-admin-modules">
            <h2 id="session-admin-modules">Trung tâm quản trị doanh nghiệp</h2>
            <WorkspaceLinks items={adminModuleLinks} />
          </section>
        ) : (
          <>
            {items.length > 0 && (
              <section className="session-group" aria-labelledby="session-work-title">
                <h2 id="session-work-title">Công việc của bạn</h2>
                <WorkspaceLinks items={items} />
              </section>
            )}

            {(clinic || doctor) && (
              <section className="session-group" aria-labelledby="session-clinic-title">
                <h2 id="session-clinic-title">Không gian phòng khám</h2>
                <WorkspaceLinks items={clinicalLinks} />
              </section>
            )}

            {!clinic && !doctor && (
              <details className="session-group session-collapsible">
                <summary>Không gian phòng khám đã được cấp quyền</summary>
                <WorkspaceLinks items={clinicalLinks} />
              </details>
            )}
          </>
        )}

        <section className="session-group session-footer-links" aria-labelledby="session-service-title">
          <h2 id="session-service-title">Dịch vụ và tài khoản</h2>
          <div className="session-secondary">
            {!isAdminPrimary && <Link to="/billing/packages">Gói và credit</Link>}
            {!isAdminPrimary && <Link to="/billing/history">Lịch sử thanh toán</Link>}
            {!isAdminPrimary && <Link to="/clinics/invitations">Chấp nhận lời mời</Link>}
            <Link to="/profile">Hồ sơ cá nhân</Link>
            {!isAdminPrimary && <Link to="/clinics/register">Đăng ký phòng khám</Link>}
            <Link to="/about">Giới thiệu AURA</Link>
          </div>
        </section>
      </div>
    </WorkspaceShell>
  )
}
