import SimulatedConclusionPanel from '../../components/SimulatedConclusionPanel'
import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { useBackendSession } from '../../auth/backendSession'
import BackendSessionNotice from '../../auth/BackendSessionNotice'
import type { BackendContext } from '../../api/backendContext'
import { AnalysisResultError, getProtectedContent } from '../../api/analysisResult'
import { getUploadClinics, type UploadClinic } from '../../api/clinicUpload'
import { getFirebaseAuth } from '../../firebase/config'
import {
  DoctorApiError,
  doctorErrorMessage,
  getDoctorAnalysis,
  getDoctorFileAccess,
  getDoctorWorklist,
  isGuid,
  submitDoctorFeedback,
  submitDoctorReview,
  type CadV2Support,
  type DoctorAnalysis,
  type FeedbackType,
  type ReviewRequest,
  type RiskLevel,
} from '../../api/doctorReview'
import InteractiveImageViewer, { layerLabels, type LayerKind } from './InteractiveImageViewer'
import DoctorReviewForm from './DoctorReviewForm'
import AppModal from '../../components/common/AppModal'
import DoctorFeedbackForm from './DoctorFeedbackForm'
import WorkspaceShell from '../../components/layout/WorkspaceShell'
import AuraIcon from '../../components/common/AuraIcons'
import ClinicalDecisionSupportCard, { SavedDoctorConclusion } from '../../components/ClinicalDecisionSupportCard'
import styles from './doctor.module.css'

type Images = {
  original: string | null
  layers: Partial<Record<LayerKind, string>>
  loading: boolean
  error: string
}
const emptyImages: Images = { original: null, layers: {}, loading: false, error: '' }
const riskLabels: Record<RiskLevel, string> = { LOW: 'Thấp', MODERATE: 'Trung bình', HIGH: 'Cao' }
const reviewLabels: Record<string, string> = {
  PENDING: 'Chờ đánh giá',
  IN_REVIEW: 'Đang đánh giá',
  REVIEWED: 'Đã đánh giá',
  CORRECTION_REQUIRED: 'Cần điều chỉnh',
  NOT_REQUIRED: 'Không yêu cầu',
}

function imageExpiryDelay(expiry: number): number {
  return Math.max(0, Math.min(expiry - Date.now(), 2_147_000_000))
}

function riskBadgeClass(risk: RiskLevel | null | undefined): string {
  if (risk === 'HIGH') return 'aura-badge aura-badge-danger'
  if (risk === 'MODERATE') return 'aura-badge aura-badge-warning'
  if (risk === 'LOW') return 'aura-badge aura-badge-success'
  return 'aura-badge aura-badge-neutral'
}

function ClinicWorkspace({ context }: { context: BackendContext }) {
  const [searchParams] = useSearchParams()
  const initialClinic = searchParams.get('clinicContextId') ?? ''
  const [authorizedClinics, setAuthorizedClinics] = useState<readonly UploadClinic[]>([])
  const [clinicInput, setClinicInput] = useState(isGuid(initialClinic) ? initialClinic : '')
  const [clinicId, setClinicId] = useState('')
  const [worklist, setWorklist] = useState<DoctorAnalysis[]>([])
  const [loaded, setLoaded] = useState(false)
  const [nextCursor, setNextCursor] = useState<string | null>(null)
  const seenCursors = useRef(new Set<string>())
  const [idFilter, setIdFilter] = useState('')
  const [patientName, setPatientName] = useState('')
  const appliedPatientName = useRef('')
  const [listLoading, setListLoading] = useState(false)
  const [listError, setListError] = useState('')
  const [dateFilter, setDateFilter] = useState('')
  const [riskFilter, setRiskFilter] = useState('ALL')
  const [statusFilter, setStatusFilter] = useState('ALL')
  const [cadPreview, setCadPreview] = useState<{ analysisId: string; resultVersion?: number; support: CadV2Support | null } | null>(null)
  const [detail, setDetail] = useState<DoctorAnalysis | null>(null)
  const [detailLoading, setDetailLoading] = useState(false)
  const [detailError, setDetailError] = useState('')
  const [saveError, setSaveError] = useState('')
  const [images, setImages] = useState<Images>(emptyImages)
  const [conflictOpen, setConflictOpen] = useState<'review' | 'feedback' | null>(null)
  const [stale, setStale] = useState(false)
  const listAbort = useRef<AbortController | null>(null)
  const detailAbort = useRef<AbortController | null>(null)
  const imageAbort = useRef<AbortController | null>(null)
  const discoveryAbort = useRef<AbortController | null>(null)
  const userInteracted = useRef(false)
  const imageTimer = useRef<ReturnType<typeof setTimeout> | null>(null)
  const imageUrls = useRef<string[]>([])
  const selection = useRef(0)
  const refreshDetailButton = useRef<HTMLButtonElement>(null)
  const focusDetailHeading = useCallback((heading: HTMLHeadingElement | null) => {
    heading?.focus()
  }, [])

  useEffect(
    () => () => {
      discoveryAbort.current?.abort()
      listAbort.current?.abort()
      detailAbort.current?.abort()
      imageAbort.current?.abort()
      if (imageTimer.current) clearTimeout(imageTimer.current)
      imageUrls.current.forEach((url) => URL.revokeObjectURL(url))
      selection.current += 1
    },
    [],
  )

  const clearImages = useCallback(() => {
    imageAbort.current?.abort()
    if (imageTimer.current) clearTimeout(imageTimer.current)
    imageUrls.current.forEach((url) => URL.revokeObjectURL(url))
    imageUrls.current = []
    setImages(emptyImages)
  }, [])

  function accessDenied(error: unknown): boolean {
    return (
      (error instanceof DoctorApiError || error instanceof AnalysisResultError) &&
      [401, 403, 404].includes(error.status)
    )
  }

  function clearDeniedAccess(error: unknown) {
    selection.current += 1
    listAbort.current?.abort()
    detailAbort.current?.abort()
    clearImages()
    setDetail(null)
    setWorklist([])
    setNextCursor(null)
    setLoaded(false)
    setStale(false)
    setConflictOpen(null)
    setDetailLoading(false)
    setListLoading(false)
    setDetailError(doctorErrorMessage(error))
    setSaveError('')
  }

  const loadWorklistForClinic = useCallback(
    async (targetClinic: string, search = '') => {
      const selectedClinic = targetClinic.trim()
      if (!isGuid(selectedClinic)) {
        setListError('Nhập clinicContextId (UUID) hợp lệ của cơ sở được phân quyền.')
        return
      }
      listAbort.current?.abort()
      detailAbort.current?.abort()
      selection.current += 1
      clearImages()
      setDetail(null)
      setStale(false)
      setConflictOpen(null)
      setDetailLoading(false)
      setDetailError('')
      setSaveError('')
      setLoaded(false)
      setListLoading(true)
      setListError('')
      setWorklist([])
      setNextCursor(null)
      seenCursors.current.clear()
      const controller = new AbortController()
      listAbort.current = controller
      appliedPatientName.current = search.trim()
      setPatientName(search.trim())
      try {
        const list = await getDoctorWorklist(context, selectedClinic, controller.signal, undefined, search.trim())
        if (controller.signal.aborted) return
        setClinicId(selectedClinic)
        setWorklist(list.items)
        setNextCursor(list.nextCursor)
        setLoaded(true)
      } catch (error) {
        if (!controller.signal.aborted) setListError(doctorErrorMessage(error))
      } finally {
        if (!controller.signal.aborted) setListLoading(false)
      }
    },
    [context, clearImages],
  )

  // Auto-discover authorized doctor clinics when running with a live Firebase session.
  useEffect(() => {
    const user = getFirebaseAuth()?.currentUser
    if (!user || user.uid !== context.firebaseUid) return
    const controller = new AbortController()
    discoveryAbort.current = controller
    void getUploadClinics(context, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return
        const doctorClinics = items.filter((item) => item.role === 'DOCTOR' || item.role === 'CLINIC_ADMIN')
        setAuthorizedClinics(doctorClinics)
        if (userInteracted.current) return
        const target =
          (isGuid(initialClinic) && doctorClinics.some((c) => c.clinicId === initialClinic)
            ? initialClinic
            : doctorClinics[0]?.clinicId) ?? ''
        if (target && !userInteracted.current) {
          setClinicInput(target)
          void loadWorklistForClinic(target)
        }
      })
      .catch(() => {
        // Fallback silently to manual clinicContextId input if clinic discovery is unavailable.
      })
    return () => controller.abort()
  }, [context, initialClinic, loadWorklistForClinic])

  async function loadWorklist() {
    userInteracted.current = true
    await loadWorklistForClinic(clinicInput, patientName)
  }

  async function loadMore(all = false) {
    if (!nextCursor || listLoading || listAbort.current?.signal.aborted) return
    const controller = listAbort.current!
    setListLoading(true); setListError('')
    let cursor: string | null = nextCursor
    try {
      do {
        if (seenCursors.current.has(cursor)) throw new DoctorApiError(0, 'ERR_INVALID_RESPONSE')
        const page = await getDoctorWorklist(context, clinicId, controller.signal, cursor, appliedPatientName.current)
        if (controller.signal.aborted) return
        if (page.nextCursor && (page.nextCursor === cursor || seenCursors.current.has(page.nextCursor))) throw new DoctorApiError(0, 'ERR_INVALID_RESPONSE')
        seenCursors.current.add(cursor)
        setWorklist(previous => Array.from(new Map([...previous, ...page.items].map(item => [item.analysisId.toLowerCase(), item])).values()))
        setNextCursor(page.nextCursor)
        cursor = page.nextCursor
      } while (all && cursor)
    } catch (error) {
      if (!controller.signal.aborted) {
        if (accessDenied(error)) clearDeniedAccess(error)
        else setListError(doctorErrorMessage(error))
      }
    } finally {
      if (!controller.signal.aborted) setListLoading(false)
    }
  }

  async function loadImages(analysis: DoctorAnalysis) {
    clearImages()
    const controller = new AbortController()
    imageAbort.current = controller
    setImages({ ...emptyImages, loading: true })
    const kinds = (Object.keys(layerLabels) as LayerKind[]).filter(
      (kind) =>
        kind !== 'heatmap' ||
        ['IMAGENET_CENTER_CROP_224', 'FUNDUS_FOV_PAD_384_V1'].includes(
          analysis.result?.research?.dr.gradcam_geometry ?? '',
        ),
    )
    const imageContext = { ...context, clinicContextId: clinicId }
    async function download(fileId: string) {
      const access = await getDoctorFileAccess(context, clinicId, analysis.analysisId, fileId, controller.signal)
      const blob = await getProtectedContent(access.url, imageContext, controller.signal)
      if (!['image/png', 'image/jpeg'].includes(blob.type.split(';')[0])) {
        throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
      }
      controller.signal.throwIfAborted()
      const bitmap = await createImageBitmap(blob).catch(() => {
        throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
      })
      bitmap.close()
      controller.signal.throwIfAborted()
      return { blob, expiry: Date.parse(access.expiresAt) }
    }
    try {
      const [original, ...layers] = await Promise.all([
        download(analysis.image.fileId),
        ...kinds.map(async (kind) => {
          const candidates = analysis.result?.annotations.filter((file) => file.kind === kind)
          if (candidates?.length !== 1) return null
          try {
            return { image: await download(candidates[0].fileId), kind }
          } catch (error) {
            if (accessDenied(error)) throw error
            return { image: null, kind }
          }
        }),
      ])
      if (controller.signal.aborted) return
      const expiry = Math.min(original.expiry, ...layers.flatMap((layer) => (layer?.image ? [layer.image.expiry] : [])))
      if (!Number.isFinite(expiry) || imageExpiryDelay(expiry) === 0) {
        throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
      }
      function imageUrl(blob: Blob) {
        const url = URL.createObjectURL(blob)
        imageUrls.current.push(url)
        return url
      }
      const originalUrl = imageUrl(original.blob)
      const layerUrls: Images['layers'] = {}
      for (const layer of layers) {
        if (layer?.image) layerUrls[layer.kind] = imageUrl(layer.image.blob)
      }
      const unavailable = layers.flatMap((layer) => (layer && !layer.image ? [layerLabels[layer.kind]] : []))
      setImages({
        original: originalUrl,
        layers: layerUrls,
        loading: false,
        error: unavailable.length ? `Chưa tải được lớp ảnh: ${unavailable.join(', ')}.` : '',
      })
      imageTimer.current = setTimeout(() => {
        if (!controller.signal.aborted) {
          clearImages()
          setImages({ ...emptyImages, error: 'URL ảnh đã hết hạn. Hãy xin lại quyền xem ảnh.' })
        }
      }, imageExpiryDelay(expiry))
    } catch (error) {
      if (controller.signal.aborted) return
      if (accessDenied(error)) clearDeniedAccess(error)
      else {
        clearImages()
        setImages({ ...emptyImages, error: doctorErrorMessage(error) })
      }
    }
  }

  async function loadDetail(analysisId: string) {
    selection.current += 1
    detailAbort.current?.abort()
    clearImages()
    setDetail(null)
    setDetailError('')
    setSaveError('')
    setDetailLoading(true)
    const controller = new AbortController()
    detailAbort.current = controller
    try {
      const fresh = await getDoctorAnalysis(context, clinicId, analysisId, controller.signal)
      if (controller.signal.aborted) return
      setDetail(fresh)
      setStale(false)
      setConflictOpen(null)
      void loadImages(fresh)
    } catch (error) {
      if (!controller.signal.aborted) {
        if (accessDenied(error)) clearDeniedAccess(error)
        else setDetailError(doctorErrorMessage(error))
      }
    } finally {
      if (!controller.signal.aborted) setDetailLoading(false)
    }
  }

  async function saveReview(review: ReviewRequest) {
    if (!detail || stale || detail.reviewStatus === 'REVIEWED') return
    const requestSelection = selection.current
    setSaveError('')
    try {
      const saved = await submitDoctorReview(context, clinicId, detail.analysisId, review)
      if (requestSelection !== selection.current) return
      setDetail((old) =>
        old?.analysisId === saved.analysisId
          ? { ...old, reviewStatus: 'REVIEWED', reviewVersion: saved.version, latestReview: saved }
          : old,
      )
      setWorklist((old) =>
        old.map((item) =>
          item.analysisId === saved.analysisId
            ? { ...item, reviewStatus: 'REVIEWED', reviewVersion: saved.version }
            : item,
        ),
      )
    } catch (error) {
      if (requestSelection !== selection.current) return
      if (accessDenied(error)) {
        clearDeniedAccess(error)
        return
      }
      if (error instanceof DoctorApiError && error.status === 409) {
        setStale(true)
        setConflictOpen('review')
      } else {
        setSaveError(doctorErrorMessage(error))
      }
    }
  }

  async function saveFeedback(type: FeedbackType, comment: string, signal: AbortSignal) {
    if (!detail || stale) return false
    const requestSelection = selection.current
    try {
      await submitDoctorFeedback(context, clinicId, detail, type, comment, signal)
      return requestSelection === selection.current && !signal.aborted
    } catch (error) {
      if (requestSelection !== selection.current || signal.aborted) return false
      if (error instanceof DoctorApiError && error.status === 404 && error.code === 'ERR_REQUEST_FAILED') {
        try {
          await getDoctorAnalysis(context, clinicId, detail.analysisId, signal)
        } catch (cause) {
          if (requestSelection !== selection.current || signal.aborted) return false
          if (accessDenied(cause)) {
            clearDeniedAccess(cause)
            return false
          }
          throw cause
        }
        throw new DoctorApiError(404, 'ERR_FEEDBACK_UNAVAILABLE')
      }
      if (accessDenied(error)) {
        clearDeniedAccess(error)
        return false
      }
      if (error instanceof DoctorApiError && error.status === 409) {
        setStale(true)
        setConflictOpen('feedback')
        return false
      }
      throw error
    }
  }

  const filtered = worklist.filter((item) => {
    const risk = item.result?.riskAvailable ? item.result.riskLevel : null
    return (
      (!dateFilter || item.createdAt?.slice(0, 10) === dateFilter) &&
      (!idFilter.trim() || [item.patientId, item.analysisId].some(id => id.toLowerCase().includes(idFilter.trim().toLowerCase()))) &&
      (riskFilter === 'ALL' || risk === riskFilter || (riskFilter === 'UNKNOWN' && !risk)) &&
      (statusFilter === 'ALL' || item.processingStatus === statusFilter)
    )
  })
  const statuses = Array.from(new Set(worklist.map((item) => item.processingStatus)))
  const pendingCount = worklist.filter((item) => item.reviewStatus !== 'REVIEWED').length
  const reviewedCount = worklist.filter((item) => item.reviewStatus === 'REVIEWED').length
  const highRiskCount = worklist.filter(
    (item) => item.result?.riskAvailable && item.result.riskLevel === 'HIGH',
  ).length

  return (
    <WorkspaceShell
      context={context}
      tone="doctor"
      wide
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Không gian bác sĩ' }]}
      title="Không gian làm việc Bác sĩ"
      subtitle="Danh sách ca chụp được phân công · Xem ảnh võng mạc đa lớp · Thẩm định chuyên môn có kiểm soát phiên bản"
      actions={
        <div className={styles.headActions}>
          <Link to="/doctor/activity" className="aura-btn aura-btn-secondary">
            <AuraIcon name="activity" size={16} /> Hoạt động bác sĩ
          </Link>
          <Link to="/clinic-upload" className="aura-btn aura-btn-secondary">
            <AuraIcon name="upload" size={16} /> Tải ảnh phòng khám
          </Link>
        </div>
      }
    >
      <div className={styles.workspace}>
        <Link to="/clinics/patients">Tìm bệnh nhân được phân công theo tên</Link>
        {/* Clinic Scope Selector */}
        <section className={styles.panel} aria-label="Chọn cơ sở y tế">
          {authorizedClinics.length > 0 && (
            <div className={styles.clinicChips}>
              <span className={styles.clinicChipsLabel}>Phòng khám được cấp quyền:</span>
              {authorizedClinics.map((clinic) => (
                <button
                  key={clinic.clinicId}
                  type="button"
                  className={clinicId === clinic.clinicId ? styles.clinicChipActive : styles.clinicChip}
                  onClick={() => {
                    userInteracted.current = true
                    setClinicInput(clinic.clinicId)
                    void loadWorklistForClinic(clinic.clinicId)
                  }}
                >
                  <AuraIcon name="building" size={14} />
                  <span>{clinic.clinicName}</span>
                </button>
              ))}
            </div>
          )}

          <div className={styles.clinicRow}>
            <label>
              Clinic Context ID (UUID)
              <input
                value={clinicInput}
                onChange={(event) => {
                  userInteracted.current = true
                  listAbort.current?.abort(); detailAbort.current?.abort(); selection.current += 1
                  clearImages(); setClinicId(''); setWorklist([]); setNextCursor(null)
                  setLoaded(false); setListLoading(false); setDetail(null); setDetailLoading(false)
                  setDetailError(''); setSaveError(''); setListError(''); setStale(false); setConflictOpen(null)
                  setClinicInput(event.target.value)
                }}
                placeholder="UUID cơ sở y tế được phân quyền"
                aria-label="Clinic Context ID"
              />
            </label>
            <button
              type="button"
              className={styles.primary}
              disabled={listLoading}
              onClick={() => void loadWorklist()}
            >
              {listLoading ? 'Đang tải...' : 'Tải worklist'}
            </button>
          </div>
          <p className={styles.hint}>
            Chọn phòng khám được phân quyền hoặc nhập UUID cơ sở y tế. Máy chủ luôn xác thực vai trò bác sĩ và phạm vi quyền trên từng ca.
          </p>
          {listError && (
            <p className={styles.error} role="alert">
              {listError}
            </p>
          )}
        </section>

        {/* Real Worklist KPI Summary */}
        {loaded && (
          <section className={styles.kpiStrip} aria-label="Tổng quan worklist hiện tại">
            <div className={styles.kpiCard}>
              <span>Tổng ca phân công</span>
              <strong>{worklist.length}</strong>
            </div>
            <div className={styles.kpiCard}>
              <span>Chờ thẩm định</span>
              <strong className={styles.kpiPending}>{pendingCount}</strong>
            </div>
            <div className={styles.kpiCard}>
              <span>Đã thẩm định</span>
              <strong className={styles.kpiDone}>{reviewedCount}</strong>
            </div>
            <div className={styles.kpiCard}>
              <span>Nghi ngờ mức cao (AI)</span>
              <strong className={styles.kpiHigh}>{highRiskCount}</strong>
            </div>
          </section>
        )}

        {/* Worklist Table */}
        <section className={styles.panel} aria-label="Danh sách ca chụp">
          <div className={styles.sectionTitle}>
            <h2>Danh sách cần xem xét</h2>
            <span>
              {filtered.length} / {worklist.length} ca
            </span>
          </div>
          <div className={styles.filters}>
            <form onSubmit={event => { event.preventDefault(); void loadWorklist() }}>
              <label>Tên bệnh nhân<input aria-label="Tìm tên bệnh nhân" value={patientName} maxLength={200}
                onChange={event => setPatientName(event.target.value)} /></label>
              <button type="submit" className={styles.secondary} disabled={listLoading || !isGuid(clinicInput)}>
                Tìm theo tên
              </button>
              <p className={styles.hint}>Lọc trên máy chủ trong các ca được phân công. Để trống tên và tìm lại để xem tất cả.</p>
            </form>
            <label>Mã bệnh nhân hoặc ca<input aria-label="Tìm mã bệnh nhân hoặc ca" value={idFilter} onChange={event => setIdFilter(event.target.value)} /></label>
            <label>
              Ngày tạo ca
              <input
                aria-label="Lọc ngày"
                type="date"
                value={dateFilter}
                onChange={(event) => setDateFilter(event.target.value)}
              />
            </label>
            <label>
              Mức độ nghi ngờ
              <select
                aria-label="Lọc mức nguy cơ"
                value={riskFilter}
                onChange={(event) => setRiskFilter(event.target.value)}
              >
                <option value="ALL">Tất cả</option>
                <option value="LOW">Thấp</option>
                <option value="MODERATE">Trung bình</option>
                <option value="HIGH">Cao</option>
                <option value="UNKNOWN">Chưa có đánh giá nguy cơ</option>
              </select>
            </label>
            <label>
              Trạng thái phân tích
              <select
                aria-label="Lọc trạng thái"
                value={statusFilter}
                onChange={(event) => setStatusFilter(event.target.value)}
              >
                <option value="ALL">Tất cả</option>
                {statuses.map((status) => (
                  <option key={status} value={status}>
                    {status}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <p className={styles.hint}>
            API hiện cung cấp createdAt (ngày tạo ca), chưa có trường ngày chụp; bộ lọc dùng ngày tạo ca và không giả định đó là ngày chụp.
          </p>

      {nextCursor && <p role="status">Bộ lọc áp dụng trên các ca đã tải. Còn ca ở trang sau.{' '}
        <button type="button" disabled={listLoading} onClick={() => void loadMore()}>Tải thêm ca</button>{' '}
        <button type="button" disabled={listLoading} onClick={() => void loadMore(true)}>Tải tất cả để lọc</button></p>}

          {loaded ? (
            <div className={styles.tableWrap}>
              <table className={styles.table}>
                <thead>
                  <tr>
                    <th>Bệnh nhân (ID)</th>
                    <th>Mã ca chụp</th>
                    <th>Ngày tạo</th>
                    <th>Nghi ngờ</th>
                    <th>Phân tích</th>
                    <th>Review</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {filtered.map((item) => {
                    const risk = item.result?.riskAvailable ? item.result.riskLevel : null
                    const isSelected = detail?.analysisId === item.analysisId
                    return (
                      <tr key={item.analysisId} className={isSelected ? styles.activeRow : undefined}>
                        <td>
                          <code>{item.patientId.slice(0, 8)}…</code>
                        </td>
                        <td>
                          <code title={item.analysisId}>{item.analysisId.slice(0, 8)}…</code>
                        </td>
                        <td>{item.createdAt ? new Date(item.createdAt).toLocaleDateString('vi-VN') : 'Chưa có'}</td>
                        <td>
                          <span className={riskBadgeClass(risk)}>
                            {risk ? riskLabels[risk] : 'Chưa có'}
                          </span>
                        </td>
                        <td>{item.processingStatus}</td>
                        <td>
                          <span className={item.reviewStatus === 'REVIEWED' ? styles.done : styles.pending}>
                            {reviewLabels[item.reviewStatus] ?? item.reviewStatus}
                          </span>
                        </td>
                        <td>
                          <button
                            type="button"
                            className={styles.textButton}
                            onClick={() => void loadDetail(item.analysisId)}
                          >
                            Mở chi tiết
                          </button>
                        </td>
                      </tr>
                    )
                  })}
                  {filtered.length === 0 && (
                    <tr>
                      <td colSpan={7}>Chưa có ca phù hợp với bộ lọc.</td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          ) : (
            <p role="status" className={styles.emptyNotice}>
              {listLoading ? 'Đang tải worklist từ API...' : 'Chọn cơ sở y tế để tải ca chụp được phân công.'}
            </p>
          )}
        </section>

        {(detailLoading || detailError) && (
          <section className={styles.panel}>
            {detailLoading && <p role="status">Đang tải chi tiết ca...</p>}
            {detailError && (
              <p role="alert" className={styles.error}>
                {detailError}
              </p>
            )}
          </section>
        )}

        {/* Case Review Workspace */}
        {detail && (
          <section className={styles.detail} aria-label="Chi tiết ca chụp">
            {detail.processingStatus === 'COMPLETED' && detail.result?.version && !detail.result.isMock &&
              <SimulatedConclusionPanel analysisId={detail.analysisId} resultVersion={detail.result.version} context={context} clinicId={clinicId} />}
            <div className={styles.detailHeading}>
              <div>
                <h2 tabIndex={-1} ref={focusDetailHeading}>
                  Chi tiết ca chụp
                </h2>
                <div className={styles.detailMetaRow}>
                  <span>Mã ca · <code>{detail.analysisId}</code></span>
                  <span>Mã người bệnh · <code>{detail.patientId}</code></span>
                  <span>
                    Trạng thái: <strong>{reviewLabels[detail.reviewStatus]}</strong>
                  </span>
                </div>
                <div className={styles.detailLinks}>
                  <Link
                    className={styles.back}
                    to={`/clinics/patients/${detail.patientId}/history?clinicContextId=${clinicId}`}
                  >
                    Lịch sử và xu hướng của bệnh nhân →
                  </Link>
                  <Link
                    className={styles.back}
                    to={`/consultations?analysisId=${detail.analysisId}&clinicContextId=${clinicId}`}
                  >
                    Tư vấn về ca này →
                  </Link>
                </div>
                {detail.result?.isMock && (
                  <p className={styles.error}>Kết quả AI được backend đánh dấu là mô phỏng.</p>
                )}
                {detail.result?.disclaimer && <p className={styles.hint}>{detail.result.disclaimer}</p>}
              </div>
              <button
                type="button"
                ref={refreshDetailButton}
                onClick={() => void loadDetail(detail.analysisId)}
              >
                <AuraIcon name="refresh" size={15} /> Làm mới chi tiết
              </button>
            </div>

            <div className={styles.caseOverview}>
              <div>{detail.result?.decisionSupport && <ClinicalDecisionSupportCard support={detail.result.decisionSupport}
                resultVersion={detail.result.version} research={detail.result.research} metrics={detail.result.metrics}
                cadSupport={cadPreview?.analysisId === detail.analysisId && cadPreview.resultVersion === detail.result.version
                  ? cadPreview.support : detail.latestReview?.clinicalReview?.cadV2Review?.source} />}</div>
              <div className={styles.evidenceColumn}>
            <InteractiveImageViewer
              key={detail.analysisId}
              originalUrl={images.original}
              layers={images.layers}
              gradcamGeometry={detail.result?.research?.dr.gradcam_geometry}
            />
            {images.loading && <p role="status">Đang xin URL ảnh riêng tư...</p>}
            {images.error && (
              <p role="alert" className={styles.error}>
                {images.error}
              </p>
            )}
            {!images.loading && (images.error || !images.original) && (
              <button type="button" onClick={() => void loadImages(detail)}>
                Xin lại quyền xem ảnh
              </button>
            )}

              </div>
            </div>
            <SavedDoctorConclusion review={detail.latestReview} />
            {detail.result && (
              <details className={styles.formPanel}>
                <summary>Nguồn kết quả AI và phiên bản</summary>
                <dl className={styles.provenance}>
                  <div>
                    <dt>Phiên bản kết quả</dt>
                    <dd>{detail.result.version ?? 'Chưa có'}</dd>
                  </div>
                  <div>
                    <dt>Mô hình</dt>
                    <dd>{detail.result.modelVersion ?? 'Chưa có'}</dd>
                  </div>
                  <div>
                    <dt>Cấu hình</dt>
                    <dd>{detail.result.configVersion ?? 'Chưa có'}</dd>
                  </div>
                  <div>
                    <dt>Ngưỡng</dt>
                    <dd>{detail.result.thresholdVersion ?? 'Chưa có'}</dd>
                  </div>
                  <div>
                    <dt>Phiên bản đánh giá</dt>
                    <dd>{detail.reviewVersion}</dd>
                  </div>
                  {detail.result.research && (
                    <>
                      <div>
                        <dt>AVR nghiên cứu</dt>
                        <dd>
                          {detail.result.research.avr.avr?.toFixed(3) ??
                            `Không đo được (${detail.result.research.avr.unavailable_reason})`}
                        </dd>
                      </div>
                      <div>
                        <dt>Mô hình AVR</dt>
                        <dd>{detail.result.research.avr.model_version}</dd>
                      </div>
                      <div>
                        <dt>Mô hình DR nhị phân</dt>
                        <dd>{detail.result.research.dr.model_version}</dd>
                      </div>
                    </>
                  )}
                </dl>
              </details>
            )}

            {saveError && (
              <p role="alert" className={styles.error}>
                {saveError}
              </p>
            )}
            {stale && (
              <p role="alert" className={styles.error}>
                Dữ liệu cũ đã bị khóa, cần tải phiên bản mới nhất trước khi tiếp tục.
              </p>
            )}

            <div className={styles.reviewFormsGrid}>
              <DoctorReviewForm
                key={detail.analysisId + ':' + detail.reviewVersion}
                cadContext={{ context, clinicId, analysisId: detail.analysisId }}
                onCadPreview={support => setCadPreview({ analysisId: detail.analysisId, resultVersion: detail.result?.version, support })}
                baseVersion={detail.reviewVersion}
                aiRisk={detail.result?.riskAvailable ? detail.result.riskLevel : null}
                aiResultVersion={detail.result?.version}
                decisionSupport={detail.result?.decisionSupport}
                reviewed={detail.reviewStatus === 'REVIEWED'}
                disabled={stale || detail.processingStatus !== 'COMPLETED'}
                onSubmit={saveReview}
              />
              {detail.result && (
                <details className={styles.feedbackDetails}><summary>Gửi phản hồi để cải thiện AI</summary>
                <DoctorFeedbackForm
                  key={`${detail.analysisId}:${detail.result.resultId}:${detail.reviewVersion}`}
                  disabled={stale || !detail.result.resultId || !detail.result.modelVersion}
                  onSubmit={saveFeedback}
                /></details>
              )}
            </div>
          </section>
        )}

        <AppModal
          isOpen={conflictOpen !== null && Boolean(detail)}
          role="alertdialog"
          title="Xung đột phiên đánh giá"
          describedBy="conflict-text"
          className={styles.modal}
          onClose={() => {
            setConflictOpen(null)
            refreshDetailButton.current?.focus()
          }}
          actions={
            detail && (
              <button
                type="button"
                className={styles.primary}
                onClick={() => void loadDetail(detail.analysisId)}
              >
                Tải phiên bản mới nhất
              </button>
            )
          }
        >
          <p id="conflict-text">
            Ca chụp đã được cập nhật bởi một phiên khác (HTTP 409).{' '}
            {conflictOpen === 'feedback'
              ? 'Phản hồi chưa được lưu. Hãy mở phiên bản hiện tại của ca trước khi gửi lại.'
              : 'Đánh giá hiện tại không được lưu để tránh ghi đè dữ liệu của bác sĩ khác.'}
          </p>
        </AppModal>
      </div>
    </WorkspaceShell>
  )
}

export default function DoctorWorkspacePage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  if (!state.context.roles.includes('DOCTOR')) {
    return (
      <WorkspaceShell context={state.context} breadcrumb={[{ label: '403' }]}>
        <section className="aura-card">
          <h1>403 - Không có quyền truy cập</h1>
          <p>Không gian bác sĩ chỉ dành cho tài khoản có vai trò DOCTOR.</p>
          <Link to="/" className="aura-btn aura-btn-primary">
            Trang chủ
          </Link>
        </section>
      </WorkspaceShell>
    )
  }
  return (
    <ClinicWorkspace
      key={`${state.context.firebaseUid}:${state.context.accountId}:${state.context.profileVersion}`}
      context={state.context}
    />
  )
}
