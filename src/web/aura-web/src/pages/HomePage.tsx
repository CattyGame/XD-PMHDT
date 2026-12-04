import { useEffect, useRef } from 'react'
import { Link } from 'react-router-dom'
import exam from '../assets/retinal-exam.webp'
import examSmall from '../assets/retinal-exam-small.webp'
import './HomePage.css'

const marks = {
  eye: <><path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z"/><circle cx="12" cy="12" r="2.7"/></>,
  arrow: <path d="M4 12h15m-6-6 6 6-6 6"/>,
  down: <path d="M12 5v14m-6-6 6 6 6-6"/>,
  upload: <><path d="M12 16V4m-5 5 5-5 5 5M4 16v4h16v-4"/></>,
  scan: <><path d="M8 4H4v4m12-4h4v4M4 16v4h4m12-4v4h-4M3 12h18"/><path d="M8 9h8m-8 6h8"/></>,
  report: <><path d="M14 3H6v18h12V7Zm0 0v5h4M9 13h6m-6 4h4"/></>,
  shield: <><path d="M12 3 4 6v6c0 4 3 7 8 9 5-2 8-5 8-9V6Z"/><path d="m8 12 3 3 5-6"/></>,
  chat: <path d="M20 4H4v12h4v4l5-4h7ZM8 9h8m-8 3h5"/>,
} as const

function Icon({ name }: { name: keyof typeof marks }) {
  return <svg aria-hidden="true" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.65" strokeLinecap="round" strokeLinejoin="round">{marks[name]}</svg>
}

const steps = [
  { icon: 'upload', title: 'Gửi ảnh đáy mắt', detail: 'Đăng nhập và chọn ảnh đáy mắt được chụp bằng thiết bị chuyên dụng.' },
  { icon: 'scan', title: 'Theo dõi xử lý', detail: 'Xem trạng thái tiếp nhận và xử lý ảnh. Hệ thống cho biết khi ảnh chưa đủ chất lượng.' },
  { icon: 'report', title: 'Đọc kết quả', detail: 'Xem ảnh gốc, lớp phủ khi có và thông tin hỗ trợ để trao đổi với bác sĩ.' },
] as const

const questions = [
  ['Tôi cần chuẩn bị ảnh gì?', 'AURA nhận ảnh chụp đáy mắt (FUNDUS). Ảnh chụp mắt thông thường bằng điện thoại không phù hợp.'],
  ['Kết quả AI có phải là chẩn đoán?', 'Kết quả AI là thông tin hỗ trợ sàng lọc. Bác sĩ nhãn khoa cần kết hợp kết quả với thăm khám và thông tin lâm sàng trước khi đưa ra chẩn đoán.'],
  ['Vì sao một số chỉ số chưa có kết quả?', 'AURA hiển thị trạng thái và lý do khi hệ thống chưa đo được một chỉ số. Chất lượng ảnh và phạm vi của mô hình có thể ảnh hưởng đến kết quả.'],
  ['Ai có thể xem ảnh và báo cáo của tôi?', 'Bạn cần đăng nhập để sử dụng hồ sơ cá nhân. Quyền đọc ảnh, kết quả và báo cáo được kiểm tra theo tài khoản và phạm vi được cấp.'],
  ['Tôi có thể thanh toán thật qua AURA không?', 'Thanh toán trong phiên bản này chạy ở môi trường Sandbox để thử nghiệm luồng mua gói.'],
] as const

export default function HomePage() {
  const page = useRef<HTMLDivElement>(null)
  useEffect(() => {
    if (!('IntersectionObserver' in window) || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const observer = new IntersectionObserver((entries) => {
      for (const entry of entries) {
        if (!entry.isIntersecting) continue
        entry.target.classList.add('aura-reveal')
        observer.unobserve(entry.target)
      }
    }, { threshold: 0.12 })
    page.current?.querySelectorAll('[data-reveal]').forEach((item) => observer.observe(item))
    return () => observer.disconnect()
  }, [])

  return (
    <div className="aura-public" ref={page}>
      <a className="aura-skip" href="#noi-dung">Đến nội dung chính</a>
      <header className="aura-public-header">
        <div className="aura-wrap aura-public-nav">
          <Link className="aura-brand" to="/about" aria-label="Giới thiệu AURA"><span><Icon name="eye" /></span>AURA</Link>
          <nav aria-label="Điều hướng giới thiệu">
            <a href="#quy-trinh">Quy trình</a>
            <a href="#bac-si">Dành cho bác sĩ</a>
            <a href="#cau-hoi">Hỏi đáp</a>
          </nav>
          <Link className="aura-button aura-button-outline" to="/login">Đăng nhập <Icon name="arrow" /></Link>
        </div>
      </header>

      <main id="noi-dung" tabIndex={-1}>
        <section className="aura-hero aura-wrap" aria-labelledby="aura-hero-title">
          <div className="aura-hero-copy">
            <p className="aura-kicker"><span aria-hidden="true" /> Sàng lọc sức khỏe võng mạc</p>
            <h1 id="aura-hero-title">Chủ động bảo vệ thị lực.</h1>
            <p className="aura-hero-lead">AURA dùng AI để hỗ trợ phân tích ảnh đáy mắt, theo dõi kết quả và trao đổi với bác sĩ.</p>
            <div className="aura-actions">
              <Link className="aura-button aura-button-primary" to="/upload">Bắt đầu phân tích <Icon name="arrow" /></Link>
              <a className="aura-button aura-button-text" href="#tong-quan">Khám phá AURA <Icon name="down" /></a>
            </div>
          </div>
          <figure className="aura-hero-photo">
            <img src={exam} srcSet={`${examSmall} 720w, ${exam} 1440w`} sizes="(max-width: 760px) calc(100vw - 40px), (max-width: 1400px) 51vw, 670px"
              width="1440" height="1080" fetchPriority="high"
              alt="Minh họa bác sĩ chụp ảnh đáy mắt bằng thiết bị chuyên dụng" />
            <figcaption><Icon name="scan" /> Chụp ảnh đáy mắt · Ảnh minh họa</figcaption>
          </figure>
        </section>

        <div className="aura-assurance">
          <div className="aura-wrap aura-assurance-grid">
            <a href="#quy-trinh"><Icon name="scan" /><span><strong>Từ ảnh đáy mắt</strong><small>Gửi ảnh, theo dõi từng bước</small></span></a>
            <a href="#bac-si"><Icon name="chat" /><span><strong>Bác sĩ thẩm định</strong><small>Trao đổi trong hồ sơ được cấp quyền</small></span></a>
            <a href="#bao-mat"><Icon name="shield" /><span><strong>Hồ sơ riêng tư</strong><small>Ảnh và báo cáo có kiểm tra quyền</small></span></a>
          </div>
        </div>

        <section className="aura-section aura-wrap aura-editorial" id="tong-quan" data-reveal>
          <div><p className="aura-kicker">Hiểu về võng mạc</p><h2>Sức khỏe thị lực bắt đầu từ võng mạc.</h2></div>
          <div><p>Võng mạc nằm ở đáy mắt và tiếp nhận ánh sáng để tạo tín hiệu thị giác. Một số thay đổi do đái tháo đường có thể xuất hiện trước khi bạn nhận thấy thị lực giảm.</p>
          <p>AURA giúp bạn lưu và xem thông tin sàng lọc ở cùng một nơi. Hãy hỏi bác sĩ nhãn khoa về việc khám mắt phù hợp với tình trạng của bạn.</p>
          <a className="aura-source" href="https://www.mayoclinic.org/diseases-conditions/diabetic-retinopathy/symptoms-causes/syc-20371611">Đọc thêm tại Mayo Clinic <span aria-hidden="true">↗</span></a></div>
        </section>

        <section className="aura-workflow" id="quy-trinh" aria-labelledby="workflow-title">
          <div className="aura-section aura-wrap">
            <p className="aura-kicker">Quy trình sử dụng</p>
            <h2 id="workflow-title">Từ ảnh đáy mắt đến kết quả</h2>
            <ol className="aura-steps" data-reveal>
              {steps.map(({ icon, title, detail }, index) => <li key={title}><div className="aura-step-top"><Icon name={icon} /><span>{String(index + 1).padStart(2, '0')}</span></div><h3>{title}</h3><p>{detail}</p></li>)}
            </ol>
          </div>
        </section>

        <section className="aura-section aura-wrap aura-result" aria-labelledby="result-title">
          <div data-reveal>
            <p className="aura-kicker">Công nghệ phân tích</p>
            <h2 id="result-title">Đọc từng phần của kết quả.</h2>
            <p>AURA trình bày ảnh gốc, lớp phủ mạch máu và chỉ số khi có dữ liệu. Kết quả AI và trạng thái thẩm định của bác sĩ được hiển thị riêng.</p>
            <p className="aura-clinical"><Icon name="eye" /><span>Kết quả AI dùng để tham khảo khi sàng lọc. Bác sĩ đưa ra chẩn đoán dựa trên thăm khám.</span></p>
          </div>
          <div className="aura-preview" aria-label="Minh họa cấu trúc kết quả">
            <div className="aura-preview-heading"><Icon name="report" /><strong>Kết quả phân tích</strong><span>Minh họa</span></div>
            <dl>
              <div><dt>Ảnh đầu vào</dt><dd>Ảnh đáy mắt (FUNDUS)</dd></div>
              <div><dt>Lớp phủ mạch máu</dt><dd>Hiển thị khi xử lý thành công</dd></div>
              <div><dt>Chỉ số võng mạc</dt><dd>Có lý do khi chưa đo được</dd></div>
              <div><dt>Thẩm định</dt><dd>Trạng thái riêng của bác sĩ</dd></div>
            </dl>
          </div>
        </section>

        <section className="aura-professional" id="bac-si" aria-labelledby="doctor-title">
          <div className="aura-section aura-wrap aura-professional-grid">
            <div data-reveal><p className="aura-kicker">Dành cho bác sĩ</p><h2 id="doctor-title">Thẩm định hồ sơ theo phạm vi được cấp.</h2><p>Xem ca được phân công, đối chiếu ảnh với kết quả hỗ trợ và cập nhật thẩm định trong cùng một không gian.</p><Link className="aura-button aura-button-light" to="/doctor/workspace">Mở không gian bác sĩ <Icon name="arrow" /></Link></div>
            <div className="aura-professional-features">
              <div><Icon name="scan" /><h3>Ảnh và lớp phủ</h3><p>Đối chiếu dữ liệu ảnh với thông tin do hệ thống phân tích.</p></div>
              <div><Icon name="chat" /><h3>Tư vấn và thông báo</h3><p>Theo dõi trao đổi và thông báo trong tài khoản được cấp quyền.</p></div>
              <div><Icon name="report" /><h3>Tiến độ và báo cáo</h3><p>Theo dõi lô ảnh và tải báo cáo khi hồ sơ cho phép.</p></div>
            </div>
          </div>
        </section>

        <section className="aura-section aura-wrap aura-editorial" id="bao-mat" data-reveal>
          <div><p className="aura-kicker"><Icon name="shield" /> Bảo mật và quyền riêng tư</p><h2>Hồ sơ chỉ mở trong phạm vi được cấp.</h2></div>
          <div><p>AURA kiểm tra quyền trước khi mở ảnh, kết quả và báo cáo. Khu vực công khai chỉ hiển thị nội dung giới thiệu và minh họa.</p><p>Đăng xuất khi dùng thiết bị chung và chỉ tải lên ảnh mà bạn được phép sử dụng.</p></div>
        </section>

        <section className="aura-faq" id="cau-hoi" aria-labelledby="faq-title">
          <div className="aura-section aura-wrap aura-editorial">
            <div><p className="aura-kicker">Hỏi đáp</p><h2 id="faq-title">Trước khi bắt đầu.</h2></div>
            <div className="aura-faq-list">{questions.map(([question, answer]) => <details key={question}><summary>{question}</summary><p>{answer}</p></details>)}</div>
          </div>
        </section>

        <section className="aura-section aura-wrap aura-final">
          <div><h2>Bạn đã có ảnh đáy mắt?</h2><p>Đăng nhập để gửi ảnh và theo dõi kết quả trong hồ sơ AURA.</p></div>
          <Link className="aura-button aura-button-primary" to="/upload">Bắt đầu phân tích <Icon name="arrow" /></Link>
        </section>
      </main>

      <footer className="aura-public-footer">
        <div className="aura-wrap"><Link className="aura-brand" to="/" aria-label="Trang chủ AURA"><span><Icon name="eye" /></span>AURA</Link><p>© 2026 AURA · Hệ thống hỗ trợ sàng lọc võng mạc</p><nav aria-label="Liên kết cuối trang"><a href="#bao-mat">Quyền riêng tư</a><a href="#cau-hoi">Hỏi đáp</a></nav></div>
      </footer>
    </div>
  )
}
