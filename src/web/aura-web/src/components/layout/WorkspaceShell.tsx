import { useEffect, useRef, useState, type ReactNode } from 'react'
import { Link, NavLink, useInRouterContext, useLocation } from 'react-router-dom'
import type { BackendContext } from '../../api/backendContext'
import { canUploadPersonal } from '../../api/analysisUpload'
import { useBackendSession } from '../../auth/backendSession'
import { ROLE_LABELS } from '../../routes/roles'
import AuraIcon, { type AuraIconName } from '../common/AuraIcons'
import './WorkspaceShell.css'
import { useClinicNavigation } from './clinicNavigation'

export type WorkspaceTone = 'patient' | 'doctor' | 'clinic' | 'admin'

type NavItem = {
  to: string
  label: string
  icon: AuraIconName
  end?: boolean
}

type NavGroup = {
  title: string
  items: NavItem[]
}

function inferTone(context: BackendContext, pathname: string): WorkspaceTone {
  if (context.roles.includes('SYSTEM_ADMIN') && (pathname.startsWith('/admin') || !context.roles.includes('DOCTOR'))) {
    return 'admin'
  }
  if (pathname.startsWith('/doctor') || (context.roles.includes('DOCTOR') && !pathname.startsWith('/clinics'))) {
    return 'doctor'
  }
  if (pathname.startsWith('/clinics') || pathname.startsWith('/clinic-upload') || pathname.startsWith('/campaigns') || context.roles.includes('CLINIC')) {
    return 'clinic'
  }
  return 'patient'
}

function buildNavigation(context: BackendContext, hasClinicAccess: boolean): NavGroup[] {
  const isPatient = context.roles.includes('PATIENT')
  const isDoctor = context.roles.includes('DOCTOR')
  const isClinic = context.roles.includes('CLINIC')
  const isAdmin = context.roles.includes('SYSTEM_ADMIN')
  const personalUpload = canUploadPersonal(context)

  const groups: NavGroup[] = []

  if (isAdmin && !isDoctor && !isClinic) {
    groups.push({
      title: 'Điều hành hệ thống',
      items: [
        { to: '/admin/dashboard', label: 'Tổng quan hệ thống', icon: 'chart' },
        { to: '/admin', label: 'Duyệt & Tài khoản', icon: 'shield', end: true },
        { to: '/admin/accounts', label: 'Quản lý tài khoản', icon: 'users' },
        { to: '/admin/clinics', label: 'Cơ sở y tế', icon: 'building' },
        { to: '/admin/catalog', label: 'Gói khám & Giá', icon: 'credit' },
        { to: '/admin/ai', label: 'Cấu hình AI', icon: 'cpu' },
        { to: '/admin/templates', label: 'Mẫu thông báo', icon: 'mail' },
        { to: '/admin/audit', label: 'Nhật ký kiểm toán', icon: 'clipboard' },
      ],
    })
    groups.push({
      title: 'Tài khoản',
      items: [
        { to: '/', label: 'Trang chủ AURA', icon: 'home', end: true },
        { to: '/profile', label: 'Hồ sơ cá nhân', icon: 'user' },
        { to: '/about', label: 'Giới thiệu AURA', icon: 'eye' },
      ],
    })
    return groups
  }

  // Primary workspace items
  const primary: NavItem[] = [{ to: '/', label: 'Tổng quan', icon: 'home', end: true }]
  if (personalUpload) {
    primary.push({ to: '/upload', label: 'Tải ảnh võng mạc', icon: 'upload' })
    primary.push({ to: '/analyses/history', label: 'Lịch sử phân tích cá nhân', icon: 'layers', end: true })
  }
  if (isDoctor) {
    primary.push({ to: '/doctor/workspace', label: 'Thẩm định ca chụp', icon: 'stethoscope' })
    primary.push({ to: '/doctor/activity', label: 'Hoạt động bác sĩ', icon: 'activity' })
  }
  if (!isAdmin) {
    primary.push({ to: '/batches', label: 'Theo dõi lô ảnh', icon: 'layers' })
  }
  if (isPatient || isDoctor) {
    primary.push({ to: '/consultations', label: 'Tư vấn trực tuyến', icon: 'chat' })
  }
  if (!isAdmin) {
    primary.push({ to: '/notifications', label: 'Thông báo', icon: 'bell' })
  }
  groups.push({ title: isDoctor ? 'Chuyên môn bác sĩ' : 'Chăm sóc sức khỏe', items: primary })

  if (hasClinicAccess) {
    groups.push({
      title: 'Vận hành phòng khám',
      items: [
        { to: '/clinic-upload', label: 'Tải ảnh phòng khám', icon: 'upload' },
        { to: '/clinics/patients', label: 'Danh bạ bệnh nhân', icon: 'users' },
        { to: '/clinics/members', label: 'Thành viên phòng khám', icon: 'building' },
        { to: '/campaigns', label: 'Chiến dịch tầm soát', icon: 'campaign' },
        { to: '/clinics/analytics', label: 'Thống kê phòng khám', icon: 'chart' },
      ],
    })
  }

  if (isAdmin) {
    groups.push({
      title: 'Điều hành hệ thống',
      items: [
        { to: '/admin/dashboard', label: 'Cổng quản trị', icon: 'shield' },
        { to: '/admin', label: 'Duyệt & Tài khoản', icon: 'users', end: true },
      ],
    })
  }

  const accountItems: NavItem[] = [
    { to: '/billing/packages', label: 'Gói khám & Credit', icon: 'credit' },
    { to: '/billing/history', label: 'Lịch sử giao dịch', icon: 'receipt' },
    { to: '/profile', label: 'Hồ sơ cá nhân', icon: 'user' },
    { to: '/clinics/invitations', label: 'Chấp nhận lời mời', icon: 'key' },
  ]
  if (!isAdmin) accountItems.push({ to: '/clinics/register', label: 'Đăng ký phòng khám', icon: 'building', end: true })
  groups.push({ title: 'Tài chính & Tài khoản', items: accountItems })

  return groups
}

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return 'AU'
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase()
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase()
}

type WorkspaceShellProps = {
  context: BackendContext
  title?: string
  subtitle?: string
  breadcrumb?: { label: string; to?: string }[]
  actions?: ReactNode
  tone?: WorkspaceTone
  wide?: boolean
  hasClinicAccess?: boolean | null
  children: ReactNode
}

export function SafeLink({
  to,
  className,
  children,
  onClick,
  'aria-label': ariaLabel,
  title,
}: {
  to: string
  className?: string
  children: ReactNode
  onClick?: () => void
  'aria-label'?: string
  title?: string
}) {
  const inRouter = useInRouterContext()
  if (inRouter) {
    return (
      <Link to={to} className={className} onClick={onClick} aria-label={ariaLabel} title={title}>
        {children}
      </Link>
    )
  }
  return (
    <a href={to} className={className} onClick={onClick} aria-label={ariaLabel} title={title}>
      {children}
    </a>
  )
}

function RouterWorkspaceShell(props: WorkspaceShellProps) {
  const { pathname } = useLocation()
  return <WorkspaceShellBody {...props} inRouter pathname={pathname} />
}

export default function WorkspaceShell(props: WorkspaceShellProps) {
  const inRouter = useInRouterContext()
  if (inRouter) return <RouterWorkspaceShell {...props} />
  const pathname = typeof window !== 'undefined' ? window.location.pathname : '/'
  return <WorkspaceShellBody {...props} inRouter={false} pathname={pathname} />
}

function WorkspaceShellBody({
  context,
  title,
  subtitle,
  breadcrumb,
  actions,
  tone,
  wide = false,
  hasClinicAccess,
  children,
  inRouter,
  pathname,
}: WorkspaceShellProps & { inRouter: boolean; pathname: string }) {
  const session = useBackendSession()
  const [menuOpen, setMenuOpen] = useState(false)
  const toggle = useRef<HTMLButtonElement>(null)
  const close = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!menuOpen) return
    close.current?.focus()
    const desktop = window.matchMedia('(min-width: 1025px)')
    const reset = (event: MediaQueryListEvent) => { if (event.matches) setMenuOpen(false) }
    desktop.addEventListener('change', reset)
    return () => desktop.removeEventListener('change', reset)
  }, [menuOpen])

  function dismissMenu() {
    setMenuOpen(false)
    requestAnimationFrame(() => toggle.current?.focus())
  }

  const resolvedTone = tone !== 'admin' && context.roles.includes('DOCTOR') ? 'doctor' : tone ?? inferTone(context, pathname)
  const clinicNavigationVisible = useClinicNavigation(context, hasClinicAccess)
  const navGroups = buildNavigation(context, clinicNavigationVisible)
  const primaryRole = context.roles.map((r) => ROLE_LABELS[r]).join(' · ')
  const workspaceSubtitle =
    resolvedTone === 'admin'
      ? 'Enterprise Administration'
      : resolvedTone === 'doctor'
        ? 'Clinical Review Cockpit'
        : resolvedTone === 'clinic'
          ? 'Clinic Operations'
          : 'Retinal Health Portal'

  const handleLogout = () => {
    setMenuOpen(false)
    if (typeof session.logout === 'function') {
      void session.logout()
    }
  }

  return (
    <div className={`ws-shell ws-tone-${resolvedTone}`}>
      <a className="ws-skip-link" href="#ws-main-content">
        Đến nội dung chính
      </a>

      {menuOpen && (
        <div
          className="ws-backdrop"
          aria-hidden="true"
          onClick={dismissMenu}
        />
      )}

      <aside
        id="ws-sidebar"
        className={`ws-sidebar ${menuOpen ? 'is-open' : ''}`}
        aria-label="Điều hướng không gian làm việc"
        onKeyDown={event => {
          if (menuOpen && event.key === 'Escape') {
            event.stopPropagation()
            dismissMenu()
          }
        }}
      >
        <div className="ws-sidebar-head">
          <SafeLink className="ws-brand" to="/" onClick={() => setMenuOpen(false)}>
            <span className="ws-brand-mark">
              <AuraIcon name="eye" size={20} />
            </span>
            <span className="ws-brand-text">
              <strong>AURA</strong>
              <small>{workspaceSubtitle}</small>
            </span>
          </SafeLink>
          <button
            type="button"
            ref={close}
            className="ws-close-btn"
            aria-label="Đóng menu điều hướng"
            onClick={dismissMenu}
          >
            <AuraIcon name="close" size={18} />
          </button>
        </div>

        <nav className="ws-nav" aria-label="Menu chính">
          {navGroups.map((group) => (
            <div className="ws-nav-group" key={group.title}>
              <p className="ws-nav-title">{group.title}</p>
              <ul>
                {group.items.map((item) => (
                  <li key={item.to}>
                    {inRouter ? (
                      <NavLink
                        to={item.to}
                        end={item.end}
                        className={({ isActive }) => `ws-nav-link ${isActive ? 'is-active' : ''}`}
                        onClick={() => setMenuOpen(false)}
                      >
                        <AuraIcon name={item.icon} size={17} />
                        <span>{item.label}</span>
                      </NavLink>
                    ) : (
                      <a
                        href={item.to}
                        className={`ws-nav-link ${pathname === item.to ? 'is-active' : ''}`}
                        onClick={() => setMenuOpen(false)}
                      >
                        <AuraIcon name={item.icon} size={17} />
                        <span>{item.label}</span>
                      </a>
                    )}
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </nav>

        <div className="ws-sidebar-foot">
          <div className="ws-user-card">
            <span className="ws-avatar" aria-hidden="true">
              {getInitials(context.displayName)}
            </span>
            <div className="ws-user-meta">
              <strong title={context.displayName}>{context.displayName}</strong>
              <small>Vai trò: {primaryRole}</small>
            </div>
          </div>
          <button type="button" className="ws-logout-btn" onClick={handleLogout}>
            <AuraIcon name="logout" size={16} />
            <span>Đăng xuất</span>
          </button>
        </div>
      </aside>

      <div className="ws-body" inert={menuOpen}>
        <header className="ws-topbar">
          <div className="ws-topbar-left">
            <button
              type="button"
              ref={toggle}
              className="ws-menu-btn"
              aria-label="Mở menu điều hướng"
              aria-expanded={menuOpen}
              aria-controls="ws-sidebar"
              onClick={() => setMenuOpen((v) => !v)}
            >
              <AuraIcon name="menu" size={20} />
            </button>
            {breadcrumb && breadcrumb.length > 0 ? (
              <nav className="ws-breadcrumb" aria-label="Vị trí trang">
                {breadcrumb.map((crumb, idx) => (
                  <span key={`${crumb.label}-${idx}`} className="ws-crumb">
                    {idx > 0 && <span className="ws-crumb-sep" aria-hidden="true">/</span>}
                    {crumb.to ? (
                      <SafeLink to={crumb.to}>{crumb.label}</SafeLink>
                    ) : (
                      <span aria-current="page">{crumb.label}</span>
                    )}
                  </span>
                ))}
              </nav>
            ) : (
              <span className="ws-topbar-context">{workspaceSubtitle}</span>
            )}
          </div>

          <div className="ws-topbar-right">
            <span className="ws-role-chip">{workspaceSubtitle}</span>
            {!context.roles.includes('SYSTEM_ADMIN') && (
              <SafeLink
                to="/notifications"
                className="ws-icon-link"
                aria-label="Hộp thư thông báo"
                title="Hộp thư thông báo"
              >
                <AuraIcon name="bell" size={18} />
              </SafeLink>
            )}
            <SafeLink
              to="/profile"
              className="ws-icon-link"
              aria-label="Hồ sơ cá nhân"
              title="Hồ sơ cá nhân"
            >
              <AuraIcon name="user" size={18} />
            </SafeLink>
          </div>
        </header>

        <main
          id="ws-main-content"
          tabIndex={-1}
          className={`ws-main ${wide ? 'ws-main-wide' : ''}`}
        >
          {(title || actions) && (
            <div className="ws-page-head">
              <div className="ws-page-head-copy">
                {title && <h1>{title}</h1>}
                {subtitle && <p>{subtitle}</p>}
              </div>
              {actions && <div className="ws-page-head-actions">{actions}</div>}
            </div>
          )}
          {children}
        </main>
      </div>
    </div>
  )
}
