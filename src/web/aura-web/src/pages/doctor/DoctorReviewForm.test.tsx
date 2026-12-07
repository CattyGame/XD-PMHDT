import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import DoctorReviewForm from './DoctorReviewForm'
import { positiveDecisionSupport } from '../../testFixtures/clinicalDecisionSupport'

afterEach(cleanup)

const onSubmit = vi.fn(async () => {})
describe('SCRUM-354: DoctorReviewForm', () => {
  it('requires an explicit conclusion and recommendation and binds approval to the available model label', async () => {
    onSubmit.mockClear()
    render(<DoctorReviewForm baseVersion={4} aiRisk={null} aiResultVersion={2}
      decisionSupport={positiveDecisionSupport} onSubmit={onSubmit} />)
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    expect(onSubmit).not.toHaveBeenCalled()
    fireEvent.change(screen.getByLabelText('Kết luận lâm sàng'), { target: { value: '  Đã đối chiếu dấu hiệu DR. ' } })
    fireEvent.change(screen.getByLabelText('Khuyến nghị của bác sĩ'), { target: { value: ' Đánh giá chuyên khoa mắt. ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledWith({ isApproved: true, baseVersion: 4,
      clinicalReview: { drFinding: 'DR', conclusion: 'Đã đối chiếu dấu hiệu DR.',
        recommendation: 'Đánh giá chuyên khoa mắt.', aiResultVersion: 2, cdsVersion: 'aura-cds-dr-v1' } }))
  })

  it('allows undetermined correction with a reason and never fabricates a LOW risk', async () => {
    onSubmit.mockClear()
    render(<DoctorReviewForm baseVersion={1} aiRisk={null} aiResultVersion={2}
      decisionSupport={positiveDecisionSupport} onSubmit={onSubmit} />)
    fireEvent.click(screen.getByLabelText('Điều chỉnh nhận định DR'))
    expect(screen.queryByLabelText('Mức nguy cơ sau điều chỉnh')).toBeNull()
    expect((screen.getByLabelText('Nhận định DR của bác sĩ') as HTMLSelectElement).value).toBe('')
    fireEvent.change(screen.getByLabelText('Nhận định DR của bác sĩ'), { target: { value: 'UNDETERMINED' } })
    fireEvent.change(screen.getByLabelText('Kết luận lâm sàng'), { target: { value: 'Cần đánh giá thêm.' } })
    fireEvent.change(screen.getByLabelText('Khuyến nghị của bác sĩ'), { target: { value: 'Đối chiếu ảnh gốc.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    expect(onSubmit).not.toHaveBeenCalled()
    fireEvent.change(screen.getByLabelText('Lý do điều chỉnh'), { target: { value: 'Ảnh chưa đủ rõ.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledWith({ isApproved: false, baseVersion: 1,
      reason: 'Ảnh chưa đủ rõ.', clinicalReview: { drFinding: 'UNDETERMINED', conclusion: 'Cần đánh giá thêm.',
        recommendation: 'Đối chiếu ảnh gốc.', aiResultVersion: 2, cdsVersion: 'aura-cds-dr-v1' } }))
  })

  it('disallows approval for unavailable evidence and submission without an AI version', () => {
    render(<DoctorReviewForm baseVersion={1} aiRisk={null} decisionSupport={{ ...positiveDecisionSupport,
      screeningStatus: 'UNAVAILABLE', reviewPriority: 'REVIEW_REQUIRED', probabilityDr: null, decisionThreshold: null }}
      onSubmit={onSubmit} />)
    expect((screen.getByLabelText('Đồng ý với nhận định DR của AI') as HTMLInputElement).disabled).toBe(true)
    expect(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }).matches(':disabled')).toBe(true)
  })

  it('clears a drafted conclusion when the evidence version changes', () => {
    const { rerender } = render(<DoctorReviewForm baseVersion={1} aiRisk={null} aiResultVersion={2}
      decisionSupport={positiveDecisionSupport} onSubmit={onSubmit} />)
    fireEvent.change(screen.getByLabelText('Kết luận lâm sàng'), { target: { value: 'Bản nháp cũ' } })
    rerender(<DoctorReviewForm baseVersion={1} aiRisk={null} aiResultVersion={3}
      decisionSupport={positiveDecisionSupport} onSubmit={onSubmit} />)
    expect((screen.getByLabelText('Kết luận lâm sàng') as HTMLTextAreaElement).value).toBe('')
  })

  it('duyệt kết quả AI với baseVersion gốc', async () => {
    onSubmit.mockClear()
    render(<DoctorReviewForm baseVersion={4} aiRisk="HIGH" onSubmit={onSubmit} />)
    fireEvent.change(screen.getByPlaceholderText('Nhập nhận xét y khoa và khuyến nghị theo đánh giá của bác sĩ'),
      { target: { value: 'Hẹn tái khám' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledWith({ isApproved: true, baseVersion: 4, doctorNotes: 'Hẹn tái khám' }))
  })

  it('yêu cầu lý do khi bác sĩ chỉnh mức nguy cơ', async () => {
    onSubmit.mockClear()
    render(<DoctorReviewForm baseVersion={1} aiRisk={null} onSubmit={onSubmit} />)
    fireEvent.click(screen.getByLabelText('Điều chỉnh mức nguy cơ'))
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    expect(screen.getByRole('alert').textContent).toContain('lý do')
    expect(onSubmit).not.toHaveBeenCalled()
    fireEvent.change(screen.getByLabelText('Lý do điều chỉnh'), { target: { value: '  Kiểm tra lại  ' } })
    fireEvent.change(screen.getByLabelText('Mức nguy cơ sau điều chỉnh'), { target: { value: 'MODERATE' } })
    fireEvent.click(screen.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }))
    await waitFor(() => expect(onSubmit).toHaveBeenCalledWith(expect.objectContaining({
      isApproved: false, correctedRiskLevel: 'MODERATE', reason: 'Kiểm tra lại', baseVersion: 1,
    })))
  })

  it('không cho gửi lại ca REVIEWED', () => {
    onSubmit.mockClear()
    render(<DoctorReviewForm baseVersion={2} aiRisk={null} reviewed onSubmit={onSubmit} />)
    expect(screen.getByRole('status').textContent).toContain('đã được đánh giá')
    expect(screen.queryByRole('button', { name: 'Xác nhận và lưu đánh giá' })).toBeNull()
  })
})
