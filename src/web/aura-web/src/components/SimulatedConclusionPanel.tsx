import './SimulatedConclusionPanel.css'
import { useEffect, useMemo, useRef, useState } from 'react'
import type { BackendContext } from '../api/backendContext'
import { getSimulatedConclusion, saveSimulatedReview, simulatedConclusionsEnabled, simulatedLabel, type SimulatedConclusion } from '../api/simulatedConclusions'
import ReportDownloadButton from './ReportDownloadButton'

type Props = { analysisId: string; resultVersion: number; context: BackendContext; clinicId?: string }
export default function SimulatedConclusionPanel(props: Props) {
  if (!simulatedConclusionsEnabled()) return null
  return <ConclusionPanel key={props.analysisId + ':' + props.resultVersion + ':' + props.context.accountId + ':' + (props.clinicId ?? props.context.clinicContextId ?? '')} {...props} />
}
function ConclusionPanel({ analysisId, resultVersion, context: session, clinicId }: Props) {
  const context = useMemo(() => clinicId ? { ...session, clinicContextId: clinicId } : session, [session, clinicId])
  const [view, setView] = useState<SimulatedConclusion>()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const [decision, setDecision] = useState<'CONFIRMED' | 'AMENDED'>('CONFIRMED')
  const [conclusion, setConclusion] = useState('')
  const [recommendation, setRecommendation] = useState('')
  const saving = useRef<AbortController | undefined>(undefined)
  useEffect(() => {
    const controller = new AbortController()
    setView(undefined); setError('')
    void getSimulatedConclusion(analysisId, resultVersion, context, controller.signal).then(value => {
      if (controller.signal.aborted) return
      setView(value)
      setConclusion(value.review?.conclusion ?? value.findings.map(f => f.conclusion).join('\n'))
      setRecommendation(value.review?.recommendation ?? value.findings.map(f => f.recommendation).join('\n'))
      setDecision(value.review?.decision ?? 'CONFIRMED')
    }).catch(() => { if (!controller.signal.aborted) setError('Chưa tải được kết luận giả lập. Kết quả AI thật vẫn ở bên dưới.') })
    return () => { controller.abort(); saving.current?.abort() }
  }, [analysisId, resultVersion, context, attempt])
  async function save() {
    if (!view || saving.current) return
    const controller = new AbortController(); saving.current = controller; setBusy(true); setError('')
    try {
      const value = await saveSimulatedReview(analysisId, resultVersion, { baseVersion: view.review?.version ?? 0,
        sourceResultId: view.sourceResultId, decision, conclusion, recommendation }, context, controller.signal)
      if (!controller.signal.aborted) setView(value)
    } catch { if (!controller.signal.aborted) setError('Chưa lưu được. Nếu nguồn AI hoặc kết luận đã đổi, hãy tải lại trước khi sửa.') }
    finally { if (saving.current === controller) { saving.current = undefined; setBusy(false) } }
  }
  return <section className="aura-card simulated-conclusion" aria-label={simulatedLabel}>
    <span className="aura-badge aura-badge-warning">{simulatedLabel}</span>
    <h2>Kết luận bệnh theo kịch bản</h2>
    <p>Chỉ phần kết luận bệnh này là giả lập. Số đo, DR, mask, Grad-CAM và đầu ra V1/V2 bên dưới vẫn do AI thật xử lý.</p>
    {error && <p role="alert">{error}</p>}
    {!view && !error && <p role="status">Đang tải kết luận giả lập sau khi AI hoàn tất...</p>}
    <button type="button" disabled={busy} onClick={() => setAttempt(n => n + 1)}>Tải lại kết luận giả lập</button>
    {view && <>
      <p><small>Kịch bản {view.scenarioCode} · Nguồn AI v{view.sourceResultVersion}</small></p>
      <div className="simulated-conclusion__scroll"><table>
        <thead><tr><th scope="col">Nhánh bệnh</th><th scope="col">Kết luận giả lập</th><th scope="col">Bác sĩ đối chiếu</th></tr></thead>
        <tbody>{view.findings.map(f => <tr key={f.code}><th scope="row">{f.name}</th><td>{f.conclusion}</td><td>{f.recommendation}</td></tr>)}</tbody>
      </table></div>
      <p><small>{view.findings[0].warning}</small></p>
      {view.review && <div role="status"><strong>Đã {view.review.decision === 'AMENDED' ? 'chỉnh sửa' : 'xác nhận'} kết luận giả lập · v{view.review.version}</strong><p style={{ whiteSpace: 'pre-line' }}>{view.review.conclusion}</p><p style={{ whiteSpace: 'pre-line' }}>{view.review.recommendation}</p></div>}
      {context.roles.includes('DOCTOR') && context.clinicContextId && <form onSubmit={e => { e.preventDefault(); void save() }}>
        <fieldset disabled={busy}><legend>Bác sĩ xử lý kết luận giả lập</legend>
          <p><label>Quyết định <select value={decision} onChange={e => setDecision(e.target.value as typeof decision)}><option value="CONFIRMED">Xác nhận kịch bản</option><option value="AMENDED">Chỉnh sửa kịch bản</option></select></label></p>
          <p><label>Kết luận <textarea required maxLength={2000} rows={4} value={conclusion} onChange={e => setConclusion(e.target.value)} /></label></p>
          <p><label>Đề nghị đối chiếu <textarea required maxLength={2000} rows={3} value={recommendation} onChange={e => setRecommendation(e.target.value)} /></label></p>
          <button type="submit" className="aura-btn aura-btn-primary" disabled={!conclusion.trim() || !recommendation.trim()}>{busy ? 'Đang lưu...' : 'Lưu xử lý kết luận giả lập'}</button>
        </fieldset>
      </form>}
      <p><ReportDownloadButton resource="analyses" resourceId={analysisId} format="pdf" context={context} simulatedConclusion label="Tải PDF có kết luận giả lập" /></p>
      <small>Xác nhận tại đây chỉ lưu cho kịch bản, không sửa kết quả mô hình hoặc hồ sơ đánh giá lâm sàng thật.</small>
    </>}
  </section>
}
