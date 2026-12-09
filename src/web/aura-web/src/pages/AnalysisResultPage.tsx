import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import type { BackendContext } from '../api/backendContext'
import { validBatchId } from '../api/batchProgress'
import {
  analysisErrorMessage,
  clinicSelector,
  getAnalysisResult,
  getPrivateFileAccess,
  getProtectedContent,
  AnalysisResultError,
  type AnalysisDetail,
  type FileRef,
} from '../api/analysisResult'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import ReportDownloadButton from '../components/ReportDownloadButton'
import SimulatedConclusionPanel from '../components/SimulatedConclusionPanel'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import ClinicalDecisionSupportCard, { SavedDoctorConclusion } from '../components/ClinicalDecisionSupportCard'
import './AnalysisResultPage.css'

type AnalysisView =
  | { phase: 'loading' }
  | { phase: 'ready'; analysis: AnalysisDetail }
  | { phase: 'error'; error: AnalysisResultError }

type ImageView =
  | { phase: 'loading' }
  | { phase: 'ready'; url: string }
  | { phase: 'expired' | 'broken' }
  | { phase: 'error'; error: AnalysisResultError }

const fileLabels: Record<FileRef['kind'], string> = {
  original: 'Ảnh võng mạc gốc',
  mask: 'Mask phân vùng mạch máu',
  overlay: 'Ảnh phủ overlay',
  heatmap: 'Grad-CAM DR — khung đầu vào mô hình',
  annotated: 'Phân vùng động/tĩnh mạch trên ảnh gốc',
}

const processingLabels: Record<string, string> = {
  PENDING: 'Đang tiếp nhận',
  QUEUED: 'Đang chờ xử lý',
  PROCESSING: 'Đang phân tích',
  RETRY_READY: 'Chờ thử lại',
  COMPLETED: 'AI đã xử lý xong',
  FAILED: 'Phân tích thất bại',
  LOW_QUALITY: 'Ảnh không đạt chất lượng',
  REJECTED: 'Đã từ chối',
  DUPLICATE: 'Ảnh trùng',
}

const reviewLabels: Record<string, string> = {
  PENDING: 'Chưa được bác sĩ review',
  IN_REVIEW: 'Bác sĩ đang review',
  REVIEWED: 'Đã được bác sĩ review',
  APPROVED: 'Đã xác nhận',
  REJECTED: 'Bị từ chối sau review',
}

const terminalStatuses = new Set(['COMPLETED', 'FAILED', 'LOW_QUALITY', 'REJECTED', 'DUPLICATE'])

function processingTone(status: string): string {
  if (status === 'COMPLETED') return 'aura-badge-success'
  if (['FAILED', 'LOW_QUALITY', 'REJECTED'].includes(status)) return 'aura-badge-danger'
  if (status === 'DUPLICATE') return 'aura-badge-neutral'
  return 'aura-badge-warning'
}

function reviewTone(status: string): string {
  if (['REVIEWED', 'APPROVED'].includes(status)) return 'aura-badge-success'
  if (status === 'REJECTED') return 'aura-badge-danger'
  return 'aura-badge-info'
}

/**
 * Mỗi file yêu cầu URL riêng tư từ backend. Không dùng public container,
 * không lưu URL ký vào storage và xóa URL khỏi state khi hết hạn.
 */
function PrivateFilePreview({
  analysisId,
  file,
  context,
  defer,
  onInspect,
}: {
  analysisId: string
  file: FileRef
  context: BackendContext
  defer: boolean
  onInspect: (payload: { url: string; label: string }) => void
}) {
  const [view, setView] = useState<ImageView>({ phase: 'loading' })
  const [attempt, setAttempt] = useState(0)
  const [nearViewport, setNearViewport] = useState(false)
  const visible = !defer || nearViewport || typeof IntersectionObserver === 'undefined'
  const previewRef = useRef<HTMLElement>(null)

  useEffect(() => {
    if (visible || !previewRef.current) return
    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry?.isIntersecting) setNearViewport(true)
      },
      { rootMargin: '200px' },
    )
    observer.observe(previewRef.current)
    return () => observer.disconnect()
  }, [visible])

  useEffect(() => {
    if (!visible) return
    const controller = new AbortController()
    let expiryTimer: ReturnType<typeof setTimeout> | undefined
    let objectUrl: string | undefined
    function releaseUrl() {
      if (!objectUrl) return
      URL.revokeObjectURL(objectUrl)
      objectUrl = undefined
    }

    void getPrivateFileAccess(analysisId, file.fileId, context, controller.signal)
      .then(async (access) => {
        if (controller.signal.aborted) return
        const expiresAt = Date.parse(access.expiresAt)
        if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
          setView({ phase: 'expired' })
          return
        }
        const blob = await getProtectedContent(access.url, context, controller.signal)
        if (controller.signal.aborted) return
        const remaining = expiresAt - Date.now()
        if (remaining <= 0) {
          setView({ phase: 'expired' })
          return
        }
        if (!['image/png', 'image/jpeg'].includes(blob.type.split(';')[0])) {
          throw new AnalysisResultError(0, 'ERR_INVALID_RESPONSE')
        }
        objectUrl = URL.createObjectURL(blob)
        setView({ phase: 'ready', url: objectUrl })
        expiryTimer = setTimeout(() => {
          releaseUrl()
          setView({ phase: 'expired' })
        }, Math.min(remaining, 2_147_000_000))
      })
      .catch((cause: unknown) => {
        if (controller.signal.aborted) return
        setView({
          phase: 'error',
          error:
            cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK', true),
        })
      })

    return () => {
      controller.abort()
      if (expiryTimer !== undefined) clearTimeout(expiryTimer)
      releaseUrl()
    }
  }, [analysisId, file.fileId, context, attempt, visible])

  const retry = useCallback(() => {
    setView({ phase: 'loading' })
    setAttempt((value) => value + 1)
  }, [])

  return (
    <figure className="analysis-file-preview" ref={previewRef}>
      <figcaption>
        <div className="analysis-file-head">
          <strong>{fileLabels[file.kind]}</strong>
          {view.phase === 'ready' && (
            <button
              type="button"
              className="analysis-zoom-btn"
              onClick={() => onInspect({ url: view.url, label: fileLabels[file.kind] })}
            >
              Phóng to
            </button>
          )}
        </div>
        <code>{file.fileId}</code>
      </figcaption>
      <div className="analysis-file-stage">
        {visible && view.phase === 'loading' && (
          <p role="status" className="analysis-file-status">
            Đang xin quyền truy cập ảnh riêng tư...
          </p>
        )}
        {view.phase === 'ready' && (
          <img
            src={view.url}
            alt={fileLabels[file.kind]}
            referrerPolicy="no-referrer"
            loading={defer ? 'lazy' : 'eager'}
            decoding="async"
            onError={() => setView({ phase: 'broken' })}
          />
        )}
        {view.phase === 'error' && (
          <p role="alert" className="analysis-file-alert">
            {analysisErrorMessage(view.error)}
          </p>
        )}
        {view.phase === 'expired' && (
          <p role="alert" className="analysis-file-alert">
            Đường dẫn ảnh đã hết hạn. Yêu cầu quyền truy cập mới để xem ảnh.
          </p>
        )}
        {view.phase === 'broken' && (
          <p role="alert" className="analysis-file-alert">
            Không tải được ảnh từ URL được cấp. Tệp có thể đã hết hạn hoặc không còn truy cập được.
          </p>
        )}
      </div>
      {(view.phase === 'error' || view.phase === 'expired' || view.phase === 'broken') && (
        <button type="button" className="aura-btn aura-btn-secondary" onClick={retry}>
          Xin lại quyền xem ảnh
        </button>
      )}
    </figure>
  )
}

/** GET trạng thái hiện hành; không tạo upload/job/reservation. Dừng khi terminal. */
function AnalysisViewer({ analysisId, context }: { analysisId: string; context: BackendContext }) {
  const [view, setView] = useState<AnalysisView>({ phase: 'loading' })
  const [retryKey, setRetryKey] = useState(0)
  const [lightbox, setLightbox] = useState<{ url: string; label: string } | null>(null)

  const refresh = useCallback(() => {
    setView({ phase: 'loading' })
    setRetryKey((value) => value + 1)
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    let timer: ReturnType<typeof setTimeout> | undefined
    const deadline = setTimeout(() => {
      controller.abort()
      if (timer !== undefined) clearTimeout(timer)
      setView({ phase: 'error', error: new AnalysisResultError(0, 'ERR_STATUS_POLL_TIMEOUT', true) })
    }, 300_000)

    const read = async () => {
      try {
        const analysis = await getAnalysisResult(analysisId, context, controller.signal)
        if (controller.signal.aborted) return
        setView({ phase: 'ready', analysis })
        if (!terminalStatuses.has(analysis.processingStatus)) {
          timer = setTimeout(() => {
            void read()
          }, 5000)
        } else {
          clearTimeout(deadline)
        }
      } catch (cause) {
        if (controller.signal.aborted) return
        clearTimeout(deadline)
        setView({
          phase: 'error',
          error:
            cause instanceof AnalysisResultError ? cause : new AnalysisResultError(0, 'ERR_NETWORK', true),
        })
      }
    }

    void read()
    return () => {
      controller.abort()
      if (timer !== undefined) clearTimeout(timer)
      clearTimeout(deadline)
    }
  }, [analysisId, context, retryKey])

  if (view.phase === 'loading') {
    return (
      <section className="aura-card">
        <p role="status">Đang tải kết quả từ Analysis API...</p>
      </section>
    )
  }

  if (view.phase === 'error') {
    return (
      <section className="aura-card analysis-error-card">
        <p role="alert" className="aura-callout aura-callout-danger">
          <AuraIcon name="alert" size={18} />
          <span>{analysisErrorMessage(view.error)}</span>
        </p>
        <p className="analysis-muted">Không hiển thị dữ liệu cũ khi không còn quyền truy cập.</p>
        <button type="button" className="aura-btn aura-btn-primary" onClick={refresh}>
          Thử đọc lại (GET)
        </button>
      </section>
    )
  }

  const { analysis } = view
  const result = analysis.result
  const avRatio = result?.metrics.avRatio ?? null
  const avrWarning = result?.warnings.find((warning) => warning.code === 'AVR_UNAVAILABLE')
  const files: FileRef[] = [...(analysis.image ? [analysis.image] : []), ...(result?.annotations ?? [])]
  const seenFiles = new Set<string>()
  const uniqueFiles = files.filter((file) => {
    if (seenFiles.has(file.fileId.toLowerCase())) return false
    seenFiles.add(file.fileId.toLowerCase())
    return true
  })

  return (
    <section className="analysis-result-stack" aria-label="Chi tiết phân tích">
      {analysis.processingStatus === 'COMPLETED' && result && !result.isMock &&
        <SimulatedConclusionPanel analysisId={analysisId} resultVersion={result.version} context={context} />}
      {/* Status & Actions Header Strip */}
      <div className="aura-card analysis-summary-bar">
        <div className="analysis-summary-badges">
          <div className="analysis-status-item">
            <span className="analysis-status-kicker">Trạng thái AI</span>
            <span className={`aura-badge ${processingTone(analysis.processingStatus)}`}>
              {processingLabels[analysis.processingStatus] ?? analysis.processingStatus}
            </span>
          </div>
          <div className="analysis-status-item">
            <span className="analysis-status-kicker">Trạng thái review</span>
            <span className={`aura-badge ${reviewTone(analysis.reviewStatus)}`}>
              {reviewLabels[analysis.reviewStatus] ?? analysis.reviewStatus}
            </span>
          </div>
          <div className="analysis-status-item">
            <span className="analysis-status-kicker">Batch</span>
            <Link to={`/batches/${analysis.batchId}${clinicSelector(context)}`}>
              <code>{analysis.batchId}</code>
            </Link>
          </div>
          <div className="analysis-status-item">
            <span className="analysis-status-kicker">Cập nhật</span>
            <span>{new Date(analysis.updatedAt).toLocaleString('vi-VN')}</span>
          </div>
        </div>

        <div className="analysis-summary-actions">
          <button type="button" className="aura-btn aura-btn-secondary" onClick={refresh}>
            <AuraIcon name="refresh" size={16} /> Tải lại trạng thái (chỉ GET)
          </button>
          {result && (
            <ReportDownloadButton
              resource="analyses"
              resourceId={analysisId}
              format="pdf"
              context={context}
            />
          )}
          {context.clinicContextId &&
            validBatchId(context.clinicContextId) &&
            (context.roles.includes('PATIENT') || context.roles.includes('DOCTOR')) && (
              <Link
                className="aura-btn aura-btn-primary"
                to={`/consultations?analysisId=${analysisId}&clinicContextId=${context.clinicContextId}`}
              >
                <AuraIcon name="chat" size={16} /> Tư vấn về ca này
              </Link>
            )}
        </div>
      </div>

      {/* Non-completed notice */}
      {analysis.processingStatus !== 'COMPLETED' &&
        (terminalStatuses.has(analysis.processingStatus) ? (
          <section className="aura-callout aura-callout-warning" aria-label="Lý do dừng phân tích">
            <AuraIcon name="alert" size={20} />
            <div>
              <p role="status" style={{ margin: 0 }}>
                Phân tích đã dừng và không trả kết quả AI hoàn tất. Hệ thống không tự đoán chỉ số AVR hoặc mức nguy cơ mặc định.
              </p>
              {analysis.error && (
                <p style={{ margin: '6px 0 0' }}>
                  <strong>{analysis.error.code}:</strong> {analysis.error.message}
                </p>
              )}
              {analysis.processingStatus === 'LOW_QUALITY' && (
                <p style={{ margin: '6px 0 0' }}>
                  Vui lòng chụp lại ảnh đáy mắt rõ nét, đủ sáng, không bị lóa rồi tải lên phân tích mới.
                </p>
              )}
            </div>
          </section>
        ) : (
          <p role="status" className="aura-callout aura-callout-info">
            Chưa có kết quả AI hoàn tất. Hệ thống chỉ hiển thị dữ liệu thật do API cung cấp. Trạng thái sẽ được đọc lại tự động.
          </p>
        ))}

      {result?.decisionSupport && <ClinicalDecisionSupportCard support={result.decisionSupport}
        resultVersion={result.version} research={result.research} metrics={result.metrics} cadSupport={analysis.latestReview?.clinicalReview?.cadV2Review?.source} />}
      <SavedDoctorConclusion review={analysis.latestReview} />

      {/* Private Retinal Image Workspace */}
      <section className="aura-card" aria-labelledby="analysis-files-heading">
        <div className="aura-card-header">
          <div>
            <h2 id="analysis-files-heading">Ảnh và chú thích riêng tư</h2>
            <p>Từng ảnh được tải sau khi máy chủ kiểm tra quyền hiện hành. Chọn Phóng to để quan sát chi tiết.</p>
          </div>
        </div>
        {uniqueFiles.length > 0 ? (
          <div className="analysis-files-grid">
            {uniqueFiles.map((file, index) => (
              <PrivateFilePreview
                key={file.fileId}
                analysisId={analysisId}
                file={file}
                context={context}
                defer={index > 0}
                onInspect={setLightbox}
              />
            ))}
          </div>
        ) : (
          <p className="analysis-muted">API chưa cung cấp tham chiếu ảnh có quyền truy cập.</p>
        )}
      </section>

      {/* Clinical Metrics & Research Output */}
      {result && (
        <>
          {result.isMock ? (
            <p className="aura-callout aura-callout-warning" role="note">
              <AuraIcon name="alert" size={18} />
              <span>
                <strong>Dữ liệu mô phỏng</strong> — không phải kết quả suy luận thật.
              </span>
            </p>
          ) : (
            <p className="aura-callout aura-callout-info" role="note">
              <AuraIcon name="info" size={18} />
              <span>Kết quả được tạo bởi AI của AURA. Bác sĩ đối chiếu ảnh và thông tin khám để kết luận.</span>
            </p>
          )}

          <div className="analysis-cards-grid">
            {/* AVR Card */}
            <section className="aura-card" aria-label="Tỷ số động/tĩnh mạch (AVR)">
              <h2>Tỷ số động/tĩnh mạch (AVR)</h2>
              {avRatio !== null ? (
                <div className="analysis-avr-readout">
                  <span>AVR</span>
                  <strong>{avRatio.toFixed(3)}</strong>
                </div>
              ) : (
                <div className="aura-callout aura-callout-warning" role="note">
                  <AuraIcon name="alert" size={18} />
                  <div>
                    <p style={{ margin: 0 }}>
                      <strong>Chưa có kết quả AVR</strong> — AI đã xử lý xong, không tiếp tục chờ chỉ số này.
                    </p>
                    <p style={{ margin: '6px 0 0' }}>
                      {avrWarning?.message ??
                        'API chưa cung cấp số đo AVR cho ảnh này; xem các cảnh báo bên dưới nếu có.'}
                    </p>
                    <p style={{ margin: '6px 0 0' }}>
                      Thiếu AVR không có nghĩa nguy cơ thấp. Các đánh giá khác, nếu có, được trình bày riêng.
                    </p>
                  </div>
                </div>
              )}
            </section>

            {/* Risk Assessment Card */}
            {result.riskAvailable ? (
              <section className="aura-card" aria-label="Đánh giá nguy cơ từ API">
                <h2>Đánh giá nguy cơ do API cung cấp</h2>
                <div className="analysis-risk-box">
                  <dl className="analysis-kv">
                    <div>
                      <dt>Mức nguy cơ</dt>
                      <dd>{result.riskLevel}</dd>
                    </div>
                    <div>
                      <dt>Điểm nguy cơ</dt>
                      <dd>{result.riskScore}</dd>
                    </div>
                    <div>
                      <dt>Độ tin cậy</dt>
                      <dd>{result.confidenceScore}</dd>
                    </div>
                  </dl>
                  {result.indicators.length > 0 && (
                    <ul className="analysis-indicator-list">
                      {result.indicators.map((value) => (
                        <li key={value}>{value}</li>
                      ))}
                    </ul>
                  )}
                </div>
              </section>
            ) : result.decisionSupport?.clinicalRiskStatus ? null : (
              <div className="aura-card">
                <h2>Phạm vi đánh giá nguy cơ</h2>
                <p className="aura-callout aura-callout-warning" role="note">
                  Chưa hỗ trợ đánh giá nguy cơ lâm sàng toàn thân hoặc điểm nguy cơ.
                  Hướng dẫn sàng lọc DR, nếu có, được trình bày riêng bên dưới để bác sĩ xem xét.
                </p>
              </div>
            )}
          </div>


          {result.research && (
            <section className="aura-card" aria-label="Kết quả AI nghiên cứu">
              <details><summary>Thông số mô hình và cách tạo lớp giải thích</summary>
              <div className="analysis-research-grid">
                <div className="analysis-research-block">
                  <h3>Đo mạch võng mạc (AVR)</h3>
                  <p>
                    <strong>AVR:</strong> {result.research.avr.model_version} (
                    <code>{result.research.avr.model_sha256}</code>)
                  </p>
                  <p>
                    CRAE: <strong>{result.research.avr.crae_px !== null ? result.research.avr.crae_px.toFixed(2) + ' px' : 'Chưa đo được'}</strong> · CRVE:{' '}
                    <strong>{result.research.avr.crve_px !== null ? result.research.avr.crve_px.toFixed(2) + ' px' : 'Chưa đo được'}</strong>
                  </p>
                  {!result.research.avr.measurement_available && (
                    <p className="analysis-muted">Lý do chưa có AVR: {result.research.avr.unavailable_reason}</p>
                  )}
                </div>

                <div className="analysis-research-block">
                  <h3>Phân loại DR nhị phân &amp; Grad-CAM</h3>
                  <p>
                    <strong>DR nhị phân:</strong> {result.research.dr.model_version} (
                    <code>{result.research.dr.checkpoint_sha256}</code>)
                  </p>
                  <p>
                    Điểm DR nghiên cứu (thang 0–1, chưa hiệu chuẩn) ·{' '}
                    <strong>{result.research.dr.probability_dr.toFixed(3)}</strong>
                  </p>
                  <p className="analysis-muted">
                    Phương pháp giải thích: {result.research.dr.gradcam_method} ({result.research.dr.gradcam_geometry}) —{' '}
                    {result.research.dr.gradcam_geometry === 'FUNDUS_FOV_PAD_384_V1'
                      ? 'giữ toàn trường ảnh, thêm đệm vuông rồi resize 384×384'
                      : 'resize cạnh ngắn 256 rồi crop vùng trung tâm 224×224'}
                    , không phải bản đồ tổn thương trên toàn ảnh gốc.
                  </p>
                  <p className="analysis-muted">
                    Không DR không đồng nghĩa mắt khỏe hoặc nguy cơ thấp; điểm mô hình chưa được hiệu chỉnh xác suất.
                  </p>
                  <p className="analysis-muted">
                    Kết quả này không phân độ ICDR và không thay thế kết luận lâm sàng.
                  </p>
                </div>
              </div></details>
            </section>
          )}

          {/* Warnings + Provenance + Glossary */}
          <div className="analysis-cards-grid">
            <section className="aura-card" aria-labelledby="analysis-warnings-heading">
              <h2 id="analysis-warnings-heading">Cảnh báo từ kết quả AI</h2>
              {result.warnings.length === 0 ? (
                <p className="analysis-muted">API không trả cảnh báo.</p>
              ) : (
                <ul className="analysis-warning-list">
                  {result.warnings.map((warning, index) => (
                    <li key={`${warning.code}-${index}`}>
                      <strong>{warning.code}:</strong> {warning.message}
                    </li>
                  ))}
                </ul>
              )}
              <p className="analysis-limit-line">
                <strong>Giới hạn:</strong> {result.limitations || 'Không có mô tả giới hạn.'}
              </p>
              <p className="analysis-result-disclaimer">{result.disclaimer}</p>
            </section>

            <section className="aura-card">
              <h2>Truy xuất phiên bản &amp; thông số</h2>
              <div className="analysis-result-metadata">
                <p>
                  <span>Phiên bản kết quả AI</span>
                  <strong>{result.version}</strong>
                </p>
                <p>
                  <span>Model</span>
                  <strong>{result.modelVersion}</strong>
                </p>
                <p>
                  <span>Cấu hình</span>
                  <strong>{result.configVersion}</strong>
                </p>
                <p>
                  <span>Ngưỡng</span>
                  <strong>{result.thresholdVersion}</strong>
                </p>
              </div>
              {Object.keys(result.metrics).length > 0 && (
                <details className="analysis-details">
                  <summary>Chỉ số phân tích do API cung cấp</summary>
                  <dl className="analysis-kv">
                    {Object.entries(result.metrics).map(([name, value]) => (
                      <div key={name}>
                        <dt>{name}</dt>
                        <dd>{value === null ? 'Chưa có dữ liệu' : value}</dd>
                      </div>
                    ))}
                  </dl>
                </details>
              )}
              <details className="analysis-details">
                <summary>Giải thích thuật ngữ dễ hiểu</summary>
                <ul className="analysis-glossary">
                  <li><strong>AVR (Arteriolar-to-Venular Ratio):</strong> Tỷ lệ đường kính tương đối giữa động mạch (CRAE) và tĩnh mạch (CRVE) võng mạc.</li>
                  <li><strong>DR nhị phân:</strong> Phân loại ảnh vào nhóm DR hoặc NO_DR để bác sĩ đối chiếu; không phân độ ICDR hoặc đánh giá nguy cơ biến chứng.</li>
                  <li><strong>Grad-CAM:</strong> Bản đồ nhiệt cho biết vùng ảnh nào ảnh hưởng nhiều đến đầu ra mô hình; không phải khoanh vùng tổn thương lâm sàng.</li>
                </ul>
              </details>
            </section>
          </div>
        </>
      )}

      {lightbox && (
        <div
          className="analysis-lightbox"
          role="dialog"
          aria-modal="true"
          aria-label={`Xem phóng to ${lightbox.label}`}
          onClick={() => setLightbox(null)}
        >
          <div className="analysis-lightbox-inner" onClick={(e) => e.stopPropagation()}>
            <div className="analysis-lightbox-head">
              <strong>{lightbox.label}</strong>
              <button type="button" className="aura-btn aura-btn-secondary" onClick={() => setLightbox(null)}>
                Đóng
              </button>
            </div>
            <img src={lightbox.url} alt={lightbox.label} referrerPolicy="no-referrer" />
          </div>
        </div>
      )}
    </section>
  )
}

export default function AnalysisResultPage() {
  const { state } = useBackendSession()
  const { analysisId } = useParams<{ analysisId: string }>()
  const [searchParams] = useSearchParams()
  const clinicContextId = searchParams.get('clinicContextId') || undefined
  const context = useMemo(
    () => (state.status === 'ready' ? { ...state.context, clinicContextId } : undefined),
    [state, clinicContextId],
  )

  if (state.status !== 'ready') return <BackendSessionNotice />

  return (
    <WorkspaceShell
      context={state.context}
      wide
      breadcrumb={[
        { label: 'Trang chủ', to: '/' },
        clinicContextId && validBatchId(clinicContextId)
          ? { label: 'Theo dõi lô ảnh', to: `/batches?clinicContextId=${encodeURIComponent(clinicContextId)}` }
          : { label: 'Theo dõi lô ảnh', to: '/batches' },
        { label: 'Kết quả phân tích' },
      ]}
      title="Kết quả phân tích võng mạc"
      subtitle={`Analysis ID: ${analysisId ?? 'Chưa có'}`}
    >
      {analysisId && validBatchId(analysisId) ? (
        <AnalysisViewer
          key={`${state.context.firebaseUid}:${state.context.accountId}:${state.context.profileVersion}:${clinicContextId ?? ''}:${analysisId}`}
          analysisId={analysisId}
          context={context!}
        />
      ) : (
        <p role="alert" className="aura-callout aura-callout-danger">
          Analysis ID trong đường dẫn không hợp lệ.
        </p>
      )}
    </WorkspaceShell>
  )
}
