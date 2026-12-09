import { describe, expect, it, vi, afterEach } from 'vitest'
import { parseSimulatedConclusion, simulatedConclusionsEnabled, simulatedLabel } from './simulatedConclusions'
const id = '11111111-1111-4111-8111-000000000001'
export const simulatedFixture = () => ({
  isSimulated: true, label: simulatedLabel, scenarioCode: 'SIM-03', analysisId: id, sourceResultId: id, sourceResultVersion: 2,
  findings: ['HYPERTENSION', 'CORONARY_ARTERY_DISEASE', 'STROKE_HISTORY'].map(code => ({
    code, name: code, status: 'REVIEW_REQUIRED', conclusion: 'Nghi ngờ theo kịch bản', warning: 'Kết luận giả lập', recommendation: 'Bác sĩ đối chiếu',
  })), review: null,
})
afterEach(() => vi.unstubAllEnvs())
describe('simulated conclusions boundary', () => {
  it('is opt-in and retains mandatory label/source without changing real result fields', () => {
    vi.stubEnv('VITE_ENABLE_SIMULATED_CONCLUSIONS', '')
    expect(simulatedConclusionsEnabled()).toBe(false)
    vi.stubEnv('VITE_ENABLE_SIMULATED_CONCLUSIONS', 'true')
    expect(simulatedConclusionsEnabled()).toBe(true)
    expect(parseSimulatedConclusion(simulatedFixture(), id, 2).findings).toHaveLength(3)
  })
  it.each([
    { isSimulated: false }, { label: 'AI thật' }, { sourceResultVersion: 1 }, { sourceResultId: 'wrong' },
    { analysisId: 'wrong' }, { findings: [] }, { review: { sourceResultId: 'wrong' } },
  ])('rejects unlabeled, stale and incomplete payloads: %o', patch => {
    expect(() => parseSimulatedConclusion({ ...simulatedFixture(), ...patch }, id, 2)).toThrow()
  })
  it('rejects real metrics or DR presented as simulated conclusions', () => {
    const value = simulatedFixture(); value.findings[0].code = 'AVR'
    expect(() => parseSimulatedConclusion(value, id, 2)).toThrow()
  })
})
