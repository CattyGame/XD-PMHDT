import type { ClinicalMessage, DecisionSupport, DrFinding, SavedDoctorReview } from '../api/clinicalDecisionSupport'
import styles from './clinicalDecisionSupport.module.css'
import SystemicFindingsCard from './SystemicFindingsCard'
import { systemicLabels, systemicStatusLabels } from '../api/systemicFindings'

export const drFindingLabels: Record<DrFinding, string> = {
  DR: 'Có dấu hiệu DR', NO_DR: 'Không ghi nhận dấu hiệu DR', UNDETERMINED: 'Chưa xác định',
}
const screeningLabels: Record<DecisionSupport['screeningStatus'], string> = {
  POSITIVE: 'Sàng lọc DR dương tính', NEGATIVE: 'Sàng lọc DR âm tính',
  UNAVAILABLE: 'Chưa có kết quả sàng lọc DR khả dụng',
}
function Messages({ title, entries }: { title: string; entries: readonly ClinicalMessage[] }) {
  if (!entries.length) return null
  return <div><h3>{title}</h3><ul>{entries.map((entry, index) =>
    <li key={`${entry.code}:${index}`}>{entry.message} <small>({entry.code})</small></li>)}</ul></div>
}

export default function ClinicalDecisionSupportCard({ support, resultVersion }: {
  support: DecisionSupport; resultVersion?: number
}) {
  return <section className={`aura-card ${styles.card}`} aria-label="Hỗ trợ quyết định lâm sàng">
    <h2>Hỗ trợ quyết định lâm sàng</h2>
    <h3>{screeningLabels[support.screeningStatus]}</h3>
    <p>{support.summary}</p>
    <p className="aura-callout aura-callout-warning">
      <strong>{support.reviewPriority === 'PRIORITY_REVIEW' ? 'Ưu tiên bác sĩ xem xét' : 'Cần bác sĩ xem xét'}.</strong>{' '}
      Đây là thứ tự công việc, không phải phân loại cấp cứu hay mức nguy cơ lâm sàng.
    </p>
    <dl className={styles.details}>
      <div><dt>Điểm mô hình DR</dt><dd>{support.probabilityDr === null ? 'Chưa có' : `${(support.probabilityDr * 100).toFixed(1)}%`}</dd></div>
      <div><dt>Ngưỡng quyết định nhị phân của mô hình</dt><dd>{support.decisionThreshold === null ? 'Chưa có' : support.decisionThreshold}</dd></div>
      <div><dt>Nguy cơ lâm sàng</dt><dd>Chưa có đánh giá</dd></div>
    </dl>
    <p>Điểm mô hình chưa được hiệu chỉnh; đây không phải xác suất mắc bệnh hay điểm nguy cơ của người bệnh.
      Không suy ra nguy cơ thấp từ kết quả sàng lọc hoặc từ việc thiếu AVR.</p>
    <div className={styles.columns}>
      <Messages title="Nhận định từ AI" entries={support.findings} />
      <Messages title="Cảnh báo và giới hạn" entries={support.warnings} />
      <Messages title="Đề nghị bác sĩ xem xét" entries={support.recommendations} />
    </div>
    <SystemicFindingsCard support={support.systemic} />
    <p>Nhận định DR và nhãn bệnh hệ thống là kết quả nghiên cứu. Chưa có đánh giá nguy cơ tim mạch,
      biến cố đột quỵ tương lai, phân độ ICDR hoặc OCT được kiểm định. Kết luận lâm sàng thuộc về bác sĩ.</p>
    <dl className={styles.details}>
      <div><dt>Phiên bản kết quả AI</dt><dd>{resultVersion ?? 'Chưa có'}</dd></div>
      <div><dt>Phiên bản quy tắc hỗ trợ</dt><dd><code>{support.version}</code></dd></div>
      <div><dt>Phạm vi quy tắc</dt><dd><code>{support.scope}</code></dd></div>
      <div><dt>Mô hình DR</dt><dd>{support.drModelVersion ?? 'Chưa xác minh'}</dd></div>
      <div><dt>SHA-256 checkpoint DR</dt><dd><code>{support.drCheckpointSha256 ?? 'Chưa xác minh'}</code></dd></div>
    </dl>
  </section>
}

export function SavedDoctorConclusion({ review }: { review?: SavedDoctorReview | null }) {
  if (!review || (!review.clinicalReview && !review.doctorNotes)) return null
  const clinical = review.clinicalReview
  return <section className={`aura-card ${styles.card}`} aria-label="Kết luận bác sĩ đã lưu">
    <h2>Kết luận bác sĩ đã lưu</h2>
    <p>{clinical?.systemicReview ? 'Bác sĩ đã lưu đánh giá theo từng nhận định.'
      : review.isApproved ? 'Bác sĩ đã xác nhận nhận định AI.' : 'Bác sĩ đã điều chỉnh nhận định AI.'} Phiên bản đánh giá: {review.version}.</p>
    {clinical ? <>
      <p><strong>Nhận định DR:</strong> {drFindingLabels[clinical.drFinding]}</p>
      {clinical.cadV2Review && <section aria-label="Đánh giá CAD V2 đã lưu">
        <h3>Gợi ý CAD V2 đã đối chiếu</h3>
        <p>{clinical.cadV2Review.source?.summary}</p>
        <p>Bác sĩ: {clinical.cadV2Review.decision === 'EDITED' ? 'Đã ghi nhận định riêng'
          : clinical.cadV2Review.decision === 'ACKNOWLEDGED' ? 'Đã xem gợi ý' : 'Chưa đánh giá CAD'}.</p>
        {clinical.cadV2Review.conclusion && <p>{clinical.cadV2Review.conclusion}</p>}
        {clinical.cadV2Review.source?.views.map(view => <p key={view.analysisId}>{view.fileName}
          {view.analysisId === clinical.cadV2Review?.source?.triggerAnalysisId ? ' · Ảnh kích hoạt gợi ý' : ''}</p>)}
      </section>}
      <h3>Kết luận lâm sàng</h3><p className={styles.prose}>{clinical.conclusion}</p>
      <h3>Khuyến nghị của bác sĩ</h3><p className={styles.prose}>{clinical.recommendation}</p>
      {clinical.systemicReview ? <section aria-label="Đánh giá bệnh hệ thống đã lưu">
        <h3>Đánh giá từng nhận định bệnh hệ thống</h3>
        {clinical.systemicReview.findings.map(row => <div key={row.label} className={styles.systemicFinding}>
          <h4>{systemicLabels[row.label]}</h4>
          <p>Đầu ra AI đã đối chiếu: {row.aiStatus ? systemicStatusLabels[row.aiStatus] : 'Chưa ghi nhận'}.</p>
          <p>Bác sĩ: {row.decision === 'CONFIRMED' ? 'Giữ nhận định AI, không tự xác nhận có bệnh'
            : row.decision === 'ADJUSTED' ? 'Đã ghi nhận định riêng' : 'Chưa đánh giá'}.</p>
          {row.conclusion && <p className={styles.prose}>{row.conclusion}</p>}
        </div>)}
        <p>Đối chiếu systemic <code>{clinical.systemicReview.modelVersion}</code> · <code>{clinical.systemicReview.modelSha256}</code>.</p>
      </section> : <p>Phiên bản bác sĩ này chưa ghi đánh giá từng nhận định bệnh hệ thống.</p>}
      <p>Đối chiếu kết quả AI phiên bản {clinical.aiResultVersion} · quy tắc <code>{clinical.cdsVersion}</code>.</p>
    </> : <p className={styles.prose}>{review.doctorNotes}</p>}
  </section>
}
