import { useState, type FormEvent } from 'react'
import type { ReviewRequest, RiskLevel } from '../../api/doctorReview'
import type { DecisionSupport, DrFinding } from '../../api/clinicalDecisionSupport'
import { drFindingLabels } from '../../components/ClinicalDecisionSupportCard'
import styles from './doctor.module.css'

type Props = {
  baseVersion: number
  aiRisk: RiskLevel | null
  aiResultVersion?: number
  decisionSupport?: DecisionSupport
  disabled?: boolean
  reviewed?: boolean
  onSubmit: (review: ReviewRequest) => Promise<void>
}
const riskNames: Record<RiskLevel, string> = { LOW: 'Thấp', MODERATE: 'Trung bình', HIGH: 'Cao' }

export default function DoctorReviewForm(props: Props) {
  return props.decisionSupport
    ? <StructuredDoctorReviewForm key={`${props.baseVersion}:${props.aiResultVersion}:${props.decisionSupport.version}`}
        {...props} decisionSupport={props.decisionSupport} />
    : <LegacyDoctorReviewForm {...props} />
}

function StructuredDoctorReviewForm({ baseVersion, aiResultVersion, decisionSupport: support, disabled, reviewed, onSubmit }:
  Props & { decisionSupport: DecisionSupport }) {
  const modelFinding = support.screeningStatus === 'POSITIVE' ? 'DR' : support.screeningStatus === 'NEGATIVE' ? 'NO_DR' : null
  const [decision, setDecision] = useState<'approve' | 'correct'>(modelFinding ? 'approve' : 'correct')
  const [finding, setFinding] = useState<DrFinding | ''>('')
  const [conclusion, setConclusion] = useState('')
  const [recommendation, setRecommendation] = useState('')
  const [reason, setReason] = useState('')
  const [sending, setSending] = useState(false)
  const [validation, setValidation] = useState('')
  const missingVersion = !Number.isSafeInteger(aiResultVersion) || (aiResultVersion ?? 0) < 1

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (disabled || reviewed || sending || missingVersion) return
    const drFinding = decision === 'approve' ? modelFinding : finding
    if (!drFinding || !conclusion.trim() || !recommendation.trim() ||
      conclusion.trim().length > 2000 || recommendation.trim().length > 2000) {
      setValidation('Vui lòng chọn nhận định DR, nhập kết luận lâm sàng và khuyến nghị của bác sĩ (tối đa 2000 ký tự mỗi mục).')
      return
    }
    if (decision === 'correct' && !reason.trim()) {
      setValidation('Vui lòng nhập lý do điều chỉnh nhận định DR.')
      return
    }
    const clinicalReview = { drFinding, conclusion: conclusion.trim(), recommendation: recommendation.trim(),
      aiResultVersion: aiResultVersion!, cdsVersion: support.version }
    const payload: ReviewRequest = decision === 'approve'
      ? { isApproved: true, baseVersion, clinicalReview }
      : { isApproved: false, baseVersion, clinicalReview, reason: reason.trim() }
    setValidation('')
    setSending(true)
    try { await onSubmit(payload) } finally { setSending(false) }
  }

  return <section className={styles.formPanel} aria-labelledby="doctor-review-heading">
    <div className={styles.sectionTitle}><h2 id="doctor-review-heading">Kết luận của bác sĩ</h2>
      <small>Phiên bản đánh giá: {baseVersion} · kết quả AI: {aiResultVersion ?? 'Chưa có'} · {support.version}</small></div>
    {reviewed ? <p role="status" className={styles.success}>Ca chụp đã được đánh giá. Không gửi ghi đè kết luận cũ.</p> : <>
      {missingVersion && <p className={styles.error}>Chưa có phiên bản kết quả AI hợp lệ. Hãy tải lại chi tiết trước khi đánh giá.</p>}
      <form onSubmit={(event) => void submit(event)} noValidate>
        <fieldset disabled={Boolean(disabled || sending || missingVersion)}>
          <legend>Đánh giá sàng lọc DR</legend>
          <label className={styles.option}><input type="radio" name="doctor-decision" checked={decision === 'approve'}
            disabled={!modelFinding} onChange={() => setDecision('approve')} /> Đồng ý với nhận định DR của AI</label>
          <label className={styles.option}><input type="radio" name="doctor-decision" checked={decision === 'correct'}
            onChange={() => setDecision('correct')} /> Điều chỉnh nhận định DR</label>
          {modelFinding ? <p className={styles.hint}>Nhận định AI: {drFindingLabels[modelFinding]}. Xác nhận không tạo mức nguy cơ lâm sàng.</p>
            : <p className={styles.hint}>Bằng chứng sàng lọc AI chưa khả dụng; bác sĩ có thể lưu nhận định riêng và lý do.</p>}
          {decision === 'correct' && <div className={styles.formFields}>
            <label>Nhận định DR của bác sĩ<select value={finding} aria-required="true"
              onChange={event => setFinding(event.target.value as DrFinding | '')}>
              <option value="">Chọn nhận định</option>
              <option value="DR">Có dấu hiệu DR</option><option value="NO_DR">Không ghi nhận dấu hiệu DR</option>
              <option value="UNDETERMINED">Chưa xác định</option>
            </select></label>
            <label>Lý do điều chỉnh (bắt buộc)<textarea aria-label="Lý do điều chỉnh" aria-required="true"
              value={reason} maxLength={1000} rows={3} onChange={event => setReason(event.target.value)} /></label>
          </div>}
          <label className={styles.notesLabel}>Kết luận lâm sàng<textarea value={conclusion} maxLength={2000}
            aria-required="true" rows={4} onChange={event => setConclusion(event.target.value)} /></label>
          <label className={styles.notesLabel}>Khuyến nghị của bác sĩ<textarea value={recommendation} maxLength={2000}
            aria-required="true" rows={4} onChange={event => setRecommendation(event.target.value)} /></label>
          {validation && <p role="alert" className={styles.error}>{validation}</p>}
          <button className={styles.primary} type="submit">{sending ? 'Đang lưu...' : 'Xác nhận và lưu đánh giá'}</button>
        </fieldset>
      </form>
    </>}
  </section>
}

function LegacyDoctorReviewForm({ baseVersion, aiRisk, disabled, reviewed, onSubmit }: Props) {
  const [decision, setDecision] = useState<'approve' | 'correct'>('approve')
  const [correctedRisk, setCorrectedRisk] = useState<RiskLevel>('LOW')
  const [reason, setReason] = useState('')
  const [notes, setNotes] = useState('')
  const [sending, setSending] = useState(false)
  const [validation, setValidation] = useState('')

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (disabled || reviewed || sending) return
    if (decision === 'correct' && !reason.trim()) {
      setValidation('Vui lòng nhập lý do điều chỉnh mức nguy cơ.')
      return
    }
    setValidation('')
    const payload: ReviewRequest = decision === 'approve'
      ? { isApproved: true, baseVersion, doctorNotes: notes.trim() }
      : { isApproved: false, baseVersion, correctedRiskLevel: correctedRisk,
          reason: reason.trim(), doctorNotes: notes.trim() }
    setSending(true)
    try { await onSubmit(payload) } finally { setSending(false) }
  }

  return <section className={styles.formPanel} aria-labelledby="doctor-review-heading">
    <div className={styles.sectionTitle}><h2 id="doctor-review-heading">Kết luận của bác sĩ</h2>
      <small>Review version đang mở: {baseVersion}</small></div>
    {reviewed ? <p role="status" className={styles.success}>Ca chụp đã được đánh giá. Không gửi ghi đè kết luận cũ.</p> :
      <form onSubmit={(event) => void submit(event)}>
        <fieldset disabled={Boolean(disabled || sending)}>
          <legend>Xác nhận kết quả AI</legend>
          <label className={styles.option}><input type="radio" name="doctor-decision" checked={decision === 'approve'}
            onChange={() => setDecision('approve')} /> Đồng ý với kết quả AI hiện tại</label>
          <label className={styles.option}><input type="radio" name="doctor-decision" checked={decision === 'correct'}
            onChange={() => setDecision('correct')} /> Điều chỉnh mức nguy cơ</label>
          {decision === 'approve' && <p className={styles.hint}>Nguy cơ AI: {aiRisk ? riskNames[aiRisk] : 'Chưa có đánh giá nguy cơ'}. Xác nhận không tạo mức nguy cơ mới.</p>}
          {decision === 'correct' && <div className={styles.formFields}>
            <label>Mức nguy cơ sau điều chỉnh
              <select value={correctedRisk} onChange={(event) => setCorrectedRisk(event.target.value as RiskLevel)}>
                <option value="LOW">Thấp</option><option value="MODERATE">Trung bình</option><option value="HIGH">Cao</option>
              </select></label>
            <label>Lý do điều chỉnh (bắt buộc)
              <textarea value={reason} maxLength={1000} onChange={(event) => setReason(event.target.value)}
                aria-label="Lý do điều chỉnh" rows={3} aria-required="true" />
            </label>
          </div>}
          <label className={styles.notesLabel}>Ghi chú / khuyến nghị điều trị
            <textarea value={notes} maxLength={2000} onChange={(event) => setNotes(event.target.value)}
              rows={5} placeholder="Nhập nhận xét y khoa và khuyến nghị theo đánh giá của bác sĩ" />
          </label>
          {validation && <p role="alert" className={styles.error}>{validation}</p>}
          <button className={styles.primary} type="submit">{sending ? 'Đang lưu...' : 'Xác nhận và lưu đánh giá'}</button>
        </fieldset>
      </form>}
  </section>
}
