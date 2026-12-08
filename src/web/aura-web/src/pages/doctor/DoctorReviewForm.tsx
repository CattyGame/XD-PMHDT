import CadV2Panel from './CadV2Panel'
import EncounterReviewPanel from './EncounterReviewPanel'
import {validClinicalContext,type EncounterReview} from '../../api/encounterReview'
import type { BackendContext } from '../../api/backendContext'
import type { CadV2Review, CadV2Support } from '../../api/doctorReview'
import { useState, type FormEvent } from 'react'
import type { ReviewRequest, RiskLevel } from '../../api/doctorReview'
import type { ClinicalReview, DecisionSupport, DrFinding } from '../../api/clinicalDecisionSupport'
import { SYSTEMIC_MODEL_VERSION, SYSTEMIC_MODEL_SHA256, SYSTEMIC_SUPPORT_VERSION,
  systemicLabels, systemicDisplayLabels, systemicStatusLabels, type SystemicLabel, type SystemicReviewDecision } from '../../api/systemicFindings'
import { drFindingLabels } from '../../components/ClinicalDecisionSupportCard'
import styles from './doctor.module.css'

type Props = {
  onCadPreview?: (support: CadV2Support | null) => void
  cadContext?: { context: BackendContext; clinicId: string; analysisId: string }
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
    ? <StructuredDoctorReviewForm key={`${props.baseVersion}:${props.aiResultVersion}:${props.decisionSupport.version}:${props.decisionSupport.systemic?.modelSha256 ?? ''}`}
        {...props} decisionSupport={props.decisionSupport} />
    : <LegacyDoctorReviewForm {...props} />
}

function StructuredDoctorReviewForm({ onCadPreview, cadContext, baseVersion, aiResultVersion, decisionSupport: support, disabled, reviewed, onSubmit }:
  Props & { decisionSupport: DecisionSupport }) {
  const modelFinding = support.screeningStatus === 'POSITIVE' ? 'DR' : support.screeningStatus === 'NEGATIVE' ? 'NO_DR' : null
  const [decision, setDecision] = useState<'approve' | 'correct'>(modelFinding ? 'approve' : 'correct')
  const [finding, setFinding] = useState<DrFinding | ''>('')
  const [conclusion, setConclusion] = useState('')
  const [recommendation, setRecommendation] = useState('')
  const [reason, setReason] = useState('')
  const [sending, setSending] = useState(false)
  const [validation, setValidation] = useState('')
  const [encounterRequired,setEncounterRequired]=useState(false)
  const [encounterScope,setEncounterScope]=useState(false)
  const [encounterReview,setEncounterReview]=useState<EncounterReview|null>(null)
  const [cadSupport,setCadSupport]=useState<CadV2Support|null>(null)
  const [clinicalContext,setClinicalContext]=useState({history:'',examFindings:'',additionalInformation:''})
  const [cadRequired, setCadRequired] = useState(false)
  const [cadReview, setCadReview] = useState<CadV2Review | null>(null)
  const [systemicDraft, setSystemicDraft] = useState<Partial<Record<SystemicLabel, {
    decision: SystemicReviewDecision | ''; conclusion: string
  }>>>({})
  const systemicFindings = support.systemic?.available ? support.systemic.findings : []
  const systemicCorrection = systemicFindings.some(row => systemicDraft[row.label]?.decision === 'ADJUSTED')
  function updateSystemic(label: SystemicLabel, change: { decision?: SystemicReviewDecision | ''; conclusion?: string }) {
    setSystemicDraft(current => ({ ...current,
      [label]: { decision: '', conclusion: '', ...current[label], ...change } }))
  }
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
    if (systemicFindings.some(row => !systemicDraft[row.label]?.decision ||
      (systemicDraft[row.label]?.decision === 'ADJUSTED' && (!systemicDraft[row.label]?.conclusion.trim() ||
        systemicDraft[row.label]!.conclusion.trim().length > 2000)))) {
      setValidation('Vui lòng chọn cách xử lý cho từng nhận định bệnh hệ thống và nhập nhận định riêng khi điều chỉnh.')
      return
    }
    if ((decision === 'correct' || systemicCorrection) && !reason.trim()) {
      setValidation('Vui lòng nhập lý do điều chỉnh nhận định AI.')
      return
    }
    if(!validClinicalContext(clinicalContext)){setValidation('Thông tin bác sĩ tối đa 2000 ký tự mỗi mục, không có ký tự điều khiển.');return}
    if(encounterRequired && !encounterReview){setValidation('Chưa có snapshot nguồn ảnh hợp lệ; tải lại tổng hợp lượt khám trước khi lưu.');return}
    if (cadRequired && !cadReview) { setValidation('Chọn cách xử lý gợi ý CAD V2 trước khi lưu.'); return }
    if (cadReview?.decision === 'EDITED' && !cadReview.conclusion?.trim()) {
      setValidation('Nhập nhận định CAD riêng của bác sĩ trước khi lưu.'); return
    }
    const clinicalReview: ClinicalReview = { drFinding, conclusion: conclusion.trim(), recommendation: recommendation.trim(),
      aiResultVersion: aiResultVersion!, cdsVersion: support.version,
      ...(encounterReview ? {encounterReview} : {}),
      ...(Object.values(clinicalContext).some(value=>value.trim()) ? {clinicalContext:Object.fromEntries(
        Object.entries(clinicalContext).filter(([,value])=>value.trim()).map(([key,value])=>[key,value.trim()]))} : {}),
      ...(cadReview ? { cadV2Review: cadReview } : {}),
      ...(systemicFindings.length ? { systemicReview: {
        version: SYSTEMIC_SUPPORT_VERSION, modelVersion: SYSTEMIC_MODEL_VERSION, modelSha256: SYSTEMIC_MODEL_SHA256,
        findings: systemicFindings.map(row => ({ label: row.label, aiStatus: row.status,
          decision: systemicDraft[row.label]!.decision as SystemicReviewDecision,
          ...(systemicDraft[row.label]!.decision === 'ADJUSTED' ? { conclusion: systemicDraft[row.label]!.conclusion.trim() } : {}) })),
      } } : {}) }
    const payload: ReviewRequest = decision === 'correct' || systemicCorrection
      ? { isApproved: false, baseVersion, clinicalReview, reason: reason.trim() }
      : { isApproved: true, baseVersion, clinicalReview }
    setValidation('')
    setSending(true)
    try { await onSubmit(payload) } finally { setSending(false) }
  }

  return <section className={styles.formPanel} aria-labelledby="doctor-review-heading">
    <div className={styles.sectionTitle}><h2 id="doctor-review-heading">Kết luận của bác sĩ</h2>
      <small>Phiên bản đánh giá: {baseVersion} · kết quả AI: {aiResultVersion ?? 'Chưa có'}</small></div>
    {reviewed ? <p role="status" className={styles.success}>Ca chụp đã được đánh giá. Không gửi ghi đè kết luận cũ.</p> : <>
      {missingVersion && <p className={styles.error}>Chưa có phiên bản kết quả AI hợp lệ. Hãy tải lại chi tiết trước khi đánh giá.</p>}
      <form onSubmit={(event) => void submit(event)} noValidate>
        <fieldset disabled={Boolean(disabled || sending || missingVersion)}>
          <legend>Đối chiếu nhận định và lưu kết luận</legend>
          {cadContext && <EncounterReviewPanel {...cadContext} cadSupport={cadSupport} onChange={setEncounterReview}
            onRequired={setEncounterRequired} onScope={setEncounterScope}/>}
          {cadContext && <CadV2Panel {...cadContext} encounterConfirmed={encounterScope}
            onSupport={value=>{setCadSupport(value);onCadPreview?.(value)}} onRequired={setCadRequired} onChange={setCadReview} />}
          <fieldset><legend>Thông tin do bác sĩ bổ sung</legend>
            <p>Thông tin nhập từ hồ sơ hoặc khám lâm sàng; được lưu riêng với đầu ra AI. Bỏ trống nếu chưa có thông tin.</p>
            <label>Tiền sử do bác sĩ ghi nhận<textarea rows={2} maxLength={2000} value={clinicalContext.history}
              onChange={e=>setClinicalContext({...clinicalContext,history:e.target.value})}/></label>
            <label>Khám lâm sàng do bác sĩ ghi nhận<textarea rows={2} maxLength={2000} value={clinicalContext.examFindings}
              onChange={e=>setClinicalContext({...clinicalContext,examFindings:e.target.value})}/></label>
            <label>Thông tin bổ sung của bác sĩ<textarea rows={2} maxLength={2000} value={clinicalContext.additionalInformation}
              onChange={e=>setClinicalContext({...clinicalContext,additionalInformation:e.target.value})}/></label>
          </fieldset>
          <h3>Sàng lọc võng mạc đái tháo đường (DR)</h3>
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
          </div>}
          {systemicFindings.length > 0 && <fieldset>
            <legend>Đánh giá nhận định bệnh hệ thống</legend>
            <p>Giữ nhận định AI là giữ đúng trạng thái đã hiển thị, kể cả “chưa đủ bằng chứng”; không tự xác nhận có bệnh.
              Có thể chọn “Chưa đánh giá” và ghi rõ phần còn thiếu trong kết luận chung.</p>
            <div className={styles.systemicReviewGrid}>{systemicFindings.map(row => <div key={row.label} className={styles.formFields}>
              <label>{systemicDisplayLabels[row.label]}<select aria-label={`Đánh giá ${systemicLabels[row.label]}`}
                value={systemicDraft[row.label]?.decision ?? ''} aria-required="true"
                onChange={event => updateSystemic(row.label, { decision: event.target.value as SystemicReviewDecision | '' })}>
                <option value="">Chọn cách xử lý</option>
                <option value="CONFIRMED">Giữ nhận định AI</option>
                <option value="ADJUSTED">Ghi nhận định riêng của bác sĩ</option>
                <option value="NOT_ASSESSED">Chưa đánh giá</option>
              </select></label>
              <p>Đầu ra AI: {systemicStatusLabels[row.status]}.</p>
              {systemicDraft[row.label]?.decision === 'ADJUSTED' && <label>Nhận định riêng: {systemicLabels[row.label]}
                <textarea value={systemicDraft[row.label]?.conclusion ?? ''} maxLength={2000} rows={3} aria-required="true"
                  onChange={event => updateSystemic(row.label, { conclusion: event.target.value })} /></label>}
            </div>)}</div>
          </fieldset>}
          {(decision === 'correct' || systemicCorrection) && <label>Lý do điều chỉnh (bắt buộc)
            <textarea aria-label="Lý do điều chỉnh" aria-required="true" value={reason} maxLength={1000} rows={3}
              onChange={event => setReason(event.target.value)} /></label>}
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
