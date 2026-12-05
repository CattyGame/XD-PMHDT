import { useCallback, useEffect, useMemo, useState, useSyncExternalStore } from 'react'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import type { BackendContext } from '../api/backendContext'
import { canUploadPersonal, uploadErrorMessage, type EyeSide } from '../api/analysisUpload'
import { getPersonalUploadWorkspace } from '../api/personalUploadWorkspace'
import { bulkFileKey } from '../api/bulkUploadUi'
import ItemUploadProgress from '../components/ItemUploadProgress'
import LoadingState from '../components/common/LoadingState'
import WorkspaceShell, { SafeLink } from '../components/layout/WorkspaceShell'
import AuraIcon from '../components/common/AuraIcons'
import './UploadPage.css'

function formatFileSize(bytes: number): string {
  if (bytes >= 1024 * 1024) return `${(bytes / (1024 * 1024)).toFixed(2)} MiB (${bytes.toLocaleString('vi-VN')} byte)`
  if (bytes >= 1024) return `${(bytes / 1024).toFixed(1)} KiB (${bytes.toLocaleString('vi-VN')} byte)`
  return `${bytes} byte`
}

function ImagePreview({ file }: { file: File }) {
  const [loadFailed, setLoadFailed] = useState(false)
  const attach = useCallback(
    (image: HTMLImageElement | null) => {
      if (!image) return
      const url = URL.createObjectURL(file)
      image.src = url
      return () => URL.revokeObjectURL(url)
    },
    [file],
  )
  return (
    <div className="upload-preview-thumb">
      {!loadFailed ? (
        <img
          ref={attach}
          loading="lazy"
          alt={`Xem trước ${file.name}`}
          onError={() => setLoadFailed(true)}
        />
      ) : (
        <div className="upload-preview-broken">
          <AuraIcon name="alert" size={18} />
          <span>Không thể xem trước ảnh này. Máy chủ sẽ kiểm tra và trả lý do nếu tệp không hợp lệ.</span>
        </div>
      )}
    </div>
  )
}

function PersonalUploadForm({ context }: { context: BackendContext }) {
  const workspace = useMemo(() => getPersonalUploadWorkspace(context), [context])
  const state = useSyncExternalStore(workspace.subscribe, workspace.getSnapshot)
  const [dragging, setDragging] = useState(false)

  useEffect(() => {
    void workspace.restoreFromUrl()
    function beforeUnload(event: BeforeUnloadEvent) {
      const current = workspace.getSnapshot()
      if (current.attempt && (current.phase === 'sending' || current.uncertain)) {
        event.preventDefault()
        event.returnValue = ''
      }
    }
    window.addEventListener('beforeunload', beforeUnload)
    return () => {
      window.removeEventListener('beforeunload', beforeUnload)
      workspace.release()
    }
  }, [workspace])

  const locked = !!state.attempt || !!state.receipt || state.phase === 'validating' || state.phase === 'restoring'
  const sending = state.phase === 'sending'
  const canSend = state.phase === 'editing' || (state.phase === 'error' && state.error?.canRetry === true)
  const receipt = state.receipt
  const reconciling =
    state.inventory?.status === 'FINALIZING' ||
    state.inventory?.items.some((item) => item.uploadStatus === 'UNKNOWN')

  return (
    <WorkspaceShell
      context={context}
      tone="patient"
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Tải ảnh võng mạc' }]}
      title="AURA — Upload ảnh võng mạc"
      subtitle={`Hồ sơ đang sử dụng: ${context.displayName}`}
      actions={
        <div className="upload-head-actions">
          <SafeLink to="/batches" className="aura-btn aura-btn-secondary">
            <AuraIcon name="layers" size={16} /> Theo dõi lô ảnh
          </SafeLink>
          <SafeLink to="/billing/packages" className="aura-btn aura-btn-secondary">
            <AuraIcon name="credit" size={16} /> Gói &amp; Credit
          </SafeLink>
        </div>
      }
    >
      <div className="personal-upload-layout">
        <div className="personal-upload">
          <form
            className="aura-card upload-form-card"
            onSubmit={(event) => {
              event.preventDefault()
              void workspace.send()
            }}
          >
            <div className="upload-field-row">
              <div className="upload-field">
                <label htmlFor="eyeSide">Mắt được chụp</label>
                <select
                  id="eyeSide"
                  value={state.eyeSide}
                  disabled={locked || !!state.resumeBatchId}
                  onChange={(event) => workspace.setEyeSide(event.target.value as EyeSide)}
                >
                  <option value="left">Mắt trái</option>
                  <option value="right">Mắt phải</option>
                  <option value="unknown">Chưa xác định</option>
                </select>
              </div>
              <div className="upload-count-pill">
                <span>Ảnh đã chọn</span>
                <strong>{state.images.length} / 100</strong>
              </div>
            </div>

            <div
              className={`personal-drop ${dragging ? 'is-dragging' : ''} ${locked ? 'is-locked' : ''}`}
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
                if (!locked) void workspace.selectImages(Array.from(event.dataTransfer.files))
              }}
            >
              <span className="personal-drop-icon" aria-hidden="true">
                <AuraIcon name="upload" size={26} />
              </span>
              <label htmlFor="images" className="personal-drop-label">
                Chọn ảnh võng mạc
              </label>
              <p className="personal-drop-hint">
                Kéo thả ảnh JPG/PNG vào đây hoặc chọn tệp từ thiết bị. Hỗ trợ tải đơn hoặc nhiều ảnh cùng lúc (tối đa 100 ảnh, 10 MiB mỗi ảnh).
              </p>
              <input
                id="images"
                type="file"
                accept="image/jpeg,image/png"
                multiple
                disabled={locked}
                onChange={(event) => {
                  const files = Array.from(event.currentTarget.files ?? [])
                  event.currentTarget.value = ''
                  void workspace.selectImages(files)
                }}
                className="personal-file-input"
              />
            </div>

            {state.images.length > 0 && (
              <div className="upload-selected-section">
                <div className="upload-selected-head">
                  <h2>Đã chọn {state.images.length} ảnh:</h2>
                </div>
                <div className="upload-file-list">
                  {state.images.map((image) => (
                    <article key={bulkFileKey(image)} className="upload-file-card">
                      <ImagePreview file={image} />
                      <div className="upload-file-info">
                        <strong className="upload-file-name" title={image.name}>
                          {image.name}
                        </strong>
                        <p className="upload-file-size">{formatFileSize(image.size)}</p>
                        {!state.resumeBatchId && (
                          <label className="upload-file-eye">
                            <span>Mắt của {image.name}</span>
                            <select
                              aria-label={`Mắt của ${image.name}`}
                              disabled={locked}
                              value={state.eyesByFile[bulkFileKey(image)] ?? state.eyeSide}
                              onChange={(event) => workspace.setImageEye(image, event.target.value as EyeSide)}
                            >
                              <option value="left">OS – Mắt trái</option>
                              <option value="right">OD – Mắt phải</option>
                              <option value="unknown">Chưa xác định</option>
                            </select>
                          </label>
                        )}
                      </div>
                      <button
                        type="button"
                        className="upload-remove-btn"
                        disabled={locked}
                        onClick={() => workspace.removeImage(image)}
                      >
                        Xóa {image.name}
                      </button>
                    </article>
                  ))}
                </div>
              </div>
            )}

            <div className="upload-submit-bar">
              <button type="submit" className="aura-btn aura-btn-primary upload-submit-btn" disabled={!canSend}>
                {receipt
                  ? 'Đã tiếp nhận'
                  : sending
                    ? 'Đang gửi ảnh...'
                    : reconciling
                      ? 'Kiểm tra tiếp nhận'
                      : state.attempt
                        ? 'Thử lại cùng lượt gửi'
                        : state.resumeBatchId
                          ? 'Tiếp tục lượt tải đã lưu'
                          : 'Gửi ảnh phân tích'}
              </button>

              {(state.attempt || state.resumeBatchId || receipt) && workspace.canReset() && (
                <button type="button" className="aura-btn aura-btn-secondary" onClick={workspace.reset}>
                  {receipt ? 'Tạo lượt tải ảnh mới' : 'Chọn lại ảnh sau khi bị từ chối'}
                </button>
              )}
            </div>
          </form>

          {state.phase === 'validating' && (
            <p role="status" className="aura-callout aura-callout-info">
              Đang kiểm tra ảnh đã chọn...
            </p>
          )}
          {state.phase === 'restoring' && <LoadingState>Đang khôi phục lượt tải từ máy chủ...</LoadingState>}

          {state.inventory && (
            <div className="aura-card">
              <ItemUploadProgress
                inventory={state.inventory}
                transfers={state.transfers}
                busy={sending}
                canRetry={workspace.canRetryItems() && state.images.length > 0}
                onRetry={(id) => void workspace.send(id)}
              />
            </div>
          )}

          {state.inventory?.items.some((item) => item.uploadStatus === 'DECLARED') && !state.attempt && (
            <p className="aura-callout aura-callout-warning">
              Chọn lại những ảnh chưa tải. Hệ thống đối chiếu nội dung bằng checksum để tiếp tục chính xác.
            </p>
          )}

          {state.validation && (
            <p role="alert" className="aura-callout aura-callout-danger">
              <AuraIcon name="alert" size={18} />
              <span>{state.validation}</span>
            </p>
          )}

          {state.attempt && (
            <p className="upload-idempotency">
              Mã yêu cầu upload: <code>{state.attempt.key}</code>
            </p>
          )}

          {state.error && (
            <div role="alert" className="aura-callout aura-callout-danger">
              <AuraIcon name="alert" size={18} />
              <div>
                <p style={{ margin: 0 }}>{uploadErrorMessage(state.error)}</p>
                {state.error.correlationId && (
                  <p style={{ margin: '4px 0 0', fontSize: '0.82rem' }}>
                    Mã đối chiếu: <code>{state.error.correlationId}</code>
                  </p>
                )}
              </div>
            </div>
          )}

          {state.uncertain && (
            <p role="status" className="aura-callout aura-callout-warning">
              Kết quả lượt gửi trước chưa rõ. Giữ nguyên ảnh và mắt đã chọn để thử lại cùng lượt gửi. Khi tải lại trang, hệ thống đối chiếu lượt tải đã lưu trên máy chủ trước khi gửi lại ảnh.
            </p>
          )}

          {receipt && (
            <section className="aura-card upload-receipt-card" aria-label="Thông tin tiếp nhận">
              <div className="aura-card-header">
                <div>
                  <h2>Thông tin tiếp nhận</h2>
                  <p role="status">Backend đã tiếp nhận lượt gửi; chưa phải kết quả phân tích AI.</p>
                </div>
                <span className="aura-badge aura-badge-success">Đã tiếp nhận</span>
              </div>

              {receipt.replayed && (
                <p className="aura-callout aura-callout-info">Đây là phản hồi phát lại của cùng lượt gửi.</p>
              )}

              <dl className="upload-receipt-meta">
                <div>
                  <dt>Batch ID</dt>
                  <dd><code>{receipt.batchId}</code></dd>
                </div>
                <div>
                  <dt>Số ảnh</dt>
                  <dd>{receipt.items.length}</dd>
                </div>
                <div>
                  <dt>Thời gian</dt>
                  <dd>{receipt.createdAt}</dd>
                </div>
                <div>
                  <dt>Status URL</dt>
                  <dd><code>{receipt.statusUrl}</code></dd>
                </div>
              </dl>

              <div style={{ marginBlock: '14px' }}>
                <SafeLink className="aura-btn aura-btn-primary" to={`/batches/${receipt.batchId}`}>
                  Theo dõi tiến trình batch (GET, không gửi lại ảnh) →
                </SafeLink>
              </div>

              <ul className="upload-receipt-items">
                {receipt.items.map((item) => (
                  <li key={item.analysisId}>
                    <strong>{item.fileName}</strong>:{' '}
                    {item.processingStatus === 'DUPLICATE'
                      ? `Ảnh trùng, tham chiếu phân tích ${item.existingAnalysisId}. Không tạo kết quả AI mới.`
                      : item.processingStatus === 'QUARANTINE'
                        ? 'Dữ liệu ảnh không hợp lệ (hỏng cấu trúc). Đã cách ly sang nhánh Quarantine trong < 1s (Không ghi rác vào DB).'
                        : item.processingStatus === 'RETRY'
                          ? 'Gặp sự cố tạm thời, hệ thống đang tự động xếp hàng thử lại (Bounded Retry).'
                          : item.processingStatus === 'REJECTED'
                            ? `Đã từ chối: ${item.error?.message ?? 'Ảnh không đủ điều kiện tiếp nhận.'}`
                            : 'Đã xếp hàng, đang chờ xử lý.'}
                  </li>
                ))}
              </ul>
            </section>
          )}
        </div>

        {/* Clinical Fundus Guidance Sidebar */}
        <aside className="upload-guidance-rail" aria-label="Hướng dẫn chất lượng ảnh">
          <section className="aura-card">
            <h3>Yêu cầu chất lượng ảnh đáy mắt</h3>
            <ul className="upload-guide-list">
              <li>
                <AuraIcon name="check" size={16} />
                <span><strong>Loại ảnh:</strong> Ảnh chụp đáy mắt (FUNDUS) từ máy chụp võng mạc chuyên dụng.</span>
              </li>
              <li>
                <AuraIcon name="check" size={16} />
                <span><strong>Định dạng &amp; dung lượng:</strong> JPG hoặc PNG, tối đa 10 MiB mỗi ảnh, tối đa 100 ảnh mỗi lượt gửi.</span>
              </li>
              <li>
                <AuraIcon name="check" size={16} />
                <span><strong>Độ rõ nét:</strong> Đủ sáng, không bị lóa sáng mạnh, thấy rõ đĩa thị và hệ mạch máu chính.</span>
              </li>
              <li>
                <AuraIcon name="alert" size={16} />
                <span><strong>Không phù hợp:</strong> Ảnh chụp mắt ngoài bằng điện thoại hoặc ảnh chụp cắt lớp OCT.</span>
              </li>
            </ul>
          </section>

          <section className="aura-card upload-guide-note">
            <h3>An toàn dữ liệu &amp; Credit</h3>
            <p>
              Mỗi ảnh tải lên được kiểm tra tính toàn vẹn bằng checksum và mã chống gửi trùng (Idempotency). Credit chỉ được khấu trừ chính thức khi phân tích xử lý theo quy tắc đối soát của máy chủ.
            </p>
          </section>
        </aside>
      </div>
    </WorkspaceShell>
  )
}

export default function UploadPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') {
    return state.status === 'anonymous' ? (
      <p role="alert">Cần đăng nhập và xác nhận hồ sơ trước khi tải ảnh.</p>
    ) : (
      <BackendSessionNotice />
    )
  }
  if (!canUploadPersonal(state.context)) {
    return <p role="alert">Chức năng này dành cho hồ sơ cá nhân có vai trò bệnh nhân.</p>
  }
  return <PersonalUploadForm context={state.context} />
}
