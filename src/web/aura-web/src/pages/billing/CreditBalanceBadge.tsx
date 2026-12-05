import { useEffect, useState } from 'react'
import type { BackendContext } from '../../api/backendContext'
import { BillingError, billingErrorMessage, getBillingWallet, type BillingOwner, type BillingWallet } from '../../api/billing'
import AuraIcon from '../../components/common/AuraIcons'
import styles from './billing.module.css'

export default function CreditBalanceBadge({ context, owner }: { context: BackendContext; owner: BillingOwner }) {
  return <WalletBalance key={`${context.firebaseUid}:${context.accountId}:${owner.type}:${owner.id}`} context={context} owner={owner} />
}

function walletErrorText(cause: unknown): string {
  if (cause instanceof BillingError && cause.status === 404) {
    return 'Ví credit chưa được khởi tạo hoặc dịch vụ số dư chưa khả dụng.'
  }
  return billingErrorMessage(cause)
}

function WalletBalance({ context, owner }: { context: BackendContext; owner: BillingOwner }) {
  const { type, id } = owner
  const [wallet, setWallet] = useState<BillingWallet | null>(null)
  const [error, setError] = useState('')
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    void getBillingWallet(context, { type, id }, controller.signal)
      .then((value) => {
        if (!controller.signal.aborted) {
          setWallet(value)
          setError('')
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) {
          setWallet(null)
          setError(walletErrorText(cause))
        }
      })
    return () => controller.abort()
  }, [context, type, id, attempt])

  return (
    <div className={styles.balance} role="status" aria-label="Thông tin Credit">
      <div className={styles.balanceTop}>
        <span className={styles.balanceLabel}>
          <AuraIcon name="credit" size={16} /> Credit
        </span>
        {wallet && (
          <span className="aura-badge aura-badge-info">
            {wallet.environment === 'TEST' ? 'Sandbox · TEST' : wallet.environment}
          </span>
        )}
      </div>
      {wallet ? (
        <>
          <strong className={styles.balanceAmount}>{wallet.balance.toLocaleString('vi-VN')}</strong>
          <small>Số dư ví hiện tại · {wallet.environment} · Backend xác nhận</small>
        </>
      ) : (
        <>
          <strong className={styles.balanceUnavailable}>Chưa có dữ liệu</strong>
          <small>{error || 'Đang đọc số dư từ backend...'}</small>
        </>
      )}
      <button
        type="button"
        className={styles.balanceRefresh}
        onClick={() => {
          setWallet(null)
          setAttempt((n) => n + 1)
        }}
      >
        <AuraIcon name="refresh" size={14} /> Cập nhật Credit
      </button>
    </div>
  )
}
