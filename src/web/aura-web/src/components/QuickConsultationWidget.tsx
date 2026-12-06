import { lazy, Suspense, useCallback, useEffect, useId, useRef, useState } from 'react'
import { Link, useLocation } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import { consultationError, isChatDenied, listConsultations, type Consultation } from '../api/consultations'
import { AnalysisResultError } from '../api/analysisResult'
import type { BackendContext } from '../api/backendContext'
import AuraIcon from './common/AuraIcons'
import './QuickConsultationWidget.css'

const QuickConsultationThread = lazy(() => import('./QuickConsultationThread'))

type ThreadLoadState =
  | { kind: 'loading' }
  | { kind: 'ready'; items: readonly Consultation[] }
  | { kind: 'error'; message: string }

const HIDDEN_PREFIXES = ['/login', '/403', '/500', '/consultations', '/demo', '/router-demo']
const INLINE_MOBILE_PREFIXES = ['/clinics/register', '/profile', '/upload', '/clinic-upload', '/billing/pay']

function matchesPath(pathname: string, prefixes: readonly string[]): boolean {
  return prefixes.some((prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`))
}

function AuthenticatedQuickPanel({
  context,
  onClose,
}: {
  context: BackendContext
  onClose: () => void
}) {
  const [loadState, setLoadState] = useState<ThreadLoadState>({ kind: 'loading' })
  const [activeId, setActiveId] = useState<string | null>(null)
  const [revokedMessage, setRevokedMessage] = useState('')
  const requestAbort = useRef<AbortController | null>(null)

  const fetchThreads = useCallback(
    (silent = false) => {
      requestAbort.current?.abort()
      const controller = new AbortController()
      requestAbort.current = controller
      if (!silent) setLoadState({ kind: 'loading' })
      void listConsultations(context, null, controller.signal)
        .then((page) => {
          if (!controller.signal.aborted) {
            setLoadState({ kind: 'ready', items: page.items })
          }
        })
        .catch((cause) => {
          if (!controller.signal.aborted && (!silent || isChatDenied(cause) ||
              cause instanceof AnalysisResultError && cause.status === 503)) {
            setActiveId(null)
            setLoadState({ kind: 'error', message: consultationError(cause) })
          }
        })
    },
    [context],
  )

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
    return () => requestAbort.current?.abort()
  }, [context])

  const activeConversation =
    loadState.kind === 'ready' && activeId
      ? (loadState.items.find((item) => item.conversationId === activeId) ?? null)
      : null

  const handleThreadChanged = useCallback(() => {
    fetchThreads(true)
  }, [fetchThreads])

  const handleThreadRevoked = useCallback(() => {
    setActiveId(null)
    setRevokedMessage('403 · Quyền truy cập cuộc trò chuyện đã thay đổi hoặc bị thu hồi.')
    fetchThreads(true)
  }, [fetchThreads])

  if (activeConversation) {
    return (
      <Suspense
        fallback={
          <div className="quick-chat-body">
            <div className="quick-chat-state" role="status">
              Đang mở khung nhắn tin...
            </div>
          </div>
        }
      >
        <QuickConsultationThread
          key={activeConversation.conversationId}
          context={context}
          conversation={activeConversation}
          onBack={() => setActiveId(null)}
          onChanged={handleThreadChanged}
          onRevoked={handleThreadRevoked}
          onCloseWidget={onClose}
        />
      </Suspense>
    )
  }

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
            onClick={() => {
              setRevokedMessage('')
              fetchThreads(false)
            }}
          >
            {loadState.kind === 'loading' ? 'Đang tải...' : 'Làm mới'}
          </button>
        </div>

        {revokedMessage && (
          <div className="quick-chat-error" role="alert">
            <AuraIcon name="alert" size={16} />
            <p style={{ margin: 0 }}>{revokedMessage}</p>
          </div>
        )}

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
              <button
                type="button"
                className="quick-chat-retry"
                onClick={() => fetchThreads(false)}
              >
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
                Bạn có <strong>{unreadTotal}</strong> tin nhắn chưa đọc. Chọn ca để nhắn trực tiếp.
              </p>
            )}
            <ul className="quick-chat-list" aria-label="Danh sách hội thoại nhanh">
              {loadState.items.slice(0, 8).map((item) => (
                <li key={item.conversationId}>
                  <button
                    type="button"
                    className="quick-chat-thread"
                    onClick={() => {
                      setRevokedMessage('')
                      setActiveId(item.conversationId)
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
                      {item.unreadCount > 0 ? (
                        <span className="quick-chat-unread-pill">{item.unreadCount} mới</span>
                      ) : (
                        <span className="quick-chat-open-hint">Nhắn tin →</span>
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
          className="aura-btn aura-btn-secondary quick-chat-primary-link"
          onClick={onClose}
        >
          Mở toàn màn hình Tư vấn <span aria-hidden="true">↗</span>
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
  const closeRef = useRef<HTMLButtonElement>(null)
  const headingId = useId()

  const isAuthenticated = state.status === 'ready'
  const canConsult =
    isAuthenticated &&
    (state.context.roles.includes('PATIENT') || state.context.roles.includes('DOCTOR'))
  const isAdminOnly = isAuthenticated && !canConsult
  const hidden = matchesPath(location.pathname, HIDDEN_PREFIXES) || isAdminOnly
  const inlineOnMobile = matchesPath(location.pathname, INLINE_MOBILE_PREFIXES)

  const closePanel = useCallback((restoreFocus = false) => {
    setOpen(false)
    if (restoreFocus) {
      queueMicrotask(() => triggerRef.current?.focus())
    }
  }, [])

  useEffect(() => {
    if (!open || hidden) return
    closeRef.current?.focus()
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && event.target instanceof Node &&
          (panelRef.current?.contains(event.target) || triggerRef.current === event.target)) {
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
  }, [open, hidden, closePanel])

  if (hidden) return null

  return (
    <div className={`quick-chat-root${inlineOnMobile ? ' is-inline-on-mobile' : ''}`}>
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
                <p>{canConsult ? 'Nhắn tin trực tiếp với bác sĩ / bệnh nhân' : 'Hỗ trợ & hướng dẫn tư vấn'}</p>
              </div>
            </div>
            <button
              ref={closeRef}
              type="button"
              className="quick-chat-close"
              aria-label="Đóng khung tư vấn nhanh"
              onClick={() => closePanel(true)}
            >
              ×
            </button>
          </header>

          {canConsult ? (
            <AuthenticatedQuickPanel key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`}
              context={state.context} onClose={() => closePanel(false)} />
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
