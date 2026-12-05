import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import type { BackendContext } from '../../api/backendContext'
import { getUploadClinics, type UploadClinic } from '../../api/clinicUpload'
import {
  BillingError,
  billingErrorMessage,
  createBillingOrder,
  getBillingPackages,
  type BillingOwner,
  type BillingPackage,
} from '../../api/billing'
import { useBackendSession } from '../../auth/backendSession'
import BackendSessionNotice from '../../auth/BackendSessionNotice'
import WorkspaceShell from '../../components/layout/WorkspaceShell'
import AuraIcon from '../../components/common/AuraIcons'
import CreditBalanceBadge from './CreditBalanceBadge'
import styles from './billing.module.css'

type CatalogState =
  | { kind: 'loading' | 'error' | 'empty'; message?: string }
  | { kind: 'ready'; packages: readonly BillingPackage[]; source: string }

type OrderIntent = { identity: string; key: string }
function newOrderKey(): string {
  return crypto.randomUUID()
}

function formatMoneyValue(amount: number, currency: string): string {
  try {
    return amount.toLocaleString('vi-VN', {
      style: 'currency',
      currency,
      maximumFractionDigits: 2,
    })
  } catch {
    return `${amount.toLocaleString('vi-VN')} ${currency}`
  }
}

function BillingWorkspace({ context }: { context: BackendContext }) {
  const navigate = useNavigate()
  const [catalog, setCatalog] = useState<CatalogState>({ kind: 'loading' })
  const [clinics, setClinics] = useState<readonly UploadClinic[]>([])
  const [clinicError, setClinicError] = useState('')
  const [ownerType, setOwnerType] = useState<'ACCOUNT' | 'CLINIC'>('ACCOUNT')
  const [clinicId, setClinicId] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [retry, setRetry] = useState(0)
  const inFlight = useRef(false)
  const active = useRef(true)

  useEffect(() => {
    active.current = true
    return () => {
      active.current = false
    }
  }, [])

  // Giữ cùng idempotency key nếu POST thất bại/không xác định, không gửi lại tự động.
  const pendingIntent = useRef<OrderIntent | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    void getBillingPackages(controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) {
          setCatalog(
            data.data.length
              ? { kind: 'ready', packages: data.data, source: data.source }
              : { kind: 'empty', message: 'Billing API chưa có gói cước.' },
          )
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setCatalog({ kind: 'error', message: billingErrorMessage(cause) })
        }
      })
    return () => controller.abort()
  }, [retry])

  useEffect(() => {
    const controller = new AbortController()
    void getUploadClinics(context, controller.signal)
      .then((items) => {
        if (!controller.signal.aborted) {
          const available = items.filter((item) => item.role === 'CLINIC_ADMIN')
          setClinics(available)
          setClinicId(available[0]?.clinicId ?? '')
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) {
          setClinicError('Chưa đọc được danh sách phòng khám được cấp quyền thanh toán.')
        }
      })
    return () => controller.abort()
  }, [context])

  const changeOwner = (type: 'ACCOUNT' | 'CLINIC') => {
    if (inFlight.current) return
    setOwnerType(type)
    pendingIntent.current = null
    setError('')
  }

  const buy = async (item: BillingPackage) => {
    if (inFlight.current) return
    const owner: BillingOwner =
      ownerType === 'ACCOUNT' ? { type: 'ACCOUNT', id: context.accountId } : { type: 'CLINIC', id: clinicId }
    if (!owner.id) {
      setError('Chưa chọn phòng khám được cấp quyền.')
      return
    }
    const identity = `${owner.type}:${owner.id}:${item.id}:${item.priceVersionId}`
    if (pendingIntent.current?.identity !== identity) {
      pendingIntent.current = { identity, key: newOrderKey() }
    }
    inFlight.current = true
    setBusy(true)
    setError('')
    try {
      const order = await createBillingOrder(context, owner, item.id, pendingIntent.current.key, item.priceVersionId)
      if (!active.current) return
      pendingIntent.current = null
      navigate(`/billing/pay/${order.orderId}`)
    } catch (cause) {
      if (!active.current) return
      if (cause instanceof BillingError && cause.code === 'ERR_PRICE_VERSION_CHANGED') {
        pendingIntent.current = null
        setError(billingErrorMessage(cause))
        setCatalog({ kind: 'loading' })
        setRetry((n) => n + 1)
        return
      }
      setError(
        `${billingErrorMessage(cause)} Nếu muốn thử lại, hãy bấm lại cùng gói cước; hệ thống dùng cùng Idempotency-Key.`,
      )
    } finally {
      inFlight.current = false
      setBusy(false)
    }
  }

  const activeOwner: BillingOwner =
    ownerType === 'ACCOUNT' ? { type: 'ACCOUNT', id: context.accountId } : { type: 'CLINIC', id: clinicId }

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[{ label: 'Trang chủ', to: '/' }, { label: 'Gói khám & Credit' }]}
      title="Mua gói khám"
      subtitle="Chọn gói credit phân tích ảnh đáy mắt và thực hiện giao dịch thử nghiệm trong môi trường Sandbox."
      actions={
        <Link to="/billing/history" className="aura-btn aura-btn-secondary">
          <AuraIcon name="receipt" size={16} /> Lịch sử thanh toán
        </Link>
      }
    >
      <div className={styles.page}>
        {/* Sandbox Notice + Wallet Strip */}
        <section className={styles.heroStrip}>
          <div className={styles.heroCopy}>
            <span className="aura-badge aura-badge-info" style={{ alignSelf: 'flex-start' }}>
              Môi trường Sandbox · TEST
            </span>
            <p className={styles.warning} role="note">
              Đơn hàng dùng đúng phiên bản giá và số credit hiển thị lúc chọn gói. Thanh toán trên phiên bản này là mô phỏng Sandbox, không thu tiền thật.
            </p>

            <div className={styles.ownerBox} aria-label="Chọn ví thanh toán">
              <h2>Đối tượng thanh toán</h2>
              <div className={styles.ownerChoices}>
                <label className={ownerType === 'ACCOUNT' ? styles.ownerOptionActive : styles.ownerOption}>
                  <input
                    type="radio"
                    name="billing-owner"
                    checked={ownerType === 'ACCOUNT'}
                    onChange={() => changeOwner('ACCOUNT')}
                    disabled={busy}
                  />
                  <span>Ví cá nhân</span>
                </label>
                {clinics.length > 0 && (
                  <label className={ownerType === 'CLINIC' ? styles.ownerOptionActive : styles.ownerOption}>
                    <input
                      type="radio"
                      name="billing-owner"
                      checked={ownerType === 'CLINIC'}
                      onChange={() => changeOwner('CLINIC')}
                      disabled={busy}
                    />
                    <span>Ví tổ chức</span>
                  </label>
                )}
              </div>

              {ownerType === 'CLINIC' && (
                <label className={styles.clinicSelectLabel}>
                  Phòng khám được cấp quyền
                  <select
                    value={clinicId}
                    disabled={busy}
                    onChange={(event) => {
                      setClinicId(event.target.value)
                      pendingIntent.current = null
                    }}
                  >
                    {clinics.map((item) => (
                      <option value={item.clinicId} key={item.clinicId}>
                        {item.clinicName}
                      </option>
                    ))}
                  </select>
                </label>
              )}

              {clinicError && <p role="status" className={styles.muted}>{clinicError}</p>}
              {clinics.length === 0 && (
                <small className={styles.muted}>
                  Gói có thể mua cho tổ chức khi Profile API xác nhận quyền quản trị phòng khám.
                </small>
              )}
            </div>
          </div>

          <CreditBalanceBadge context={context} owner={activeOwner} />
        </section>

        {/* Catalog States */}
        {catalog.kind === 'loading' && (
          <p role="status" className="aura-callout aura-callout-info">
            Đang tải bảng giá từ Billing API...
          </p>
        )}
        {catalog.kind === 'empty' && (
          <div role="status" className="aura-empty-state">
            <strong>Chưa có gói cước khả dụng</strong>
            <p style={{ margin: 0 }}>{catalog.message}</p>
          </div>
        )}
        {catalog.kind === 'error' && (
          <section role="alert" className="aura-card" style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start', gap: 12 }}>
            <p className={styles.error} style={{ width: '100%' }}>{catalog.message}</p>
            <button
              type="button"
              onClick={() => {
                setCatalog({ kind: 'loading' })
                setRetry((n) => n + 1)
              }}
            >
              Thử tải lại
            </button>
          </section>
        )}

        {catalog.kind === 'ready' && (
          <section aria-label="Danh sách gói khám" className={styles.packageGrid}>
            {catalog.packages.map((item) => {
              const unitPrice = item.credits > 0 ? item.price / item.credits : null
              return (
                <article className={styles.packageCard} key={item.id}>
                  <div className={styles.packageTop}>
                    <span className={styles.eyebrow}>GÓI KHÁM • ID {item.id}</span>
                    <span className="aura-badge aura-badge-neutral">v{item.version}</span>
                  </div>
                  <h2>{item.name}</h2>

                  <div className={styles.creditsBlock}>
                    <p className={styles.credits}>
                      <strong>{item.credits.toLocaleString('vi-VN')}</strong> Credit
                    </p>
                    {unitPrice !== null && (
                      <small className={styles.unitPrice}>
                        ≈ {formatMoneyValue(unitPrice, item.currency)} / credit
                      </small>
                    )}
                  </div>

                  <ul className={styles.packageFacts}>
                    <li>
                      <AuraIcon name="check" size={15} />
                      <span>Cộng trực tiếp vào {ownerType === 'ACCOUNT' ? 'ví cá nhân' : 'ví phòng khám'} sau khi backend xác nhận</span>
                    </li>
                    <li>
                      <AuraIcon name="check" size={15} />
                      <span>Áp dụng mức giá niêm yết tại thời điểm xác nhận đơn</span>
                    </li>
                    <li>
                      <AuraIcon name="shield" size={15} />
                      <span>Chống tạo trùng đơn qua Idempotency-Key</span>
                    </li>
                  </ul>

                  <div className={styles.packageFoot}>
                    <p className={styles.price}>{formatMoneyValue(item.price, item.currency)}</p>
                    <button
                      type="button"
                      disabled={busy || (ownerType === 'CLINIC' && !clinicId)}
                      onClick={() => void buy(item)}
                    >
                      {busy ? 'Đang xử lý...' : 'Mua gói'}
                    </button>
                  </div>
                </article>
              )
            })}
          </section>
        )}

        {error && (
          <p className={styles.error} role="alert">
            {error}
          </p>
        )}

        <p className={styles.muted}>
          Không tự tạo đơn khi tải lại trang; chỉ tạo đơn sau khi bạn nhấn Mua gói.
        </p>
      </div>
    </WorkspaceShell>
  )
}

export default function BillingPage() {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <BillingWorkspace
      key={`${state.context.firebaseUid}:${state.context.accountId}`}
      context={state.context}
    />
  )
}
