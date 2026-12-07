import { describe, expect, it } from 'vitest'
import { parseSystemicResearch, parseSystemicSupport, validSystemicReview, SYSTEMIC_MODEL_SHA256,
  SYSTEMIC_MODEL_VERSION, SYSTEMIC_SUPPORT_VERSION } from './systemicFindings'
import { parseDecisionSupport } from './clinicalDecisionSupport'
import { systemicResearch, systemicSupport } from '../testFixtures/systemicFindings'
import { positiveDecisionSupport, screeningResearch } from '../testFixtures/clinicalDecisionSupport'

const invalid = (): never => { throw new Error('invalid response') }
describe('systemic V1 trust and backward compatibility', () => {
  it('binds verified findings to their persisted model and scores without creating clinical risk', () => {
    expect(parseSystemicResearch(systemicResearch, invalid)?.findings[2].score).toBeNull()
    const result = parseDecisionSupport({ ...positiveDecisionSupport, systemic: systemicSupport }, invalid,
      screeningResearch.dr, systemicResearch)!
    expect(result.systemic?.available).toBe(true)
    expect(result.clinicalRiskAvailable).toBe(false)
    expect(parseDecisionSupport(positiveDecisionSupport, invalid, screeningResearch.dr)?.systemic).toBeUndefined()
  })
  it('rejects a fabricated score on the CAD head and unbound support', () => {
    const bad = structuredClone(systemicResearch)
    const value = { ...bad, findings: bad.findings.map(row => row.label === 'coronary_artery_disease'
      ? { ...row, score: .8 } : row) }
    expect(() => parseSystemicResearch(value, invalid)).toThrow()
    expect(() => parseSystemicSupport(systemicSupport, invalid)).toThrow()
    expect(() => parseDecisionSupport(positiveDecisionSupport, invalid, screeningResearch.dr, systemicResearch)).toThrow()
  })
  it('rejects wrong provenance, duplicate labels and clinical risk', () => {
    expect(() => parseSystemicResearch({ ...systemicResearch, model_sha256: 'wrong' }, invalid)).toThrow()
    expect(() => parseSystemicResearch({ ...systemicResearch, clinical_risk_available: true }, invalid)).toThrow()
    expect(() => parseSystemicResearch({ ...systemicResearch,
      findings: [systemicResearch.findings[0], ...systemicResearch.findings.slice(0, 3)] }, invalid)).toThrow()
  })
  it('requires each reviewed label and a nonempty doctor correction', () => {
    const review = { version: SYSTEMIC_SUPPORT_VERSION, modelVersion: SYSTEMIC_MODEL_VERSION,
      modelSha256: SYSTEMIC_MODEL_SHA256,
      findings: systemicSupport.findings.map(row => ({ label: row.label, decision: 'CONFIRMED' })) }
    expect(validSystemicReview(review)).toBe(true)
    expect(validSystemicReview({ ...review, findings: review.findings.slice(1) })).toBe(false)
    expect(validSystemicReview({ ...review, findings: review.findings.map(row => ({ ...row, decision: 'ADJUSTED' })) })).toBe(false)
  })
})
