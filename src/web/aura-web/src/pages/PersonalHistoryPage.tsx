import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { getPersonalHistory, type PersonalHistoryPage } from '../api/personalHistory'
import { AnalysisResultError, analysisErrorMessage } from '../api/analysisResult'

function History({ context }: { context: BackendContext }) {
  const [cursor, setCursor] = useState<string>()
  const [reload, setReload] = useState(0)
  const [page, setPage] = useState<PersonalHistoryPage | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const seen = useRef(new Set<string>())
  useEffect(() => {
    const controller = new AbortController()
    setPage(null); setLoading(true); setError('')
    getPersonalHistory(context, cursor, controller.signal).then(value => {
      if (!controller.signal.aborted) {
        if (value.nextCursor && (value.nextCursor === cursor || seen.current.has(value.nextCursor))) {
          setError('Con trỏ lịch sử không hợp lệ. Hãy tải lại từ lượt mới nhất.')
        } else setPage(value)
      }
    }).catch(cause => { if (!controller.signal.aborted) setError(cause instanceof AnalysisResultError ? analysisErrorMessage(cause) : 'Không thể tải lịch sử cá nhân.') })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [context, cursor, reload])
  return <main className="batch-page"><Link to="/">Trang chủ</Link><h1>Lịch sử phân tích cá nhân</h1>
    <p>Các ảnh đáy mắt thuộc hồ sơ cá nhân của bạn. Kết quả AI nghiên cứu không thay thế chẩn đoán.</p>
    {loading && <p role="status">Đang tải lịch sử…</p>}{error && <p role="alert">{error}</p>}
    {page && (page.items.length ? <table className="batch-detail-table" aria-label="Lịch sử cá nhân">
      <thead><tr><th scope="col">Ngày tiếp nhận</th><th scope="col">Xử lý AI</th><th scope="col">Đánh giá bác sĩ</th><th scope="col">Kết quả</th></tr></thead>
      <tbody>{page.items.map(item => <tr key={item.analysisId}><td>{new Date(item.createdAt).toLocaleString('vi-VN')}</td>
        <td>{item.processingStatus}</td><td>{item.reviewStatus}</td><td><Link to={`/analyses/${item.analysisId}`}>Xem kết quả</Link></td></tr>)}</tbody>
    </table> : <p>Chưa có lượt phân tích cá nhân.</p>)}
    <button type="button" disabled={loading} onClick={() => { seen.current.clear(); setCursor(undefined); setReload(value => value + 1) }}>Lượt mới nhất / Tải lại</button>{' '}
    {page?.nextCursor && <button type="button" disabled={loading} onClick={() => {
      if (cursor) seen.current.add(cursor)
      setCursor(page.nextCursor!)
    }}>Các lượt cũ hơn</button>}
  </main>
}
export default function PersonalHistoryPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return <History key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`} context={state.context} />
}
