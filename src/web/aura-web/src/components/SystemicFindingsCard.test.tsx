import { cleanup, render, screen } from '@testing-library/react'
import { afterEach, expect, it } from 'vitest'
import SystemicFindingsCard from './SystemicFindingsCard'
import { systemicSupport } from '../testFixtures/systemicFindings'

afterEach(cleanup)
it('shows withheld CAD/stroke evidence and never turns missing scores into zero', () => {
  render(<SystemicFindingsCard support={systemicSupport} />)
  expect(screen.getAllByText('Không phát điểm')).toHaveLength(2)
  expect(screen.getAllByText('Chưa đủ bằng chứng của mô hình')).toHaveLength(2)
  expect(screen.queryByText('0.000')).toBeNull()
  expect(screen.getByText(/không phải xác suất mắc bệnh/)).toBeTruthy()
})
it('explains old cases without systemic inference', () => {
  render(<SystemicFindingsCard />)
  expect(screen.getByText(/Ca này chưa có kết quả systemic V1/)).toBeTruthy()
})
