import assert from 'node:assert/strict'
import { createHash, X509Certificate } from 'node:crypto'
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join, resolve } from 'node:path'
import { chromium, expect } from '@playwright/test'

const origin = new URL(process.argv[2] ?? 'https://localhost:5450')
if (origin.protocol !== 'https:' || !['localhost', '127.0.0.1'].includes(origin.hostname)) {
  throw new Error('Run the recorder against the local HTTPS web profile.')
}
const output = resolve(process.argv[3] ?? '../../../docs/testing/sprint8-m5')
const args = []
if (process.env.AURA_LOOPBACK_CERT) {
  const certificate = new X509Certificate(await readFile(process.env.AURA_LOOPBACK_CERT))
  const key = certificate.publicKey.export({ type: 'spki', format: 'der' })
  args.push('--ignore-certificate-errors-spki-list=' + createHash('sha256').update(key).digest('base64'))
}
const browser = await chromium.launch({ channel: 'chrome', args })
const date = '2026-12-04T08:00:00Z'
const id = n => 'c1000000-0000-4000-8000-' + String(n).padStart(12, '0')
const [account, patient, clinic, batch, analysis, file, report, conversation] = Array.from({ length: 8 }, (_, i) => id(i + 1))
const order = id(9)
const images = new URL('../../../../data-assets/synthetic-fundus-smoke.png', import.meta.url)
const screens = resolve(output, 'screenshots')
await mkdir(screens, { recursive: true })

function fixturePdf() {
  const stream = 'BT /F1 18 Tf 45 250 Td (AURA TEST - Synthetic report) Tj ET'
  const objects = [
    '<< /Type /Catalog /Pages 2 0 R >>',
    '<< /Type /Pages /Kids [3 0 R] /Count 1 >>',
    '<< /Type /Page /Parent 2 0 R /MediaBox [0 0 420 300] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>',
    '<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>',
    '<< /Length ' + stream.length + ' >>\nstream\n' + stream + '\nendstream',
  ]
  let pdf = '%PDF-1.4\n'
  const entries = objects.map((object, index) => {
    const offset = String(pdf.length).padStart(10, '0')
    pdf += (index + 1) + ' 0 obj\n' + object + '\nendobj\n'
    return offset + ' 00000 n \n'
  })
  return Buffer.from(pdf + 'xref\n0 6\n0000000000 65535 f \n' + entries.join('') +
    'trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n' + pdf.length + '\n%%EOF\n')
}

async function publicEvidence() {
  const context = await browser.newContext({ baseURL: origin.href, ignoreHTTPSErrors: true, reducedMotion: 'reduce' })
  const metrics = []
  for (const [width, height] of [[1920, 1080], [1440, 900], [1366, 768], [768, 1024], [390, 844]]) {
    const page = await context.newPage()
    await page.setViewportSize({ width, height })
    const errors = []
    page.on('pageerror', error => errors.push(error.message))
    page.on('console', message => { if (message.type() === 'error') errors.push(message.text()) })
    await page.addInitScript(() => {
      new PerformanceObserver(list => {
        const entry = list.getEntries().at(-1)
        if (entry) window.auraLcp = Math.round(entry.startTime)
      }).observe({ type: 'largest-contentful-paint', buffered: true })
    })
    await page.goto('/')
    await expect(page.getByRole('heading', { name: 'Chủ động bảo vệ thị lực.' })).toBeVisible()
    await page.locator('.aura-hero-photo img').evaluate(img => img.decode())
    await page.waitForFunction(() => typeof window.auraLcp === 'number')
    const stats = await page.evaluate(() => ({
      overflow: document.documentElement.scrollWidth > innerWidth,
      path: location.pathname,
      video: document.querySelectorAll('video').length,
      lcpMs: window.auraLcp ?? null,
      transferBytes: performance.getEntriesByType('resource').reduce((sum, entry) => sum + entry.transferSize, 0),
      heroBytes: performance.getEntriesByType('resource').find(entry => entry.name.includes('retinal-exam'))?.encodedBodySize ?? null,
      invalidAnchors: [...document.querySelectorAll('a[href^="#"]')].filter(link => !document.getElementById(link.hash.slice(1))).length,
    }))
    assert.equal(stats.overflow, false)
    assert.equal(stats.invalidAnchors, 0)
    assert.equal(stats.path, '/')
    assert.equal(await page.evaluate(() => matchMedia('(prefers-reduced-motion: reduce)').matches), true)
    const name = width + 'x' + height
    await page.screenshot({ path: resolve(screens, 'after-' + name + '.jpg'), quality: 85 })
    if (width === 1440 || width === 390) {
      await page.screenshot({ path: resolve(screens, 'full-' + name + '.jpg'), quality: 78, fullPage: true })
    }
    await page.keyboard.press('Tab')
    await expect(page.getByRole('link', { name: 'Đến nội dung chính' })).toBeFocused()
    await page.keyboard.press('Enter')
    await expect(page.locator('main')).toBeFocused()
    const faq = page.getByText('Kết quả AI có phải là chẩn đoán?', { exact: true })
    await faq.press('Enter')
    await expect(faq.locator('..')).toHaveAttribute('open', '')
    if (width === 390) {
      await page.getByRole('link', { name: 'Bắt đầu phân tích' }).first().click()
      await expect(page).toHaveURL(/\/login$/)
      await expect(page.getByLabel('Email', { exact: true })).toBeVisible()
      await page.screenshot({ path: resolve(screens, 'login-390.jpg'), quality: 84 })
    }
    assert.deepEqual(errors, [])
    metrics.push({ viewport: name, ...stats, errors })
    await page.close()
  }

  const responseHeaders = async (path, method = 'GET') => {
    const response = await context.request.fetch(new URL(path, origin).href, { method })
    const headers = response.headers()
    return { status: response.status(), cache: headers['cache-control'], mime: headers['content-type'],
      scope: headers['service-worker-allowed'] ?? null, hsts: Boolean(headers['strict-transport-security']) }
  }
  const deep = await responseHeaders('/analyses/' + analysis)
  const sw = await responseHeaders('/firebase-messaging-sw.js')
  const api = await responseHeaders('/api/v1/reports/' + report + '/content')
  const hub = await responseHeaders('/hubs/consultations/negotiate?negotiateVersion=1', 'POST')
  const missing = await responseHeaders('/assets/sprint8-missing.js')
  const page = await context.newPage()
  await page.goto('/')
  const assets = await page.locator('script[type="module"][src]').first().getAttribute('src')
  const staticAsset = await responseHeaders(assets)
  const registrations = await page.evaluate(async () => {
    const worker = await navigator.serviceWorker.register('/firebase-messaging-sw.js', { scope: '/firebase-messaging-scope/' })
    return { scope: new URL(worker.scope).pathname, caches: await caches.keys(),
      mockWorker: (await navigator.serviceWorker.getRegistrations()).some(item => item.active?.scriptURL.includes('mockServiceWorker')) }
  })
  assert.equal(deep.status, 200)
  assert.equal(deep.cache, 'no-store')
  assert.match(deep.mime, /text\/html/)
  assert.equal(deep.hsts, true)
  assert.equal(sw.status, 200)
  assert.match(sw.mime, /javascript/)
  assert.equal(sw.scope, '/firebase-messaging-scope/')
  assert.equal(sw.cache, 'no-store')
  assert.equal(registrations.scope, sw.scope)
  assert.equal(registrations.mockWorker, false)
  assert.deepEqual(registrations.caches, [])
  assert.equal(api.status, 401)
  assert.equal(hub.status, 401)
  assert.equal(api.cache, 'no-store')
  assert.equal(hub.cache, 'no-store')
  assert.equal(missing.status, 404)
  assert.match(staticAsset.cache, /immutable/)
  await page.goto('/analyses/' + analysis)
  await expect(page).toHaveURL(/\/login$/)
  await writeFile(resolve(output, 'loopback-checks.json'), JSON.stringify({ origin: origin.origin, metrics,
    deep, sw, api, hub, missing, staticAsset, registrations }, null, 2) + '\n')
  await context.close()
}

async function syntheticDemo() {
  const dir = await mkdtemp(join(tmpdir(), 'aura-w8-'))
  const context = await browser.newContext({ baseURL: origin.href, ignoreHTTPSErrors: true, reducedMotion: 'reduce',
    serviceWorkers: 'block', viewport: { width: 1366, height: 768 }, recordVideo: {
      dir, size: { width: 1366, height: 768 },
    } })
  const page = await context.newPage()
  await page.addInitScript(() => {
    document.addEventListener('DOMContentLoaded', () => {
      const badge = document.createElement('div')
      badge.id = 'w8-recording-caption'
      badge.style.cssText = 'position:fixed;z-index:5000;right:14px;bottom:14px;padding:10px 16px;background:#103d37;color:#fff;border:1px solid #c7e7d9;border-radius:7px;box-shadow:0 3px 15px #102c3144;font:700 15px Segoe UI,sans-serif;pointer-events:none'
      badge.textContent = 'TEST · Dữ liệu tổng hợp'
      document.body.append(badge)
    })
  })

  const uid = 'aura-sprint8-synthetic'
  const email = 'demo@example.invalid'
  const encode = obj => Buffer.from(JSON.stringify(obj)).toString('base64url')
  const token = encode({ alg: 'none' }) + '.' + encode({ sub: uid, iat: Math.floor(Date.now() / 1000),
    exp: Math.floor(Date.now() / 1000) + 3600, firebase: { sign_in_provider: 'password' } }) + '.fixture'
  await context.route('https://identitytoolkit.googleapis.com/**', route => {
    const headers = { 'access-control-allow-origin': '*', 'access-control-allow-headers': '*' }
    if (route.request().method() === 'OPTIONS') return route.fulfill({ status: 204, headers })
    const lookup = new URL(route.request().url()).pathname.endsWith('accounts:lookup')
    return route.fulfill({ headers, json: lookup ? { users: [{ localId: uid, email, emailVerified: true }] } :
      { localId: uid, email, idToken: token, refreshToken: 'synthetic-only', expiresIn: '3600', registered: true } })
  })
  await context.route('https://securetoken.googleapis.com/**', route => route.abort())
  const png = await readFile(images)
  let items = []
  let analysisId = analysis
  let role = ['PATIENT', 'DOCTOR', 'CLINIC']
  let progressReads = 0
  let paid = false
  const inventory = () => ({ batchId: batch, statusUrl: '/api/v1/batches/' + batch, createdAt: date, items, status: 'UPLOADING' })
  const detail = () => ({ analysisId, batchId: batch, patientId: patient, processingStatus: 'COMPLETED',
    reviewStatus: 'PENDING', reviewVersion: 1, createdAt: date, updatedAt: date, image: { fileId: file, kind: 'original' },
    result: { version: 1, riskAvailable: false, riskLevel: null, riskScore: null, confidenceScore: null,
      isMock: true, annotations: [], indicators: [], metrics: { avRatio: null }, warnings: [],
      modelVersion: 'synthetic-model', configVersion: 'synthetic-config', thresholdVersion: 'synthetic-threshold',
      limitations: 'Chỉ số chưa đo được trong dữ liệu tổng hợp.',
      disclaimer: 'Dữ liệu tổng hợp để kiểm thử giao diện.' } })
  const chat = () => ({ conversationId: conversation, analysisId, clinicContextId: clinic, status: 'OPEN', unreadCount: 0 })
  const root = '/api/v1/analysis-upload-batches'
  const messages = [{
    messageId: id(15), clientMessageId: id(16), conversationId: conversation, senderAccountId: id(20),
    text: 'Chào bạn, hồ sơ tổng hợp đã được mở để kiểm thử luồng tư vấn.',
    sentAt: date, deliveryState: 'PERSISTED',
  }]
  await context.route('**/api/v1/**', route => {
    const request = route.request()
    const path = new URL(request.url()).pathname
    const method = request.method()
    const ok = (json, status = 200) => route.fulfill({ status, json })
    const isPublic = path === '/api/v1/billing/packages'
    if (!isPublic && request.headers().authorization !== 'Bearer ' + token) return ok({ error: { code: 'ERR_FORBIDDEN' } }, 403)
    if (path.endsWith('/identity/bootstrap')) return ok({ accountId: account, firebaseUid: uid, roles: role,
      accountStatus: 'ACTIVE', profileProvisioningStatus: 'READY' })
    if (path.endsWith('/profiles/me')) return ok({ accountId: account, patientId: patient, personalTenantId: id(25),
      displayName: 'Hồ sơ tổng hợp', profileVersion: 1, email })
    if (path === '/api/v1/clinics') return ok({ items: [{ clinicId: clinic, clinicName: 'Phòng khám tổng hợp', status: 'ACTIVE', role: 'CLINIC_ADMIN' }] })
    if (path === '/api/v1/clinics/' + clinic + '/patients') return ok({ items: [], nextCursor: null })
    if (path === root && method === 'POST') {
      items = request.postDataJSON().items.map(item => ({ ...item, uploadStatus: 'DECLARED' }))
      analysisId = items[0].itemId
      return ok(inventory(), 201)
    }
    if (path.startsWith(root + '/' + batch + '/items/') && method === 'PUT') {
      const item = items.find(entry => entry.itemId === path.split('/').at(-1))
      item.uploadStatus = 'STAGED'
      return ok(item)
    }
    if (path === root + '/' + batch + '/finalize') {
      return ok({ ...inventory(), items: items.map(item => ({ analysisId: item.itemId, fileName: item.fileName, processingStatus: 'QUEUED' })) }, 202)
    }
    if (path === root + '/' + batch) return ok(inventory())
    if (path === '/api/v1/batches/' + batch) {
      const done = ++progressReads >= 2
      return ok({ batchId: batch, createdAt: date, batchStatus: done ? 'COMPLETED' : 'IN_PROGRESS',
        items: [{ analysisId, fileName: 'synthetic-fundus-smoke.png', processingStatus: done ? 'COMPLETED' : 'PROCESSING', reviewStatus: 'PENDING' }],
        summary: { total: 1, active: done ? 0 : 1, succeeded: done ? 1 : 0, failed: 0, duplicate: 0 } })
    }
    if (path.endsWith('/reports') && method === 'POST') return ok({ reportId: report, format: 'pdf',
      downloadUrl: '/api/v1/reports/' + report + '/content',
      expiresAt: new Date(Date.now() + 60_000).toISOString() }, 201)
    if (path.includes('/reports/') && path.endsWith('/content')) return route.fulfill({ contentType: 'application/pdf', body: fixturePdf() })
    if (path.endsWith('/worklist')) return ok({ items: [detail()] })
    if (path === '/api/v1/analyses/' + analysisId || path.startsWith('/api/v1/doctor/')) return ok(detail())
    if (path.includes('/files/') && path.endsWith('/access')) {
      const url = new URL(request.url())
      url.pathname = path.replace(/access$/, 'content')
      return ok({ url: url.pathname + url.search, expiresAt: new Date(Date.now() + 60_000).toISOString() })
    }
    if (path.includes('/files/') && path.endsWith('/content')) return route.fulfill({ contentType: 'image/png', body: png })
    if (path === '/api/v1/billing/packages') return ok({ data: [{ id: 1, name: 'Gói kiểm thử', price: 1000, credits: 10,
      priceVersionId: id(21), currency: 'VND', version: 1 }], source: 'legacy', cacheHit: false, ttlSeconds: 60, databaseReadCount: 1 })
    if (path === '/api/v1/billing/orders' && method === 'POST') return ok({ orderId: order, packageName: 'Gói kiểm thử',
      priceVersionId: id(21), status: 'PENDING', amount: 1000, currency: 'VND', credits: 10,
      paymentUrl: '', createdAt: date }, 201)
    if (path === '/api/v1/billing/orders/' + order) return ok({ id: order, billingOwnerType: 'CLINIC', billingOwnerId: clinic,
      packageNameSnapshot: 'Gói kiểm thử', priceAmountSnapshot: 1000, currencyCodeSnapshot: 'VND',
      creditsSnapshot: 10, environment: 'TEST', status: paid ? 'COMPLETED' : 'PENDING' })
    if (path === '/api/v1/billing/sandbox/pay') {
      paid = true
      return ok({ orderId: order, transactionId: 'synthetic-transaction', status: 'COMPLETED', message: '',
        creditsAdded: 10, balanceAfter: 10, replayed: false })
    }
    if (path.startsWith('/api/v1/billing/wallets/')) return ok({ ownerType: path.split('/').at(-2), ownerId: path.split('/').at(-1),
      environment: 'TEST', balance: paid ? 10 : 0 })
    if (path.endsWith('/notifications/inbox')) return ok({ items: [], nextCursor: null })
    if (path.endsWith('/notifications/inbox/unread-count')) return ok({ unreadCount: 0 })
    if (path === '/api/v1/consultations') return ok({ items: [chat()], nextCursor: null })
    if (path.endsWith('/messages')) return ok({ items: messages, nextBeforeId: null })
    if (path.startsWith('/api/v1/consultations/')) return ok(chat())
    if (path.startsWith('/api/v1/admin/')) return ok({ items: [], nextCursor: null })
    return ok({ error: { code: 'ERR_NOT_FOUND' } }, 404)
  })

  const frame = value => JSON.stringify(value) + '\u001e'
  await context.route('**/hubs/consultations/negotiate?*', route => route.fulfill({ json: { negotiateVersion: 1,
    connectionId: 'fixture', connectionToken: 'fixture', availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text'] }] } }))
  await context.routeWebSocket(url => url.pathname === '/hubs/consultations', ws => ws.onMessage(raw => {
    for (const part of String(raw).split('\u001e').filter(Boolean)) {
      const invocation = JSON.parse(part)
      if (invocation.protocol === 'json') ws.send(frame({}))
      if (invocation.target === 'JoinConversation') ws.send(frame({ type: 3, invocationId: invocation.invocationId }))
    }
  }))

  async function chapter(title, heading, filename, pause = 2200) {
    await expect(page.getByRole('heading', { name: heading, exact: true })).toBeVisible()
    await page.locator('#w8-recording-caption').evaluate((element, text) => { element.textContent = text }, 'TEST · Dữ liệu tổng hợp · ' + title)
    if (filename) await page.screenshot({ path: resolve(screens, filename + '.jpg'), quality: 83 })
    // Recorded walkthrough pace.
    await new Promise(done => setTimeout(done, pause))
  }
  try {
    await page.goto('/')
    await chapter('Giới thiệu AURA', 'Chủ động bảo vệ thị lực.', null, 3100)
    await page.getByRole('link', { name: 'Đăng nhập', exact: true }).click()
    await page.getByLabel('Email', { exact: true }).fill(email)
    await page.getByLabel('Mật khẩu', { exact: true }).fill('fixture-only')
    await page.getByRole('button', { name: 'Đăng nhập bằng Email' }).click()
    await chapter('Hồ sơ bệnh nhân', 'Trang chủ AURA', 'patient-1366')
    await page.getByRole('link', { name: 'Mở trang tải ảnh' }).click()
    await page.getByLabel('Chọn ảnh võng mạc').setInputFiles({ name: 'synthetic-fundus-smoke.png', mimeType: 'image/png', buffer: png })
    await expect(page.getByRole('button', { name: 'Gửi ảnh phân tích' })).toBeEnabled()
    await page.getByRole('img', { name: 'Xem trước synthetic-fundus-smoke.png' }).evaluate(img => img.decode())
    await chapter('Gửi ảnh đáy mắt', 'AURA — Upload ảnh võng mạc', 'upload-1366')
    await page.getByRole('button', { name: 'Gửi ảnh phân tích' }).click()
    await expect(page.getByRole('heading', { name: 'Thông tin tiếp nhận' })).toBeVisible()
    await page.getByRole('link', { name: /Theo dõi tiến trình batch/ }).click()
    await chapter('Hàng đợi xử lý', 'Theo dõi batch ảnh võng mạc', 'queue-1366')
    await expect(page.getByRole('progressbar', { name: 'Tiến độ xử lý batch' })).toHaveAttribute('value', '100')
    await page.goto('/analyses/' + analysisId)
    await expect(page.getByRole('img', { name: 'Ảnh võng mạc gốc' })).toHaveAttribute('src', /^blob:/)
    await chapter('Kết quả AI hỗ trợ', 'Kết quả phân tích võng mạc', 'result-1366')
    const download = page.waitForEvent('download')
    await page.getByRole('button', { name: 'Tải PDF', exact: true }).click()
    const file = await download
    assert.match(file.suggestedFilename(), /\.pdf$/)
    assert.match((await readFile(await file.path())).toString(), /AURA TEST - Synthetic report/)
    await chapter('Tải báo cáo PDF được cấp quyền trong TEST', 'Kết quả phân tích võng mạc', 'report-1366')
    await page.goto('/doctor/workspace')
    await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(clinic)
    await page.getByRole('button', { name: 'Tải worklist' }).click()
    await page.getByRole('button', { name: 'Mở chi tiết' }).click()
    await chapter('Không gian bác sĩ', 'Kết luận của bác sĩ', 'doctor-1366')
    const doctorImage = page.getByRole('img', { name: 'Ảnh võng mạc gốc', exact: true }).first()
    await doctorImage.evaluate(img => img.decode())
    await doctorImage.scrollIntoViewIfNeeded()
    await chapter('Đối chiếu ảnh gốc trước khi thẩm định', 'Kết luận của bác sĩ', 'doctor-image-1366')
    await page.goto('/clinic-upload')
    await chapter('Upload theo lô cho phòng khám', 'Tải ảnh phòng khám', 'clinic-upload-1366', 1300)
    await page.goto('/billing/packages')
    await expect(page.getByText('Gói kiểm thử', { exact: true })).toBeVisible()
    await chapter('Danh mục Billing Sandbox', 'Mua gói khám', 'billing-1366')
    await page.getByRole('radio', { name: 'Ví tổ chức' }).check()
    await page.getByRole('button', { name: 'Mua gói', exact: true }).click()
    await page.getByRole('button', { name: 'Thanh toán thành công (Sandbox)' }).click()
    await chapter('Xác nhận giao dịch Sandbox', 'Thanh toán đã được backend xác nhận', 'sandbox-1366')
    await page.goto('/consultations/' + conversation)
    await expect(page.getByText(messages[0].text, { exact: true })).toBeVisible()
    await chapter('Hội thoại tư vấn (WebSocket giả lập)', 'Tư vấn', 'chat-1366')
    await page.goto('/notifications')
    await chapter('Hộp thư thông báo', 'Hộp thư thông báo', 'notifications-1366', 900)
    await page.goto('/profile')
    await chapter('Hồ sơ cá nhân', 'Hồ sơ cá nhân', 'profile-1366', 900)
    role = ['SYSTEM_ADMIN']
    await page.reload()
    await page.goto('/admin/dashboard')
    await chapter('Quản trị hệ thống', 'Quản trị hệ thống', 'admin-1366', 900)
    await page.goto('/about')
    await chapter('Theo dõi kết quả và trao đổi với bác sĩ', 'Chủ động bảo vệ thị lực.', null, 3500)
    const video = page.video()
    await context.close()
    await video.saveAs(resolve(output, 'aura-demo-test.webm'))
    await rm(await video.path())
  } catch (error) {
    await page.screenshot({ path: resolve(dir, 'capture-error.png') })
    console.error('Recording diagnostics: ' + dir)
    await context.close()
    throw error
  }
}

try {
  if (process.env.AURA_CAPTURE_ONLY !== 'demo') await publicEvidence()
  if (process.env.AURA_CAPTURE_ONLY !== 'public') await syntheticDemo()
} finally {
  await browser.close()
}
