import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import heroOptics from '../assets/hero-retinal-optics.jpg'
import doctorReview from '../assets/doctor-clinical-review.jpg'
import AuraIcon, { type AuraIconName } from '../components/common/AuraIcons'
import './HomePage.css'

const journeySteps: { icon: AuraIconName; num: string; title: string; detail: string }[] = [
  {
    icon: 'upload',
    num: '01',
    title: 'Gửi ảnh đáy mắt chuẩn FUNDUS',
    detail: 'Đăng nhập hồ sơ cá nhân hoặc phòng khám, tải ảnh chụp đáy mắt JPG/PNG và chọn đúng bên mắt cần theo dõi.',
  },
  {
    icon: 'cpu',
    num: '02',
    title: 'Kiểm tra chất lượng & phân tích',
    detail: 'Hệ thống kiểm tra chất lượng đầu vào, theo dõi trạng thái xử lý thực tế theo thời gian thực và báo rõ nếu ảnh chưa đạt chuẩn.',
  },
  {
    icon: 'layers',
    num: '03',
    title: 'Đọc kết quả minh bạch từng lớp',
    detail: 'Quan sát ảnh võng mạc gốc, lớp phủ mạch máu, tỷ số AVR khi đo được và cảnh báo giới hạn mô hình tách biệt rõ ràng.',
  },
  {
    icon: 'stethoscope',
    num: '04',
    title: 'Chủ động trao đổi cùng bác sĩ',
    detail: 'Theo dõi trạng thái thẩm định chuyên môn, tải báo cáo PDF và nhắn tin tư vấn trực tiếp trong phạm vi được cấp quyền.',
  },
]

const retinalSignals = [
  {
    title: 'Diễn tiến âm thầm ở giai đoạn sớm',
    body: 'Nhiều biến đổi vi mạch võng mạc liên quan đến đái tháo đường và tăng huyết áp xuất hiện trước khi thị lực có dấu hiệu suy giảm rõ rệt.',
  },
  {
    title: 'Ghi nhận nhất quán qua từng lần khám',
    body: 'Lưu trữ có hệ thống ảnh đáy mắt, phiên bản phân tích và ghi chú bác sĩ giúp việc so sánh theo thời gian minh bạch và thuận tiện hơn.',
  },
  {
    title: 'Cầu nối giữa người bệnh và chuyên khoa',
    body: 'Thông tin sàng lọc được tổ chức rõ ràng, giúp bạn chuẩn bị câu hỏi và chủ động trao đổi với bác sĩ nhãn khoa kịp thời.',
  },
]

const capabilityCards: { icon: AuraIconName; title: string; detail: string }[] = [
  {
    icon: 'eye',
    title: 'Ảnh gốc & lớp phủ mạch máu',
    detail: 'Đối chiếu trực quan ảnh đáy mắt gốc với phân vùng mạch máu và phân biệt động mạch – tĩnh mạch khi xử lý hoàn tất.',
  },
  {
    icon: 'activity',
    title: 'Chỉ số minh bạch, không suy diễn',
    detail: 'Hiển thị tỷ số AVR, mật độ mạch hoặc độ ngoằn ngoèo khi có dữ liệu; khi không đo được luôn hiển thị lý do cụ thể thay vì gán bằng 0.',
  },
  {
    icon: 'stethoscope',
    title: 'Tách biệt AI và thẩm định bác sĩ',
    detail: 'Kết quả phân tích nghiên cứu từ AI và kết luận lâm sàng của bác sĩ luôn được phân tách rõ ràng, không tự động duyệt thay chuyên gia.',
  },
  {
    icon: 'shield',
    title: 'Kiểm soát quyền theo hồ sơ',
    detail: 'Mọi tệp ảnh, báo cáo PDF và cuộc trò chuyện đều yêu cầu xác thực phiên hiện hành và kiểm tra quyền sở hữu phía máy chủ.',
  },
]

const questions = [
  [
    'Tôi cần chuẩn bị ảnh gì?',
    'AURA nhận ảnh chụp đáy mắt (FUNDUS) định dạng JPG hoặc PNG từ thiết bị chụp võng mạc chuyên dụng. Ảnh chụp mắt thông thường bằng điện thoại hoặc ảnh OCT không phù hợp với phạm vi hiện tại.',
  ],
  [
    'Kết quả AI có phải là chẩn đoán?',
    'Kết quả AI là thông tin hỗ trợ sàng lọc. Bác sĩ nhãn khoa cần kết hợp kết quả với thăm khám và thông tin lâm sàng trước khi đưa ra chẩn đoán.',
  ],
  [
    'Vì sao một số chỉ số chưa có kết quả?',
    'AURA hiển thị trạng thái và lý do khi hệ thống chưa đo được một chỉ số (ví dụ thiếu vùng mạch chuẩn). Chất lượng ảnh và phạm vi của mô hình có thể ảnh hưởng đến kết quả; thiếu chỉ số không đồng nghĩa nguy cơ thấp.',
  ],
  [
    'Ai có thể xem ảnh và báo cáo của tôi?',
    'Bạn cần đăng nhập để sử dụng hồ sơ cá nhân. Quyền đọc ảnh, kết quả và báo cáo được kiểm tra theo tài khoản và phạm vi phòng khám được cấp qua đường dẫn riêng tư có thời hạn.',
  ],
  [
    'Tôi có thể thanh toán thật qua AURA không?',
    'Thanh toán trong phiên bản này chạy ở môi trường Sandbox để thử nghiệm luồng mua gói credit và đối soát đơn hàng, không phát sinh giao dịch tài chính thật.',
  ],
] as const

export default function HomePage() {
  const page = useRef<HTMLDivElement>(null)
  const videoRef = useRef<HTMLVideoElement>(null)
  const [motionPaused, setMotionPaused] = useState(() =>
    typeof window !== 'undefined' && typeof window.matchMedia === 'function'
      ? window.matchMedia('(prefers-reduced-motion: reduce)').matches
      : false,
  )

  useEffect(() => {
    const video = videoRef.current
    if (!video) return
    if (motionPaused) {
      if (typeof video.pause === 'function') video.pause()
    } else if (typeof video.play === 'function') {
      const result = video.play()
      if (result && typeof result.catch === 'function') {
        void result.catch(() => {
          // Autoplay may be blocked by browser policy; poster fallback remains visible.
        })
      }
    }
  }, [motionPaused])

  useEffect(() => {
    if (
      typeof window === 'undefined' ||
      !('IntersectionObserver' in window) ||
      (typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches)
    ) {
      return
    }
    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          if (!entry.isIntersecting) continue
          entry.target.classList.add('aura-reveal')
          observer.unobserve(entry.target)
        }
      },
      { threshold: 0.1 },
    )
    page.current?.querySelectorAll('[data-reveal]').forEach((item) => observer.observe(item))
    return () => observer.disconnect()
  }, [])

  return (
    <div className="aura-public" ref={page}>
      <a className="aura-skip" href="#noi-dung">
        Đến nội dung chính
      </a>

      <header className="aura-public-header">
        <div className="aura-wrap aura-public-nav">
          <Link className="aura-brand" to="/about" aria-label="Giới thiệu AURA">
            <span className="aura-brand-orb">
              <AuraIcon name="eye" size={20} />
            </span>
            <span>AURA</span>
          </Link>

          <nav aria-label="Điều hướng giới thiệu">
            <a href="#tong-quan">Sức khỏe võng mạc</a>
            <a href="#giai-phap">Giải pháp</a>
            <a href="#quy-trinh">Quy trình</a>
            <a href="#bac-si">Dành cho bác sĩ</a>
            <a href="#cau-hoi">Hỏi đáp</a>
          </nav>

          <div className="aura-nav-actions">
            <Link className="aura-button aura-button-outline" to="/login">
              Đăng nhập <AuraIcon name="arrowRight" size={16} />
            </Link>
          </div>
        </div>
      </header>

      <main id="noi-dung" tabIndex={-1}>
        {/* Hero Section */}
        <section className="aura-hero-band" aria-labelledby="aura-hero-title">
          <div className="aura-wrap aura-hero">
            <div className="aura-hero-copy">
              <p className="aura-kicker">
                <span className="aura-kicker-dot" aria-hidden="true" />
                Sàng lọc sức khỏe võng mạc · FUNDUS
              </p>
              <h1 id="aura-hero-title">Chủ động bảo vệ thị lực.</h1>
              <p className="aura-hero-lead">
                AURA hỗ trợ phân tích ảnh chụp đáy mắt bằng AI nghiên cứu, theo dõi tiến trình minh bạch và kết nối trực tiếp với bác sĩ nhãn khoa trong hồ sơ riêng tư.
              </p>
              <div className="aura-actions">
                <Link className="aura-button aura-button-primary" to="/upload">
                  Bắt đầu phân tích <AuraIcon name="arrowRight" size={18} />
                </Link>
                <a className="aura-button aura-button-text" href="#tong-quan">
                  Khám phá AURA <AuraIcon name="arrowDown" size={18} />
                </a>
              </div>
              <dl className="aura-hero-facts" aria-label="Nguyên tắc hoạt động">
                <div>
                  <dt>Đầu vào chuẩn</dt>
                  <dd>Ảnh đáy mắt FUNDUS</dd>
                </div>
                <div>
                  <dt>Minh bạch chuyên môn</dt>
                  <dd>Tách biệt AI &amp; bác sĩ</dd>
                </div>
                <div>
                  <dt>Kiểm soát quyền</dt>
                  <dd>Phân quyền theo hồ sơ</dd>
                </div>
              </dl>
            </div>

            <figure className="aura-hero-stage">
              <div className="aura-hero-media">
                {motionPaused ? (
                  <img
                    src={heroOptics}
                    width="1408"
                    height="768"
                    fetchPriority="high"
                    alt="Thiết bị chụp ảnh đáy mắt hiện đại trong phòng khám nhãn khoa"
                  />
                ) : (
                  <video
                    ref={videoRef}
                    className="aura-hero-video"
                    autoPlay
                    muted
                    loop
                    playsInline
                    preload="metadata"
                    poster={heroOptics}
                    aria-label="Video nền minh họa quang học thiết bị chụp đáy mắt"
                  >
                    <source src="/media/retinal-ambient.webm" type="video/webm" />
                    <img
                      src={heroOptics}
                      alt="Thiết bị chụp ảnh đáy mắt hiện đại trong phòng khám nhãn khoa"
                    />
                  </video>
                )}
                <button
                  type="button"
                  className="aura-motion-toggle"
                  aria-pressed={motionPaused}
                  onClick={() => setMotionPaused((paused) => !paused)}
                >
                  <AuraIcon name={motionPaused ? 'play' : 'pause'} size={14} />
                  <span>{motionPaused ? 'Phát chuyển động' : 'Dừng chuyển động'}</span>
                </button>
              </div>
              <figcaption>
                <AuraIcon name="eye" size={16} />
                <span>Thiết bị chụp đáy mắt · Hình ảnh &amp; chuyển động minh họa</span>
              </figcaption>
            </figure>
          </div>
        </section>

        {/* Assurance Strip */}
        <div className="aura-assurance">
          <div className="aura-wrap aura-assurance-grid">
            <a href="#quy-trinh">
              <span className="aura-assurance-icon">
                <AuraIcon name="upload" size={20} />
              </span>
              <span>
                <strong>Từ ảnh đáy mắt</strong>
                <small>Gửi ảnh, kiểm tra chất lượng và theo dõi từng bước</small>
              </span>
            </a>
            <a href="#bac-si">
              <span className="aura-assurance-icon">
                <AuraIcon name="chat" size={20} />
              </span>
              <span>
                <strong>Bác sĩ thẩm định</strong>
                <small>Đối chiếu ảnh và trao đổi trong hồ sơ được cấp quyền</small>
              </span>
            </a>
            <a href="#bao-mat">
              <span className="aura-assurance-icon">
                <AuraIcon name="shield" size={20} />
              </span>
              <span>
                <strong>Hồ sơ riêng tư</strong>
                <small>Tệp ảnh và báo cáo cấp quyền riêng tư có thời hạn</small>
              </span>
            </a>
          </div>
        </div>

        {/* Awareness: Understanding Retinal Health */}
        <section className="aura-section aura-wrap" id="tong-quan" data-reveal>
          <div className="aura-editorial">
            <div className="aura-editorial-lead">
              <p className="aura-kicker">Nhận thức sức khỏe đôi mắt</p>
              <h2>Sức khỏe thị lực bắt đầu từ võng mạc.</h2>
              <p>
                Võng mạc nằm ở đáy mắt, nơi hệ thống vi mạch nuôi dưỡng tế bào tiếp nhận ánh sáng. Những thay đổi sớm ở vi mạch võng mạc thường không gây đau hay mờ mắt ngay lập tức.
              </p>
              <a
                className="aura-source"
                href="https://www.mayoclinic.org/diseases-conditions/diabetic-retinopathy/symptoms-causes/syc-20371611"
                target="_blank"
                rel="noreferrer"
              >
                Tìm hiểu về bệnh võng mạc tại Mayo Clinic <AuraIcon name="external" size={15} />
              </a>
            </div>
            <div className="aura-signal-list">
              {retinalSignals.map((item) => (
                <article key={item.title} className="aura-signal-card">
                  <h3>{item.title}</h3>
                  <p>{item.body}</p>
                </article>
              ))}
            </div>
          </div>
        </section>

        {/* Solution & Capabilities */}
        <section className="aura-section-tint" id="giai-phap" aria-labelledby="solution-title">
          <div className="aura-section aura-wrap">
            <div className="aura-result" data-reveal>
              <div>
                <p className="aura-kicker">Giải pháp AURA</p>
                <h2 id="solution-title">Đọc rõ từng lớp của kết quả phân tích.</h2>
                <p>
                  Thay vì một con số mơ hồ, AURA tổ chức kết quả theo cấu trúc rõ ràng: ảnh đáy mắt gốc, lớp phủ phân vùng mạch máu khi xử lý thành công, chỉ số AVR kèm lý do nếu chưa đo được, và trạng thái thẩm định riêng của bác sĩ.
                </p>
                <p className="aura-clinical">
                  <AuraIcon name="info" size={20} />
                  <span>
                    Kết quả AI dùng để tham khảo khi sàng lọc và nghiên cứu. Bác sĩ nhãn khoa đưa ra chẩn đoán dựa trên thăm khám lâm sàng.
                  </span>
                </p>
              </div>

              <div className="aura-preview" aria-label="Minh họa cấu trúc kết quả">
                <div className="aura-preview-heading">
                  <AuraIcon name="fileText" size={19} />
                  <strong>Cấu trúc hồ sơ kết quả</strong>
                  <span>Minh họa</span>
                </div>
                <dl>
                  <div>
                    <dt>Ảnh đầu vào</dt>
                    <dd>Ảnh đáy mắt chuẩn FUNDUS (JPG/PNG)</dd>
                  </div>
                  <div>
                    <dt>Lớp phủ mạch máu</dt>
                    <dd>Hiển thị tách lớp khi xử lý thành công</dd>
                  </div>
                  <div>
                    <dt>Chỉ số võng mạc (AVR)</dt>
                    <dd>Trình bày số đo thực hoặc nêu rõ lý do chưa đo được</dd>
                  </div>
                  <div>
                    <dt>Giải thích mô hình</dt>
                    <dd>Bản đồ Grad-CAM hiển thị riêng khung tọa độ</dd>
                  </div>
                  <div>
                    <dt>Thẩm định bác sĩ</dt>
                    <dd>Trạng thái và ghi chú chuyên khoa tách biệt với AI</dd>
                  </div>
                </dl>
              </div>
            </div>

            <div className="aura-cap-grid" data-reveal>
              {capabilityCards.map((card) => (
                <article key={card.title} className="aura-cap-card">
                  <span className="aura-cap-icon">
                    <AuraIcon name={card.icon} size={20} />
                  </span>
                  <h3>{card.title}</h3>
                  <p>{card.detail}</p>
                </article>
              ))}
            </div>
          </div>
        </section>

        {/* Screening Workflow */}
        <section className="aura-section aura-wrap" id="quy-trinh" aria-labelledby="workflow-title">
          <div className="aura-section-intro" data-reveal>
            <p className="aura-kicker">Quy trình sàng lọc</p>
            <h2 id="workflow-title">Từ ảnh đáy mắt đến trao đổi cùng bác sĩ</h2>
            <p>Mỗi bước đều lưu trạng thái trên máy chủ để bạn dễ dàng theo dõi mà không lo mất dữ liệu khi tải lại trang.</p>
          </div>
          <ol className="aura-steps" data-reveal>
            {journeySteps.map((step) => (
              <li key={step.num}>
                <div className="aura-step-top">
                  <span className="aura-step-icon">
                    <AuraIcon name={step.icon} size={20} />
                  </span>
                  <span className="aura-step-num">{step.num}</span>
                </div>
                <h3>{step.title}</h3>
                <p>{step.detail}</p>
              </li>
            ))}
          </ol>
        </section>

        {/* Clinical Workspace for Doctors & Clinics */}
        <section className="aura-professional" id="bac-si" aria-labelledby="doctor-title">
          <div className="aura-section aura-wrap aura-professional-grid">
            <div data-reveal>
              <p className="aura-kicker">Dành cho bác sĩ &amp; cơ sở y tế</p>
              <h2 id="doctor-title">Không gian thẩm định chuyên môn theo đúng phạm vi được cấp.</h2>
              <p>
                Quản lý danh sách ca chụp theo từng phòng khám, phóng to và chồng lớp ảnh võng mạc với độ trong suốt tùy chỉnh, ghi nhận thẩm định có kiểm soát phiên bản và quản lý chiến dịch tầm soát.
              </p>
              <div className="aura-professional-features">
                <div>
                  <AuraIcon name="layers" size={20} />
                  <h3>Trình xem ảnh đa lớp</h3>
                  <p>Phóng to, xoay, kéo rê và so sánh song song ảnh gốc với lớp phủ mạch máu hoặc Grad-CAM.</p>
                </div>
                <div>
                  <AuraIcon name="users" size={20} />
                  <h3>Quản lý phòng khám &amp; chiến dịch</h3>
                  <p>Phân quyền rõ ràng giữa bác sĩ, nhân viên và quản trị viên cơ sở y tế trong từng tenant.</p>
                </div>
                <div>
                  <AuraIcon name="chat" size={20} />
                  <h3>Tư vấn &amp; báo cáo bảo mật</h3>
                  <p>Trao đổi trực tiếp với bệnh nhân thuộc phạm vi phân công và tải báo cáo PDF/CSV/ZIP.</p>
                </div>
              </div>
              <Link className="aura-button aura-button-light" to="/doctor/workspace">
                Mở không gian bác sĩ <AuraIcon name="arrowRight" size={18} />
              </Link>
            </div>

            <figure className="aura-doctor-photo" data-reveal>
              <img
                src={doctorReview}
                loading="lazy"
                width="1408"
                height="768"
                alt="Bác sĩ nhãn khoa xem ảnh võng mạc trên màn hình y khoa trong phòng khám"
              />
              <figcaption>Không gian thẩm định chuyên môn · Ảnh minh họa</figcaption>
            </figure>
          </div>
        </section>

        {/* Privacy & Governance */}
        <section className="aura-section aura-wrap aura-editorial" id="bao-mat" data-reveal>
          <div>
            <p className="aura-kicker">
              <AuraIcon name="shield" size={15} /> Bảo mật &amp; Quyền riêng tư
            </p>
            <h2>Dữ liệu y tế chỉ mở trong đúng phạm vi được cấp quyền.</h2>
          </div>
          <div className="aura-privacy-points">
            <p>
              AURA xác thực tài khoản và kiểm tra quyền sở hữu ở máy chủ trước khi trả về ảnh võng mạc, kết quả phân tích hay tệp báo cáo. Đường dẫn xem ảnh có thời hạn ngắn và không lưu công khai.
            </p>
            <p>
              Bạn luôn có quyền xem, cập nhật hồ sơ tự phục vụ hoặc gửi yêu cầu xuất dữ liệu cá nhân trực tiếp trong mục Hồ sơ cá nhân. Hãy đăng xuất khi sử dụng thiết bị dùng chung.
            </p>
          </div>
        </section>

        {/* FAQ */}
        <section className="aura-faq" id="cau-hoi" aria-labelledby="faq-title">
          <div className="aura-section aura-wrap aura-editorial">
            <div>
              <p className="aura-kicker">Hỏi đáp thường gặp</p>
              <h2 id="faq-title">Những điều cần biết trước khi bắt đầu.</h2>
              <p>Thông tin trung thực về phạm vi ảnh đầu vào, vai trò hỗ trợ của AI và môi trường thanh toán Sandbox.</p>
            </div>
            <div className="aura-faq-list">
              {questions.map(([question, answer]) => (
                <details key={question}>
                  <summary>{question}</summary>
                  <p>{answer}</p>
                </details>
              ))}
            </div>
          </div>
        </section>

        {/* Final CTA */}
        <section className="aura-section aura-wrap">
          <div className="aura-final" data-reveal>
            <div>
              <p className="aura-kicker">Chăm sóc chủ động</p>
              <h2>Bạn đã có ảnh chụp đáy mắt?</h2>
              <p>Đăng nhập để tải ảnh, theo dõi tiến trình xử lý và lưu giữ lịch sử sàng lọc võng mạc của bạn.</p>
            </div>
            <div className="aura-final-actions">
              <Link className="aura-button aura-button-primary" to="/upload">
                Bắt đầu phân tích <AuraIcon name="arrowRight" size={18} />
              </Link>
              <Link className="aura-button aura-button-outline" to="/login">
                Đăng nhập tài khoản
              </Link>
            </div>
          </div>
        </section>
      </main>

      <footer className="aura-public-footer">
        <div className="aura-wrap aura-footer-grid">
          <div className="aura-footer-brand">
            <Link className="aura-brand" to="/" aria-label="Trang chủ AURA">
              <span className="aura-brand-orb">
                <AuraIcon name="eye" size={18} />
              </span>
              <span>AURA</span>
            </Link>
            <p>
              Nền tảng hỗ trợ sàng lọc ảnh đáy mắt (FUNDUS), theo dõi tiến trình phân tích AI nghiên cứu và kết nối bác sĩ nhãn khoa.
            </p>
          </div>
          <div className="aura-footer-col">
            <h3>Khám phá</h3>
            <ul>
              <li><a href="#tong-quan">Sức khỏe võng mạc</a></li>
              <li><a href="#giai-phap">Giải pháp AURA</a></li>
              <li><a href="#quy-trinh">Quy trình sử dụng</a></li>
              <li><a href="#cau-hoi">Hỏi đáp</a></li>
            </ul>
          </div>
          <div className="aura-footer-col">
            <h3>Truy cập hệ thống</h3>
            <ul>
              <li><Link to="/login">Đăng nhập</Link></li>
              <li><Link to="/upload">Tải ảnh phân tích</Link></li>
              <li><Link to="/doctor/workspace">Không gian bác sĩ</Link></li>
              <li><a href="#bao-mat">Quyền riêng tư</a></li>
            </ul>
          </div>
          <div className="aura-footer-col">
            <h3>Lưu ý phạm vi</h3>
            <p className="aura-footer-note">
              Kết quả phân tích AI phục vụ mục đích hỗ trợ sàng lọc và nghiên cứu, không thay thế chẩn đoán lâm sàng. Thanh toán vận hành trên môi trường Sandbox.
            </p>
          </div>
        </div>
        <div className="aura-wrap aura-footer-bottom">
          <p>© 2026 AURA · Hệ thống hỗ trợ sàng lọc sức khỏe võng mạc</p>
          <nav aria-label="Liên kết cuối trang">
            <a href="#bao-mat">Quyền riêng tư</a>
            <a href="#cau-hoi">Hỏi đáp</a>
          </nav>
        </div>
      </footer>
    </div>
  )
}
