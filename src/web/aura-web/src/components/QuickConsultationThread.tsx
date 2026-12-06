import { useEffect, useRef, type FormEvent, type KeyboardEvent as ReactKeyboardEvent } from 'react'
import { Link } from 'react-router-dom'
import { validChatText, type Consultation } from '../api/consultations'
import type { BackendContext } from '../api/backendContext'
import useConsultationThread from '../hooks/useConsultationThread'
import AuraIcon from './common/AuraIcons'

const timeFormat = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'short', timeStyle: 'short' })

const streamLabels = {
  live: 'Trực tiếp',
  connecting: 'Đang kết nối lại...',
  rest: 'Đồng bộ API',
  offline: 'Ngoại tuyến',
} as const

export default function QuickConsultationThread({
  context,
  conversation,
  onBack,
  onChanged,
  onRevoked,
  onCloseWidget,
}: {
  context: BackendContext
  conversation: Consultation
  onBack: () => void
  onChanged: () => void
  onRevoked: () => void
  onCloseWidget: () => void
}) {
  const thread = useConsultationThread(context, conversation.conversationId, onChanged, onRevoked)
  const listRef = useRef<HTMLUListElement>(null)
  const owner = context.accountId.toLowerCase()
  const isDoctor = context.roles.includes('DOCTOR')

  useEffect(() => {
    const el = listRef.current
    if (!el) return
    el.scrollTop = el.scrollHeight
  }, [thread.messages.length])

  const sendBlocked =
    !thread.ready ||
    thread.busy ||
    thread.stream === 'offline' ||
    conversation.status !== 'OPEN' ||
    (!thread.pending && !validChatText(thread.draft))

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!sendBlocked) void thread.send()
  }

  const handleTextareaKeyDown = (event: ReactKeyboardEvent<HTMLTextAreaElement>) => {
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) {
      event.preventDefault()
      if (!sendBlocked) void thread.send()
    }
  }

  return (
    <div className="quick-chat-thread-view">
      <div className="quick-chat-subbar">
        <button type="button" className="quick-chat-back-btn" onClick={onBack}>
          ← Danh sách
        </button>
        <div className="quick-chat-subbar-info">
          <strong>Ca {conversation.analysisId.slice(0, 8)}</strong>
          <span className={`quick-chat-stream quick-chat-stream-${thread.stream}`}>
            {streamLabels[thread.stream]}
          </span>
        </div>
        <Link
          to={`/consultations/${conversation.conversationId}`}
          className="quick-chat-expand-link"
          title="Mở toàn màn hình"
          aria-label="Mở hội thoại toàn màn hình"
          onClick={onCloseWidget}
        >
          ↗
        </Link>
      </div>

      {conversation.unreadCount > 0 && (
        <div className="quick-chat-unread-bar">
          <span>{conversation.unreadCount} tin chưa đọc</span>
          <button
            type="button"
            className="quick-chat-mark-read"
            disabled={thread.busy || thread.stream === 'offline' || thread.messages.length === 0}
            onClick={() => void thread.markRead()}
          >
            Đánh dấu đã đọc
          </button>
        </div>
      )}

      {thread.error && (
        <div className="quick-chat-inline-error" role="alert">
          <AuraIcon name="alert" size={15} />
          <span>{thread.error}</span>
          <button
            type="button"
            className="quick-chat-inline-sync"
            disabled={thread.busy}
            onClick={() => void thread.refresh()}
          >
            Đồng bộ
          </button>
        </div>
      )}

      <ul
        ref={listRef}
        className="quick-chat-messages"
        aria-label="Tin nhắn tư vấn nhanh"
        tabIndex={0}
      >
        {thread.olderAvailable && (
          <li className="quick-chat-older-row">
            <button
              type="button"
              className="quick-chat-older-btn"
              disabled={thread.busy}
              onClick={() => void thread.older()}
            >
              Tải tin cũ hơn
            </button>
          </li>
        )}

        {thread.loading && thread.messages.length === 0 && (
          <li className="quick-chat-empty-msg" role="status">
            Đang tải lịch sử tin nhắn...
          </li>
        )}

        {!thread.loading && thread.messages.length === 0 && (
          <li className="quick-chat-empty-msg">
            Chưa có tin nhắn nào. Hãy nhập nội dung bên dưới để trao đổi với{' '}
            {isDoctor ? 'bệnh nhân' : 'bác sĩ'}.
          </li>
        )}

        {thread.messages.map((message) => {
          const own = message.senderAccountId === owner
          return (
            <li
              key={message.messageId}
              className={`quick-chat-bubble-row ${own ? 'is-own' : 'is-peer'}`}
            >
              <div className="quick-chat-bubble">
                <p className="quick-chat-bubble-text">{message.text}</p>
                <div className="quick-chat-bubble-meta">
                  <span>{own ? 'Bạn' : isDoctor ? 'Bệnh nhân' : 'Bác sĩ'}</span>
                  <time dateTime={message.sentAt}>
                    {timeFormat.format(new Date(message.sentAt))}
                  </time>
                  {own && message.deliveryState === 'READ' && (
                    <span className="quick-chat-read-flag">Đã đọc</span>
                  )}
                </div>
              </div>
            </li>
          )
        })}
      </ul>

      {conversation.status === 'OPEN' ? (
        <form className="quick-chat-composer" onSubmit={handleSubmit}>
          <textarea
            rows={2}
            value={thread.draft}
            disabled={thread.busy || Boolean(thread.pending)}
            aria-label="Nhập tin nhắn tư vấn nhanh"
            placeholder={
              thread.stream === 'offline'
                ? 'Đang ngoại tuyến · bản nháp được giữ trong phiên'
                : 'Nhập tin nhắn... (Enter để gửi)'
            }
            onChange={(event) => thread.setDraft(event.target.value)}
            onKeyDown={handleTextareaKeyDown}
          />
          {thread.draft && !validChatText(thread.draft) && (
            <p className="quick-chat-validation">
              Nhập từ 1 đến 4.000 ký tự (tối đa 16 KiB).
            </p>
          )}
          <div className="quick-chat-composer-actions">
            <span className="quick-chat-composer-hint">
              {thread.pending ? 'Tin trước chưa gửi được' : 'Shift + Enter xuống dòng'}
            </span>
            <button
              type="submit"
              className="aura-btn aura-btn-primary quick-chat-send-btn"
              disabled={sendBlocked}
            >
              {thread.busy
                ? 'Đang gửi...'
                : thread.pending
                  ? 'Gửi lại tin này'
                  : 'Gửi'}
            </button>
          </div>
        </form>
      ) : (
        <div className="quick-chat-closed-note">
          Cuộc trò chuyện này đã đóng. Bạn vẫn có thể xem lại lịch sử tin nhắn.
        </div>
      )}
    </div>
  )
}
