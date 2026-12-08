import type { ClinicalMessage, DecisionSupport, DrFinding, SavedDoctorReview } from '../api/clinicalDecisionSupport'
import type { CadV2Support } from '../api/doctorReview'
import type { ResearchResults } from '../api/analysisResult'
import styles from './clinicalDecisionSupport.module.css'
import EncounterEvidence from './EncounterEvidence'
import SystemicFindingsCard from './SystemicFindingsCard'
import { systemicLabels, systemicDisplayLabels, systemicStatusLabels } from '../api/systemicFindings'

export const drFindingLabels: Record<DrFinding, string> = {
  DR: 'Có dấu hiệu DR', NO_DR: 'Không ghi nhận dấu hiệu DR', UNDETERMINED: 'Chưa xác định',
}
const screeningLabels: Record<DecisionSupport['screeningStatus'], string> = {
  POSITIVE: 'Có tín hiệu DR cần đối chiếu', NEGATIVE: 'Chưa có tín hiệu DR vượt ngưỡng',
  UNAVAILABLE: 'Chưa có kết quả DR khả dụng',
}
function Messages({ title, entries }: { title: string; entries: readonly ClinicalMessage[] }) {
  if (!entries.length) return null
  return <div><h3>{title}</h3><ul>{entries.map((entry, index) =>
    <li key={`${entry.code}:${index}`}>{entry.message}</li>)}</ul></div>
}

export default function ClinicalDecisionSupportCard({ support, resultVersion, research, cadSupport, metrics }: {
  support: DecisionSupport; resultVersion?: number; research?: ResearchResults; cadSupport?: CadV2Support | null; metrics?: Readonly<Record<string, number | null>>
}) {
  const avr = research?.avr
  const recommendations = [...support.recommendations, ...(cadSupport?.guidanceVersion ? cadSupport.recommendations ?? [] : [])]
  const warnings = [...support.warnings, ...(cadSupport?.guidanceVersion ? cadSupport.warnings ?? [] : [])]
  const cadFinding = cadSupport && cadSupport.status !== 'DISABLED'  && <section className={styles.cadNotice}
      data-state={cadSupport.status} aria-label="Tóm tắt gợi ý CAD V2">
      <h3>Bệnh mạch vành · gợi ý CAD V2 bổ sung</h3>
      <strong>{cadSupport.status === 'REVIEW_SUGGESTED' ? 'Có tín hiệu cần xem lại'
        : cadSupport.status === 'NO_REVIEW_SIGNAL' ? 'Chưa kích hoạt gợi ý xem lại' : 'Chưa đủ dữ liệu để đưa gợi ý'}</strong>
      <p>{cadSupport.sameEncounter ? `Đang đối chiếu ${cadSupport.views.length} ảnh cùng lượt khám.` : 'Đang xét riêng ảnh hiện tại.'}</p>
      {cadSupport.views.filter(view => view.analysisId === cadSupport.triggerAnalysisId).map(view =>
        <p key={view.analysisId}>Ảnh kích hoạt gợi ý · <code>{view.fileName}</code></p>)}
    </section>
  return <section className={`aura-card ${styles.card}`} aria-label="Hỗ trợ quyết định lâm sàng">
    <header className={styles.heading}>
      <h2>AI ghi nhận gì trên ảnh?</h2>
      <p>Kết quả sàng lọc để bác sĩ đối chiếu ảnh, tiền sử và thông tin khám.</p>
    </header>
    <div className={styles.summaryGrid}>
      <section className={styles.finding} data-state={support.screeningStatus}>
        <h3>Võng mạc đái tháo đường (DR)</h3>
        <strong>{screeningLabels[support.screeningStatus]}</strong>
        <p>{support.screeningStatus === 'POSITIVE' ? 'AI xếp ảnh vào nhóm DR. Bác sĩ cần kiểm tra ảnh trước khi kết luận.'
          : support.screeningStatus === 'NEGATIVE' ? 'AI xếp ảnh vào nhóm NO_DR. Vẫn cần đối chiếu các dấu hiệu và thông tin khám.'
          : support.summary}</p>
      </section>
      <section className={styles.finding} data-state={avr?.measurement_available ? 'MEASURED' : 'UNAVAILABLE'}>
        <h3>Tỷ số động mạch / tĩnh mạch (AVR)</h3>
        <strong>{avr?.measurement_available && avr.avr !== null ? avr.avr.toFixed(3) : 'Chưa đo được'}</strong>
        <p>{avr?.measurement_available ? 'Chỉ số hình thái mạch máu để bác sĩ tham khảo.'
          : 'Chưa có phép đo hợp lệ. Bác sĩ kiểm tra chất lượng ảnh và vị trí đo mạch.'}</p>
      </section>
    </div>
    {metrics && <section className={styles.geometry} aria-label="Chỉ số hình thái mạch máu">
      <dl className={styles.details}>
        <div><dt>Mật độ mạch máu</dt><dd>{metrics.vesselDensity?.toFixed(6) ?? 'Chưa đo được'}</dd></div>
        <div><dt>Độ ngoằn ngoèo mạch</dt><dd>{metrics.tortuosityIndex?.toFixed(4) ?? 'Chưa đo được'}</dd></div>
      </dl>
      <p>Độ ngoằn ngoèo là tỷ lệ độ dài đường đi của mạch so với khoảng cách hai đầu,
        tính trên các đoạn đủ điều kiện của mask phân vùng.</p>
    </section>}
    <SystemicFindingsCard support={support.systemic} cadFinding={cadFinding} />
    {support.clinicalRiskStatus && <section className={styles.guidance} aria-label="Phạm vi mức nguy cơ lâm sàng">
      <h3>Mức nguy cơ lâm sàng · Chưa được kiểm định</h3>
      <p>Hệ thống chưa phát mức thấp / trung bình / cao hoặc xác suất bệnh cá nhân.
        Xác nhận của bác sĩ và thứ tự ưu tiên xem xét không tạo mức nguy cơ AI.</p>
      <Messages title="Vì sao từng nhánh chưa có mức nguy cơ?" entries={support.clinicalRiskReasons ?? []} />
    </section>}
    <section className={styles.guidance} aria-label="Khuyến nghị và cảnh báo tự động">
      <h3>Khuyến nghị và cảnh báo tự động</h3>
      <p>Cho ảnh đang xem; bác sĩ đối chiếu trước khi quyết định bước tiếp theo.</p>
      <div className={styles.columns}>
        <Messages title="Việc cần đối chiếu tiếp theo" entries={recommendations} />
        <Messages title="Cảnh báo theo kết quả" entries={warnings} />
      </div>
      {cadSupport?.status !== 'DISABLED' && cadSupport && <p className={styles.scope}>
        Gợi ý CAD V2 trong PDF dùng nguồn đối chiếu bác sĩ đã lưu; hãy lưu đánh giá để báo cáo giữ đúng ảnh nguồn.
      </p>}
    </section>
    <div className={styles.nextStep}>
      <strong>{support.reviewPriority === 'PRIORITY_REVIEW' ? 'Ưu tiên bác sĩ xem xét ca này' : 'Bước tiếp theo của bác sĩ'}</strong>
      <p>Đối chiếu ảnh gốc và lớp giải thích, sau đó xác nhận đã xem hoặc ghi nhận định riêng trong phần kết luận.</p>
    </div>
    <p className={styles.scope}>Đầu ra AI thuộc phạm vi nghiên cứu. Nguy cơ lâm sàng chưa được đánh giá;
      kết quả chưa có tín hiệu hoặc chưa đo được vẫn cần bác sĩ xem xét.</p>
    <details className={styles.technical}>
      <summary>Điểm nghiên cứu, phiên bản và giới hạn</summary>
      <dl className={styles.details}>
        <div><dt>Điểm mô hình DR (thang 0–1)</dt><dd>{support.probabilityDr?.toFixed(3) ?? 'Chưa có'}</dd></div>
        <div><dt>Ngưỡng DR</dt><dd>{support.decisionThreshold ?? 'Chưa có'}</dd></div>
        <div><dt>Phiên bản kết quả AI</dt><dd>{resultVersion ?? 'Chưa có'}</dd></div>
        <div><dt>Quy tắc hỗ trợ</dt><dd>{support.version}</dd></div>
        {support.guidanceVersion && <div><dt>Phiên bản khuyến nghị</dt><dd>{support.guidanceVersion}</dd></div>}
        <div><dt>Mô hình DR</dt><dd>{support.drModelVersion ?? 'Chưa xác minh'}</dd></div>
        <div><dt>SHA-256 mô hình DR</dt><dd><code>{support.drCheckpointSha256 ?? 'Chưa xác minh'}</code></dd></div>
      </dl>
      <p>Điểm mô hình chưa hiệu chuẩn, không phải xác suất mắc bệnh của người bệnh.
        Thứ tự ưu tiên xem xét phục vụ luồng công việc.</p>
      <div className={styles.columns}>
        <Messages title="Chi tiết nhận định AI" entries={support.findings} />
      </div>
    </details>
  </section>
}

export function SavedDoctorConclusion({ review }: { review?: SavedDoctorReview | null }) {
  if (!review || (!review.clinicalReview && !review.doctorNotes)) return null
  const clinical = review.clinicalReview
  return <section className={`aura-card ${styles.card} ${styles.physician}`} aria-label="Kết luận bác sĩ đã lưu">
    <header className={styles.heading}><h2>Kết luận của bác sĩ</h2><p>Đã lưu đánh giá phiên bản {review.version}.</p></header>
    {clinical ? <>
      <p><strong>Nhận định DR của bác sĩ</strong> · {drFindingLabels[clinical.drFinding]}</p>
      <div className={styles.summaryGrid}>
        <div className={styles.finding}><h3>Kết luận lâm sàng</h3><p className={styles.prose}>{clinical.conclusion}</p></div>
        <div className={styles.finding}><h3>Khuyến nghị của bác sĩ</h3><p className={styles.prose}>{clinical.recommendation}</p></div>
      </div>
      {clinical.clinicalContext && <section aria-label="Thông tin bác sĩ đã bổ sung"><h3>Thông tin do bác sĩ ghi nhận</h3>
        {clinical.clinicalContext.history && <p className={styles.prose}><strong>Tiền sử · </strong>{clinical.clinicalContext.history}</p>}
        {clinical.clinicalContext.examFindings && <p className={styles.prose}><strong>Khám lâm sàng · </strong>{clinical.clinicalContext.examFindings}</p>}
        {clinical.clinicalContext.additionalInformation && <p className={styles.prose}><strong>Thông tin bổ sung · </strong>{clinical.clinicalContext.additionalInformation}</p>}
      </section>}
      {clinical.encounterReview && <details className={styles.technical}><summary>Nguồn ảnh cùng lượt khám đã lưu</summary>
        <EncounterEvidence source={clinical.encounterReview.source} cadSupport={clinical.cadV2Review?.source}/></details>}
      {clinical.cadV2Review && <section className={styles.cadSaved} aria-label="Đánh giá CAD V2 đã lưu">
        <h3>Bệnh mạch vành · gợi ý bổ sung CAD V2</h3>
        <p>{clinical.cadV2Review.source?.summary}</p>
        <p><strong>Bác sĩ {clinical.cadV2Review.decision === 'EDITED' ? 'đã ghi nhận định riêng'
          : clinical.cadV2Review.decision === 'ACKNOWLEDGED' ? 'đã xem gợi ý' : 'chưa đánh giá CAD'}.</strong></p>
        {clinical.cadV2Review.conclusion && <p className={styles.prose}>{clinical.cadV2Review.conclusion}</p>}
        {clinical.cadV2Review.source?.views.filter(view => view.analysisId === clinical.cadV2Review?.source?.triggerAnalysisId)
          .map(view => <p key={view.analysisId}>Ảnh kích hoạt gợi ý · <code>{view.fileName}</code></p>)}
      </section>}
      {clinical.systemicReview && <details className={styles.technical}>
        <summary>Đánh giá từng nhận định bệnh hệ thống</summary>
        <section aria-label="Đánh giá bệnh hệ thống đã lưu">
          {clinical.systemicReview.findings.map(row => <div key={row.label} className={styles.systemicFinding}>
            <h4>{systemicDisplayLabels[row.label]}</h4>
            <p>AI · {row.aiStatus ? systemicStatusLabels[row.aiStatus] : 'Chưa ghi nhận'}.</p>
            <p>Bác sĩ · {row.decision === 'CONFIRMED' ? 'Đã xem và giữ trạng thái gợi ý'
              : row.decision === 'ADJUSTED' ? 'Đã ghi nhận định riêng' : 'Chưa đánh giá'}.</p>
            {row.conclusion && <p className={styles.prose}>{row.conclusion}</p>}
            <small>{systemicLabels[row.label]}</small>
          </div>)}
          <p>Giữ trạng thái gợi ý chưa đủ bằng chứng vẫn cần bác sĩ đánh giá lâm sàng riêng.</p>
        </section>
      </details>}
    </> : <p className={styles.prose}>{review.doctorNotes}</p>}
  </section>
}
