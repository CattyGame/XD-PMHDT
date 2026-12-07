import { systemicLabels, systemicStatusLabels, type SystemicSupport } from '../api/systemicFindings'
import styles from './clinicalDecisionSupport.module.css'

export default function SystemicFindingsCard({ support }: { support?: SystemicSupport }) {
  return <section aria-label="Nhận định gợi ý bệnh hệ thống">
    <h3>Nhận định gợi ý bệnh hệ thống — systemic V1</h3>
    {!support ? <p>Ca này chưa có kết quả systemic V1. Dữ liệu thiếu không cho phép kết luận có bệnh, loại trừ bệnh hoặc xếp nguy cơ thấp.</p>
      : !support.available ? <p role="status">Chưa có suy luận systemic V1 đã xác minh. Nhận định DR và AVR được hiển thị riêng; bác sĩ đánh giá bằng dữ liệu lâm sàng.</p>
      : <>
        <p>Đây là tín hiệu theo nhãn của bộ dữ liệu nguồn, không phải xác suất mắc bệnh hoặc dự báo biến cố tương lai.
          Một ảnh có thể thiếu thông tin từ mắt/góc chụp khác. Bác sĩ xác nhận hoặc ghi nhận định riêng.</p>
        {support.findings.map(row => <section key={row.label} className={styles.systemicFinding} aria-label={systemicLabels[row.label]}>
          <h4>{systemicLabels[row.label]}</h4>
          <p><strong>{systemicStatusLabels[row.status]}</strong></p>
          <p>{row.summary}</p>
          <dl className={styles.details}>
            <div><dt>Điểm mô hình chưa hiệu chuẩn</dt><dd>{row.score === null ? 'Không phát điểm' : row.score.toFixed(3)}</dd></div>
            <div><dt>Ngưỡng nghiên cứu</dt><dd>{row.threshold === null ? 'Không áp dụng' : row.threshold.toFixed(3)}</dd></div>
            <div><dt>Nguồn nhãn</dt><dd>{row.dataset}</dd></div>
          </dl>
          {row.status === 'INSUFFICIENT_EVIDENCE' && <p>Không đủ bằng chứng để kết luận có hoặc không có bệnh từ model này.</p>}
        </section>)}
        <p>Mô hình: <code>{support.modelVersion}</code> · quy tắc: <code>{support.version}</code>.</p>
        <p>SHA-256: <code>{support.modelSha256}</code></p>
      </>}
  </section>
}
