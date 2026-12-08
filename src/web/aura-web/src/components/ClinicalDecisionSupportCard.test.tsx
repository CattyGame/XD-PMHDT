import { cleanup, render, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import ClinicalDecisionSupportCard from './ClinicalDecisionSupportCard'
import { parseDecisionSupport, validAutomatedGuidance } from '../api/clinicalDecisionSupport'
import { positiveDecisionSupport, screeningResearch } from '../testFixtures/clinicalDecisionSupport'

afterEach(cleanup)

describe('FR-5 server-authored guidance', () => {
  it('shows FR-3 limits from the API without creating a risk grade or confusing review priority', () => {
    const reasons = ['DR', 'HYPERTENSION', 'CAD', 'STROKE'].map(code => ({ code, message: `${code}: thiếu bằng chứng kiểm định.` }))
    render(<ClinicalDecisionSupportCard support={{ ...positiveDecisionSupport,
      clinicalRiskStatus: 'NOT_VALIDATED', clinicalRiskReasons: reasons }} />)
    const region = screen.getByRole('region', { name: 'Phạm vi mức nguy cơ lâm sàng' })
    for (const reason of reasons) expect(within(region).getByText(reason.message)).toBeTruthy()
    expect(region.textContent).toContain('Chưa được kiểm định')
    expect(region.textContent).toContain('thứ tự ưu tiên xem xét không tạo mức nguy cơ AI')
    expect(region.closest('details')).toBeNull()
    const invalid = () => { throw new Error('Invalid result') }
    for (const patch of [{ clinicalRiskStatus: 'LOW', clinicalRiskReasons: reasons },
      { clinicalRiskStatus: 'NOT_VALIDATED' }, { clinicalRiskReasons: reasons },
      { clinicalRiskStatus: 'NOT_VALIDATED', clinicalRiskReasons: [{ code: 'X', message: ' ' }] }])
      expect(() => parseDecisionSupport({ ...positiveDecisionSupport, ...patch }, invalid, screeningResearch.dr)).toThrow()
  })
  it('shows the API recommendations outside collapsed technical details and keeps CAD source separate', () => {
    const support = { ...positiveDecisionSupport, guidanceVersion: 'aura-fr5-guidance-v1' as const,
      recommendations: [{ code: 'DR_EYE_EXAM', message: 'Khuyến nghị DR do API cung cấp.' }],
      warnings: [{ code: 'DR_REVIEW_SIGNAL', message: 'Cảnh báo DR do API cung cấp.' }] }
    render(<ClinicalDecisionSupportCard support={support} cadSupport={{
      version: 'ret-cad-v2-band003-v1', status: 'REVIEW_SUGGESTED', sameEncounter: true,
      views: [], summary: 'Synthetic CAD', snapshotDigest: 'a'.repeat(64), triggerAnalysisId: null,
      guidanceVersion: 'aura-fr5-guidance-v1',
      recommendations: [{ code: 'REVIEW_CAD_V2_SOURCE', message: 'Đối chiếu ảnh kích hoạt CAD từ API.' }],
      warnings: [{ code: 'CAD_V2_REVIEW_SIGNAL', message: 'Gợi ý CAD không phải mức nguy cơ.' }],
    }} />)
    const section = screen.getByRole('region', { name: 'Khuyến nghị và cảnh báo tự động' })
    expect(section.closest('details')).toBeNull()
    expect(within(section).getByText(support.recommendations[0].message)).toBeTruthy()
    expect(within(section).getByText(support.warnings[0].message)).toBeTruthy()
    expect(within(section).getByText('Đối chiếu ảnh kích hoạt CAD từ API.')).toBeTruthy()
    expect(within(section).getByText(/PDF dùng nguồn đối chiếu bác sĩ đã lưu/)).toBeTruthy()
    expect(section.textContent).not.toContain('nguy cơ thấp')
  })

  it('preserves older servers while rejecting malformed or unknown new guidance', () => {
    const invalid = () => { throw new Error('Invalid result') }
    expect(parseDecisionSupport(positiveDecisionSupport, invalid, screeningResearch.dr)).toEqual(positiveDecisionSupport)
    for (const patch of [{ guidanceVersion: 'unknown' },
      { guidanceVersion: 'aura-fr5-guidance-v1', recommendations: null },
      { guidanceVersion: 'aura-fr5-guidance-v1', warnings: [{ code: 'X', message: ' ' }] }]) {
      expect(() => parseDecisionSupport({ ...positiveDecisionSupport, ...patch }, invalid, screeningResearch.dr)).toThrow()
      expect(validAutomatedGuidance({ ...positiveDecisionSupport, ...patch })).toBe(false)
    }
  })

  it('renders the negative branch exactly as supplied without positive guidance or an inferred risk', () => {
    render(<ClinicalDecisionSupportCard support={{ ...positiveDecisionSupport,
      screeningStatus: 'NEGATIVE', reviewPriority: 'REVIEW_REQUIRED', probabilityDr: .1,
      recommendations: [{ code: 'DR_FOLLOW_UP_CONTEXT', message: 'Không tự dừng theo dõi khi ảnh chưa có tín hiệu.' }],
      warnings: [{ code: 'DR_NEGATIVE_NOT_EXCLUSION', message: 'Tín hiệu âm không loại trừ bệnh.' }],
    }} />)
    const section = screen.getByRole('region', { name: 'Khuyến nghị và cảnh báo tự động' })
    expect(within(section).getByText('Tín hiệu âm không loại trừ bệnh.')).toBeTruthy()
    expect(section.textContent).not.toContain('Khuyến nghị DR do API cung cấp.')
  })
})
