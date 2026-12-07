import { useEffect, useRef, useState } from 'react'
import { Link, matchPath, Navigate, useLocation } from 'react-router-dom'
import {
  GoogleAuthProvider,
  signInWithEmailAndPassword,
  createUserWithEmailAndPassword,
  signInWithPopup,
  browserSessionPersistence,
  setPersistence,
} from 'firebase/auth'
import { getFirebaseAuth } from '../firebase/config'
import { useBackendSession } from '../auth/backendSession'
import BackendSessionNotice from '../auth/BackendSessionNotice'
import AuraIcon from '../components/common/AuraIcons'
import './LoginPage.css'

export default function LoginPage() {
  const { state } = useBackendSession()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const [registering, setRegistering] = useState(false)
  const submitting = useRef(false)
  const mounted = useRef(false)

  useEffect(() => {
    mounted.current = true
    return () => {
      mounted.current = false
    }
  }, [])

  async function login(method: 'email' | 'google') {
    if (submitting.current || state.status !== 'anonymous') return
    if (method === 'email' && (!email.trim() || !password)) {
      setError('Vui lòng nhập đầy đủ địa chỉ email và mật khẩu.')
      return
    }
    submitting.current = true
    setError('')
    setLoading(true)
    try {
      const auth = getFirebaseAuth()
      if (!auth) throw new Error('Firebase unavailable')
      await setPersistence(auth, browserSessionPersistence)
      if (!mounted.current) return
      if (method === 'email') {
        await (registering ? createUserWithEmailAndPassword : signInWithEmailAndPassword)(auth, email.trim(), password)
      } else {
        await signInWithPopup(auth, new GoogleAuthProvider())
      }
      // Only the shared backend-ready state permits navigation.
    } catch {
      if (mounted.current) setError(method === 'email'
        ? registering ? 'Không thể tạo tài khoản. Kiểm tra email và mật khẩu hoặc đăng nhập nếu đã có tài khoản.'
          : 'Đăng nhập thất bại. Vui lòng kiểm tra email và mật khẩu.'
        : 'Không thể đăng nhập Google. Vui lòng thử lại.')
    } finally {
      submitting.current = false
      if (mounted.current) {
        setPassword('')
        setShowPassword(false)
        setLoading(false)
      }
    }
  }

  if (state.status === 'ready') {
    const returnTo: unknown = location.state?.returnTo
    const destination =
      typeof returnTo === 'string' &&
      returnTo.startsWith('/') &&
      !returnTo.startsWith('//') &&
      !returnTo.includes('\\')
        ? returnTo
        : '/'
    const adminDestination = matchPath('/admin/*', new URL(destination, window.location.origin).pathname)
    if (adminDestination && !state.context.roles.includes('SYSTEM_ADMIN')) {
      return <Navigate to="/" replace />
    }
    return <Navigate to={destination} replace />
  }

  const canLogin = state.status === 'anonymous' && !loading

  return (
    <main className="aura-login">
      <div className="aura-login-container">
        <section className="aura-login-brand" aria-label="Giới thiệu AURA">
          <div className="aura-login-logo" aria-hidden="true">
            <span className="aura-login-logo-icon">
              <AuraIcon name="eye" size={20} />
            </span>
            <span>AURA</span>
          </div>

          <div className="aura-login-brand-content">
            <p className="aura-login-kicker">Hệ thống hỗ trợ sàng lọc võng mạc</p>
            <h1>Hồ sơ sức khỏe võng mạc</h1>
            <p>Gửi ảnh đáy mắt, theo dõi kết quả phân tích và trao đổi với bác sĩ trong không gian riêng tư.</p>
            <ul className="aura-login-pillars">
              <li>
                <AuraIcon name="shield" size={16} />
                <span>Xác thực phiên an toàn và phân quyền đúng vai trò</span>
              </li>
              <li>
                <AuraIcon name="layers" size={16} />
                <span>Tách biệt rõ kết quả AI nghiên cứu và thẩm định bác sĩ</span>
              </li>
              <li>
                <AuraIcon name="lock" size={16} />
                <span>Ảnh và báo cáo chỉ mở cho tài khoản được cấp quyền</span>
              </li>
            </ul>
          </div>

          <div className="aura-login-brand-footer">© 2026 AURA · Retinal Health Screening System</div>
        </section>

        <section className="aura-login-form-section" aria-labelledby="aura-login-title">
          <div className="aura-login-heading">
            <h2 id="aura-login-title">AURA — {registering ? 'Đăng ký' : 'Đăng nhập'}</h2>
            <p>{registering ? 'Tạo tài khoản cá nhân bằng email và mật khẩu.' : 'Dùng tài khoản của bạn để mở hồ sơ AURA.'}</p>
          </div>

          <BackendSessionNotice />

          {state.status === 'anonymous' && (
            <>
              <form
                onSubmit={(event) => {
                  event.preventDefault()
                  void login('email')
                }}
              >
                <div className="aura-login-field">
                  <label htmlFor="email">Email</label>
                  <div className="aura-login-input-wrapper">
                    <input
                      id="email"
                      type="email"
                      autoComplete="email"
                      placeholder="ten.ban@example.com"
                      required
                      value={email}
                      disabled={!canLogin}
                      onChange={(event) => setEmail(event.target.value)}
                    />
                  </div>
                </div>

                <div className="aura-login-field">
                  <label htmlFor="password">Mật khẩu</label>
                  <div className="aura-login-input-wrapper">
                    <input id="password" className="has-toggle" type={showPassword ? 'text' : 'password'}
                      autoComplete={registering ? 'new-password' : 'current-password'} minLength={registering ? 6 : undefined} placeholder="Nhập mật khẩu" required
                      aria-describedby={registering ? 'aura-signup-password-hint' : undefined}
                      value={password} disabled={!canLogin} onChange={(event) => setPassword(event.target.value)} />
                    <button type="button" className="aura-login-password-toggle" disabled={!canLogin}
                      aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'} aria-pressed={showPassword}
                      onClick={() => setShowPassword((visible) => !visible)}>
                      {showPassword ? 'Ẩn' : 'Hiện'}
                    </button>
                  </div>
                  {registering && <small id="aura-signup-password-hint" className="aura-login-field-hint">Mật khẩu có ít nhất 6 ký tự.</small>}
                </div>

                {error && (
                  <p role="alert" className="aura-login-error">
                    <AuraIcon name="alert" size={16} />
                    <span>{error}</span>
                  </p>
                )}

                <button type="submit" className="aura-login-submit" disabled={!canLogin}>
                  {loading ? 'Đang xử lý...' : registering ? 'Đăng ký bằng Email' : 'Đăng nhập bằng Email'}
                </button>
              </form>
              <div className="aura-login-divider">hoặc tiếp tục với</div>

              <button
                type="button"
                className="aura-login-google"
                onClick={() => void login('google')}
                disabled={!canLogin}
              >
                <span className="aura-login-google-icon" aria-hidden="true">
                  <svg width="18" height="18" viewBox="0 0 24 24">
                    <path fill="#4285F4" d="M23.5 12.3c0-.8-.1-1.6-.2-2.3H12v4.5h6.5a5.6 5.6 0 0 1-2.4 3.6v3h3.9c2.3-2.1 3.5-5.2 3.5-8.8z" />
                    <path fill="#34A853" d="M12 24c3.2 0 6-1.1 8-2.9l-3.9-3c-1.1.7-2.5 1.2-4.1 1.2-3.1 0-5.8-2.1-6.7-5H1.3v3.1A12 12 0 0 0 12 24z" />
                    <path fill="#FBBC05" d="M5.3 14.3a7.2 7.2 0 0 1 0-4.6V6.6H1.3a12 12 0 0 0 0 10.8l4-3.1z" />
                    <path fill="#EA4335" d="M12 4.8c1.8 0 3.4.6 4.6 1.8l3.5-3.5A11.9 11.9 0 0 0 12 0 12 12 0 0 0 1.3 6.6l4 3.1c.9-2.9 3.6-4.9 6.7-4.9z" />
                  </svg>
                </span>
                Tiếp tục với Google
              </button>
              <button type="button" className="aura-login-switch" disabled={!canLogin}
                onClick={() => { setRegistering(value => !value); setError(''); setShowPassword(false) }}>
                {registering ? 'Đã có tài khoản? Đăng nhập' : 'Tạo tài khoản mới'}
              </button>
            </>
          )}

          <p className="aura-login-note">
            AURA hỗ trợ sàng lọc và cung cấp thông tin tham khảo; không thay thế chẩn đoán lâm sàng. Phiên làm việc lưu theo tab trình duyệt để bảo vệ hồ sơ y tế.
          </p>
          <Link className="aura-login-back" to="/">
            ← Về trang giới thiệu AURA
          </Link>
        </section>
      </div>
    </main>
  )
}
