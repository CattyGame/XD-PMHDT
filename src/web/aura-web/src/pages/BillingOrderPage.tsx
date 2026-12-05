import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { getFirebaseAuth } from '../firebase/config'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import { validBatchId } from '../api/batchProgress'
import type { BackendContext } from '../api/backendContext'
import WorkspaceShell from '../components/layout/WorkspaceShell'
import styles from './billing/billing.module.css'

type Order = {
  id: string
  status: string
  packageNameSnapshot: string
  priceAmountSnapshot: number
  currencyCodeSnapshot: string
  creditsSnapshot: number
  environment?: string
}

export default function BillingOrderPage() {
  const { orderId = '' } = useParams()
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  return (
    <OrderDetails
      key={`${state.context.firebaseUid}:${orderId}`}
      context={state.context}
      uid={state.context.firebaseUid}
      orderId={orderId}
    />
  )
}

function OrderDetails({
  context,
  uid,
  orderId,
}: {
  context: BackendContext
  uid: string
  orderId: string
}) {
  const [order, setOrder] = useState<Order | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!uid) return
    const abort = new AbortController()
    const user = getFirebaseAuth()?.currentUser
    void (async () => {
      if (!validBatchId(orderId) || !user || user.uid !== uid) {
        throw new Error('Phiên đăng nhập hoặc mã đơn hàng không hợp lệ.')
      }
      const token = await user.getIdToken()
      if (getFirebaseAuth()?.currentUser !== user || abort.signal.aborted) return
      const response = await fetch(`/api/v1/billing/orders/${orderId}`, {
        headers: { Authorization: `Bearer ${token}` },
        signal: abort.signal,
        credentials: 'omit',
        redirect: 'error',
        cache: 'no-store',
      })
      if (!response.ok) {
        throw new Error(
          response.status === 403 || response.status === 404
            ? 'Bạn không có quyền xem đơn hàng này.'
            : 'Không thể tải đơn hàng.',
        )
      }
      const value: unknown = await response.json()
      if (!value || typeof value !== 'object') throw new Error('Phản hồi đơn hàng không hợp lệ.')
      const o = value as Record<string, unknown>
      if (
        o.id !== orderId ||
        !['PENDING', 'COMPLETED', 'CANCELLED'].includes(String(o.status)) ||
        typeof o.packageNameSnapshot !== 'string' ||
        typeof o.priceAmountSnapshot !== 'number' ||
        !Number.isFinite(o.priceAmountSnapshot) ||
        typeof o.currencyCodeSnapshot !== 'string' ||
        !Number.isSafeInteger(o.creditsSnapshot)
      ) {
        throw new Error('Phản hồi đơn hàng không hợp lệ.')
      }
      if (!abort.signal.aborted && getFirebaseAuth()?.currentUser === user) setOrder(o as Order)
    })().catch((e: unknown) => {
      if (!abort.signal.aborted) setError(e instanceof Error ? e.message : 'Không thể tải đơn hàng.')
    })
    return () => abort.abort()
  }, [orderId, uid])

  const badgeTone =
    order?.status === 'COMPLETED'
      ? 'aura-badge-success'
      : order?.status === 'CANCELLED'
        ? 'aura-badge-danger'
        : 'aura-badge-warning'

  return (
    <WorkspaceShell
      context={context}
      breadcrumb={[
        { label: 'Trang chủ', to: '/' },
        { label: 'Lịch sử giao dịch', to: '/billing/history' },
        { label: 'Chi tiết đơn hàng' },
      ]}
      title="Đơn hàng"
      subtitle="Thông tin chi tiết hóa đơn và trạng thái đối soát từ Billing API."
    >
      <div className={styles.page}>
        <section className={styles.panel}>
          {error ? (
            <p role="alert" className={styles.error}>
              {error}
            </p>
          ) : order ? (
            <>
              <div className={styles.orderHeader}>
                <div>
                  <h2>Chi tiết đơn hàng</h2>
                  {order.environment && (
                    <span className="aura-badge aura-badge-info">Môi trường {order.environment}</span>
                  )}
                </div>
                <span className={`aura-badge ${badgeTone}`}>{order.status}</span>
              </div>
              <dl className={styles.orderSummary}>
                <div>
                  <dt>Mã đơn</dt>
                  <dd><code>{order.id}</code></dd>
                </div>
                <div>
                  <dt>Trạng thái</dt>
                  <dd>{order.status}</dd>
                </div>
                <div>
                  <dt>Gói dịch vụ</dt>
                  <dd>{order.packageNameSnapshot}</dd>
                </div>
                <div>
                  <dt>Giá</dt>
                  <dd>
                    {order.priceAmountSnapshot} {order.currencyCodeSnapshot}
                  </dd>
                </div>
                <div>
                  <dt>Tín dụng</dt>
                  <dd>{order.creditsSnapshot}</dd>
                </div>
              </dl>
              {order.status === 'PENDING' && (
                <div className={styles.actions}>
                  <Link className="aura-btn aura-btn-primary" to={`/billing/pay/${order.id}`}>
                    Tiếp tục thanh toán Sandbox →
                  </Link>
                </div>
              )}
            </>
          ) : (
            <p role="status">Đang tải…</p>
          )}

          <div className={styles.actions}>
            <Link to="/notifications" className="aura-btn aura-btn-secondary">
              Về thông báo
            </Link>
            <Link to="/billing/history" className="aura-btn aura-btn-ghost">
              Lịch sử thanh toán
            </Link>
            <Link to="/billing/packages" className="aura-btn aura-btn-ghost">
              Danh sách gói khám
            </Link>
          </div>
        </section>
      </div>
    </WorkspaceShell>
  )
}
