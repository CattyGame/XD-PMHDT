import type { ReactNode } from 'react'
import { systemicLabels, systemicDisplayLabels, systemicStatusLabels, type SystemicSupport } from '../api/systemicFindings'
import styles from './clinicalDecisionSupport.module.css'

export default function SystemicFindingsCard({ support, cadFinding }: { support?: SystemicSupport; cadFinding?: ReactNode }) {
  return <section className={styles.systemic} aria-label="Nhận định gợi ý bệnh hệ thống">
    <h3>Nhận định bệnh hệ thống · V1</h3>
    {!support ? <p>Ca này chưa có kết quả systemic V1. Bác sĩ cần đánh giá riêng.</p>
      : !support.available ? <p role="status">Chưa có suy luận V1 đã xác minh. Bác sĩ đánh giá bằng dữ liệu lâm sàng.</p>
      : <>
        <div className={styles.systemicGrid}>
          {support.findings.map(row => <section key={row.label} className={styles.systemicFinding}
            data-state={row.status} aria-label={systemicLabels[row.label]}>
            <h4>{systemicDisplayLabels[row.label]}</h4>
            {row.label==='coronary_artery_disease' && <small>Nguồn chính V1</small>}
            <p className={styles.verdict}>{systemicStatusLabels[row.status]}</p>
            {row.label==='coronary_artery_disease' && cadFinding}
            <p>{row.status === 'INSUFFICIENT_EVIDENCE' ? 'Bác sĩ đánh giá riêng bằng tiền sử và thông tin khám.'
              : row.status === 'REVIEW_SIGNAL' ? 'Đề nghị bác sĩ đối chiếu ảnh và thông tin khám.'
              : 'Tiếp tục xem xét lâm sàng theo hồ sơ người bệnh.'}</p>
            <details className={styles.sourceDetails}>
              <summary>Điểm và nguồn nhãn</summary>
              <dl className={styles.details}>
                <div><dt>Điểm nghiên cứu</dt><dd>{row.score === null ? 'Không phát điểm' : row.score.toFixed(3)}</dd></div>
                <div><dt>Ngưỡng nghiên cứu</dt><dd>{row.threshold?.toFixed(3) ?? 'Không áp dụng'}</dd></div>
                <div><dt>Nguồn nhãn</dt><dd>{row.dataset} · {row.target}</dd></div>
              </dl>
              <p>{row.summary}</p>
            </details>
          </section>)}
        </div>
        <details className={styles.sourceDetails}>
          <summary>Phạm vi bằng chứng của V1</summary>
          <p>Đây là tín hiệu theo nhãn của bộ dữ liệu nguồn, không phải xác suất mắc bệnh.
            Một ảnh có thể thiếu thông tin từ mắt hoặc góc chụp khác.</p>
          <p>Mô hình <code>{support.modelVersion}</code> · quy tắc <code>{support.version}</code>.</p>
          <p>SHA-256 <code>{support.modelSha256}</code></p>
        </details>
      </>}
    {!support?.available && cadFinding}
  </section>
}
