import { cleanup, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it } from 'vitest'
import InteractiveImageViewer from './InteractiveImageViewer'

afterEach(cleanup)

describe('SCRUM-354: InteractiveImageViewer', () => {
  it('zoom, xoay, reset, bật tắt overlay và chế độ song song', () => {
    render(<InteractiveImageViewer originalUrl="https://example.org/retina.png"
      layers={{ mask: 'https://example.org/vessel.png' }} />)
    fireEvent.click(screen.getByRole('button', { name: 'Phóng to' }))
    expect(screen.getByLabelText('Tỷ lệ phóng to').textContent).toBe('125%')
    fireEvent.click(screen.getByRole('button', { name: 'Xoay 90°' }))
    fireEvent.change(screen.getByRole('slider', { name: 'Độ trong suốt lớp phủ' }), { target: { value: '30' } })
    expect((screen.getByRole('slider') as HTMLInputElement).value).toBe('30')
    fireEvent.click(screen.getByLabelText('So sánh song song'))
    expect(screen.getByText('Ảnh gốc')).toBeTruthy()
    expect(screen.getByText('Frangi · mask', { selector: 'p' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Đặt lại' }))
    expect(screen.getByLabelText('Tỷ lệ phóng to').textContent).toBe('100%')
  })

  it('khóa công cụ overlay khi API chưa cung cấp mask', () => {
    render(<InteractiveImageViewer originalUrl="https://example.org/retina.png" layers={{}} />)
    expect((screen.getByLabelText('Lớp phủ mạch máu') as HTMLInputElement).disabled).toBe(true)
    expect(screen.getByText(/Chưa có lớp ảnh/)).toBeTruthy()
  })

  it('pans with arrow keys only after zooming in', () => {
    render(<InteractiveImageViewer originalUrl="blob:original" layers={{}} />)
    const viewport = screen.getByRole('group', { name: 'Di chuyển ảnh gốc' })
    const image = screen.getByRole('img', { name: 'Ảnh võng mạc gốc' })
    expect(fireEvent.keyDown(viewport, { key: 'ArrowLeft' })).toBe(true)
    fireEvent.click(screen.getByRole('button', { name: 'Phóng to' }))
    expect(fireEvent.keyDown(viewport, { key: 'ArrowLeft' })).toBe(false)
    expect(image.parentElement?.style.transform).toContain('translate(-24px, 0px) scale(1.25)')
    fireEvent.click(screen.getByRole('button', { name: 'Đặt lại' }))
    expect(image.parentElement?.style.transform).toContain('translate(0px, 0px) scale(1)')
  })

  it('renders the Grad-CAM crop separately from the original even with overlay selected', () => {
    render(<InteractiveImageViewer originalUrl="blob:original" layers={{ overlay: 'blob:frangi', heatmap: 'blob:crop' }} />)
    fireEvent.change(screen.getByRole('combobox', { name: 'Lớp ảnh' }), { target: { value: 'heatmap' } })
    const original = screen.getByRole('img', { name: 'Ảnh võng mạc gốc' })
    const crop = screen.getByRole('img', { name: 'Grad-CAM · ảnh cắt 224 × 224' })
    expect(original.parentElement).not.toBe(crop.parentElement)
    expect((screen.getByRole('slider') as HTMLInputElement).disabled).toBe(true)
  })

  it('renders padded384 separately with its actual coordinates instead of stretching to native', () => {
    render(<InteractiveImageViewer originalUrl="blob:original" layers={{ heatmap: 'blob:pad384' }}
      gradcamGeometry="FUNDUS_FOV_PAD_384_V1" />)
    const original = screen.getByRole('img', { name: 'Ảnh võng mạc gốc' })
    const padded = screen.getByRole('img', { name: 'Grad-CAM · khung đệm 384 × 384' })
    expect(original.parentElement).not.toBe(padded.parentElement)
    expect((screen.getByLabelText('Lớp phủ mạch máu') as HTMLInputElement).disabled).toBe(true)
    expect(screen.getByText(/giữ toàn trường ảnh.*384/)).toBeTruthy()
  })
})
