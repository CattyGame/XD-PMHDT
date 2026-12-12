import { useEffect, useId, useRef, useState } from 'react'
import { Link, useNavigate, useOutletContext } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import type { ClinicUploadHandoff } from '../routes/ClinicUploadNavigation'
import {
  getActorClinics,
  getClinicPatients,
  getClinicPatientDetail,
  registerClinicPatient,
  type ClinicInfo,
  type ClinicPatient,
  type RegisterClinicPatientInput,
} from '../api/clinicManagement'
import { AnalysisResultError } from '../api/analysisResult'
import AppModal from '../components/common/AppModal'
import ClinicDoctorAssignments from '../components/ClinicDoctorAssignments'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './ClinicPatientPage.css'

const emptyRegistration: RegisterClinicPatientInput = {
  fullName: '',
  dateOfBirth: '',
  gender: 'MALE',
  phone: '',
  healthInsuranceNumber: '',
  medicalHistory: { hasDiabetes: false, hasHypertension: false, notes: '' },
}
const pageSize = 100

function ClinicPatientContent({ context }: { context: BackendContext }) {
  const navigate = useNavigate()
  const registrationFormId = useId()
  const uploadHandoff = useOutletContext<ClinicUploadHandoff | null>()
  const uploadInput = useRef<HTMLInputElement>(null)
  const patientDetailHeading = useRef<HTMLHeadingElement>(null)
  const setUploadDraft = uploadHandoff?.setDraft
  const [clinics, setClinics] = useState<readonly ClinicInfo[]>([])
  const [selectedClinicId, setSelectedClinicId] = useState<string>('')
  const [patients, setPatients] = useState<readonly ClinicPatient[]>([])
  const [totalCount, setTotalCount] = useState<number>(0)
  const [search, setSearch] = useState<string>('')
  const [offset, setOffset] = useState(0)
  const [selectedPatient, setSelectedPatient] = useState<ClinicPatient | null>(null)

  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string>('')
  const [clinicsError, setClinicsError] = useState('')
  const [successMsg, setSuccessMsg] = useState<string>('')
  const [reloadTrigger, setReloadTrigger] = useState(0)
  const [registrationClinicId, setRegistrationClinicId] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const [formData, setFormData] = useState<RegisterClinicPatientInput>(emptyRegistration)
  const scope = useRef(new AbortController())
  const detailRequest = useRef<AbortController | null>(null)
  const currentClinic = clinics.find((c) => c.clinicId === selectedClinicId)
  const canRegister = currentClinic?.role === 'CLINIC_ADMIN' || currentClinic?.role === 'STAFF'
  const registrationOpen = canRegister && registrationClinicId === selectedClinicId

  useEffect(() => {
    setUploadDraft?.(null)
  }, [setUploadDraft])

  useEffect(() => {
    if (!selectedPatient) return
    patientDetailHeading.current?.focus({ preventScroll: true })
    patientDetailHeading.current?.scrollIntoView({ block: 'start' })
  }, [selectedPatient])

  const changeClinic = (nextClinicId: string) => {
    scope.current.abort()
    scope.current = new AbortController()
    detailRequest.current?.abort()
    setSelectedClinicId(nextClinicId)
    setOffset(0)
    setPatients([])
    setTotalCount(0)
    setSelectedPatient(null)
    setError('')
    setSuccessMsg('')
    setSaving(false)
    setRegistrationClinicId(null)
    setFormData(emptyRegistration)
    if (nextClinicId) setLoading(true)
  }

  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => {
      controller.abort()
      detailRequest.current?.abort()
    }
  }, [])

  // 1. Load actor's clinics
  useEffect(() => {
    const controller = new AbortController()
    getActorClinics(context, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return
        setClinicsError('')
        setClinics(items)
        setSelectedClinicId((previous) =>
          items.some((clinic) => clinic.clinicId === previous) ? previous : (items[0]?.clinicId ?? ''),
        )
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          if (err instanceof AnalysisResultError && [401, 403].includes(err.status)) {
            setClinics([])
            setSelectedClinicId('')
          }
          setClinicsError(
            err instanceof AnalysisResultError && [401, 403].includes(err.status)
              ? 'Bạn không có quyền truy cập quản lý phòng khám này.'
              : 'Không thể tải danh sách phòng khám.',
          )
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [context])

  // 2. Load patients for selected clinic
  useEffect(() => {
    if (!selectedClinicId) return
    const controller = new AbortController()
    setLoading(true)
    setPatients([])

    getClinicPatients(context, selectedClinicId, { search, limit: pageSize, offset }, controller.signal)
      .then((res) => {
        if (!controller.signal.aborted) {
          setPatients(res.items)
          setTotalCount(res.totalCount)
          setError('')
        }
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          setPatients([])
          setTotalCount(0)
          if (err instanceof AnalysisResultError && [401, 403, 404].includes(err.status)) {
            detailRequest.current?.abort()
            setSelectedPatient(null)
            setRegistrationClinicId(null)
          }
          setError(
            err instanceof AnalysisResultError && err.status === 403
              ? 'Bạn không có quyền xem danh sách bệnh nhân tại phòng khám này.'
              : 'Không thể tải danh sách bệnh nhân.',
          )
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [context, selectedClinicId, search, offset, reloadTrigger])

  // 3. View Patient Detail
  const handleSelectPatient = async (patient: ClinicPatient) => {
    if (!selectedClinicId) return
    detailRequest.current?.abort()
    detailRequest.current = new AbortController()
    const signal = AbortSignal.any([scope.current.signal, detailRequest.current.signal])
    setSelectedPatient(null)
    setError('')
    try {
      const detail = await getClinicPatientDetail(context, selectedClinicId, patient.patientId, signal)
      if (!signal.aborted) setSelectedPatient(detail)
    } catch (cause) {
      if (!signal.aborted) {
        if (cause instanceof AnalysisResultError && [401, 403, 404].includes(cause.status)) {
          setPatients([])
          setTotalCount(0)
        }
        setError('Không thể mở hồ sơ bệnh nhân. Quyền truy cập có thể đã thay đổi; hãy tải lại danh sách.')
      }
    }
  }

  // 4. Register new Patient
  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!registrationOpen || !formData.fullName.trim() || saving) return
    setSaving(true)
    setError('')
    setSuccessMsg('')
    const signal = scope.current.signal

    try {
      const newPatient = await registerClinicPatient(
        context,
        selectedClinicId,
        {
          ...formData,
          fullName: formData.fullName.trim(),
          dateOfBirth: formData.dateOfBirth || null,
          phone: formData.phone?.trim() || null,
          healthInsuranceNumber: formData.healthInsuranceNumber?.trim() || null,
          medicalHistory: currentClinic?.role === 'STAFF' ? null : formData.medicalHistory,
        },
        signal,
      )

      if (signal.aborted) return

      setSuccessMsg(`Đã tiếp nhận hồ sơ bệnh nhân "${newPatient.fullName}" thành công!`)
      setRegistrationClinicId(null)
      setFormData(emptyRegistration)
      setOffset(0)
      setReloadTrigger((v) => v + 1)
      setSelectedPatient(newPatient)
    } catch (err) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.status === 403) {
        setError('Bạn không có quyền tiếp nhận bệnh nhân tại phòng khám này.')
      } else {
        setError('Không thể đăng ký bệnh nhân. Vui lòng kiểm tra lại thông tin.')
      }
    } finally {
      if (!signal.aborted) setSaving(false)
    }
  }

  const hasListError = Boolean(clinicsError || (!registrationOpen && error))

  return (
    <WorkspaceShell
      context={context}
      tone="clinic"
      wide
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Danh bạ bệnh nhân' }]}
      title="Quản lý Danh bạ Bệnh nhân Phòng khám"
      subtitle="Tra cứu hồ sơ bệnh nhân, lịch sử phân tích và gửi ảnh chụp võng mạc trong phạm vi phòng khám."
      actions={
        canRegister ? (
          <button
            type="button"
            className="aura-btn aura-btn-primary"
            onClick={() => {
              setRegistrationClinicId(selectedClinicId)
              setError('')
              setSuccessMsg('')
            }}
          >
            + Đăng ký Bệnh nhân mới
          </button>
        ) : undefined
      }
    >
      <div className="clinic-patient-stack">
        {hasListError && (
          <div className="aura-callout aura-callout-danger" role="alert">
            <AuraIcon name="alert" size={18} />
            <span>{clinicsError || error}</span>
          </div>
        )}
        {successMsg && (
          <div className="aura-callout aura-callout-success" role="status">
            <AuraIcon name="check" size={18} />
            <span>{successMsg}</span>
          </div>
        )}

        <section className="aura-card patient-controls-bar">
          <div className="patient-clinic-picker">
            <label htmlFor="patient-clinic-select">Phòng khám:</label>
            <select
              id="patient-clinic-select"
              value={selectedClinicId}
              onChange={(e) => changeClinic(e.target.value)}
              disabled={loading || clinics.length === 0}
            >
              {clinics.map((c) => (
                <option key={c.clinicId} value={c.clinicId}>
                  {c.clinicName}
                </option>
              ))}
            </select>
          </div>

          <div className="search-input-box">
            <input
              type="search"
              placeholder="Tìm kiếm bệnh nhân theo tên..."
              value={search}
              onChange={(e) => { setSearch(e.target.value); setOffset(0) }}
              aria-label="Tìm kiếm bệnh nhân"
            />
          </div>
        </section>

        {!hasListError && (
          <section className="aura-card" style={{ padding: 0, overflow: 'hidden' }}>
            <div className="patient-table-container">
              <table className="patient-table" aria-label="Bảng danh sách bệnh nhân phòng khám">
                <thead>
                  <tr>
                    <th>Họ và Tên</th>
                    <th>Ngày sinh / Giới tính</th>
                    <th>Số điện thoại</th>
                    <th>Số thẻ BHYT</th>
                    <th>Tiền sử bệnh</th>
                    <th>Trạng thái</th>
                    <th>Hành động</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && patients.length === 0 ? (
                    <tr>
                      <td colSpan={7} style={{ textAlign: 'center', padding: '28px', color: 'var(--color-muted)' }}>
                        Đang tải danh bạ bệnh nhân...
                      </td>
                    </tr>
                  ) : patients.length === 0 ? (
                    <tr>
                      <td colSpan={7} style={{ textAlign: 'center', padding: '28px', color: 'var(--color-muted)' }}>
                        Không tìm thấy hồ sơ bệnh nhân nào trong phòng khám này.
                      </td>
                    </tr>
                  ) : (
                    patients.map((p) => (
                      <tr
                        key={p.patientId}
                        className={selectedPatient?.patientId === p.patientId ? 'is-selected' : undefined}
                        onClick={() => handleSelectPatient(p)}
                      >
                        <td>
                          <strong>{p.fullName}</strong>
                          <div className="patient-id-sub">Mã: {p.patientId.slice(0, 8)}...</div>
                        </td>
                        <td>
                          {p.dateOfBirth || '—'} /{' '}
                          {p.gender === 'MALE' ? 'Nam' : p.gender === 'FEMALE' ? 'Nữ' : 'Khác'}
                        </td>
                        <td>{p.phone || '—'}</td>
                        <td>{p.healthInsuranceNumber || '—'}</td>
                        <td>
                          <div className="disease-tag-row">
                            {p.medicalHistory?.hasDiabetes && (
                              <span className="aura-badge aura-badge-warning">Đái tháo đường</span>
                            )}
                            {p.medicalHistory?.hasHypertension && (
                              <span className="aura-badge aura-badge-danger">Tăng huyết áp</span>
                            )}
                            {!p.medicalHistory?.hasDiabetes && !p.medicalHistory?.hasHypertension && (
                              <span className="patient-muted">Không ghi nhận</span>
                            )}
                          </div>
                        </td>
                        <td>
                          <span className="aura-badge aura-badge-success">
                            {p.status === 'ACTIVE' ? 'Đang điều trị' : p.status}
                          </span>
                        </td>
                        <td>
                          <button
                            type="button"
                            className="aura-btn aura-btn-secondary"
                            style={{ minHeight: 34, padding: '4px 12px', fontSize: '0.82rem' }}
                            onClick={(e) => {
                              e.stopPropagation()
                              handleSelectPatient(p)
                            }}
                          >
                            Chi tiết
                          </button>
                        </td>
                      </tr>
                    ))
                  )}
                </tbody>
              </table>
            </div>
            <div className="patient-table-footer">
              <span role="status">Tổng số hồ sơ: <strong>{totalCount}</strong> bệnh nhân thuộc phòng khám.
                {' '}Trang {Math.floor(offset / pageSize) + 1} / {Math.max(1, Math.ceil(totalCount / pageSize))}.
              </span>
              <nav aria-label="Phân trang bệnh nhân" style={{ display: 'flex', gap: 8, marginTop: 12 }}>
                <button type="button" className="aura-btn aura-btn-secondary" disabled={loading || offset === 0}
                  onClick={() => setOffset(previous => Math.max(0, previous - pageSize))}>Trang trước</button>
                <button type="button" className="aura-btn aura-btn-secondary"
                  disabled={loading || offset + pageSize >= totalCount}
                  onClick={() => setOffset(previous => previous + pageSize)}>Trang tiếp</button>
              </nav>
            </div>
          </section>
        )}

        {selectedPatient && (
          <section className="aura-card patient-detail-card" aria-labelledby="patient-detail-title">
            <div className="patient-detail-head">
              <h3 id="patient-detail-title" ref={patientDetailHeading} tabIndex={-1}>
                Hồ Sơ Bệnh Án: {selectedPatient.fullName}
              </h3>
              <div className="patient-detail-actions">
                {uploadHandoff ? (
                  <>
                    <button
                      type="button"
                      className="aura-btn aura-btn-primary"
                      disabled={selectedPatient.status !== 'ACTIVE'}
                      onClick={() => uploadInput.current?.click()}
                    >
                      + Chụp / Gửi ảnh phân tích
                    </button>
                    <input
                      hidden
                      ref={uploadInput}
                      type="file"
                      accept="image/png,image/jpeg"
                      multiple
                      onChange={(event) => {
                        const files = Array.from(event.currentTarget.files ?? [])
                        event.currentTarget.value = ''
                        if (files.length === 0) return
                        const { clinicId, patientId } = selectedPatient
                        uploadHandoff.setDraft({ clinicId, patientId, files })
                        void navigate(`/clinic-upload?clinicContextId=${clinicId}&patientId=${patientId}`)
                      }}
                    />
                  </>
                ) : (
                  <Link
                    className="aura-btn aura-btn-primary"
                    to={`/clinic-upload?clinicContextId=${selectedPatient.clinicId}&patientId=${selectedPatient.patientId}`}
                  >
                    + Chụp / Gửi ảnh phân tích
                  </Link>
                )}
                {currentClinic?.role !== 'STAFF' && (
                  <Link
                    className="aura-btn aura-btn-secondary"
                    to={`/clinics/patients/${selectedPatient.patientId}/history?clinicContextId=${selectedPatient.clinicId}`}
                  >
                    Lịch sử đợt khám
                  </Link>
                )}
              </div>
            </div>

            <div className="patient-detail-grid">
              <div className="detail-item">
                <span className="label">Mã định danh bệnh nhân</span>
                <span className="value"><code>{selectedPatient.patientId}</code></span>
              </div>
              <div className="detail-item">
                <span className="label">Ngày sinh &amp; Giới tính</span>
                <span className="value">
                  {selectedPatient.dateOfBirth || 'Chưa cập nhật'} (
                  {selectedPatient.gender === 'MALE' ? 'Nam' : selectedPatient.gender === 'FEMALE' ? 'Nữ' : 'Khác'})
                </span>
              </div>
              <div className="detail-item">
                <span className="label">Số điện thoại liên hệ</span>
                <span className="value">{selectedPatient.phone || 'Chưa cập nhật'}</span>
              </div>
              <div className="detail-item">
                <span className="label">Mã thẻ BHYT</span>
                <span className="value">{selectedPatient.healthInsuranceNumber || 'Không có BHYT'}</span>
              </div>
            </div>

            {currentClinic?.role === 'CLINIC_ADMIN' && currentClinic.status === 'ACTIVE' && selectedPatient.status === 'ACTIVE' && (
              <ClinicDoctorAssignments key={`${selectedPatient.clinicId}/${selectedPatient.patientId}`}
                context={context} clinicId={selectedPatient.clinicId} patientId={selectedPatient.patientId} />
            )}

            <div className="patient-clinical-notes">
              <strong>Tiền sử bệnh án &amp; Ghi chú lâm sàng:</strong>
              <p>
                {selectedPatient.medicalHistory?.notes ||
                  'Chưa có ghi chú lâm sàng đặc biệt. Bác sĩ có thể bổ sung khi khám trực tiếp.'}
              </p>
            </div>
          </section>
        )}

        <AppModal
          isOpen={registrationOpen}
          title="Tiếp Nhận Bệnh Nhân Phòng Khám Mới"
          className="patient-modal"
          closeLabel="Hủy bỏ"
          closeDisabled={saving}
          onClose={() => setRegistrationClinicId(null)}
          actions={
            registrationOpen && (
              <button
                type="submit"
                form={registrationFormId}
                className="aura-btn aura-btn-primary"
                disabled={saving}
              >
                {saving ? 'Đang lưu...' : 'Lưu hồ sơ'}
              </button>
            )
          }
        >
          {registrationOpen && (
            <form id={registrationFormId} onSubmit={handleRegister}>
              {error && (
                <div className="aura-callout aura-callout-danger" role="alert" style={{ marginBottom: 14 }}>
                  {error}
                </div>
              )}
              <div className="form-group">
                <label htmlFor="reg-fullname">Họ và tên bệnh nhân (*):</label>
                <input
                  id="reg-fullname"
                  type="text"
                  required
                  placeholder="Ví dụ: Nguyễn Văn An"
                  value={formData.fullName}
                  onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
                />
              </div>

              <div className="form-row">
                <div className="form-group" style={{ flex: 1 }}>
                  <label htmlFor="reg-dob">Ngày sinh:</label>
                  <input
                    id="reg-dob"
                    type="date"
                    value={formData.dateOfBirth || ''}
                    onChange={(e) => setFormData({ ...formData, dateOfBirth: e.target.value })}
                  />
                </div>
                <div className="form-group" style={{ flex: 1 }}>
                  <label htmlFor="reg-gender">Giới tính:</label>
                  <select
                    id="reg-gender"
                    value={formData.gender || 'MALE'}
                    onChange={(e) => setFormData({ ...formData, gender: e.target.value })}
                  >
                    <option value="MALE">Nam</option>
                    <option value="FEMALE">Nữ</option>
                    <option value="OTHER">Khác</option>
                  </select>
                </div>
              </div>

              <div className="form-row">
                <div className="form-group" style={{ flex: 1 }}>
                  <label htmlFor="reg-phone">Số điện thoại:</label>
                  <input
                    id="reg-phone"
                    type="tel"
                    placeholder="0912345678"
                    value={formData.phone || ''}
                    onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
                  />
                </div>
                <div className="form-group" style={{ flex: 1 }}>
                  <label htmlFor="reg-insurance">Số thẻ BHYT:</label>
                  <input
                    id="reg-insurance"
                    type="text"
                    placeholder="GD479..."
                    value={formData.healthInsuranceNumber || ''}
                    onChange={(e) => setFormData({ ...formData, healthInsuranceNumber: e.target.value })}
                  />
                </div>
              </div>

              {currentClinic?.role !== 'STAFF' && (
                <>
                  <div className="form-group">
                    <label>Tiền sử bệnh lý:</label>
                    <div className="checkbox-group">
                      <label className="checkbox-label">
                        <input
                          type="checkbox"
                          checked={formData.medicalHistory?.hasDiabetes === true}
                          onChange={(e) =>
                            setFormData({
                              ...formData,
                              medicalHistory: {
                                ...formData.medicalHistory,
                                hasDiabetes: e.target.checked,
                              },
                            })
                          }
                        />
                        Tiền sử Đái tháo đường
                      </label>
                      <label className="checkbox-label">
                        <input
                          type="checkbox"
                          checked={formData.medicalHistory?.hasHypertension === true}
                          onChange={(e) =>
                            setFormData({
                              ...formData,
                              medicalHistory: {
                                ...formData.medicalHistory,
                                hasHypertension: e.target.checked,
                              },
                            })
                          }
                        />
                        Tiền sử Tăng huyết áp
                      </label>
                    </div>
                  </div>

                  <div className="form-group">
                    <label htmlFor="reg-notes">Ghi chú lâm sàng:</label>
                    <input
                      id="reg-notes"
                      type="text"
                      placeholder="Ghi chú triệu chứng ban đầu hoặc lý do khám..."
                      value={formData.medicalHistory?.notes || ''}
                      onChange={(e) =>
                        setFormData({
                          ...formData,
                          medicalHistory: {
                            ...formData.medicalHistory,
                            notes: e.target.value,
                          },
                        })
                      }
                    />
                  </div>
                </>
              )}
            </form>
          )}
        </AppModal>
      </div>
    </WorkspaceShell>
  )
}

export default function ClinicPatientPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <ClinicPatientContent
      key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`}
      context={state.context}
    />
  )
}
