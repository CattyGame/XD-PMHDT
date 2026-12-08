import styles from '../../components/clinicalDecisionSupport.module.css'
import { useEffect, useState } from 'react'
import type { BackendContext } from '../../api/backendContext'
import { getCadV2Support, getDoctorFileAccess, type CadV2Support, type CadV2Review } from '../../api/doctorReview'
import { getProtectedContent } from '../../api/analysisResult'

export default function CadV2Panel({ context, clinicId, analysisId, onChange, onRequired, onSupport, encounterConfirmed = false }: {
  encounterConfirmed?: boolean
  context: BackendContext; clinicId: string; analysisId: string
  onSupport?: (support: CadV2Support | null) => void
  onRequired: (required: boolean) => void
  onChange: (review: CadV2Review | null) => void
}) {
  const [sameEncounter, setSameEncounter] = useState(false)
  const effectiveEncounter = encounterConfirmed || sameEncounter
  const [support, setSupport] = useState<CadV2Support | null>(null)
  const [decision, setDecision] = useState<CadV2Review['decision'] | ''>('')
  const [conclusion, setConclusion] = useState('')
  const [error, setError] = useState('')
  const [image, setImage] = useState<string | null>(null)
  const [selectedImage, setSelectedImage] = useState<string | null>(null)
  useEffect(() => {
    const abort = new AbortController()
    setSupport(null); setDecision(''); setConclusion(''); onChange(null); onSupport?.(null); setError(''); onRequired(true)
    void getCadV2Support(context, clinicId, analysisId, effectiveEncounter, abort.signal)
      .then(value => { if (!abort.signal.aborted) { setSupport(value); onSupport?.(value); onRequired(value.status!=='DISABLED') } })
      .catch(() => { if (!abort.signal.aborted) setError('Chưa tải được gợi ý CAD V2. Hãy tải lại ca trước khi đánh giá.') })
    return () => abort.abort()
  }, [analysisId, clinicId, effectiveEncounter]) // The parent remounts this form when the account or case changes.
  useEffect(() => {
    const abort = new AbortController()
    let url: string | undefined
    let timer: ReturnType<typeof setTimeout> | undefined
    setImage(null)
    const view = support?.views.find(row => row.analysisId === selectedImage)
    if (view) void (async () => {
      const access = await getDoctorFileAccess(context, clinicId, view.analysisId, view.fileId, abort.signal)
      const blob = await getProtectedContent(access.url, { ...context, clinicContextId: clinicId }, abort.signal)
      if (!['image/png', 'image/jpeg'].includes(blob.type.split(';')[0])) throw new Error('Invalid image')
      abort.signal.throwIfAborted()
      const remaining = Date.parse(access.expiresAt) - Date.now()
      if (!Number.isFinite(remaining) || remaining <= 0) throw new Error('Expired image')
      url = URL.createObjectURL(blob); setImage(url)
      timer = setTimeout(() => { setImage(null); if (url) URL.revokeObjectURL(url) }, remaining)
    })().catch(() => { if (!abort.signal.aborted) setError('Chưa tải được ảnh nguồn CAD V2.') })
    return () => { abort.abort(); if (url) URL.revokeObjectURL(url); if (timer) clearTimeout(timer) }
  }, [selectedImage, support, analysisId, clinicId])
  function update(nextDecision: typeof decision, nextConclusion: string) {
    setDecision(nextDecision); setConclusion(nextConclusion)
    onChange(support && nextDecision && (support.snapshotDigest || support.status==='UNAVAILABLE' && nextDecision==='NOT_ASSESSED') ? {
      sameEncounter: effectiveEncounter, snapshotDigest: support.snapshotDigest, decision: nextDecision, source: support,
      ...(nextConclusion.trim() ? { conclusion: nextConclusion.trim() } : {}),
    } : null)
  }
  if (support?.status === 'DISABLED') return null
  return <fieldset className={styles.cadPanel} aria-label="Gợi ý xem lại CAD V2">
    <legend>Bệnh mạch vành · gợi ý bổ sung CAD V2</legend>
    <p>AI tìm tín hiệu cần bác sĩ xem lại bệnh mạch vành từ các ảnh trong cùng lượt khám.</p>
    {encounterConfirmed ? <p>Đang đối chiếu nhóm ảnh cùng lượt khám đã xác nhận phía trên.</p> : <label className={styles.encounter}><input type="checkbox" checked={sameEncounter}
      onChange={event => { setSelectedImage(null); setSameEncounter(event.target.checked) }} />
      Tôi xác nhận toàn bộ ảnh trong lượt tải này thuộc cùng bệnh nhân và cùng lượt khám</label>}
    {!effectiveEncounter && <p>Đang xét riêng ảnh hiện tại. Xác nhận phía trên để đối chiếu thêm các ảnh cùng lượt khám.</p>}
    {error && <p role="alert">{error}</p>}
    {!support && !error && <p role="status">Đang đọc gợi ý CAD V2…</p>}
    {support && <>
      <div className={styles.cadNotice} data-state={support.status} role="status">
        <strong>{support.status === 'REVIEW_SUGGESTED' ? 'Có tín hiệu cần xem lại bệnh mạch vành'
          : support.status === 'NO_REVIEW_SIGNAL' ? 'Chưa kích hoạt gợi ý xem lại'
          : 'Chưa đủ dữ liệu để đưa gợi ý'}</strong>
        <span>{support.summary}</span>
      </div>
      {support.views.length > 0 && <ul className={styles.sourceList} aria-label="Ảnh dùng cho gợi ý CAD">
        {support.views.map((view, index) => <li key={view.analysisId} data-trigger={view.analysisId === support.triggerAnalysisId}>
          <div><span>{index === 0 ? 'Ảnh đầu theo tên tệp' : 'Ảnh bổ sung'}</span><code>{view.fileName}</code>
            {view.analysisId === support.triggerAnalysisId && <strong>Ảnh kích hoạt gợi ý</strong>}</div>
          <button className="aura-btn aura-btn-secondary" type="button" onClick={() => setSelectedImage(view.analysisId)}>Xem ảnh nguồn {index + 1}</button>
        </li>)}
      </ul>}
      {image && <figure className={styles.sourceImage}>
        <img src={image} alt="Ảnh đáy mắt nguồn dùng cho gợi ý CAD V2" />
        <figcaption>{support.views.find(view => view.analysisId === selectedImage)?.fileName}</figcaption>
      </figure>}
      {<>
        <label>Xử lý gợi ý CAD V2<select aria-label="Xử lý gợi ý CAD V2" value={decision}
          onChange={event => update(event.target.value as typeof decision, conclusion)}>
          <option value="">Chọn cách xử lý</option>
          {support.snapshotDigest && <><option value="ACKNOWLEDGED">Đã xem gợi ý</option>
          <option value="EDITED">Ghi nhận định riêng</option></>}
          <option value="NOT_ASSESSED">Chưa đánh giá CAD</option>
        </select></label>
        {decision === 'EDITED' && <label>Nhận định CAD của bác sĩ<textarea aria-label="Nhận định CAD của bác sĩ"
          value={conclusion} maxLength={2000} onChange={event => update(decision, event.target.value)} /></label>}
      </>}
      <details className={styles.sourceDetails}>
        <summary>Phạm vi gợi ý và cách đối chiếu ảnh</summary>
        <p>V1 là mô hình systemic chính; V2 bổ sung tín hiệu nghiên cứu CAD. Quy tắc dùng khoảng 0,03
          tính từ ngưỡng nghiên cứu của ảnh đầu, rồi đối chiếu ảnh bổ sung. Bác sĩ xem ảnh cùng tiền sử và thông tin khám.</p>
        <p>Điểm chưa hiệu chuẩn. Trạng thái chưa kích hoạt vẫn cần bác sĩ đánh giá lâm sàng riêng.</p>
      </details>
    </>}
  </fieldset>
}
