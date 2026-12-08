import { DoctorApiError, isGuid, parseDoctorResult, requestDoctor, type DoctorResult } from './doctorReview'
import type { BackendContext } from './backendContext'

export type ClinicalContext = Readonly<{history?: string | null; examFindings?: string | null; additionalInformation?: string | null}>
export type EncounterView = Readonly<{analysisId:string; fileName:string; eyeSide:'left'|'right'|'unknown'; fileId:string;
  sha256:string; processingStatus:string; result:(DoctorResult & {warnings?: readonly {code:string;message:string}[]}) | null}>
export type EncounterSupport = Readonly<{version:'aura-encounter-sources-v1';sameEncounter:boolean;
  status:'READY'|'PARTIAL'|'UNAVAILABLE';views:readonly EncounterView[];snapshotDigest:string}>
export type EncounterReview = Readonly<{snapshotDigest:string;source:EncounterSupport}>
const record=(v:unknown):v is Record<string,unknown>=>typeof v==='object' && v!==null && !Array.isArray(v)
const hash=(v:unknown):v is string=>typeof v==='string' && /^[a-f0-9]{64}$/i.test(v)
function invalid():never {throw new DoctorApiError(0,'ERR_INVALID_RESPONSE')}

export function validClinicalContext(value:unknown):value is ClinicalContext {
  return record(value) && Object.entries(value).every(([key,item])=>['history','examFindings','additionalInformation'].includes(key)
    && (item==null || typeof item==='string' && item.length<=2000 && !/[\u0000-\u0008\u000b\u000c\u000e-\u001f\u007f-\u009f]/.test(item)))
}
export function parseEncounterSupport(value:unknown):EncounterSupport {
  if(!record(value) || value.version!=='aura-encounter-sources-v1' || typeof value.sameEncounter!=='boolean'
    || !['READY','PARTIAL','UNAVAILABLE'].includes(String(value.status)) || !Array.isArray(value.views)
    || value.views.length>10 || (!value.sameEncounter && value.views.length>1)) invalid()
  const views=value.views as unknown[]
  if(value.status==='UNAVAILABLE') {if(views.length || value.snapshotDigest!=='')invalid()}
  else if(!views.length || !hash(value.snapshotDigest)) invalid()
  for(const row of views) {
    if(!record(row) || !isGuid(String(row.analysisId)) || !isGuid(String(row.fileId)) || !hash(row.sha256)
      || typeof row.fileName!=='string' || !row.fileName.trim() || /[\u0000-\u001f\u007f-\u009f]/.test(row.fileName)
      || !['left','right','unknown'].includes(String(row.eyeSide)) || typeof row.processingStatus!=='string') invalid()
    if(row.result!==null) {
      parseDoctorResult(row.result)
      if(!record(row.result) || row.result.isMock!==false || !Number.isSafeInteger(row.result.version)) invalid()
      const warnings=row.result.warnings
      if(warnings!==undefined && (!Array.isArray(warnings) || warnings.some(w=>!record(w) || typeof w.code!=='string' || typeof w.message!=='string')))invalid()
    }
    if(row.processingStatus!=='COMPLETED' && row.result!==null)invalid()
  }
  for(const field of ['analysisId','fileName','sha256'])
    if(new Set(views.map(v=>String((v as Record<string,unknown>)[field]))).size!==views.length)invalid()
  const complete=views.length>0 && views.every(v=>record(v) && v.processingStatus==='COMPLETED' && v.result!==null)
  if(value.status==='READY' && !complete || value.status==='PARTIAL' && complete)invalid()
  // Keep the original server payload, including provenance fields, for exact snapshot verification at save time.
  return value as unknown as EncounterSupport
}
export function validEncounterReview(value:unknown):value is EncounterReview {
  if(!record(value) || !hash(value.snapshotDigest))return false
  try {const source=parseEncounterSupport(value.source);return source.sameEncounter && source.status!=='UNAVAILABLE' && source.snapshotDigest===value.snapshotDigest}
  catch{return false}
}
export async function getEncounterSupport(context:BackendContext,clinicId:string,analysisId:string,signal?:AbortSignal) {
  if(!isGuid(clinicId)||!isGuid(analysisId))throw new DoctorApiError(400,'ERR_VALIDATION')
  const response=await requestDoctor('/api/v1/doctor/analyses/'+analysisId+'/encounter-summary?clinicContextId='+encodeURIComponent(clinicId),
    'POST',context,{sameEncounter:true},signal)
  if(response.status!==200)invalid()
  const source=parseEncounterSupport(response.data)
  if(!source.sameEncounter)invalid()
  return source
}
