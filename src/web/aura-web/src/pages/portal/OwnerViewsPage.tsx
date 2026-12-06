import { useEffect, useState } from 'react'
import { Link, Navigate } from 'react-router-dom'
import type { BackendContext } from '../../api/backendContext'
import { getUploadClinics, type UploadClinic } from '../../api/clinicUpload'
import { analytics, ownerOrders, ownerUsage, portalError, type PortalOwner } from '../../api/sprint6Portal'
import { useBackendSession } from '../../auth/backendSession'
import BackendSessionNotice from '../../auth/BackendSessionNotice'
import WorkspaceShell from '../../components/layout/WorkspaceShell'
import AuraIcon from '../../components/common/AuraIcons'
import styles from '../billing/billing.module.css'
import PortalSection, { AnalyticsCards, DateRangeForm, PortalTable } from './PortalSection'
import { defaultRange, formatCount, formatDate, formatMoney, formatRange } from './display'

type Mode = 'billing' | 'clinic' | 'doctor'

function OwnerWorkspace({ context, mode }: { context: BackendContext; mode: Mode }) {
  const [clinics, setClinics] = useState<readonly UploadClinic[]>([])
  const [clinicError, setClinicError] = useState('')
  const [clinicLoading, setClinicLoading] = useState(true)
  const [clinicId, setClinicId] = useState('')
  const [retry, setRetry] = useState(0)
  const [range, setRange] = useState(defaultRange)

  useEffect(() => {
    const controller = new AbortController()
    void getUploadClinics(context, controller.signal)
      .then((rows) => {
        if (!controller.signal.aborted) {
          setClinics(rows)
        }
      })
      .catch((cause) => {
        if (!controller.signal.aborted) setClinicError(portalError(cause))
      })
      .finally(() => {
        if (!controller.signal.aborted) setClinicLoading(false)
      })
    return () => controller.abort()
  }, [context, retry, mode])

  const selectableClinics = clinics.filter(row =>
    mode === 'doctor' ? row.role === 'DOCTOR' :
      row.role === 'CLINIC_ADMIN' || (mode === 'clinic' && row.role === 'DOCTOR' && context.roles.includes('DOCTOR')),
  )
  const selectedClinic = selectableClinics.find(row => row.clinicId === clinicId)
  const useDoctorScope = mode === 'doctor' || selectedClinic?.role === 'DOCTOR'
  const owner: PortalOwner = clinicId ? { type: 'CLINIC', id: clinicId } : { type: 'PERSONAL', id: context.accountId }
  const title =
    mode === 'billing'
      ? 'Lịch sử thanh toán và sử dụng credit'
      : mode === 'clinic'
        ? 'Tổng quan phòng khám'
        : 'Hoạt động bác sĩ'
  const subtitle =
    mode === 'billing'
      ? 'Theo dõi biến động credit, đơn hàng mua gói và trạng thái thanh toán theo chủ ví.'
      : mode === 'clinic'
        ? 'Thống kê số ca phân tích, đánh giá bác sĩ và tình trạng đo lường trong phạm vi phòng khám.'
        : 'Theo dõi tổng hợp ca chụp và kết quả thẩm định chuyên môn theo phòng khám được phân quyền.'

  return (
    <WorkspaceShell
      context={context}
      hasClinicAccess={clinicLoading ? null : !clinicError && clinics.length > 0}
      tone={mode === 'doctor' ? 'doctor' : mode === 'clinic' ? 'clinic' : 'patient'}
      wide
      breadcrumb={[
        { label: 'Trang chủ', to: '/' },
        ...(mode === 'billing' ? [{ label: 'Gói khám', to: '/billing/packages' }] : []),
        { label: title },
      ]}
      title={title}
      subtitle={subtitle}
      actions={
        mode === 'billing' ? (
          <Link to="/billing/packages" className="aura-btn aura-btn-primary">
            <AuraIcon name="credit" size={16} /> Mua gói / Credit
          </Link>
        ) : undefined
      }
    >
      <div className={styles.page}>
        <section className={styles.panel} aria-label="Chọn phạm vi">
          <label className={styles.clinicSelectLabel} style={{ marginTop: 0 }}>
            {mode === 'billing' ? 'Chủ ví' : 'Phòng khám được cấp quyền'}
            <select value={clinicId} onChange={(event) => setClinicId(event.target.value)}>
              <option value="">{mode === 'billing' ? 'Ví cá nhân' : 'Chọn phòng khám'}</option>
              {selectableClinics.map((clinic) => (
                <option key={clinic.clinicId} value={clinic.clinicId}>
                  {clinic.clinicName}
                </option>
              ))}
            </select>
          </label>
          {clinicLoading && <p role="status" className={styles.muted}>Đang tải danh sách phòng khám…</p>}
          {!clinicLoading && !clinicError && !selectableClinics.length && (
            <p className={styles.muted}>Chưa có phòng khám phù hợp với quyền hiện tại.</p>
          )}
          {clinicError && (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10, alignItems: 'flex-start' }}>
              <p role="alert" className={styles.error}>
                {clinicError}
              </p>
              <button
                className={styles.secondary}
                type="button"
                onClick={() => {
                  setClinicError('')
                  setClinicLoading(true)
                  setRetry((previous) => previous + 1)
                }}
              >
                Tải lại phòng khám
              </button>
            </div>
          )}
        </section>

        {(mode === 'billing' || clinicId) && <DateRangeForm range={range} onChange={setRange} />}

        {mode === 'billing' && (
          <BillingData
            key={owner.type + ':' + owner.id + ':' + range.from + ':' + range.to}
            context={context}
            owner={owner}
            range={range}
          />
        )}

        {mode !== 'billing' && clinicId && (
          <PortalSection
            key={clinicId + ':' + range.from + ':' + range.to}
            title={mode === 'clinic' && useDoctorScope ? 'Thống kê ca được phân công' : title}
            read={(signal) => analytics(context, range, signal, { type: useDoctorScope ? 'doctor' : 'clinic', clinicId })}
          >
            {(data) => <AnalyticsCards data={data} />}
          </PortalSection>
        )}
      </div>
    </WorkspaceShell>
  )
}

function BillingData({
  context,
  owner,
  range,
}: {
  context: BackendContext
  owner: PortalOwner
  range: { from: string; to: string }
}) {
  return (
    <>
      <PortalSection<Awaited<ReturnType<typeof ownerUsage>>>
        title="Sử dụng credit"
        cursor={(data) => data.nextCursor}
        read={(signal, cursor) => ownerUsage(context, owner, range, signal, cursor)}
      >
        {(usage) => (
          <>
            <p className={styles.muted}>
              {usage.environment} · {formatRange(range)}
            </p>
            <PortalTable
              columns={[
                'Thời điểm',
                'Loại giao dịch',
                'Thay đổi credit',
                'Số dư sau giao dịch',
                'Đơn vị giữ chỗ',
                'Đơn hàng',
                'Giữ chỗ',
              ]}
            >
              {usage.items.map((entry) => (
                <tr key={entry.id}>
                  <td>{formatDate(entry.createdAt)}</td>
                  <td>{entry.entryType}</td>
                  <td>{formatCount(entry.balanceDelta)}</td>
                  <td>{formatCount(entry.balanceAfter)}</td>
                  <td>{formatCount(entry.reservationUnits)}</td>
                  <td>{entry.orderId ?? '—'}</td>
                  <td>{entry.reservationId ?? '—'}</td>
                </tr>
              ))}
            </PortalTable>
          </>
        )}
      </PortalSection>

      <PortalSection<Awaited<ReturnType<typeof ownerOrders>>>
        title="Lịch sử đơn hàng"
        cursor={(data) => data.nextCursor}
        read={(signal, cursor) => ownerOrders(context, owner, cursor, signal)}
      >
        {(orders) => (
          <>
            <p className={styles.muted}>Lịch sử theo chủ ví. Bộ lọc ngày áp dụng cho sử dụng credit.</p>
            <PortalTable
              columns={[
                'Thời điểm',
                'Đơn hàng',
                'Gói',
                'Trạng thái',
                'Môi trường',
                'Giá',
                'Credit',
                'Phiên bản giá',
              ]}
            >
              {orders.items.map((order) => (
                <tr key={order.id}>
                  <td>{formatDate(order.createdAt)}</td>
                  <td>
                    <Link to={'/billing/orders/' + order.id}>{order.id}</Link>
                  </td>
                  <td>{order.packageName}</td>
                  <td>{order.status}</td>
                  <td>{order.environment}</td>
                  <td>{formatMoney(order.amount, order.currency)}</td>
                  <td>{formatCount(order.credits)}</td>
                  <td>{order.priceVersionId}</td>
                </tr>
              ))}
            </PortalTable>
          </>
        )}
      </PortalSection>
    </>
  )
}

export default function OwnerViewsPage({ mode = 'billing' }: { mode?: Mode }) {
  const { state } = useBackendSession()
  if (state.status !== 'ready') return <BackendSessionNotice />
  const context = state.context
  if (mode === 'doctor' && !context.roles.includes('DOCTOR')) return <Navigate to="/403" replace />
  return (
    <OwnerWorkspace
      key={mode + ':' + context.firebaseUid + ':' + context.accountId + ':' + context.profileVersion}
      context={context}
      mode={mode}
    />
  )
}
