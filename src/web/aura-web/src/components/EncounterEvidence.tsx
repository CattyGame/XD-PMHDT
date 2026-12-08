import type { EncounterSupport } from '../api/encounterReview'
import type { CadV2Support } from '../api/doctorReview'
import {systemicDisplayLabels,systemicStatusLabels,type SystemicLabel} from '../api/systemicFindings'
import styles from './clinicalDecisionSupport.module.css'
export const eyeName=(eye:string)=>eye==='left'?'Mắt trái':eye==='right'?'Mắt phải':'Chưa xác định mắt'
export default function EncounterEvidence({source,cadSupport,onImage}:{source:EncounterSupport;cadSupport?:CadV2Support|null;onImage?:(id:string)=>void}) {
  const rows=source.views
  const show=(value:number|null|undefined,digits=4)=>value==null?'Chưa đo được':value.toFixed(digits)
  return <section className={styles.encounterEvidence} aria-label="Tổng hợp nguồn ảnh cùng lượt khám">
    <p><strong>{rows.length} ảnh được đối chiếu.</strong> {source.status==='PARTIAL'?'Còn ảnh chưa có kết quả; các phần thiếu được giữ nguyên.':'Kết quả AI đã có trên từng ảnh.'}</p>
    <p>Mỗi số đo gắn với một ảnh và một mắt. Kết luận bác sĩ được lưu cho ca đang mở, không tự duyệt các ca khác.</p>
    <div className={styles.sourceTable}><table><caption>Số đo và chất lượng từng ảnh</caption><thead><tr>
      <th>Ảnh / mắt</th><th>Trạng thái</th><th>Mật độ</th><th>Ngoằn ngoèo</th><th>AVR</th><th>CRAE / CRVE (px)</th>
    </tr></thead><tbody>{rows.map((view,index)=><tr key={view.analysisId}>
      <th scope="row"><code>{view.fileName}</code><br/>{eyeName(view.eyeSide)}
        {onImage && <button type="button" className="aura-btn aura-btn-secondary" onClick={()=>onImage(view.analysisId)}>Xem ảnh lượt khám {index+1}</button>}</th>
      <td>{view.processingStatus==='COMPLETED'?'Đã phân tích':view.processingStatus==='LOW_QUALITY'?'Ảnh chưa đạt chất lượng':view.processingStatus==='FAILED'?'Xử lý lỗi':view.processingStatus}
        {view.result?.warnings?.some(w=>/QUALITY|BLUR|DARK/.test(w.code)) && <p>Có cảnh báo chất lượng; bác sĩ kiểm tra ảnh nguồn.</p>}</td>
      <td>{show(view.result?.metrics?.vesselDensity,6)}</td><td>{show(view.result?.metrics?.tortuosityIndex)}</td>
      <td>{show(view.result?.research?.avr?.measurement_available?view.result.research.avr.avr:null)}</td>
      <td>{show(view.result?.research?.avr?.crae_px,3)} / {show(view.result?.research?.avr?.crve_px,3)}</td>
    </tr>)}</tbody></table></div>
    <details className={styles.sourceDetails}><summary>Phiên bản và nguồn dữ liệu từng ảnh</summary>
      {rows.map(view=><div key={view.analysisId}><strong>{view.fileName} · {eyeName(view.eyeSide)}</strong>
        <p>SHA-256 ảnh · <code>{view.sha256}</code></p>
        <p>Kết quả AI v{view.result?.version??'chưa có'} · cấu hình <code>{view.result?.configVersion??'chưa có'}</code></p>
        <p>Mô hình AVR · <code>{view.result?.research?.avr?.model_sha256??'chưa có'}</code></p>
        <p>Mô hình DR · <code>{view.result?.research?.dr?.checkpoint_sha256??'chưa có'}</code></p>
        <p>Systemic V1 · <code>{view.result?.decisionSupport?.systemic?.modelSha256??'chưa có'}</code></p>
        {view.result?.warnings?.filter(w=>/QUALITY|BLUR|DARK/.test(w.code)).map(w=><p key={w.code}>{w.message}</p>)}
      </div>)}
    </details>
    <h3>Đối chiếu theo từng bệnh</h3>
    <div className={styles.systemicGrid}>
      <section className={styles.systemicFinding}><h4>Võng mạc đái tháo đường (DR)</h4><ul>{rows.map(view=><li key={view.analysisId}><code>{view.fileName}</code> · {
        view.result?.decisionSupport?.screeningStatus==='POSITIVE'?'Có tín hiệu cần đối chiếu':view.result?.decisionSupport?.screeningStatus==='NEGATIVE'?'Chưa có tín hiệu vượt ngưỡng':'Chưa có đầu ra khả dụng'}</li>)}</ul></section>
      {(['odir_h_label','hypertension','coronary_artery_disease','stroke_history'] as SystemicLabel[]).map(label=><section key={label} className={styles.systemicFinding}>
        <h4>{systemicDisplayLabels[label]}</h4><ul>{rows.map(view=>{const finding=view.result?.decisionSupport?.systemic?.findings.find(row=>row.label===label);return <li key={view.analysisId}>
          <code>{view.fileName}</code> · V1: {finding?systemicStatusLabels[finding.status]:'Chưa có đầu ra khả dụng'}</li>})}</ul>
        {label==='coronary_artery_disease' && cadSupport?.sameEncounter && <p>CAD V2 bổ sung · {cadSupport.status==='REVIEW_SUGGESTED'?'Có tín hiệu cần xem lại':cadSupport.status==='NO_REVIEW_SIGNAL'?'Chưa kích hoạt gợi ý':'Chưa đủ dữ liệu'}.
          {cadSupport.triggerAnalysisId && <> Ảnh kích hoạt: <code>{cadSupport.views.find(v=>v.analysisId===cadSupport.triggerAnalysisId)?.fileName}</code>.</>}</p>}
      </section>)}
    </div>
    <p>Đây là tổng hợp bằng chứng từng ảnh, không phải xác suất bệnh của cả lượt khám. Không suy ra không có bệnh từ kết quả thiếu.</p>
  </section>
}
