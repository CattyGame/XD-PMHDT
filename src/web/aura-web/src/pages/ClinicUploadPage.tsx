import { useCallback, useEffect, useRef, useState } from 'react'
import { bulkFileKey, matchPatientIdInFilename, validateBulkFiles, type InvalidBulkImage } from '../api/bulkUploadUi'
import { captureBatchPreviews } from '../api/batchLocalPreviews'
import { validBatchId } from '../api/batchProgress'
import { Link, useOutletContext } from 'react-router-dom'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import type { ClinicUploadHandoff } from '../routes/ClinicUploadNavigation'
import { AnalysisResultError, analysisErrorMessage } from '../api/analysisResult'
import { getUploadClinics, getUploadPatients, type UploadClinic, type UploadPatient } from '../api/clinicUpload'
import { getClinicPatientDetail } from '../api/clinicManagement'
import {
  createClinicItemUploadAttempt,
  sendItemUploadAttempt,
  resumeItemUpload,
  loadUploadInventory,
  type ItemTransferState,
  type UploadInventory,
} from '../api/itemUpload'
import {
  UploadRequestError,
  uploadErrorMessage,
  type UploadAttempt,
  type UploadReceipt,
  type EyeSide,
} from '../api/analysisUpload'
import ItemUploadProgress from '../components/ItemUploadProgress'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './BulkUploadPage.css'

type Selection = { file: File; patientId: string; eyeSide: EyeSide }
type LinkedPatient = { clinicId: string; patientId: string } & ({ name: string } | { error: string })

/** Giai phong URL khi anh bi xoa hoac component unmount. */
function FilePreview({ file }: { file: File }) {
  const attach = useCallback(
    (image: HTMLImageElement | null) => {
      if (!image || typeof URL.createObjectURL !== 'function') return
      const url = URL.createObjectURL(file)
      image.src = url
      return () => URL.revokeObjectURL(url)
    },
    [file],
  )

  return (
    <img
      ref={attach}
      className="bulk-image-preview"
      loading="lazy"
      alt={`Xem trước ${file.name}`}
    />
  )
}

function ClinicUploadForm({ context }: { context: BackendContext }) {
  const { draft, setDraft } = useOutletContext<ClinicUploadHandoff | null>() ?? {}
  const [clinics, setClinics] = useState<readonly UploadClinic[]>([])
  const [clinicId, setClinicId] = useState('')
  const [patients, setPatients] = useState<readonly UploadPatient[]>([])
  const [search, setSearch] = useState('')
  const [patientNames, setPatientNames] = useState<Record<string, string>>({})
  const [selections, setSelections] = useState<Selection[]>([])
  const [attempt, setAttempt] = useState<UploadAttempt>()
  const [invalidFiles, setInvalidFiles] = useState<InvalidBulkImage[]>([])
  const [inventory, setInventory] = useState<UploadInventory>()
  const [receipt, setReceipt] = useState<UploadReceipt>()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [uncertain, setUncertain] = useState(false)
  const [restoring, setRestoring] = useState(() => new URLSearchParams(window.location.search).has('uploadBatchId'))
  const [expired, setExpired] = useState(false)
  const [transfers, setTransfers] = useState<Record<string, ItemTransferState>>({})
  const [blocked, setBlocked] = useState(false)
  const [linkedPatient, setLinkedPatient] = useState<LinkedPatient>()
  const [dragging, setDragging] = useState(false)
  const active = useRef<AbortController | undefined>(undefined)
  const savedBatch = new URLSearchParams(window.location.search).get('uploadBatchId')
  const savedClinic = new URLSearchParams(window.location.search).get('clinicContextId')
  const requestedPatient = new URLSearchParams(window.location.search).get('patientId')
  const hasLinkedSelection = Boolean(clinicId && clinicId === savedClinic && requestedPatient)
  const linkedClinic = hasLinkedSelection && !savedBatch ? clinicId : ''
  const preselected =
    linkedClinic && linkedPatient?.clinicId === linkedClinic && linkedPatient.patientId === requestedPatient
      ? linkedPatient
      : undefined
  const checkingLinkedPatient = Boolean(linkedClinic && requestedPatient && !preselected)

  useEffect(() => {
    const controller = new AbortController()
    void getUploadClinics(context, controller.signal)
      .then((items) => {
        if (controller.signal.aborted) return
        setClinics(items)
        if (savedClinic && !items.some((x) => x.clinicId === savedClinic)) {
          throw new AnalysisResultError(403, 'ERR_FORBIDDEN')
        }
        setClinicId(savedClinic || items[0]?.clinicId || '')
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setDraft?.(null)
          setRestoring(false)
          setError(
            analysisErrorMessage(
              cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK'),
            ),
          )
        }
      })
    return () => controller.abort()
  }, [context, savedClinic, setDraft])

  useEffect(() => () => active.current?.abort(), [context])

  useEffect(() => {
    if (!linkedClinic || !requestedPatient) return
    const controller = new AbortController()
    const target = { clinicId: linkedClinic, patientId: requestedPatient }
    void getClinicPatientDetail(context, linkedClinic, requestedPatient, controller.signal)
      .then((patient) => {
        if (controller.signal.aborted) return
        if (patient.clinicId !== linkedClinic || patient.patientId !== requestedPatient || patient.status !== 'ACTIVE') {
          throw new AnalysisResultError(403, 'ERR_FORBIDDEN')
        }
        setLinkedPatient({ ...target, name: patient.fullName })
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setLinkedPatient({
            ...target,
            error: analysisErrorMessage(
              cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK'),
            ),
          })
        }
      })
    return () => controller.abort()
  }, [context, linkedClinic, requestedPatient])

  useEffect(() => {
    if (!clinicId) return
    const controller = new AbortController()
    const timer = setTimeout(() => {
      void getUploadPatients(context, clinicId, search, controller.signal)
        .then((items) => {
          if (!controller.signal.aborted) {
            setPatients(items)
            setPatientNames((previous) => ({
              ...previous,
              ...Object.fromEntries(items.map((x) => [x.patientId, x.fullName])),
            }))
            setSelections((previous) =>
              previous.map((x) =>
                x.patientId || hasLinkedSelection
                  ? x
                  : { ...x, patientId: matchPatientIdInFilename(x.file.name, items) },
              ),
            )
          }
        })
        .catch((cause) => {
          if (!controller.signal.aborted) {
            setPatients([])
            setPatientNames({})
            setError(
              analysisErrorMessage(
                cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK'),
              ),
            )
          }
        })
    }, 200)
    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [context, clinicId, search, hasLinkedSelection])

  useEffect(() => {
    if (attempt || receipt || blocked || !savedBatch || !clinicId || savedClinic !== clinicId) return
    const controller = new AbortController()
    void loadUploadInventory(context, savedBatch, { clinicContextId: clinicId, signal: controller.signal })
      .then((value) => {
        if (!controller.signal.aborted) {
          setInventory(value)
          setRestoring(false)
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setRestoring(false)
          if (cause instanceof UploadRequestError) {
            setExpired(cause.code === 'ERR_UPLOAD_EXPIRED')
            setError(uploadErrorMessage(cause))
          } else {
            setError(
              analysisErrorMessage(
                cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK'),
              ),
            )
          }
        }
      })
    return () => controller.abort()
  }, [context, clinicId, savedBatch, savedClinic, attempt, receipt, blocked])

  const reconciling =
    inventory?.status === 'FINALIZING' || inventory?.items.some((item) => item.uploadStatus === 'UNKNOWN')
  const locked = busy || restoring || expired || blocked || reconciling || !!attempt || !!receipt

  const choose = useCallback(
    (files: File[]) => {
      if (locked || checkingLinkedPatient) return
      if(preselected && 'name' in preselected && files.length>10){setError('Một lượt khám của bệnh nhân chỉ đối chiếu tối đa 10 ảnh. Hãy chọn 1–10 ảnh.');return}
      const result = validateBulkFiles(files)
      setInvalidFiles([...result.rejected])
      if (!result.accepted.length) {
        setError(
          files.length === 0
            ? 'Vui lòng chọn ảnh JPG/PNG.'
            : 'Không có ảnh hợp lệ để gửi. Hãy kiểm tra danh sách lỗi.',
        )
        return
      }
      setError('')
      const linkedPatientId = preselected && 'name' in preselected ? preselected.patientId : ''
      setSelections(
        result.accepted.map((file) => ({
          file,
          patientId: preselected ? linkedPatientId : matchPatientIdInFilename(file.name, patients),
          eyeSide: 'unknown',
        })),
      )
    },
    [locked, checkingLinkedPatient, patients, preselected],
  )

  useEffect(() => {
    if (!draft || !setDraft) return
    if (savedBatch || draft.clinicId !== savedClinic || draft.patientId !== requestedPatient) {
      setDraft(null)
      return
    }
    if (!preselected) return
    setDraft(null)
    if ('name' in preselected) choose(draft.files)
  }, [draft, setDraft, savedBatch, savedClinic, requestedPatient, preselected, choose])

  async function send(retryItemId?: string) {
    if (active.current || blocked || receipt || !clinicId) return
    if (!inventory && (!selections.length || selections.some((x) => !validBatchId(x.patientId)))) {
      setError('Nhập hoặc chọn mã bệnh nhân UUID hợp lệ cho từng ảnh trước khi gửi.')
      return
    }
    const controller = new AbortController()
    active.current = controller
    setBusy(true)
    setError('')
    const onInventory = (value: UploadInventory) => {
      if (controller.signal.aborted) return
      setInventory(value)
      const url = new URL(window.location.href)
      if (url.searchParams.get('uploadBatchId') !== value.batchId || url.searchParams.get('clinicContextId') !== clinicId) {
        url.searchParams.set('uploadBatchId', value.batchId)
        url.searchParams.set('clinicContextId', clinicId)
        window.history.replaceState(window.history.state, '', url)
      }
    }
    try {
      const options = {
        clinicContextId: clinicId,
        signal: controller.signal,
        onInventory,
        onItemState: (id: string, state: ItemTransferState) => {
          if (!controller.signal.aborted) setTransfers((previous) => ({ ...previous, [id]: state }))
        },
      }
      let result: UploadReceipt | undefined
      if (!attempt && inventory) {
        const files = selections.map((x) => x.file)
        result = retryItemId
          ? await resumeItemUpload(context, inventory.batchId, files, { ...options, retryItemId })
          : await resumeItemUpload(context, inventory.batchId, files, options)
      } else {
        const current = attempt ?? createClinicItemUploadAttempt(context, clinicId, selections)
        setAttempt(current)
        result = retryItemId
          ? await sendItemUploadAttempt(current, { ...options, retryItemId })
          : await sendItemUploadAttempt(current, options)
      }
      if (!controller.signal.aborted && result) {
        void captureBatchPreviews(result.batchId, context.firebaseUid, selections.map((x) => x.file))
        setReceipt(result)
        setUncertain(false)
        setSelections([])
        setAttempt(undefined)
      }
    } catch (cause) {
      if (!controller.signal.aborted) {
        const failure =
          cause instanceof UploadRequestError ? cause : new UploadRequestError(0, 'ERR_NETWORK', 'uncertain', true)
        setError(uploadErrorMessage(failure))
        setExpired(failure.code === 'ERR_UPLOAD_EXPIRED')
        if ([401, 403, 404].includes(failure.status)) {
          setBlocked(true)
          setSelections([])
          setInventory(undefined)
          setTransfers({})
          setAttempt(undefined)
          setPatients([])
          setPatientNames({})
        }
        setUncertain(failure.disposition === 'uncertain' || failure.disposition === 'conflict')
      }
    } finally {
      if (active.current === controller) active.current = undefined
      if (!controller.signal.aborted) setBusy(false)
    }
  }

  const queuedAnalysis =
    receipt?.items.length === 1 && receipt.items[0].processingStatus === 'QUEUED'
      ? receipt.items[0].analysisId
      : undefined

  return (
    <WorkspaceShell
      context={context}
      tone="clinic"
      wide
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Tải ảnh phòng khám' }]}
      title="Tải ảnh phòng khám"
      subtitle="Chọn phòng khám và gán đúng hồ sơ bệnh nhân cho từng ảnh đáy mắt. Máy chủ kiểm tra quyền khi tiếp nhận và xử lý."
      actions={
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <Link to="/clinics/patients" className="aura-btn aura-btn-secondary">
            <AuraIcon name="users" size={16} /> Danh bạ bệnh nhân
          </Link>
          <Link to="/batches" className="aura-btn aura-btn-secondary">
            <AuraIcon name="layers" size={16} /> Theo dõi batch
          </Link>
        </div>
      }
    >
      <div className="bulk-upload-stack">
        {error && (
          <p role="alert" className="aura-callout aura-callout-danger">
            <AuraIcon name="alert" size={18} />
            <span>{error}</span>
          </p>
        )}

        {invalidFiles.length > 0 && (
          <div role="alert" aria-label="Ảnh không hợp lệ" className="aura-callout aura-callout-warning">
            <AuraIcon name="alert" size={18} />
            <div>
              <strong>{invalidFiles.length} ảnh bị loại trước khi upload:</strong>
              <ul className="bulk-validation-list">
                {invalidFiles.map((item, index) => (
                  <li key={`${item.name}:${index}`}>
                    <strong>{item.name}</strong>: {item.reason}
                  </li>
                ))}
              </ul>
              {selections.length > 0 && (
                <p style={{ margin: '6px 0 0' }}>
                  Chỉ {selections.length} ảnh hợp lệ ở dưới sẽ được gửi khi bạn xác nhận.
                </p>
              )}
            </div>
          </div>
        )}

        {expired && (
          <button
            type="button"
            className="aura-btn aura-btn-primary"
            style={{ alignSelf: 'flex-start' }}
            onClick={() => {
              const url = new URL(window.location.href)
              url.searchParams.delete('uploadBatchId')
              window.history.replaceState(window.history.state, '', url)
              setAttempt(undefined)
              setInventory(undefined)
              setSelections([])
              setTransfers({})
              setReceipt(undefined)
              setError('')
              setExpired(false)
              setUncertain(false)
            }}
          >
            Tạo lượt tải mới
          </button>
        )}

        <section className="aura-card bulk-controls-card">
          <div className="bulk-controls-grid">
            <div className="bulk-field">
              <label htmlFor="upload-clinic">Phòng khám</label>
              <select
                id="upload-clinic"
                disabled={locked || !!inventory}
                value={clinicId}
                onChange={(event) => {
                  setClinicId(event.target.value)
                  setLinkedPatient(undefined)
                  setSelections([])
                  setInvalidFiles([])
                  setPatients([])
                  setPatientNames({})
                  setSearch('')
                  setError('')
                }}
              >
                <option value="">Chọn phòng khám</option>
                {clinics.map((x) => (
                  <option key={x.clinicId} value={x.clinicId}>
                    {x.clinicName}
                  </option>
                ))}
              </select>
            </div>

            {clinicId && !blocked && (
              <div className="bulk-field">
                <label htmlFor="upload-patient-search">Tìm bệnh nhân theo tên</label>
                <input
                  id="upload-patient-search"
                  value={search}
                  placeholder="Nhập tên bệnh nhân để lọc danh sách..."
                  onChange={(event) => setSearch(event.target.value)}
                  disabled={locked}
                />
              </div>
            )}
          </div>

          {clinics.length === 0 && (
            <p className="aura-callout aura-callout-info" style={{ marginTop: 12 }}>
              Chưa có phòng khám đang hoạt động được cấp quyền cho tài khoản này.
            </p>
          )}
          {checkingLinkedPatient && <p role="status">Đang xác nhận bệnh nhân đã chọn...</p>}
          {preselected && 'error' in preselected && (
            <p role="alert" className="aura-callout aura-callout-danger" style={{ marginTop: 12 }}>
              Không thể xác nhận bệnh nhân đã chọn. {preselected.error}
            </p>
          )}
          {preselected && 'name' in preselected && (
            <p className="aura-callout aura-callout-success" style={{ marginTop: 12 }}>
              <AuraIcon name="check" size={16} />
              <span>
                Bệnh nhân đã chọn: <strong>{preselected.name}</strong><br/>
                Có thể gửi 1–10 ảnh hai mắt hoặc nhiều góc chụp của cùng lượt khám. Ghi đúng mắt cho từng ảnh;
                mỗi ảnh được kiểm tra chất lượng và phân tích riêng. Bác sĩ xác nhận nhóm ảnh khi đối chiếu kết quả.
              </span>
            </p>
          )}
        </section>

        {clinicId && !blocked && (
          <section className="aura-card bulk-upload-card">
            <div
              className={`bulk-upload-drop ${dragging ? 'is-dragging' : ''}`}
              onDragOver={(event) => {
                if (!locked) {
                  event.preventDefault()
                  setDragging(true)
                }
              }}
              onDragLeave={() => setDragging(false)}
              onDrop={(event) => {
                event.preventDefault()
                setDragging(false)
                if (!locked) choose(Array.from(event.dataTransfer.files))
              }}
            >
              <span className="bulk-drop-icon" aria-hidden="true">
                <AuraIcon name="upload" size={24} />
              </span>
              <label htmlFor="clinic-images" className="bulk-drop-label">
                Chọn ảnh phòng khám
              </label>
              <p>Kéo thả tối đa 100 ảnh JPG/PNG, mỗi ảnh không quá 10 MiB. Ảnh lỗi bị loại tại trình duyệt.</p>
              <input
                id="clinic-images"
                type="file"
                accept="image/png,image/jpeg"
                multiple
                disabled={locked || checkingLinkedPatient}
                onChange={(event) => {
                  choose(Array.from(event.currentTarget.files ?? []))
                  event.currentTarget.value = ''
                }}
              />
            </div>

            <div className="bulk-select-summary" aria-live="polite">
              <span>
                Ảnh hợp lệ đã chọn: <strong>{selections.length}/100</strong>
              </span>
              <span>
                Đã gán bệnh nhân:{' '}
                <strong>
                  {selections.filter((x) => validBatchId(x.patientId)).length}/{selections.length}
                </strong>
              </span>
            </div>

            {!receipt &&
              (!inventory || !attempt) &&
              selections.map((selection, index) => (
                <fieldset
                  key={bulkFileKey(selection.file)}
                  disabled={locked}
                  className="bulk-image-row"
                >
                  <legend>{selection.file.name}</legend>
                  <FilePreview file={selection.file} />
                  <div className="bulk-row-meta">
                    <span>{selection.file.size.toLocaleString('vi-VN')} byte</span>
                    {!inventory && (
                      <span className="aura-badge aura-badge-neutral">
                        {busy ? 'Đang chuẩn bị' : 'Đang chờ tải'}
                      </span>
                    )}
                  </div>
                  {!inventory && (
                    <div className="bulk-row-fields">
                      <label>
                        Mã bệnh nhân ảnh{index + 1}
                        <input
                          aria-label={`Mã bệnh nhân ảnh${index + 1}`}
                          value={selection.patientId}
                          placeholder="UUID bệnh nhân đã tồn tại"
                          onChange={(event) =>
                            setSelections((previous) =>
                              previous.map((x, i) =>
                                i === index ? { ...x, patientId: event.target.value.trim() } : x,
                              ),
                            )
                          }
                        />
                      </label>
                      <label>
                        Bệnh nhân ảnh{index + 1}
                        <select
                          value={selection.patientId}
                          onChange={(event) =>
                            setSelections((previous) =>
                              previous.map((x, i) =>
                                i === index ? { ...x, patientId: event.target.value } : x,
                              ),
                            )
                          }
                        >
                          <option value="">Chọn bệnh nhân</option>
                          {patients.map((patient) => (
                            <option key={patient.patientId} value={patient.patientId}>
                              {patient.fullName}
                            </option>
                          ))}
                          {selection.patientId && !patients.some((x) => x.patientId === selection.patientId) && (
                            <option value={selection.patientId}>
                              {patientNames[selection.patientId] ||
                                (preselected?.patientId === selection.patientId &&
                                  'name' in preselected &&
                                  preselected.name) ||
                                'Bệnh nhân đã chọn'}
                            </option>
                          )}
                        </select>
                      </label>
                      <label>
                        Mắt ảnh{index + 1}
                        <select
                          value={selection.eyeSide}
                          onChange={(event) =>
                            setSelections((previous) =>
                              previous.map((x, i) =>
                                i === index ? { ...x, eyeSide: event.target.value as EyeSide } : x,
                              ),
                            )
                          }
                        >
                          <option value="left">OS – Mắt trái</option>
                          <option value="right">OD – Mắt phải</option>
                          <option value="unknown">Chưa xác định</option>
                        </select>
                      </label>
                    </div>
                  )}
                  <button
                    type="button"
                    className="bulk-remove-btn"
                    onClick={() =>
                      setSelections((previous) => previous.filter((x) => x.file !== selection.file))
                    }
                  >
                    Xóa {selection.file.name}
                  </button>
                </fieldset>
              ))}

            {restoring && <p role="status">Đang khôi phục lượt tải trên máy chủ...</p>}

            {inventory && (
              <ItemUploadProgress
                inventory={inventory}
                transfers={transfers}
                busy={busy}
                canRetry={!expired && !receipt && selections.length > 0}
                onRetry={(id) => void send(id)}
              />
            )}

            {inventory &&
              !attempt &&
              !receipt &&
              !reconciling &&
              inventory.items.some((item) => item.uploadStatus === 'DECLARED') && (
                <p className="aura-callout aura-callout-warning">
                  Chọn lại các tệp chưa tải. Nội dung được đối chiếu checksum trước khi tiếp tục.
                </p>
              )}

            {!receipt && !expired && (
              <div style={{ marginTop: 16 }}>
                <button
                  className="aura-btn aura-btn-primary bulk-upload-submit"
                  type="button"
                  disabled={busy || restoring || (!inventory && selections.length === 0)}
                  aria-label={
                    reconciling
                      ? 'Kiểm tra tiếp nhận'
                      : inventory
                        ? 'Tiếp tục lượt tải'
                        : 'Gửi ảnh phòng khám'
                  }
                  onClick={() => void send()}
                >
                  {busy
                    ? 'Đang tải...'
                    : reconciling
                      ? 'Kiểm tra tiếp nhận'
                      : inventory
                        ? 'Tiếp tục lượt tải'
                        : `Gửi ${selections.length} ảnh phòng khám`}
                </button>
              </div>
            )}

            {uncertain && (
              <p role="status" className="aura-callout aura-callout-warning" style={{ marginTop: 12 }}>
                Kết quả chưa rõ. Hệ thống sẽ đối chiếu máy chủ trước khi thử lại cùng lượt tải.
              </p>
            )}

            {receipt && (
              <section className="bulk-receipt-box">
                <h2>Đã tiếp nhận lượt tải phòng khám</h2>
                <p>{receipt.items.length} ảnh, trạng thái riêng từng ảnh được lưu trên máy chủ.</p>
                <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', marginTop: 12 }}>
                  <Link
                    className="aura-btn aura-btn-primary"
                    to={`/batches/${receipt.batchId}?clinicContextId=${clinicId}`}
                  >
                    Theo dõi tiến trình phòng khám <span aria-hidden="true">→</span>
                  </Link>
                  {queuedAnalysis && (
                    <Link
                      className="aura-btn aura-btn-secondary"
                      to={`/analyses/${queuedAnalysis}?clinicContextId=${clinicId}`}
                    >
                      Xem kết quả phân tích
                    </Link>
                  )}
                </div>
                <ul>
                  {receipt.items
                    .filter((x) => x.processingStatus === 'REJECTED')
                    .map((x) => (
                      <li key={x.analysisId}>
                        {x.fileName}: {x.error?.message || 'Bị từ chối tiếp nhận'}
                      </li>
                    ))}
                </ul>
              </section>
            )}
          </section>
        )}
      </div>
    </WorkspaceShell>
  )
}

export default function ClinicUploadPage() {
  const { state } = useBackendSession()
  return state.status === 'ready' ? (
    <ClinicUploadForm
      key={`${state.context.firebaseUid}:${state.context.accountId}:${state.context.profileVersion}`}
      context={state.context}
    />
  ) : (
    <BackendSessionNotice />
  )
}
