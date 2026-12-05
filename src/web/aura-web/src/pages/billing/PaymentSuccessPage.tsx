import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import type { BackendContext } from '../../api/backendContext'
import { billingErrorMessage, getBillingOrder, validBillingId, type BillingOrder } from '../../api/billing'
import { useBackendSession } from '../../auth/backendSession'
import BackendSessionNotice from '../../auth/BackendSessionNotice'
import WorkspaceShell from '../../components/layout/WorkspaceShell'
import AuraIcon from '../../components/common/AuraIcons'
import CreditBalanceBadge from './CreditBalanceBadge'
import styles from './billing.module.css'

function SuccessView({ context, orderId }: { context: BackendContext; orderId: string }) {
  const [order, setOrder] = useState<BillingOrder | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    void getBillingOrder(context, orderId, controller.signal)
      .then((data) => {
        if (!controller.signal.aborted) {
          setOrder(data)
          setError('')
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setOrder(null)
          setError(billingErrorMessage(cause))
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
  }, [context, orderId, attempt])

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[
        { label: 'Trang chủ', to: '/' },
        { label: 'Gói khám', to: '/billing/packages' },
        { label: 'Kết quả thanh toán' },
      ]}
      title="Kết quả thanh toán Sandbox"
      subtitle="Trạng thái giao dịch được xác minh trực tiếp từ Billing API."
    >
      <div className={styles.page}>
        {loading && (
          <p role="status" className="aura-callout aura-callout-info">
            Đang xác minh trạng thái đơn hàng từ backend...
          </p>
        )}
        {error && (
          <p role="alert" className={styles.error}>
            {error}
          </p>
        )}

        {!loading && order && (
          <section className={styles.panel}>
            {order.status === 'COMPLETED' ? (
              <div className={styles.successGrid}>
                <div>
                  <span className="aura-badge aura-badge-success">
                    <AuraIcon name="check" size={14} /> Đã xác nhận
                  </span>
                  <h2 style={{ marginTop: 12 }}>Thanh toán đã được backend xác nhận</h2>
                  <p>
                    Đơn: <code>{order.id}</code>
                  </p>
                  <p>
                    Gói: <strong>{order.packageNameSnapshot}</strong> —{' '}
                    <strong>{order.creditsSnapshot} Credit</strong>
                  </p>
                </div>
                <CreditBalanceBadge
                  context={context}
                  owner={{ type: order.billingOwnerType, id: order.billingOwnerId }}
                />
              </div>
            ) : (
              <div>
                <span className="aura-badge aura-badge-warning">{order.status}</span>
                <h2 style={{ marginTop: 12 }}>Chưa ghi nhận thanh toán thành công</h2>
                <p>
                  Trạng thái đơn hàng: <strong>{order.status}</strong>. Credit chưa được hiển thị là đã cộng.
                </p>
                {order.status === 'PENDING' && (
                  <Link className="aura-btn aura-btn-primary" to={`/billing/pay/${orderId}`}>
                    Quay lại trang thanh toán
                  </Link>
                )}
              </div>
            )}
          </section>
        )}

        <div className={styles.actions}>
          <button
            type="button"
            className={styles.secondary}
            disabled={loading}
            onClick={() => {
              setLoading(true)
              setAttempt((n) => n + 1)
            }}
          >
            <AuraIcon name="refresh" size={15} /> Xác minh lại đơn hàng (GET)
          </button>
          <Link to="/billing/packages" className="aura-btn aura-btn-secondary">
            Về danh sách gói
          </Link>
          <Link to="/billing/history" className="aura-btn aura-btn-ghost">
            Xem lịch sử giao dịch
          </Link>
        </div>
      </div>
    </WorkspaceShell>
  )
}

export default function PaymentSuccessPage() {
  const { state } = useBackendSession()
  const { orderId } = useParams<{ orderId: string }>()
  if (state.status !== 'ready') return <BackendSessionNotice />
  if (!validBillingId(orderId)) return <p role="alert">Mã đơn không hợp lệ.</p>
  return (
    <SuccessView
      key={`${state.context.firebaseUid}:${state.context.accountId}:${orderId}`}
      context={state.context}
      orderId={orderId}
    />
  )
}
