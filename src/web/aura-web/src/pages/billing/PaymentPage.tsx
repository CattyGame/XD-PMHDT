import { useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import type { BackendContext } from '../../api/backendContext'
import {
  billingErrorMessage,
  getBillingOrder,
  paySandbox,
  validBillingId,
  type BillingOrder,
} from '../../api/billing'
import { useBackendSession } from '../../auth/backendSession'
import BackendSessionNotice from '../../auth/BackendSessionNotice'
import WorkspaceShell from '../../components/layout/WorkspaceShell'
import AuraIcon from '../../components/common/AuraIcons'
import styles from './billing.module.css'

type View = { kind: 'loading' | 'error'; message?: string } | { kind: 'ready'; order: BillingOrder }

function statusBadgeClass(status: string): string {
  if (status === 'COMPLETED') return 'aura-badge aura-badge-success'
  if (status === 'CANCELLED') return 'aura-badge aura-badge-danger'
  return 'aura-badge aura-badge-warning'
}

function Checkout({ orderId, context }: { orderId: string; context: BackendContext }) {
  const navigate = useNavigate()
  const [view, setView] = useState<View>({ kind: 'loading' })
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [unknown, setUnknown] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const inFlight = useRef(false)
  const active = useRef(true)

  useEffect(() => {
    active.current = true
    return () => {
      active.current = false
    }
  }, [])

  useEffect(() => {
    const controller = new AbortController()
    void getBillingOrder(context, orderId, controller.signal)
      .then((order) => {
        if (!controller.signal.aborted) setView({ kind: 'ready', order })
      })
      .catch((cause) => {
        if (!controller.signal.aborted) setView({ kind: 'error', message: billingErrorMessage(cause) })
      })
    return () => controller.abort()
  }, [context, orderId, attempt])

  const pay = async (simulateFailure: boolean) => {
    if (inFlight.current || view.kind !== 'ready' || view.order.status !== 'PENDING' || unknown) return
    inFlight.current = true
    setBusy(true)
    setError('')
    try {
      const result = await paySandbox(context, orderId, simulateFailure)
      if (!active.current) return
      if (result.status === 'COMPLETED') {
        navigate(`/billing/success/${orderId}`)
      } else {
        setError(
          result.status === 'CANCELLED'
            ? 'Thanh toán Sandbox thất bại. Đơn hàng đã hủy, không cộng Credit.'
            : `Trạng thái thanh toán từ backend: ${result.status}. Chưa ghi nhận Credit.`,
        )
        setAttempt((n) => n + 1)
      }
    } catch (cause) {
      if (!active.current) return
      setUnknown(true)
      setError(`${billingErrorMessage(cause)} Hãy đọc lại đơn trước khi quyết định thao tác tiếp.`)
    } finally {
      inFlight.current = false
      setBusy(false)
    }
  }

  const reload = () => {
    if (inFlight.current) return
    setView({ kind: 'loading' })
    setUnknown(false)
    setError('')
    setAttempt((n) => n + 1)
  }

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[
        { label: 'Trang chủ', to: '/' },
        { label: 'Gói khám', to: '/billing/packages' },
        { label: 'Thanh toán Sandbox' },
      ]}
      title="Thanh toán Sandbox"
      subtitle="Xác nhận giao dịch thử nghiệm với Billing API. Credit chỉ được ghi nhận sau khi máy chủ xác nhận hoàn tất."
    >
      <div className={styles.page}>
        {view.kind === 'loading' && (
          <p role="status" className="aura-callout aura-callout-info">
            Đang đọc trạng thái đơn hàng từ Billing API...
          </p>
        )}

        {view.kind === 'error' && (
          <section className={styles.panel} role="alert">
            <p className={styles.error}>{view.message}</p>
            <button type="button" onClick={reload}>
              Thử đọc lại đơn
            </button>
          </section>
        )}

        {view.kind === 'ready' && (
          <section className={styles.panel}>
            <div className={styles.orderHeader}>
              <div>
                <span className="aura-badge aura-badge-info">Môi trường: {view.order.environment}</span>
                <h2 style={{ marginTop: 10 }}>{view.order.packageNameSnapshot}</h2>
              </div>
              <span className={statusBadgeClass(view.order.status)}>{view.order.status}</span>
            </div>

            <dl className={styles.orderSummary}>
              <div>
                <dt>Mã đơn hàng</dt>
                <dd><code>{view.order.id}</code></dd>
              </div>
              <div>
                <dt>Giá</dt>
                <dd>
                  <strong>
                    {view.order.priceAmountSnapshot.toLocaleString('vi-VN')} {view.order.currencyCodeSnapshot}
                  </strong>
                </dd>
              </div>
              <div>
                <dt>Số lượng</dt>
                <dd><strong>{view.order.creditsSnapshot} Credit</strong></dd>
              </div>
              <div>
                <dt>Trạng thái backend</dt>
                <dd><strong>{view.order.status}</strong></dd>
              </div>
            </dl>

            {view.order.status === 'PENDING' && (
              <div className={styles.actions}>
                <button
                  type="button"
                  onClick={() => void pay(false)}
                  disabled={busy || unknown || view.order.environment !== 'TEST'}
                >
                  <AuraIcon name="check" size={16} />
                  {busy ? 'Đang chờ xác nhận...' : 'Thanh toán thành công (Sandbox)'}
                </button>
                <button
                  type="button"
                  className={styles.secondary}
                  onClick={() => void pay(true)}
                  disabled={busy || unknown || view.order.environment !== 'TEST'}
                >
                  Mô phỏng thất bại
                </button>
              </div>
            )}

            {view.order.status === 'COMPLETED' && (
              <p>
                <Link className="aura-btn aura-btn-primary" to={`/billing/success/${orderId}`}>
                  Xem xác nhận thanh toán →
                </Link>
              </p>
            )}

            {view.order.status === 'CANCELLED' && (
              <p role="status" className="aura-callout aura-callout-warning">
                Đơn đã hủy. Muốn thử lại cần chủ động tạo đơn mới.
              </p>
            )}

            {view.order.environment !== 'TEST' && (
              <p className={styles.warning}>Sandbox chỉ được dùng với đơn hàng môi trường TEST.</p>
            )}

            {unknown && (
              <p className={styles.warning} role="alert">
                Phản hồi thanh toán không rõ ràng. Nút thanh toán đã bị khóa để tránh gửi lặp.
              </p>
            )}

            <div className={styles.actions}>
              <button type="button" className={styles.secondary} onClick={reload} disabled={busy}>
                <AuraIcon name="refresh" size={15} /> Đọc lại trạng thái từ backend (GET)
              </button>
              <Link to="/billing/packages" className="aura-btn aura-btn-ghost">
                ← Quay lại gói khám
              </Link>
            </div>
          </section>
        )}

        {error && (
          <p role="alert" className={styles.error}>
            {error}
          </p>
        )}
      </div>
    </WorkspaceShell>
  )
}

export default function PaymentPage() {
  const { state } = useBackendSession()
  const { orderId } = useParams<{ orderId: string }>()
  if (state.status !== 'ready') return <BackendSessionNotice />
  if (!validBillingId(orderId)) return <p role="alert">Mã đơn hàng không hợp lệ.</p>
  return (
    <Checkout
      key={`${state.context.firebaseUid}:${state.context.accountId}:${orderId}`}
      orderId={orderId}
      context={state.context}
    />
  )
}
