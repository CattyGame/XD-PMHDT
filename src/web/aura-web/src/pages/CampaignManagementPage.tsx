import { useState, useEffect, useRef } from 'react'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { getActorClinics, type ClinicInfo } from '../api/clinicManagement'
import {
  getCampaigns,
  createCampaign,
  linkBatchToCampaign,
  updateCampaignStatus,
  getCampaignSummary,
  getCampaignExport,
  type CampaignItem,
  type CampaignSummary,
  type CampaignStatus,
} from '../api/campaignManagement'
import { AnalysisResultError } from '../api/analysisResult'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './CampaignManagementPage.css'

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function nextWeekIso(): string {
  return new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10)
}

function campaignStatusTone(status: string): string {
  if (status === 'IN_PROGRESS') return 'aura-badge-info'
  if (status === 'COMPLETED') return 'aura-badge-success'
  if (status === 'CLOSED') return 'aura-badge-neutral'
  return 'aura-badge-warning'
}

function CampaignManagementContent({ context }: { context: BackendContext }) {
  const [clinics, setClinics] = useState<readonly ClinicInfo[]>([])
  const [clinicAccess, setClinicAccess] = useState<boolean | null>(null)
  const [selectedClinicId, setSelectedClinicId] = useState<string>('')
  const [campaigns, setCampaigns] = useState<readonly CampaignItem[]>([])
  const [statusFilter, setStatusFilter] = useState<string>('ALL')
  const [loading, setLoading] = useState<boolean>(true)
  const [error, setError] = useState<string | null>(null)
  const [successMsg, setSuccessMsg] = useState<string | null>(null)
  const [reloadTrigger, setReloadTrigger] = useState<number>(0)

  const [showCreateModal, setShowCreateModal] = useState<boolean>(false)
  const [newName, setNewName] = useState('')
  const [newLocation, setNewLocation] = useState('')
  const [newDesc, setNewDesc] = useState('')
  const [newTarget, setNewTarget] = useState<number>(100)
  const [newStartDate, setNewStartDate] = useState<string>(todayIso)
  const [newEndDate, setNewEndDate] = useState<string>(nextWeekIso)
  const [submitting, setSubmitting] = useState<boolean>(false)

  const [linkingCampaignId, setLinkingCampaignId] = useState<string | null>(null)
  const [linkBatchId, setLinkBatchId] = useState('')
  const [linking, setLinking] = useState<boolean>(false)

  const [selectedSummary, setSelectedSummary] = useState<CampaignSummary | null>(null)
  const scope = useRef(new AbortController())
  const summaryRequest = useRef<AbortController | null>(null)

  const selectClinic = (nextId: string) => {
    scope.current.abort()
    scope.current = new AbortController()
    summaryRequest.current?.abort()
    setSelectedClinicId(nextId)
    setCampaigns([])
    setSelectedSummary(null)
    setShowCreateModal(false)
    setLinkingCampaignId(null)
    setLinkBatchId('')
    setNewName('')
    setNewLocation('')
    setNewDesc('')
    setError(null)
    setSuccessMsg(null)
    setSubmitting(false)
    setLinking(false)
    if (nextId) setLoading(true)
  }

  useEffect(() => {
    const controller = new AbortController()
    scope.current = controller
    return () => {
      controller.abort()
      summaryRequest.current?.abort()
    }
  }, [])

  // 1. Tải danh sách phòng khám
  useEffect(() => {
    const controller = new AbortController()
    getActorClinics(context, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return
        setClinics(items)
        setClinicAccess(items.some(clinic => clinic.status === 'ACTIVE'))
        if (items.length > 0) {
          setSelectedClinicId(items[0].clinicId)
        } else {
          setLoading(false)
        }
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          setClinicAccess(false)
          setError(
            err instanceof AnalysisResultError && err.status === 403
              ? 'Bạn không có quyền truy cập quản lý phòng khám.'
              : 'Không thể tải danh sách phòng khám.',
          )
          setLoading(false)
        }
      })

    return () => controller.abort()
  }, [context])

  // 2. Tải danh sách chiến dịch
  useEffect(() => {
    if (!selectedClinicId) return
    const controller = new AbortController()

    getCampaigns(context, selectedClinicId, controller.signal, statusFilter)
      .then((data) => {
        if (!controller.signal.aborted) {
          setCampaigns(data)
          setError(null)
        }
      })
      .catch((err) => {
        if (!controller.signal.aborted) {
          setCampaigns([])
          setError(
            err instanceof AnalysisResultError && err.status === 403
              ? 'Không có quyền xem chiến dịch của phòng khám này.'
              : err instanceof AnalysisResultError && err.status === 503
                ? 'Dịch vụ chiến dịch tầm soát hiện tạm thời không khả dụng (503). Vui lòng thử lại sau.'
                : 'Lỗi tải danh sách chiến dịch tầm soát.',
          )
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })

    return () => controller.abort()
  }, [context, selectedClinicId, statusFilter, reloadTrigger])

  async function handleCreateCampaign(e: React.FormEvent) {
    e.preventDefault()
    if (!selectedClinicId) return

    setError(null)
    setSuccessMsg(null)
    setSubmitting(true)
    const signal = scope.current.signal

    try {
      await createCampaign(
        context,
        selectedClinicId,
        {
          name: newName,
          description: newDesc,
          location: newLocation,
          targetPatientCount: Number(newTarget),
          startDate: new Date(newStartDate).toISOString(),
          endDate: new Date(newEndDate).toISOString(),
        },
        signal,
      )

      if (signal.aborted) return

      setSuccessMsg('Tạo chiến dịch tầm soát thành công!')
      setShowCreateModal(false)
      setNewName('')
      setNewLocation('')
      setNewDesc('')
      setLoading(true)
      setReloadTrigger((v) => v + 1)
    } catch (err: unknown) {
      if (signal.aborted) return
      setError(
        err instanceof AnalysisResultError
          ? `Lỗi: ${err.code}`
          : err instanceof Error
            ? err.message
            : 'Tạo chiến dịch thất bại.',
      )
    } finally {
      if (!signal.aborted) setSubmitting(false)
    }
  }

  async function handleUpdateStatus(campaignId: string, status: CampaignStatus) {
    if (!selectedClinicId) return
    setError(null)
    setSuccessMsg(null)
    const signal = scope.current.signal

    try {
      await updateCampaignStatus(context, selectedClinicId, campaignId, status, signal)
      if (signal.aborted) return
      setSuccessMsg(`Đã cập nhật chiến dịch sang trạng thái ${status}.`)
      setLoading(true)
      setReloadTrigger((v) => v + 1)
    } catch (err: unknown) {
      if (signal.aborted) return
      setError(
        err instanceof AnalysisResultError
          ? `Lỗi: ${err.code}`
          : err instanceof Error
            ? err.message
            : 'Cập nhật trạng thái thất bại.',
      )
    }
  }

  async function handleLinkBatch(e: React.FormEvent) {
    e.preventDefault()
    if (!selectedClinicId || !linkingCampaignId || !linkBatchId.trim()) return

    setError(null)
    setSuccessMsg(null)
    setLinking(true)
    const signal = scope.current.signal

    try {
      const res = await linkBatchToCampaign(context, selectedClinicId, linkingCampaignId, linkBatchId.trim(), signal)
      if (signal.aborted) return
      setSuccessMsg(res.message || 'Gắn batch ảnh vào chiến dịch thành công!')
      setLinkingCampaignId(null)
      setLinkBatchId('')
      setLoading(true)
      setReloadTrigger((v) => v + 1)
    } catch (err: unknown) {
      if (signal.aborted) return
      if (err instanceof AnalysisResultError && err.code === 'ERR_CAMPAIGN_CLOSED') {
        setError('Chiến dịch đã kết thúc (CLOSED), không cho phép gắn thêm batch ảnh mới.')
      } else {
        setError(
          err instanceof AnalysisResultError
            ? `Lỗi: ${err.code}`
            : err instanceof Error
              ? err.message
              : 'Không thể liên kết batch.',
        )
      }
    } finally {
      if (!signal.aborted) setLinking(false)
    }
  }

  async function handleViewSummary(campaignId: string) {
    if (!selectedClinicId) return
    setError(null)
    summaryRequest.current?.abort()
    summaryRequest.current = new AbortController()
    const signal = AbortSignal.any([scope.current.signal, summaryRequest.current.signal])
    setSelectedSummary(null)

    try {
      const data = await getCampaignSummary(context, selectedClinicId, campaignId, signal)
      if (!signal.aborted) setSelectedSummary(data)
    } catch (err: unknown) {
      if (signal.aborted) return
      setError(
        err instanceof AnalysisResultError
          ? `Lỗi: ${err.code}`
          : err instanceof Error
            ? err.message
            : 'Không thể tải thống kê chiến dịch.',
      )
    }
  }

  async function handleExportCsv(campaignId: string) {
    if (!selectedClinicId) return
    const signal = scope.current.signal
    setError(null)
    try {
      const blob = await getCampaignExport(context, selectedClinicId, campaignId, signal)
      if (signal.aborted) return
      const url = URL.createObjectURL(blob)
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = `aura-campaign-${campaignId}.csv`
      document.body.appendChild(anchor)
      anchor.click()
      anchor.remove()
      setTimeout(() => URL.revokeObjectURL(url), 0)
    } catch (err) {
      if (!signal.aborted) {
        setError(err instanceof AnalysisResultError ? `Lỗi: ${err.code}` : 'Không thể tải báo cáo CSV.')
      }
    }
  }

  const totalCampaigns = campaigns.length
  const activeCampaigns = campaigns.filter((c) => c.status === 'IN_PROGRESS' || c.status === 'PLANNED').length
  const closedCampaigns = campaigns.filter((c) => c.status === 'CLOSED').length

  return (
    <WorkspaceShell
      context={context}
      hasClinicAccess={clinicAccess}
      tone="clinic"
      wide
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Chiến dịch tầm soát' }]}
      title="AURA — Quản Lý Chiến Dịch Tầm Soát"
      subtitle="Quản lý các đợt khám lưu động cộng đồng, tầm soát sức khỏe định kỳ doanh nghiệp và gắn batch ảnh chụp."
      actions={
        selectedClinicId && !error ? (
          <button
            type="button"
            className="aura-btn aura-btn-primary"
            onClick={() => setShowCreateModal(true)}
          >
            + Tạo Chiến Dịch Mới
          </button>
        ) : undefined
      }
    >
      <div className="campaign-stack">
        <section className="aura-card campaign-controls">
          <div className="campaign-selector-bar">
            <label htmlFor="clinic-select">Phòng khám:</label>
            {clinics.length > 0 ? (
              <select
                id="clinic-select"
                value={selectedClinicId}
                onChange={(e) => selectClinic(e.target.value)}
              >
                {clinics.map((c) => (
                  <option key={c.clinicId} value={c.clinicId}>
                    {c.clinicName} ({c.role})
                  </option>
                ))}
              </select>
            ) : (
              <span style={{ color: 'var(--color-muted)' }}>Không có phòng khám liên kết</span>
            )}
          </div>

          <div className="campaign-filter-bar">
            <span>Trạng thái:</span>
            {['ALL', 'PLANNED', 'IN_PROGRESS', 'COMPLETED', 'CLOSED'].map((st) => (
              <button
                key={st}
                type="button"
                className={statusFilter === st ? 'active' : ''}
                onClick={() => {
                  setLoading(true)
                  setStatusFilter(st)
                }}
              >
                {st === 'ALL' ? 'Tất cả' : st}
              </button>
            ))}
          </div>
        </section>

        {error && (
          <div className="aura-callout aura-callout-danger campaign-error-bar" role="alert">
            <div style={{ display: 'flex', alignItems: 'flex-start', gap: 10 }}>
              <AuraIcon name="alert" size={18} />
              <span>{error}</span>
            </div>
            <button
              type="button"
              className="aura-btn aura-btn-secondary"
              onClick={() => {
                setError(null)
                setLoading(true)
                setReloadTrigger((v) => v + 1)
              }}
            >
              <AuraIcon name="refresh" size={15} /> Thử tải lại
            </button>
          </div>
        )}
        {successMsg && (
          <div className="aura-callout aura-callout-success" role="status">
            <AuraIcon name="check" size={18} />
            <span>{successMsg}</span>
          </div>
        )}

        {/* Never render fake 0 KPIs or empty list when API returned an error */}
        {!error && (
          <>
            <div className="campaign-kpi-grid">
              <div className="aura-card kpi-card">
                <span className="kpi-label">Tổng chiến dịch</span>
                <strong className="kpi-value">{loading ? '—' : totalCampaigns}</strong>
              </div>
              <div className="aura-card kpi-card">
                <span className="kpi-label">Đang triển khai</span>
                <strong className="kpi-value kpi-active">{loading ? '—' : activeCampaigns}</strong>
              </div>
              <div className="aura-card kpi-card">
                <span className="kpi-label">Đã đóng / Hoàn tất</span>
                <strong className="kpi-value">{loading ? '—' : closedCampaigns}</strong>
              </div>
            </div>

            <section className="aura-card" style={{ padding: 0, overflow: 'hidden' }}>
              {loading ? (
                <div style={{ padding: 28, textAlign: 'center', color: 'var(--color-muted)' }}>
                  Đang tải dữ liệu chiến dịch...
                </div>
              ) : campaigns.length === 0 ? (
                <div style={{ padding: 40, textAlign: 'center', color: 'var(--color-muted)' }}>
                  <p style={{ margin: 0 }}>Chưa có chiến dịch tầm soát nào trong phòng khám này.</p>
                </div>
              ) : (
                <div className="campaign-table-wrap">
                  <table className="campaign-table">
                    <thead>
                      <tr>
                        <th>Tên chiến dịch</th>
                        <th>Địa điểm</th>
                        <th>Chỉ tiêu</th>
                        <th>Thời gian</th>
                        <th>Trạng thái</th>
                        <th style={{ textAlign: 'right' }}>Thao tác</th>
                      </tr>
                    </thead>
                    <tbody>
                      {campaigns.map((camp) => (
                        <tr key={camp.id}>
                          <td><strong>{camp.name}</strong></td>
                          <td>{camp.location}</td>
                          <td>{camp.targetPatientCount} người</td>
                          <td style={{ fontSize: '0.83rem', color: 'var(--color-muted)' }}>
                            {new Date(camp.startDate).toLocaleDateString('vi-VN')} –{' '}
                            {new Date(camp.endDate).toLocaleDateString('vi-VN')}
                          </td>
                          <td>
                            <span className={`aura-badge ${campaignStatusTone(camp.status)}`}>
                              {camp.status}
                            </span>
                          </td>
                          <td>
                            <div className="campaign-row-actions">
                              <button
                                type="button"
                                className="btn-action"
                                onClick={() => handleViewSummary(camp.id)}
                              >
                                Thống kê
                              </button>
                              {camp.status !== 'CLOSED' && (
                                <button
                                  type="button"
                                  className="btn-action"
                                  onClick={() => setLinkingCampaignId(camp.id)}
                                >
                                  Gắn Batch
                                </button>
                              )}
                              <button
                                type="button"
                                className="btn-action"
                                onClick={() => handleExportCsv(camp.id)}
                              >
                                Xuất CSV
                              </button>
                              {camp.status !== 'CLOSED' && (
                                <button
                                  type="button"
                                  className="btn-action btn-action-close"
                                  onClick={() => handleUpdateStatus(camp.id, 'CLOSED')}
                                >
                                  Đóng
                                </button>
                              )}
                            </div>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>
          </>
        )}

        {/* Modal Xem Thống Kê */}
        {selectedSummary && (
          <div className="modal-backdrop">
            <div className="modal-content" style={{ width: 'min(580px, 100%)' }}>
              <div className="modal-header">
                <h3>Tiến Độ &amp; Kết Quả Tầm Soát: {selectedSummary.campaignName}</h3>
                <button type="button" onClick={() => setSelectedSummary(null)} aria-label="Đóng">✕</button>
              </div>

              <div style={{ marginBottom: 16 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.85rem', marginBottom: 6 }}>
                  <span>Tỷ lệ hoàn thành phân tích:</span>
                  <strong>
                    {selectedSummary.completionRatePercent}% ({selectedSummary.completedImages}/{selectedSummary.totalImages} ảnh)
                  </strong>
                </div>
                <div style={{ height: 10, background: 'var(--color-border)', borderRadius: 999, overflow: 'hidden' }}>
                  <div
                    style={{
                      width: `${Math.min(selectedSummary.completionRatePercent, 100)}%`,
                      height: '100%',
                      background: 'var(--color-primary)',
                    }}
                  />
                </div>
              </div>

              <div className="summary-kpi-grid">
                <div className="summary-tile">
                  <span>Tổng số Batch đã nạp</span>
                  <strong>{selectedSummary.totalBatches}</strong>
                </div>
                <div className="summary-tile">
                  <span>Số bệnh nhân thực tế</span>
                  <strong>{selectedSummary.uniquePatients} / {selectedSummary.targetPatientCount}</strong>
                </div>
                <div className="summary-tile summary-tile-ok">
                  <span>Ca bình thường (LOW)</span>
                  <strong>{selectedSummary.normalCases}</strong>
                </div>
                <div className="summary-tile summary-tile-warn">
                  <span>Nghi ngờ tổn thương</span>
                  <strong>{selectedSummary.suspectedCases} ({selectedSummary.highRiskCases} ca nặng)</strong>
                </div>
              </div>

              <div className="modal-actions">
                <button
                  type="button"
                  className="aura-btn aura-btn-primary"
                  onClick={() => handleExportCsv(selectedSummary.campaignId)}
                >
                  Tải Báo Cáo CSV
                </button>
                <button
                  type="button"
                  className="aura-btn aura-btn-secondary"
                  onClick={() => setSelectedSummary(null)}
                >
                  Đóng
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Modal Gắn Batch */}
        {linkingCampaignId && (
          <div className="modal-backdrop">
            <form className="modal-content" onSubmit={handleLinkBatch}>
              <div className="modal-header">
                <h3>Gắn Batch Ảnh Vào Chiến Dịch</h3>
                <button type="button" onClick={() => setLinkingCampaignId(null)} aria-label="Đóng">✕</button>
              </div>
              <p style={{ fontSize: '0.86rem', color: 'var(--color-muted)', marginBottom: 14 }}>
                Nhập mã Batch ID đã tiếp nhận thành công để liên kết vào đợt tầm soát này:
              </p>
              <div className="form-group">
                <label htmlFor="batch-id-input">Mã Batch (UUID) *</label>
                <input
                  id="batch-id-input"
                  type="text"
                  placeholder="Ví dụ: b1111111-0000-0000-0000-000000000001"
                  value={linkBatchId}
                  onChange={(e) => setLinkBatchId(e.target.value)}
                  required
                />
              </div>
              <div className="modal-actions">
                <button
                  type="button"
                  className="aura-btn aura-btn-secondary"
                  onClick={() => setLinkingCampaignId(null)}
                  disabled={linking}
                >
                  Hủy
                </button>
                <button type="submit" className="aura-btn aura-btn-primary" disabled={linking}>
                  {linking ? 'Đang gắn...' : 'Xác nhận Gắn Batch'}
                </button>
              </div>
            </form>
          </div>
        )}

        {/* Modal Tạo Chiến Dịch */}
        {showCreateModal && (
          <div className="modal-backdrop">
            <form className="modal-content" onSubmit={handleCreateCampaign}>
              <div className="modal-header">
                <h3>Khởi Tạo Chiến Dịch Tầm Soát Mới</h3>
                <button type="button" onClick={() => setShowCreateModal(false)} aria-label="Đóng">✕</button>
              </div>
              <div className="form-group">
                <label htmlFor="camp-name">Tên đợt tầm soát *</label>
                <input
                  id="camp-name"
                  type="text"
                  placeholder="Ví dụ: Khám mắt học đường THPT Nguyễn Huệ"
                  value={newName}
                  onChange={(e) => setNewName(e.target.value)}
                  required
                />
              </div>
              <div className="form-group">
                <label htmlFor="camp-location">Địa điểm tổ chức *</label>
                <input
                  id="camp-location"
                  type="text"
                  placeholder="Ví dụ: Hội trường B - Quận 5, TP.HCM"
                  value={newLocation}
                  onChange={(e) => setNewLocation(e.target.value)}
                  required
                />
              </div>
              <div className="form-group-row">
                <div className="form-group">
                  <label htmlFor="camp-start">Ngày bắt đầu *</label>
                  <input
                    id="camp-start"
                    type="date"
                    value={newStartDate}
                    onChange={(e) => setNewStartDate(e.target.value)}
                    required
                  />
                </div>
                <div className="form-group">
                  <label htmlFor="camp-end">Ngày kết thúc *</label>
                  <input
                    id="camp-end"
                    type="date"
                    value={newEndDate}
                    onChange={(e) => setNewEndDate(e.target.value)}
                    required
                  />
                </div>
              </div>
              <div className="form-group">
                <label htmlFor="camp-target">Chỉ tiêu số người khám dự kiến</label>
                <input
                  id="camp-target"
                  type="number"
                  min="0"
                  value={newTarget}
                  onChange={(e) => setNewTarget(Number(e.target.value))}
                />
              </div>
              <div className="form-group">
                <label htmlFor="camp-desc">Mô tả thêm</label>
                <textarea
                  id="camp-desc"
                  rows={2}
                  placeholder="Thông tin đối tượng khám hoặc ghi chú chuẩn bị..."
                  value={newDesc}
                  onChange={(e) => setNewDesc(e.target.value)}
                />
              </div>
              <div className="modal-actions">
                <button
                  type="button"
                  className="aura-btn aura-btn-secondary"
                  onClick={() => setShowCreateModal(false)}
                  disabled={submitting}
                >
                  Hủy
                </button>
                <button type="submit" className="aura-btn aura-btn-primary" disabled={submitting}>
                  {submitting ? 'Đang tạo...' : 'Tạo Mới'}
                </button>
              </div>
            </form>
          </div>
        )}
      </div>
    </WorkspaceShell>
  )
}

export default function CampaignManagementPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <CampaignManagementContent
      key={`${state.context.accountId}:${state.context.firebaseUid}:${state.context.profileVersion}`}
      context={state.context}
    />
  )
}
