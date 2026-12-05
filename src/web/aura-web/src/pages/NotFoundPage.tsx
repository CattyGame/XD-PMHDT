import { Link } from 'react-router-dom'
import AuraIcon from '../components/common/AuraIcons'

export default function NotFoundPage() {
  return (
    <main
      style={{
        minHeight: '100vh',
        display: 'grid',
        placeItems: 'center',
        padding: '24px',
        background: 'var(--color-background)',
      }}
    >
      <section
        className="aura-card"
        style={{ maxWidth: 480, width: '100%', textAlign: 'center', padding: '40px 32px' }}
      >
        <div
          style={{
            width: 56,
            height: 56,
            borderRadius: 14,
            display: 'grid',
            placeItems: 'center',
            margin: '0 auto 18px',
            background: 'var(--color-tint)',
            color: 'var(--color-primary)',
            border: '1px solid var(--color-border)',
          }}
        >
          <AuraIcon name="search" size={26} />
        </div>
        <h1 style={{ margin: '0 0 8px', color: 'var(--color-primary)', fontSize: '2.75rem', lineHeight: 1 }}>
          404
        </h1>
        <h2 style={{ margin: '0 0 10px', fontSize: '1.25rem' }}>Không tìm thấy trang</h2>
        <p style={{ margin: '0 0 24px', color: 'var(--color-muted)', fontSize: '0.94rem' }}>
          Đường dẫn bạn truy cập không tồn tại trong hệ thống AURA.
        </p>
        <Link to="/" className="aura-btn aura-btn-primary">
          Quay về Dashboard
        </Link>
      </section>
    </main>
  )
}
