import { useEffect, useState } from 'react'
import type { BackendContext } from '../../api/backendContext'
import { getCadV2Support, getDoctorFileAccess, type CadV2Support, type CadV2Review } from '../../api/doctorReview'
import { getProtectedContent } from '../../api/analysisResult'

export default function CadV2Panel({ context, clinicId, analysisId, onChange, onRequired }: {
  context: BackendContext; clinicId: string; analysisId: string
  onRequired: (required: boolean) => void
  onChange: (review: CadV2Review | null) => void
}) {
  const [sameEncounter, setSameEncounter] = useState(false)
  const [support, setSupport] = useState<CadV2Support | null>(null)
  const [decision, setDecision] = useState<CadV2Review['decision'] | ''>('')
  const [conclusion, setConclusion] = useState('')
  const [error, setError] = useState('')
  const [image, setImage] = useState<string | null>(null)
  const [selectedImage, setSelectedImage] = useState<string | null>(null)
  useEffect(() => {
    const abort = new AbortController()
    setSupport(null); setDecision(''); setConclusion(''); onChange(null); setError('')
    void getCadV2Support(context, clinicId, analysisId, sameEncounter, abort.signal)
      .then(value => { if (!abort.signal.aborted) { setSupport(value); onRequired(Boolean(value.snapshotDigest)) } })
      .catch(() => { if (!abort.signal.aborted) setError('Chưa tải được gợi ý CAD V2. Hãy tải lại ca trước khi đánh giá.') })
    return () => abort.abort()
  }, [analysisId, clinicId, sameEncounter]) // The parent remounts this form when the account or case changes.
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
    onChange(support?.snapshotDigest && nextDecision ? {
      sameEncounter, snapshotDigest: support.snapshotDigest, decision: nextDecision, source: support,
      ...(nextConclusion.trim() ? { conclusion: nextConclusion.trim() } : {}),
    } : null)
  }
  if (support?.status === 'DISABLED') return null
  return <fieldset aria-label="Gợi ý xem lại CAD V2">
    <legend>Gợi ý xem lại bệnh mạch vành · V2 nghiên cứu</legend>
    <p>Systemic V1 là mô hình chính. V2 bổ sung tín hiệu để bác sĩ xem lại cùng thông tin khám.</p>
    <label><input type="checkbox" checked={sameEncounter}
      onChange={event => { setSelectedImage(null); setSameEncounter(event.target.checked) }} />
      Tôi xác nhận toàn bộ ảnh trong lượt tải này thuộc cùng bệnh nhân và cùng lượt khám</label>
    {!sameEncounter && <p>Đang xem riêng ảnh hiện tại. Xác nhận phía trên để xét các ảnh khác trong lượt tải.</p>}
    {error && <p role="alert">{error}</p>}
    {!support && !error && <p role="status">Đang đọc gợi ý CAD V2…</p>}
    {support && <>
      <p role="status">{support.summary}</p>
      {support.views.map((view, index) => <p key={view.analysisId}>
        {index === 0 ? 'Ảnh đầu theo tên tệp' : 'Ảnh bổ sung'} · {view.fileName}
        {view.analysisId === support.triggerAnalysisId && <strong> · Ảnh kích hoạt gợi ý</strong>}
        {' '}<button type="button" onClick={() => setSelectedImage(view.analysisId)}>Xem ảnh nguồn {index + 1}</button>
      </p>)}
      {image && <img src={image} alt="Ảnh đáy mắt nguồn dùng cho gợi ý CAD V2" style={{ maxWidth: '100%', maxHeight: 400 }} />}
      <p>Điểm nghiên cứu chưa hiệu chuẩn. Bác sĩ đối chiếu ảnh, tiền sử và khám trước khi kết luận.
        Chưa kích hoạt gợi ý vẫn cần đánh giá riêng.</p>
      {support.snapshotDigest && <>
        <label>Xử lý gợi ý CAD V2<select aria-label="Xử lý gợi ý CAD V2" value={decision}
          onChange={event => update(event.target.value as typeof decision, conclusion)}>
          <option value="">Chọn cách xử lý</option>
          <option value="ACKNOWLEDGED">Đã xem gợi ý</option>
          <option value="EDITED">Ghi nhận định riêng</option>
          <option value="NOT_ASSESSED">Chưa đánh giá CAD</option>
        </select></label>
        {decision === 'EDITED' && <label>Nhận định CAD của bác sĩ<textarea aria-label="Nhận định CAD của bác sĩ"
          value={conclusion} maxLength={2000} onChange={event => update(decision, event.target.value)} /></label>}
      </>}
    </>}
  </fieldset>
}
