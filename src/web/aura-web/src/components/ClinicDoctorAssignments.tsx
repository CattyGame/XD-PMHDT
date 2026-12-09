import { useEffect, useId, useRef, useState } from 'react'
import type { BackendContext } from '../api/backendContext'
import { getClinicMembers, type ClinicMember } from '../api/clinicManagement'
import { AnalysisResultError } from '../api/analysisResult'
import { validBatchId } from '../api/batchProgress'
import { assignPatientDoctor, getPatientAssignments, revokePatientAssignment,
  transferPatientAssignment, type ClinicAssignment } from '../api/clinicAssignments'

export default function ClinicDoctorAssignments({ context, clinicId, patientId }: {
  context: BackendContext; clinicId: string; patientId: string
}) {
  const selectId = useId()
  const [doctors, setDoctors] = useState<readonly ClinicMember[]>([])
  const [assignments, setAssignments] = useState<readonly ClinicAssignment[]>([])
  const [doctorId, setDoctorId] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [reload, setReload] = useState(0)
  const scope = useRef<AbortController | null>(null)
  const submitting = useRef(false)
  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    submitting.current = false
    setLoading(true); setBusy(false); setDoctors([]); setAssignments([]); setDoctorId(''); setError('')
    Promise.all([getClinicMembers(context, clinicId, controller.signal, 'ACTIVE'),
      getPatientAssignments(context, clinicId, patientId, controller.signal)])
      .then(([members, rows]) => {
        if (controller.signal.aborted) return
        setDoctors(members.filter(member => member.clinicId === clinicId && member.role === 'DOCTOR' &&
          member.status === 'ACTIVE' && member.accountId !== null && validBatchId(member.accountId)))
        setAssignments(rows)
      })
      .catch(() => {
        if (!controller.signal.aborted) setError('Không thể xác minh danh sách bác sĩ và phân công. Hãy tải lại; quyền truy cập có thể đã thay đổi.')
      })
      .finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [context, clinicId, patientId, reload])

  async function save(kind: 'assign' | 'revoke' | 'transfer', row?: ClinicAssignment) {
    const signal = scope.current?.signal
    if (!signal || signal.aborted || loading || error || submitting.current) return
    if (kind !== 'revoke' && !doctors.some(doctor => doctor.accountId === doctorId)) return
    if (kind === 'revoke' && !window.confirm('Thu hồi phân công này? Bác sĩ sẽ mất quyền do phân công này cấp.')) return
    if (kind === 'transfer' && !window.confirm('Chuyển phân công sang bác sĩ đang chọn? Quyền của phân công cũ sẽ được thu hồi.')) return
    submitting.current = true; setBusy(true); setError(''); setSuccess('')
    try {
      if (kind === 'assign') await assignPatientDoctor(context, clinicId, patientId, doctorId, signal)
      else if (kind === 'revoke' && row) await revokePatientAssignment(context, clinicId, row.assignmentId, signal)
      else if (kind === 'transfer' && row) await transferPatientAssignment(context, clinicId, patientId, row.assignmentId, doctorId, signal)
      if (signal.aborted) return
      setSuccess(kind === 'assign' ? 'Đã phân công bác sĩ.' : kind === 'revoke' ? 'Đã thu hồi phân công.' : 'Đã chuyển phân công bác sĩ.')
      setReload(value => value + 1)
    } catch (cause) {
      if (signal.aborted) return
      setDoctors([]); setAssignments([]); setDoctorId('')
      setError(cause instanceof AnalysisResultError && cause.status === 409
        ? 'Phân công đã tồn tại hoặc đã thay đổi. Tải lại để kiểm tra trạng thái mới.'
        : 'Không thể lưu phân công. Tải lại để xác minh quyền và trạng thái trước khi thử lại.')
    } finally {
      submitting.current = false
      if (!signal.aborted) setBusy(false)
    }
  }
  const hasFullAssignment = assignments.some(row => row.doctorId === doctorId && row.analysisId === null)
  return <section className="patient-doctor-assignments" aria-label="Phân công bác sĩ" aria-busy={loading || busy}>
    <h4>Phân công bác sĩ</h4>
    <p>Chỉ bác sĩ đang hoạt động tại phòng khám được chọn. Phân công mới áp dụng cho hồ sơ bệnh nhân; phân công riêng một ca được ghi rõ bên dưới.</p>
    {loading && <p role="status">Đang xác minh phân công…</p>}
    {error && <p role="alert">{error}</p>}
    {success && <p role="status">{success}</p>}
    <div className="patient-assignment-actions">
      <label htmlFor={selectId}>Bác sĩ phụ trách</label>
      <select id={selectId} value={doctorId} disabled={loading || busy || !!error} onChange={event => setDoctorId(event.target.value)}>
        <option value="">Chọn bác sĩ</option>
        {doctors.map(doctor => <option key={doctor.accountId} value={doctor.accountId!}>{doctor.displayName || doctor.accountId}</option>)}
      </select>
      <button type="button" className="aura-btn aura-btn-primary" disabled={loading || busy || !!error || !doctorId || hasFullAssignment}
        onClick={() => void save('assign')}>Phân công bác sĩ</button>
      <button type="button" className="aura-btn aura-btn-secondary" disabled={loading || busy}
        onClick={() => { setSuccess(''); setReload(value => value + 1) }}>Tải lại phân công</button>
    </div>
    {!loading && !error && doctors.length === 0 && <p>Chưa có bác sĩ hoạt động. Mời bác sĩ và hoàn tất tham gia tại mục Thành viên phòng khám.</p>}
    {!loading && !error && assignments.length === 0 && <p>Hồ sơ chưa có phân công bác sĩ.</p>}
    <ul>{assignments.map(row => <li key={row.assignmentId}>
      <span>{row.doctorName || row.doctorId} · {row.analysisId ? `Chỉ ca ${row.analysisId}` : 'Toàn bộ hồ sơ'}</span>
      <button type="button" className="aura-btn aura-btn-secondary" disabled={loading || busy || !!error}
        aria-label={`Thu hồi phân công ${row.doctorName || row.doctorId}`} onClick={() => void save('revoke', row)}>Thu hồi</button>
      <button type="button" className="aura-btn aura-btn-secondary"
        disabled={loading || busy || !!error || !doctorId || row.doctorId === doctorId}
        aria-label={`Chuyển phân công ${row.doctorName || row.doctorId}`} onClick={() => void save('transfer', row)}>Chuyển bác sĩ</button>
    </li>)}</ul>
  </section>
}
