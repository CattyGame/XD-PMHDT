import {useEffect,useState} from 'react'
import type {BackendContext} from '../../api/backendContext'
import {getEncounterSupport,type EncounterReview,type EncounterSupport} from '../../api/encounterReview'
import {getDoctorFileAccess,type CadV2Support} from '../../api/doctorReview'
import {getProtectedContent} from '../../api/analysisResult'
import EncounterEvidence from '../../components/EncounterEvidence'
import styles from '../../components/clinicalDecisionSupport.module.css'
export default function EncounterReviewPanel({context,clinicId,analysisId,onChange,onRequired,onScope,cadSupport}:{
  context:BackendContext;clinicId:string;analysisId:string;onChange:(value:EncounterReview|null)=>void;
  onRequired:(value:boolean)=>void;onScope:(value:boolean)=>void;cadSupport?:CadV2Support|null}) {
  const [confirmed,setConfirmed]=useState(false),[source,setSource]=useState<EncounterSupport|null>(null),[error,setError]=useState('')
  const [selected,setSelected]=useState<string|null>(null),[image,setImage]=useState<string|null>(null)
  useEffect(()=>{
    const abort=new AbortController();setSource(null);setError('');onChange(null);onScope(confirmed);onRequired(confirmed)
    if(confirmed)void getEncounterSupport(context,clinicId,analysisId,abort.signal).then(value=>{
      if(abort.signal.aborted)return;setSource(value)
      if(value.status!=='UNAVAILABLE')onChange({snapshotDigest:value.snapshotDigest,source:value})
    }).catch(()=>{if(!abort.signal.aborted)setError('Chưa đọc được nguồn ảnh. Tải lại hoặc bỏ xác nhận nhóm để xem riêng ảnh hiện tại.')})
    return()=>abort.abort()
  },[confirmed,analysisId,clinicId]) // The parent remounts on account or result-version changes.
  useEffect(()=>{
    const abort=new AbortController();let url:string|undefined,timer:ReturnType<typeof setTimeout>|undefined;setImage(null)
    const view=source?.views.find(v=>v.analysisId===selected)
    if(view)void(async()=>{
      const access=await getDoctorFileAccess(context,clinicId,view.analysisId,view.fileId,abort.signal)
      const blob=await getProtectedContent(access.url,{...context,clinicContextId:clinicId},abort.signal)
      if(!['image/png','image/jpeg'].includes(blob.type.split(';')[0]))throw Error('Invalid source image')
      abort.signal.throwIfAborted();const remaining=Date.parse(access.expiresAt)-Date.now();if(remaining<=0 || !Number.isFinite(remaining))throw Error('Expired image')
      url=URL.createObjectURL(blob);setImage(url);timer=setTimeout(()=>{setImage(null);if(url)URL.revokeObjectURL(url)},remaining)
    })().catch(()=>{if(!abort.signal.aborted)setError('Chưa tải được ảnh nguồn lượt khám.')})
    return()=>{abort.abort();if(url)URL.revokeObjectURL(url);if(timer)clearTimeout(timer)}
  },[selected,source,clinicId])
  return <fieldset className={styles.cadPanel} aria-label="Đối chiếu nhiều ảnh cùng lượt khám"><legend>Nguồn ảnh của lượt khám</legend>
    <label className={styles.encounter}><input type="checkbox" checked={confirmed} onChange={e=>{setSelected(null);setConfirmed(e.target.checked)}}/>
      Tôi xác nhận các ảnh trong lượt tải thuộc cùng bệnh nhân và cùng lượt khám</label>
    <p>Chỉ dùng 1–10 ảnh của lượt tải này. Ghi đúng mắt trái/phải khi gửi; hệ thống không tự ghép các lượt tải hoặc bệnh nhân khác.</p>
    {error && <p role="alert">{error}</p>}
    {confirmed && !source && !error && <p role="status">Đang đọc nguồn ảnh và phiên bản AI…</p>}
    {source?.status==='UNAVAILABLE' && <p role="alert">Chưa có nhóm ảnh hợp lệ: kiểm tra số ảnh, bệnh nhân, lượt tải đã hoàn tất và quyền truy cập. Không ghép nguồn thay thế.</p>}
    {source && source.status!=='UNAVAILABLE' && <EncounterEvidence source={source} cadSupport={cadSupport} onImage={setSelected}/>}
    {image && <figure className={styles.sourceImage}><img src={image} alt="Ảnh nguồn trong lượt khám đã xác nhận"/><figcaption>{source?.views.find(v=>v.analysisId===selected)?.fileName}</figcaption></figure>}
  </fieldset>
}
