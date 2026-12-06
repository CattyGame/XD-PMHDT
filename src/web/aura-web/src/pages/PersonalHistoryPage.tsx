import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { getPersonalHistory, type PersonalHistoryPage } from '../api/personalHistory'
import { AnalysisResultError, analysisErrorMessage } from '../api/analysisResult'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './PersonalHistoryPage.css'

const processing = new Map([
  ['QUEUED', 'Chờ xử lý'], ['PROCESSING', 'Đang phân tích'], ['COMPLETED', 'AI đã xử lý xong'],
  ['FAILED', 'Xử lý thất bại'], ['LOW_QUALITY', 'Ảnh không đạt chất lượng'],
  ['REJECTED', 'Đã từ chối'], ['DUPLICATE', 'Ảnh trùng'], ['QUARANTINE', 'Đã cách ly'],
])
const review = new Map([
  ['NOT_REQUIRED', 'Không yêu cầu đánh giá'], ['PENDING', 'Chờ đánh giá'],
  ['IN_REVIEW', 'Đang đánh giá'], ['REVIEWED', 'Đã đánh giá'], ['CORRECTION_REQUIRED', 'Cần điều chỉnh'],
])
const date = new Intl.DateTimeFormat('vi-VN', { dateStyle: 'medium', timeStyle: 'short' })

function History({ context }: { context: BackendContext }) {
  const [cursor, setCursor] = useState<string>()
  const [reload, setReload] = useState(0)
  const [page, setPage] = useState<PersonalHistoryPage | null>(null)
  const [loading, setLoading] = useState(true)
  const [resolvedContext, setResolvedContext] = useState<BackendContext>()
  const [error, setError] = useState('')
  const seen = useRef(new Set<string>())
  useEffect(() => {
    const controller = new AbortController()
    void getPersonalHistory(context, cursor, controller.signal).then(value => {
      if (!controller.signal.aborted) {
        if (value.nextCursor && (value.nextCursor === cursor || seen.current.has(value.nextCursor))) {
          setError('Không thể tải lượt cũ hơn. Hãy tải lại từ lượt mới nhất.')
        } else setPage(value)
      }
    }).catch(cause => { if (!controller.signal.aborted) setError(cause instanceof AnalysisResultError ? analysisErrorMessage(cause) : 'Không thể tải lịch sử cá nhân.') })
      .finally(() => {
        if (!controller.signal.aborted) {
          setResolvedContext(context)
          setLoading(false)
        }
      })
    return () => controller.abort()
  }, [context, cursor, reload])

  function startLoading() {
    setPage(null)
    setLoading(true)
    setError('')
  }
  const waiting = loading || resolvedContext !== context

  return <WorkspaceShell context={context} tone="patient" title="Lịch sử phân tích cá nhân"
    subtitle="Xem lại các lượt gửi ảnh và trạng thái đánh giá của bác sĩ."
    breadcrumb={[{ label: 'Tổng quan', to: '/' }, { label: 'Lịch sử phân tích cá nhân' }]}>
    <section className="aura-card personal-history" aria-labelledby="personal-history-list">
      <h2 id="personal-history-list">Các lượt phân tích</h2>
      {waiting && <p className="aura-callout aura-callout-info" role="status">Đang tải lịch sử…</p>}
      {!waiting && error && <p className="aura-callout aura-callout-danger" role="alert">{error}</p>}
      {!waiting && page && (page.items.length ? <div className="personal-history-table-wrap" role="region"
        aria-label="Bảng lịch sử có thể cuộn ngang" tabIndex={0}>
        <table className="personal-history-table" aria-label="Lịch sử cá nhân">
          <thead><tr><th scope="col">Ngày tiếp nhận</th><th scope="col">Xử lý AI</th><th scope="col">Đánh giá bác sĩ</th><th scope="col">Kết quả</th></tr></thead>
          <tbody>{page.items.map(item => <tr key={item.analysisId}>
            <td><time dateTime={item.createdAt}>{date.format(new Date(item.createdAt))}</time></td>
            <td><span className="aura-badge">{processing.get(item.processingStatus) ?? item.processingStatus}</span></td>
            <td>{review.get(item.reviewStatus) ?? item.reviewStatus}</td>
            <td><Link className="aura-btn aura-btn-secondary" to={`/analyses/${item.analysisId}`}>Xem kết quả</Link></td>
          </tr>)}</tbody>
        </table>
      </div> : <p className="personal-history-empty">{cursor ? 'Lượt này chưa có kết quả để hiển thị.' : 'Chưa có lượt phân tích cá nhân.'}</p>)}
      <nav className="personal-history-actions" aria-label="Phân trang lịch sử">
        <button className="aura-btn aura-btn-secondary" type="button" disabled={waiting} onClick={() => {
          startLoading()
          seen.current.clear()
          setCursor(undefined)
          setReload(value => value + 1)
        }}><AuraIcon name="refresh" size={16} /> Lượt mới nhất / Tải lại</button>
        {!waiting && page?.nextCursor && <button className="aura-btn aura-btn-primary" type="button" onClick={() => {
          startLoading()
          if (cursor) seen.current.add(cursor)
          setCursor(page.nextCursor ?? undefined)
        }}>Các lượt cũ hơn</button>}
      </nav>
    </section>
  </WorkspaceShell>
}
export default function PersonalHistoryPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <History key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`} context={state.context} />
}
