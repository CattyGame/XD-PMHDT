import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import { canUploadPersonal } from '../api/analysisUpload'
import { ROLE_LABELS } from '../routes/roles'
import './SessionHomePage.css'

type WorkspaceLink = { to: string; title: string; detail: string }

const clinicalLinks: WorkspaceLink[] = [
  { to: '/clinic-upload', title: 'Tải ảnh phòng khám', detail: 'Gửi nhiều ảnh và gắn ảnh với đúng hồ sơ bệnh nhân.' },
  { to: '/clinics/patients', title: 'Bệnh nhân phòng khám', detail: 'Mở danh bạ, lịch sử phân tích và báo cáo trong phạm vi được cấp.' },
  { to: '/clinics/members', title: 'Thành viên phòng khám', detail: 'Xem và quản lý thành viên theo quyền.' },
  { to: '/campaigns', title: 'Chiến dịch tầm soát', detail: 'Theo dõi hoạt động của các chiến dịch phòng khám.' },
  { to: '/clinics/analytics', title: 'Tổng quan phòng khám', detail: 'Theo dõi số liệu tổng hợp trong phạm vi phòng khám.' },
]

function WorkspaceLinks({ items }: { items: WorkspaceLink[] }) {
  return <ul className="session-card-grid">
    {items.map(({ to, title, detail }) => <li key={to}>
      <Link to={to}><strong>{title}</strong><span aria-hidden="true">↗</span><p>{detail}</p></Link>
    </li>)}
  </ul>
}

export default function SessionHomePage() {
  const { state, logout } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  const { context } = state
  const patient = context.roles.includes('PATIENT')
  const doctor = context.roles.includes('DOCTOR')
  const clinic = context.roles.includes('CLINIC')
  const admin = context.roles.includes('SYSTEM_ADMIN')
  const personalUpload = canUploadPersonal(context)

  const items: WorkspaceLink[] = []
  if (personalUpload) items.push({ to: '/upload', title: 'Tải ảnh võng mạc', detail: 'Gửi ảnh đáy mắt từ hồ sơ cá nhân và xem biên nhận.' })
  if (patient && !admin) items.push({ to: '/analyses/history', title: 'Lịch sử phân tích cá nhân', detail: 'Mở các lượt phân tích đã gửi từ hồ sơ của bạn.' })
  if (doctor) items.push({ to: '/doctor/workspace', title: 'Không gian bác sĩ', detail: 'Mở danh sách ca và cập nhật thẩm định.' })
  if (admin) items.push({ to: '/admin/dashboard', title: 'Cổng quản trị', detail: 'Theo dõi vận hành, cấu hình và nhật ký truy cập.' })
  if (!admin) items.push({ to: '/batches', title: 'Theo dõi lô ảnh', detail: 'Mở lượt gửi bằng mã lô để xem tiến độ và kết quả.' })
  if (patient || doctor) items.push({ to: '/consultations', title: 'Tư vấn', detail: 'Mở các cuộc trao đổi trong phạm vi được cấp.' })
  if (doctor) items.push({ to: '/doctor/activity', title: 'Hoạt động bác sĩ', detail: 'Xem lịch sử hoạt động và kết quả thẩm định của bạn.' })
  if (admin) items.push({ to: '/admin', title: 'Quản lý tài khoản hệ thống', detail: 'Mở các tác vụ dành cho quản trị hệ thống.' })

  return (
    <div className="session-home">
      <header className="session-header">
        <div className="session-width session-header-inner">
          <Link className="session-brand" to="/" aria-label="AURA">AURA</Link>
          <nav aria-label="Điều hướng tài khoản">
            <Link to="/" aria-current="page">Trang chủ</Link>
            {!admin && <Link to="/notifications">Thông báo</Link>}
            <Link to="/profile">Hồ sơ cá nhân</Link>
          </nav>
          <button type="button" onClick={() => void logout()}>Đăng xuất</button>
        </div>
      </header>

      <main className="session-width session-content">
        <section className="session-account" aria-labelledby="session-account-title">
          <div>
            <h1>Trang chủ AURA</h1>
            <h2 id="session-account-title">Xin chào, {context.displayName}</h2>
            <ul aria-label="Vai trò đã xác nhận">{context.roles.map(role => <li key={role}>{ROLE_LABELS[role]}</li>)}</ul>
          </div>
          {personalUpload && <Link className="session-primary-link" to="/upload">Mở trang tải ảnh <span aria-hidden="true">→</span></Link>}
        </section>

        {items.length > 0 && <section className="session-group" aria-labelledby="session-work-title">
          <h2 id="session-work-title">Công việc của bạn</h2>
          <WorkspaceLinks items={items} />
        </section>}

        {(clinic || doctor) && <section className="session-group" aria-labelledby="session-clinic-title">
          <h2 id="session-clinic-title">Không gian phòng khám</h2>
          <WorkspaceLinks items={clinicalLinks} />
        </section>}
        {!clinic && !doctor && <details className="session-group">
          <summary>Không gian phòng khám đã được cấp quyền</summary>
          <WorkspaceLinks items={clinicalLinks} />
        </details>}

        <section className="session-group" aria-labelledby="session-service-title">
          <h2 id="session-service-title">Dịch vụ và tài khoản</h2>
          <div className="session-secondary">
            <Link to="/billing/packages">Gói và credit</Link><Link to="/billing/history">Lịch sử thanh toán</Link>
            <Link to="/clinics/invitations">Chấp nhận lời mời</Link>
            {!admin && <Link to="/clinics/register">Đăng ký phòng khám</Link>}
            <Link to="/about">Giới thiệu AURA</Link>
          </div>
        </section>
      </main>
    </div>
  )
}
