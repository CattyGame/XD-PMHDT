import { useCallback, useEffect, useId, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import { consultationError, listConsultations, type Consultation } from '../api/consultations'
import type { BackendContext } from '../api/backendContext'
import AuraIcon from './common/AuraIcons'
import './QuickConsultationWidget.css'

type ThreadLoadState =
  | { kind: 'idle' }
  | { kind: 'loading' }
  | { kind: 'ready'; items: readonly Consultation[] }
  | { kind: 'error'; message: string }

const HIDDEN_PREFIXES = ['/login', '/403', '/500', '/consultations', '/demo', '/router-demo']

function shouldHideWidget(pathname: string): boolean {
  return HIDDEN_PREFIXES.some((prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`))
}

function AuthenticatedQuickPanel({
  context,
  onClose,
}: {
  context: BackendContext
  onClose: () => void
}) {
  const navigate = useNavigate()
  const [loadState, setLoadState] = useState<ThreadLoadState>({ kind: 'loading' })
  const requestAbort = useRef<AbortController | null>(null)

  const fetchThreads = useCallback(() => {
    requestAbort.current?.abort()
    const controller = new AbortController()
    requestAbort.current = controller
    setLoadState({ kind: 'loading' })
    void listConsultations(context, null, controller.signal)
      .then((page) => {
        if (!controller.signal.aborted) {
          setLoadState({ kind: 'ready', items: page.items })
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setLoadState({ kind: 'error', message: consultationError(cause) })
        }
      })
  }, [context])

  useEffect(() => {
    const controller = new AbortController()
    requestAbort.current = controller
    void listConsultations(context, null, controller.signal)
      .then((page) => {
        if (!controller.signal.aborted) {
          setLoadState({ kind: 'ready', items: page.items })
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setLoadState({ kind: 'error', message: consultationError(cause) })
        }
      })
    return () => controller.abort()
  }, [context])

  const unreadTotal =
    loadState.kind === 'ready'
      ? loadState.items.reduce((sum, item) => sum + item.unreadCount, 0)
      : 0

  return (
    <>
      <div className="quick-chat-body">
        <div className="quick-chat-status-row">
          <span className="quick-chat-role-note">
            {context.roles.includes('DOCTOR')
              ? 'Hội thoại tư vấn trong phạm vi bác sĩ'
              : 'Hội thoại tư vấn với bác sĩ của bạn'}
          </span>
          <button
            type="button"
            className="quick-chat-refresh"
            disabled={loadState.kind === 'loading'}
            onClick={fetchThreads}
          >
            {loadState.kind === 'loading' ? 'Đang tải...' : 'Làm mới'}
          </button>
        </div>

        {loadState.kind === 'loading' && (
          <div className="quick-chat-state" role="status">
            Đang tải danh sách hội thoại từ máy chủ...
          </div>
        )}

        {loadState.kind === 'error' && (
          <div className="quick-chat-error" role="alert">
            <AuraIcon name="alert" size={16} />
            <div>
              <p>{loadState.message}</p>
              <button type="button" className="quick-chat-retry" onClick={fetchThreads}>
                Thử lại
              </button>
            </div>
          </div>
        )}

        {loadState.kind === 'ready' && loadState.items.length === 0 && (
          <div className="quick-chat-empty">
            <p>
              <strong>Chưa có hội thoại tư vấn nào.</strong>
            </p>
            <p>
              Bạn có thể mở cuộc trò chuyện từ trang chi tiết kết quả phân tích hoặc truy cập trung tâm tư vấn.
            </p>
          </div>
        )}

        {loadState.kind === 'ready' && loadState.items.length > 0 && (
          <>
            {unreadTotal > 0 && (
              <p className="quick-chat-unread-summary" role="status">
                Bạn có <strong>{unreadTotal}</strong> tin nhắn chưa đọc.
              </p>
            )}
            <ul className="quick-chat-list" aria-label="Danh sách hội thoại nhanh">
              {loadState.items.slice(0, 6).map((item) => (
                <li key={item.conversationId}>
                  <button
                    type="button"
                    className="quick-chat-thread"
                    onClick={() => {
                      onClose()
                      void navigate(`/consultations/${item.conversationId}`)
                    }}
                  >
                    <div className="quick-chat-thread-top">
                      <strong>Ca {item.analysisId.slice(0, 8)}</strong>
                      <span
                        className={
                          item.status === 'OPEN'
                            ? 'aura-badge aura-badge-success'
                            : 'aura-badge aura-badge-neutral'
                        }
                      >
                        {item.status === 'OPEN' ? 'Đang mở' : 'Đã đóng'}
                      </span>
                    </div>
                    <div className="quick-chat-thread-meta">
                      <span>Cơ sở: {item.clinicContextId.slice(0, 8)}</span>
                      {item.unreadCount > 0 && (
                        <span className="quick-chat-unread-pill">{item.unreadCount} mới</span>
                      )}
                    </div>
                  </button>
                </li>
              ))}
            </ul>
          </>
        )}
      </div>

      <div className="quick-chat-footer">
        <Link
          to="/consultations"
          className="aura-btn aura-btn-primary quick-chat-primary-link"
          onClick={onClose}
        >
          Mở trung tâm tư vấn <span aria-hidden="true">→</span>
        </Link>
      </div>
    </>
  )
}

function PublicQuickPanel({ onClose }: { onClose: () => void }) {
  return (
    <>
      <div className="quick-chat-body">
        <p className="quick-chat-intro">
          Trao đổi trực tiếp với bác sĩ nhãn khoa về kết quả sàng lọc võng mạc trong tài khoản AURA được cấp quyền.
        </p>

        <ul className="quick-chat-guide">
          <li>
            <AuraIcon name="shield" size={16} />
            <span>Hội thoại gắn theo từng ca phân tích và được bảo vệ theo phiên đăng nhập.</span>
          </li>
          <li>
            <AuraIcon name="stethoscope" size={16} />
            <span>Bác sĩ chuyên khoa đối chiếu ảnh gốc, kết quả hỗ trợ AI và giải đáp trực tiếp.</span>
          </li>
        </ul>

        <div className="quick-chat-shortcuts">
          <Link
            to="/login"
            state={{ returnTo: '/consultations' }}
            className="aura-btn aura-btn-primary quick-chat-primary-link"
            onClick={onClose}
          >
            Đăng nhập để mở tư vấn <span aria-hidden="true">→</span>
          </Link>
          <div className="quick-chat-secondary-links">
            <a href="/#quy-trinh" onClick={onClose}>
              Quy trình sàng lọc
            </a>
            <a href="/#cau-hoi" onClick={onClose}>
              Câu hỏi thường gặp
            </a>
          </div>
        </div>
      </div>

      <div className="quick-chat-footer quick-chat-disclaimer">
        <AuraIcon name="info" size={14} />
        <span>
          Tư vấn trực tuyến không thay thế khám cấp cứu. Nếu thị lực giảm đột ngột, hãy đến cơ sở nhãn khoa ngay.
        </span>
      </div>
    </>
  )
}

export default function QuickConsultationWidget() {
  const { state } = useBackendSession()
  const location = useLocation()
  const [open, setOpen] = useState(false)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const panelRef = useRef<HTMLElement>(null)
  const headingId = useId()

  const isAuthenticated = state.status === 'ready'
  const canConsult =
    isAuthenticated &&
    (state.context.roles.includes('PATIENT') || state.context.roles.includes('DOCTOR'))
  const isAdminOnly = isAuthenticated && !canConsult
  const hidden = shouldHideWidget(location.pathname) || isAdminOnly

  const closePanel = useCallback((restoreFocus = false) => {
    setOpen(false)
    if (restoreFocus) {
      queueMicrotask(() => triggerRef.current?.focus())
    }
  }, [])

  useEffect(() => {
    if (!open) return
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault()
        closePanel(true)
      }
    }
    const onPointerDown = (event: MouseEvent) => {
      const target = event.target as Node | null
      if (!target) return
      if (panelRef.current?.contains(target) || triggerRef.current?.contains(target)) return
      setOpen(false)
    }
    window.addEventListener('keydown', onKeyDown)
    document.addEventListener('mousedown', onPointerDown)
    return () => {
      window.removeEventListener('keydown', onKeyDown)
      document.removeEventListener('mousedown', onPointerDown)
    }
  }, [open, closePanel])

  if (hidden) return null

  return (
    <div className="quick-chat-root">
      {open && (
        <section
          ref={panelRef}
          className="quick-chat-panel"
          role="dialog"
          aria-labelledby={headingId}
        >
          <header className="quick-chat-header">
            <div className="quick-chat-header-title">
              <span className="quick-chat-header-icon" aria-hidden="true">
                <AuraIcon name="chat" size={17} />
              </span>
              <div>
                <h2 id={headingId}>Tư vấn nhanh AURA</h2>
                <p>{canConsult ? 'Mở nhanh hội thoại bác sĩ' : 'Hỗ trợ & hướng dẫn tư vấn'}</p>
              </div>
            </div>
            <button
              type="button"
              className="quick-chat-close"
              aria-label="Đóng khung tư vấn nhanh"
              onClick={() => closePanel(true)}
            >
              ×
            </button>
          </header>

          {canConsult ? (
            <AuthenticatedQuickPanel context={state.context} onClose={() => closePanel(false)} />
          ) : (
            <PublicQuickPanel onClose={() => closePanel(false)} />
          )}
        </section>
      )}

      <button
        ref={triggerRef}
        type="button"
        className={`quick-chat-fab ${open ? 'is-open' : ''}`}
        aria-expanded={open}
        aria-haspopup="dialog"
        aria-label={open ? 'Đóng tư vấn nhanh' : 'Mở tư vấn nhanh'}
        onClick={() => setOpen((prev) => !prev)}
      >
        <span className="quick-chat-fab-icon" aria-hidden="true">
          <AuraIcon name="chat" size={19} />
        </span>
        <span className="quick-chat-fab-label">Tư vấn nhanh</span>
      </button>
    </div>
  )
}
