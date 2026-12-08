import {validCadV2Review} from './doctorReview'
import { describe, expect, it } from 'vitest'
import { parseEncounterSupport, validClinicalContext } from './encounterReview'

const view = {analysisId:'10000000-0000-4000-8000-000000000001',fileName:'left.jpg',eyeSide:'left',
  fileId:'20000000-0000-4000-8000-000000000001',sha256:'a'.repeat(64),processingStatus:'FAILED',result:null}
const source = {version:'aura-encounter-sources-v1',sameEncounter:true,status:'PARTIAL',views:[view],snapshotDigest:'b'.repeat(64)}
describe('same-encounter evidence boundaries',()=>{
  it('preserves unavailable images and source identity without invented metrics',()=>{
    expect(parseEncounterSupport(source)).toEqual(source)
    expect(parseEncounterSupport(source).views[0].result).toBeNull()
  })
  it('rejects ambiguous sources, invalid states and mismatched single-image scope',()=>{
    for(const value of [{...source,views:[view,view]},{...source,status:'READY'},
      {...source,views:[{...view,eyeSide:'both'}]},{...source,snapshotDigest:''}])
      expect(()=>parseEncounterSupport(value)).toThrow()
  })
  it('bounds physician-entered context and rejects malformed values',()=>{
    expect(validClinicalContext({history:'Known history',examFindings:'',additionalInformation:''})).toBe(true)
    expect(validClinicalContext({history:'x'.repeat(2001)})).toBe(false)
    expect(validClinicalContext({history:3})).toBe(false)
    expect(validClinicalContext({examFindings:'bad\0text'})).toBe(false)
  })
})

it('requires explicit not-assessed acknowledgement for unavailable CAD source',()=>{
  const source={version:'ret-cad-v2-band003-v1',sameEncounter:true,status:'UNAVAILABLE',views:[],snapshotDigest:''}
  const value={sameEncounter:true,snapshotDigest:'',decision:'NOT_ASSESSED',source}
  expect(validCadV2Review(value)).toBe(true)
  expect(validCadV2Review({...value,decision:'ACKNOWLEDGED'})).toBe(false)
  expect(validCadV2Review({...value,sameEncounter:false})).toBe(false)
})
