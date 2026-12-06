import { expect, test, type Page, type WebSocketRoute } from '@playwright/test'

/**
 * TC-W7-M6-04: Four-role End-to-End & Regression Contract Suite (SYNTHETIC FIXTURE).
 * Covers PATIENT, DOCTOR, CLINIC_ADMIN, and SYSTEM_ADMIN with positive controls before
 * negative controls, explicit synthetic labeling, measured/unavailable/LOW_QUALITY states,
 * 409 conflict, UNKNOWN recovery, replay deduplication, offline/F5, and access revocation.
 */
const id = (n: number) => `20000000-0000-4000-8000-${String(n).padStart(12, '0')}`
const clinicAlpha = id(10)
const clinicBeta = id(11)
const patientId = id(20)
const analysisMeasured = id(30)
const analysisLowQuality = id(31)
const batchId = id(40)
const reportId = id(50)
const conversationId = id(60)
const doctorId = id(70)
const fileOriginal = id(80)
const fileAnnotated = id(81)
const fileHeatmap = id(82)
const orderId = id(90)
const priceVersionId = id(91)

const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString('base64url')
const makeToken = (uid: string) =>
  `${encode({ alg: 'none' })}.${encode({
    sub: uid,
    iat: Math.floor(Date.now() / 1000),
    exp: Math.floor(Date.now() / 1000) + 3600,
    firebase: { sign_in_provider: 'password' },
  })}.synthetic-w7m604-fixture`

const syntheticPng = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==',
  'base64',
)
const syntheticPdf = Buffer.from('%PDF-1.4\n1 0 obj\n<<>>\nendobj\ntrailer\n<<>>\n%%EOF\n', 'latin1')

async function signInSyntheticRole(
  page: Page,
  options: {
    uid: string
    email: string
    accountId: string
    roles: string[]
    displayName: string
  },
) {
  const token = makeToken(options.uid)
  await page.route('https://identitytoolkit.googleapis.com/**', route => {
    const headers = { 'access-control-allow-origin': '*', 'access-control-allow-headers': '*' }
    if (route.request().method() === 'OPTIONS') return route.fulfill({ status: 204, headers })
    return route.fulfill({
      headers,
      json: new URL(route.request().url()).pathname.endsWith('accounts:lookup')
        ? { users: [{ localId: options.uid, email: options.email, emailVerified: true }] }
        : {
            localId: options.uid,
            email: options.email,
            idToken: token,
            refreshToken: 'synthetic-refresh',
            expiresIn: '3600',
            registered: true,
          },
    })
  })
  await page.route('https://securetoken.googleapis.com/**', route => route.abort())
  await page.route('**/api/v1/identity/bootstrap', route => {
    expect(route.request().headers().authorization).toBe(`Bearer ${token}`)
    return route.fulfill({
      json: {
        accountId: options.accountId,
        firebaseUid: options.uid,
        roles: options.roles,
        accountStatus: 'ACTIVE',
        profileProvisioningStatus: 'READY',
      },
    })
  })
  await page.route('**/api/v1/profiles/me', route => {
    expect(route.request().headers().authorization).toBe(`Bearer ${token}`)
    return route.fulfill({
      json: {
        accountId: options.accountId,
        patientId,
        personalTenantId: id(101),
        displayName: options.displayName,
        profileVersion: 1,
      },
    })
  })
  await page.route('**/api/v1/notifications/inbox/unread-count', route =>
    route.fulfill({ json: { unreadCount: 1 } }),
  )
  await page.route('**/api/v1/notifications/inbox?*', route =>
    route.fulfill({ json: { items: [], nextCursor: null } }),
  )
  await page.route(url => url.pathname === '/api/v1/consultations', route =>
    route.request().method() === 'GET'
      ? route.fulfill({ json: { items: [], nextCursor: null } })
      : route.fallback(),
  )
  await page.route(url => url.pathname === '/api/v1/clinics', route =>
    route.request().method() === 'GET'
      ? route.fulfill({ json: { items: [] } })
      : route.fallback(),
  )
  await page.route('**/api/v1/billing/wallets/ACCOUNT/**', route =>
    route.fulfill({ json: { ownerType: 'ACCOUNT', ownerId: options.accountId, environment: 'TEST', balance: 0 } }),
  )

  await page.goto('/login')
  await page.getByLabel('Email', { exact: true }).fill(options.email)
  await page.getByLabel('Mật khẩu', { exact: true }).fill('synthetic-w7m604-only')
  await page.getByRole('button', { name: 'Đăng nhập bằng Email' }).click()
  await expect(page).toHaveURL(/\/$/)
  return token
}

test('SYNTHETIC TC-W7-M6-04 [PATIENT]: measured AVR, PDF export, inbox/FCM deep-link, chat replay/offline, and 403/revoke controls', async ({ page }) => {
  const accountId = id(1)
  const token = await signInSyntheticRole(page, {
    uid: 'w7-patient-uid',
    email: 'synthetic-patient@example.invalid',
    accountId,
    roles: ['PATIENT'],
    displayName: 'Synthetic Patient W7',
  })

  let analysisAllowed = true
  let chatRevoked = false
  let unreadInbox = true
  const chatKeys: string[] = []
  let socket: WebSocketRoute | undefined
  const frame = (value: object) => JSON.stringify(value) + '\u001e'

  await page.route(url => url.pathname === '/hubs/consultations/negotiate', route => {
    expect(route.request().headers().authorization).toBe(`Bearer ${token}`)
    return route.fulfill({
      json: {
        negotiateVersion: 1,
        connectionId: 'w7-patient-conn',
        connectionToken: 'w7-patient-tok',
        availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text'] }],
      },
    })
  })
  await page.routeWebSocket('**/hubs/consultations**', ws => {
    socket = ws
    ws.onMessage(raw => {
      for (const part of String(raw).split('\u001e').filter(Boolean)) {
        const packet = JSON.parse(part) as { protocol?: string; target?: string; invocationId?: string }
        if (packet.protocol === 'json') ws.send(frame({}))
        else if (packet.target === 'JoinConversation' && packet.invocationId) {
          ws.send(frame({ type: 3, invocationId: packet.invocationId, result: null }))
        }
      }
    })
  })

  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname
    if (path === '/api/v1/identity/bootstrap' || path === '/api/v1/profiles/me' || path === '/api/v1/notifications/inbox/unread-count'
      || (request.method() === 'GET' && path.startsWith('/api/v1/billing/wallets/ACCOUNT/'))) {
      return route.fallback()
    }
    expect(request.headers().authorization).toBe(`Bearer ${token}`)

    if (request.method() === 'GET' && path === '/api/v1/clinics') {
      return route.fulfill({ json: { items: [] } })
    }
    if (path.startsWith('/api/v1/admin/') || path.startsWith('/api/v1/doctor/')) {
      return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN', message: 'Forbidden for PATIENT' } } })
    }
    if (path === `/api/v1/analyses/${analysisMeasured}`) {
      if (!analysisAllowed) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_ACCESS_REVOKED', message: 'Access revoked' } } })
      }
      return route.fulfill({
        json: {
          analysisId: analysisMeasured,
          batchId,
          patientId,
          processingStatus: 'COMPLETED',
          reviewStatus: 'PENDING',
          updatedAt: '2026-11-27T12:00:00Z',
          image: { fileId: fileOriginal, kind: 'original' },
          result: {
            resultId: id(300),
            version: 1,
            isMock: true,
            modelVersion: 'avr-v2-synthetic',
            configVersion: 'cfg-2026-11-27',
            thresholdVersion: 'thr-v2.0',
            riskAvailable: false,
            riskLevel: null,
            riskScore: null,
            confidenceScore: null,
            metrics: { avRatio: 0.68, craePx: 136, crvePx: 200 },
            indicators: [],
            annotations: [{ kind: 'annotated', fileId: fileAnnotated }],
            warnings: [],
            limitations: 'Synthetic V2 research output only; binary DR is not ICDR.',
            disclaimer: 'Synthetic fixture only; not clinical diagnosis.',
            research: {
              avr: {
                measurement_available: true,
                avr: 0.68,
                crae_px: 136,
                crve_px: 200,
                unavailable_reason: null,
                model_version: 'rrwnet-avr-v2',
                model_sha256: 'a'.repeat(64),
              },
              dr: {
                probability_dr: 0.21,
                model_version: 'resnet34-dr-v1',
                checkpoint_sha256: 'b'.repeat(64),
                gradcam_method: 'GRAD_CAM',
                gradcam_geometry: 'IMAGENET_CENTER_CROP_224',
              },
            },
          },
        },
      })
    }
    if (path.startsWith(`/api/v1/analyses/${analysisMeasured}/files/`)) {
      if (!analysisAllowed) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN' } } })
      }
      if (path.endsWith('/access')) {
        const fileId = path.split('/').at(-2)
        return route.fulfill({
          json: {
            url: `/api/v1/analyses/${analysisMeasured}/files/${fileId}/content`,
            expiresAt: new Date(Date.now() + 60_000).toISOString(),
          },
        })
      }
      if (path.endsWith('/content')) {
        return route.fulfill({ contentType: 'image/png', body: syntheticPng })
      }
    }
    if (path === `/api/v1/analyses/${analysisMeasured}/reports` && request.method() === 'POST') {
      return route.fulfill({
        status: 201,
        json: {
          reportId,
          format: 'pdf',
          downloadUrl: `/api/v1/reports/${reportId}/content`,
          expiresAt: new Date(Date.now() + 60_000).toISOString(),
        },
      })
    }
    if (path === `/api/v1/reports/${reportId}/content`) {
      return route.fulfill({
        status: 200,
        headers: { 'content-type': 'application/pdf' },
        body: syntheticPdf,
      })
    }
    if (path === '/api/v1/notifications/inbox') {
      return route.fulfill({
        json: {
          items: [
            {
              notificationId: id(601),
              eventId: id(602),
              type: 'CONSULTATION_MESSAGE',
              title: 'Tin nhắn tư vấn mới (generic non-PHI)',
              targetPath: `/consultations/${conversationId}`,
              analysisId: null,
              orderId: null,
              isRead: !unreadInbox,
              createdAt: '2026-11-27T12:05:00Z',
              readAt: unreadInbox ? null : '2026-11-27T12:05:30Z',
            },
          ],
          nextCursor: null,
        },
      })
    }
    if (path === `/api/v1/notifications/${id(601)}/read`) {
      unreadInbox = false
      return route.fulfill({ status: 200, json: { read: true } })
    }
    if (path === '/api/v1/consultations') {
      return route.fulfill({
        json: {
          items: chatRevoked
            ? []
            : [{ conversationId, analysisId: analysisMeasured, clinicContextId: clinicAlpha, status: 'OPEN', unreadCount: 0 }],
          nextCursor: null,
        },
      })
    }
    if (path === `/api/v1/consultations/${conversationId}/messages`) {
      if (chatRevoked) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_ACCESS_REVOKED' } } })
      }
      if (request.method() === 'POST') {
        const body = request.postDataJSON() as { clientMessageId: string; text: string }
        chatKeys.push(body.clientMessageId)
        if (chatKeys.length === 1) {
          return route.abort('failed')
        }
        expect(body.clientMessageId).toBe(chatKeys[0])
        const saved = {
          messageId: id(650),
          clientMessageId: body.clientMessageId,
          conversationId,
          senderAccountId: accountId,
          text: body.text,
          sentAt: '2026-11-27T12:06:00Z',
          deliveryState: 'PERSISTED',
        }
        socket?.send(frame({ type: 1, target: 'MessagePersisted', arguments: [{ ...saved, type: 'MessagePersisted' }] }))
        return route.fulfill({ json: saved })
      }
      return route.fulfill({
        json: {
          items: [
            {
              messageId: id(649),
              clientMessageId: id(648),
              conversationId,
              senderAccountId: doctorId,
              text: 'Bác sĩ đã tiếp nhận ca chụp tổng hợp',
              sentAt: '2026-11-27T12:04:00Z',
              deliveryState: 'PERSISTED',
            },
          ],
          nextBeforeId: null,
        },
      })
    }

    throw new Error(`Unexpected PATIENT synthetic request: ${request.method()} ${path}`)
  })

  // 1. Positive controls BEFORE negative controls
  await page.goto(`/analyses/${analysisMeasured}`)
  await expect(page.getByRole('heading', { name: 'Kết quả phân tích võng mạc' })).toBeVisible()
  await expect(page.getByText('Dữ liệu mô phỏng')).toBeVisible()
  await expect(page.getByRole('region', { name: 'Tỷ số động/tĩnh mạch (AVR)' })).toContainText('0.68')
  await expect(page.getByText(/không phân độ ICDR/i)).toBeVisible()
  await expect(page.getByRole('img', { name: 'Ảnh võng mạc gốc' })).toHaveAttribute('src', /^blob:/)

  // F5 reload keeps measured state via authoritative GET
  await page.reload()
  await expect(page.getByRole('region', { name: 'Tỷ số động/tĩnh mạch (AVR)' })).toContainText('0.68')

  // PDF report download (FR-7)
  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Tải PDF' }).click()
  const download = await downloadPromise
  expect(download.suggestedFilename()).toBe(`aura-${reportId}.pdf`)

  // Notification inbox + CONSULTATION_MESSAGE deep-link (FR-9, FR-10)
  await page.goto('/notifications')
  await expect(page.getByText('Tin nhắn tư vấn mới (generic non-PHI)')).toBeVisible()
  await page.getByRole('link', { name: 'Mở tư vấn' }).click()
  await expect(page).toHaveURL(new RegExp(`/consultations/${conversationId}$`))
  await expect(page.getByText('Bác sĩ đã tiếp nhận ca chụp tổng hợp')).toBeVisible()

  // Chat send -> error -> retry with same clientMessageId -> single persisted item (replay dedup)
  const composer = page.getByRole('textbox', { name: 'Tin nhắn', exact: true })
  await composer.fill('Câu hỏi tổng hợp từ bệnh nhân')
  await page.getByRole('button', { name: 'Gửi tin nhắn' }).click()
  await expect(page.getByRole('button', { name: 'Gửi lại tin này' })).toBeEnabled()
  await page.getByRole('button', { name: 'Gửi lại tin này' }).click()
  await expect(page.getByText('Câu hỏi tổng hợp từ bệnh nhân', { exact: true })).toHaveCount(1)

  // Offline/online recovery preserves composer draft
  await composer.fill('Bản nháp khi mất mạng')
  await page.evaluate(() => window.dispatchEvent(new Event('offline')))
  await expect(page.getByRole('button', { name: 'Gửi tin nhắn' })).toBeDisabled()
  await expect(composer).toHaveValue('Bản nháp khi mất mạng')
  await page.evaluate(() => window.dispatchEvent(new Event('online')))
  await expect(page.getByRole('button', { name: 'Gửi tin nhắn' })).toBeEnabled()

  // 2. Negative controls: role bounds & revocation wipe
  await page.goto('/admin')
  await expect(page.getByRole('heading', { name: /403 — Không có quyền truy cập/ })).toBeVisible()

  chatRevoked = true
  await page.goto(`/consultations/${conversationId}`)
  await expect(page.getByText(/403 · Không tìm thấy cuộc trò chuyện/)).toBeVisible()
  await expect(page.getByRole('list', { name: 'Tin nhắn đã lưu' })).toHaveCount(0)

  analysisAllowed = false
  await page.goto(`/analyses/${analysisMeasured}`)
  await expect(page.getByRole('alert')).toContainText(/không được truy cập|quyền/i)
  await expect(page.getByRole('img', { name: 'Ảnh võng mạc gốc' })).toHaveCount(0)
})

test('SYNTHETIC TC-W7-M6-04 [DOCTOR]: unavailable LOW_QUALITY invariant, review 201, 409 conflict, UNKNOWN recovery, revoke & cross-clinic', async ({ page }) => {
  const token = await signInSyntheticRole(page, {
    uid: 'w7-doctor-uid',
    email: 'synthetic-doctor@example.invalid',
    accountId: doctorId,
    roles: ['DOCTOR'],
    displayName: 'Synthetic Doctor W7',
  })

  const state = {
    reviewStatus: 'PENDING',
    reviewVersion: 1,
    reviewMode: 'ok' as 'ok' | 'conflict' | 'network_unknown' | 'revoked',
    reviewPosts: 0,
  }

  const lowQualityDetail = {
    analysisId: analysisLowQuality,
    batchId,
    patientId,
    processingStatus: 'COMPLETED',
    reviewStatus: state.reviewStatus,
    reviewVersion: state.reviewVersion,
    createdAt: '2026-11-27T11:00:00Z',
    image: { fileId: fileOriginal, kind: 'original' },
    result: {
      resultId: id(301),
      version: 2,
      isMock: true,
      modelVersion: 'frangi-v2-synthetic',
      configVersion: 'cfg-2026-11-27',
      thresholdVersion: 'thr-v2.0',
      riskAvailable: false,
      riskLevel: null,
      annotations: [
        { kind: 'annotated', fileId: fileAnnotated },
        { kind: 'heatmap', fileId: fileHeatmap },
      ],
      disclaimer: 'Synthetic software test; binaryDR is not ICDR.',
      research: {
        avr: {
          measurement_available: false,
          avr: null,
          crae_px: null,
          crve_px: null,
          unavailable_reason: 'LOW_QUALITY',
          model_version: 'rrwnet-avr-v2',
          model_sha256: 'c'.repeat(64),
        },
        dr: {
          probability_dr: 0.72,
          model_version: 'resnet34-dr-v1',
          checkpoint_sha256: 'd'.repeat(64),
          gradcam_method: 'GRAD_CAM',
          gradcam_geometry: 'IMAGENET_CENTER_CROP_224',
        },
      },
    },
  }

  const lowQualityDetail2 = {
    ...lowQualityDetail,
    analysisId: id(32),
    reviewStatus: 'PENDING',
    reviewVersion: 1,
  }

  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname
    if (path === '/api/v1/identity/bootstrap' || path === '/api/v1/profiles/me' || path === '/api/v1/notifications/inbox/unread-count'
      || (request.method() === 'GET' && (path === '/api/v1/notifications/inbox' || path === '/api/v1/consultations' || path.startsWith('/api/v1/billing/wallets/ACCOUNT/')))) {
      return route.fallback()
    }
    expect(request.headers().authorization).toBe(`Bearer ${token}`)
    if (path === '/api/v1/clinics' && request.method() === 'GET') {
      return route.fulfill({
        json: { items: [{ clinicId: clinicAlpha, clinicName: 'Synthetic Clinic Alpha', role: 'DOCTOR', status: 'ACTIVE' }] },
      })
    }

    if (path.startsWith(`/api/v1/analyses/${analysisLowQuality}/files/`) || path.startsWith(`/api/v1/analyses/${id(32)}/files/`)) {
      const ctx = url.searchParams.get('clinicContextId')
      if (ctx && ctx !== clinicAlpha) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN' } } })
      }
      const fid = path.split('/').at(-2)
      const targetAnalysis = path.includes(id(32)) ? id(32) : analysisLowQuality
      if (path.endsWith('/access')) {
        return route.fulfill({
          json: {
            url: `/api/v1/analyses/${targetAnalysis}/files/${fid}/content?clinicContextId=${clinicAlpha}`,
            expiresAt: new Date(Date.now() + 60_000).toISOString(),
          },
        })
      }
      if (path.endsWith('/content')) {
        return route.fulfill({ contentType: 'image/png', body: syntheticPng })
      }
    }
    if (path.startsWith('/api/v1/doctor/')) {
      const ctx = url.searchParams.get('clinicContextId')
      if (ctx === clinicBeta) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN', message: 'Not a member of Clinic Beta' } } })
      }
      expect(ctx).toBe(clinicAlpha)
      if (path.endsWith('/worklist')) {
        return route.fulfill({
          json: {
            items: [
              { ...lowQualityDetail, reviewStatus: state.reviewStatus, reviewVersion: state.reviewVersion },
              lowQualityDetail2,
            ],
            nextCursor: null,
          },
        })
      }
      if (path.endsWith('/reviews')) {
        state.reviewPosts++
        if (state.reviewMode === 'network_unknown') return route.abort('internetdisconnected')
        if (state.reviewMode === 'conflict') {
          return route.fulfill({ status: 409, json: { error: { code: 'ERR_CONCURRENT_REVIEW', message: 'Version mismatch' } } })
        }
        if (state.reviewMode === 'revoked') {
          return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN', message: 'Assignment revoked' } } })
        }
        state.reviewStatus = 'REVIEWED'
        state.reviewVersion = 2
        return route.fulfill({ status: 201, json: { reviewId: id(350), analysisId: analysisLowQuality, version: 2, isApproved: true } })
      }
      if (path.includes('/files/') && path.endsWith('/access')) {
        const fid = path.split('/').at(-2)
        return route.fulfill({
          json: {
            url: `/api/v1/doctor/analyses/${analysisLowQuality}/files/${fid}/content?clinicContextId=${clinicAlpha}`,
            expiresAt: new Date(Date.now() + 60_000).toISOString(),
          },
        })
      }
      if (path.includes('/files/') && path.endsWith('/content')) {
        return route.fulfill({ contentType: 'image/png', body: syntheticPng })
      }
      if (path.includes(id(32))) {
        return route.fulfill({ json: lowQualityDetail2 })
      }
      return route.fulfill({ json: { ...lowQualityDetail, reviewStatus: state.reviewStatus, reviewVersion: state.reviewVersion } })
    }

    throw new Error(`Unexpected DOCTOR synthetic request: ${request.method()} ${path}`)
  })

  // 1. Positive: Worklist -> unavailable LOW_QUALITY (null + reason) -> Review 201
  await page.goto('/doctor/workspace')
  await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(clinicAlpha)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await page.getByRole('button', { name: 'Mở chi tiết' }).first().click()
  await expect(page.getByText('Không đo được (LOW_QUALITY)')).toBeVisible()
  await expect(page.getByText(/AVR:\s*0\b/)).toHaveCount(0)
  await expect(page.getByRole('img', { name: 'Ảnh võng mạc gốc' }).first()).toHaveAttribute('src', /^blob:/)

  const notes = page.getByRole('textbox', { name: 'Ghi chú / khuyến nghị điều trị' })
  await notes.fill('Nhận định tổng hợp lần 1')
  await page.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }).click()
  await expect(page.getByText(/Ca chụp đã được đánh giá/)).toBeVisible()

  // 2. Error & Recovery on second PENDING case: UNKNOWN network drop preserves draft -> 409 conflict blocks overwrite -> 403 revoke clears PHI
  await page.getByRole('button', { name: 'Mở chi tiết' }).nth(1).click()
  state.reviewMode = 'network_unknown'
  await notes.fill('Bản nháp khi rớt mạng UNKNOWN')
  await page.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }).click()
  await expect(page.getByRole('alert').filter({ hasText: /Không/ })).toBeVisible()
  await expect(notes).toHaveValue('Bản nháp khi rớt mạng UNKNOWN')

  state.reviewMode = 'conflict'
  await page.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }).click()
  const conflictDialog = page.getByRole('alertdialog', { name: 'Xung đột phiên đánh giá' })
  await expect(conflictDialog).toBeVisible()
  await conflictDialog.getByRole('button', { name: 'Tải phiên bản mới nhất' }).click()
  await expect(conflictDialog).toHaveCount(0)

  state.reviewMode = 'revoked'
  await page.getByRole('button', { name: 'Xác nhận và lưu đánh giá' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // 3. Negative cross-clinic boundary
  await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(clinicBeta)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chọn cơ sở y tế' }).getByRole('alert')).toBeVisible()
  expect(state.reviewPosts).toBe(4)
})

test('SYNTHETIC TC-W7-M6-04 [CLINIC_ADMIN]: clinic members, bulk partial failure/retry, sandbox clinic billing UNKNOWN/recovery/replay, and cross-clinic 403', async ({ page }) => {
  const adminAccountId = id(2)
  const token = await signInSyntheticRole(page, {
    uid: 'w7-clinic-admin-uid',
    email: 'synthetic-clinic-admin@example.invalid',
    accountId: adminAccountId,
    roles: ['PATIENT'],
    displayName: 'Synthetic Clinic Admin W7',
  })

  let items: Array<{ itemId: string; patientId: string; fileName: string; eyeSide: string; uploadStatus: string }> = []
  let itemDroppedOnce = false
  let walletBalance = 0
  let orderStatus: 'PENDING' | 'COMPLETED' = 'PENDING'
  let payCalls = 0

  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname
    if (path === '/api/v1/identity/bootstrap' || path === '/api/v1/profiles/me' || path === '/api/v1/notifications/inbox/unread-count'
      || (request.method() === 'GET' && (path === '/api/v1/notifications/inbox' || path === '/api/v1/consultations' || path.startsWith('/api/v1/billing/wallets/ACCOUNT/')))) {
      return route.fallback()
    }
    if (path !== '/api/v1/billing/packages') {
      expect(request.headers().authorization).toBe(`Bearer ${token}`)
    }

    if (path === '/api/v1/clinics') {
      return route.fulfill({
        json: { items: [{ clinicId: clinicAlpha, clinicName: 'Synthetic Clinic Alpha', role: 'CLINIC_ADMIN', status: 'ACTIVE' }] },
      })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/memberships`) {
      return route.fulfill({
        json: {
          clinicId: clinicAlpha,
          items: [
            {
              membershipId: id(400),
              clinicId: clinicAlpha,
              accountId: adminAccountId,
              displayName: 'Synthetic Clinic Admin W7',
              invitedEmail: 'synthetic-clinic-admin@example.invalid',
              role: 'CLINIC_ADMIN',
              status: 'ACTIVE',
              createdAt: '2026-11-20T00:00:00Z',
              updatedAt: '2026-11-20T00:00:00Z',
            },
          ],
        },
      })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/patients`) {
      return route.fulfill({
        json: {
          clinicId: clinicAlpha,
          totalCount: 1,
          items: [{ patientId, clinicId: clinicAlpha, fullName: 'Synthetic Clinic Patient', status: 'ACTIVE' }],
        },
      })
    }
    if (path.startsWith(`/api/v1/clinics/${clinicBeta}/`)) {
      return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN', message: 'Cross-clinic denied' } } })
    }
    if (path.startsWith('/api/v1/analysis-upload-batches')) {
      const ctx = url.searchParams.get('clinicContextId')
      if (ctx === clinicBeta) {
        return route.fulfill({ status: 403, json: { error: { code: 'ERR_FORBIDDEN' } } })
      }
      expect(ctx).toBe(clinicAlpha)
      if (path === '/api/v1/analysis-upload-batches' && request.method() === 'POST') {
        items = (request.postDataJSON().items as typeof items).map(entry => ({ ...entry, uploadStatus: 'DECLARED' }))
        return route.fulfill({
          status: 201,
          json: { batchId, statusUrl: `/api/v1/batches/${batchId}`, createdAt: '2026-11-27T12:10:00Z', status: 'UPLOADING', items },
        })
      }
      if (request.method() === 'PUT' && path.startsWith(`/api/v1/analysis-upload-batches/${batchId}/items/`)) {
        if (!itemDroppedOnce) {
          itemDroppedOnce = true
          return route.abort('connectionreset')
        }
        items = items.map(entry => ({ ...entry, uploadStatus: 'STAGED' }))
        return route.fulfill({ json: items[0] })
      }
      if (request.method() === 'GET' && path === `/api/v1/analysis-upload-batches/${batchId}`) {
        return route.fulfill({
          json: { batchId, statusUrl: `/api/v1/batches/${batchId}`, createdAt: '2026-11-27T12:10:00Z', status: 'UPLOADING', items },
        })
      }
      if (path === `/api/v1/analysis-upload-batches/${batchId}/finalize`) {
        return route.fulfill({
          status: 202,
          json: {
            batchId,
            statusUrl: `/api/v1/batches/${batchId}`,
            createdAt: '2026-11-27T12:10:00Z',
            status: 'QUEUED',
            items: items.map(entry => ({ analysisId: entry.itemId, fileName: entry.fileName, processingStatus: 'QUEUED' })),
          },
        })
      }
    }
    if (path === '/api/v1/billing/packages') {
      return route.fulfill({
        json: {
          data: [{ id: 1, name: 'Gói Phòng Khám Sandbox', price: 50000, credits: 10, priceVersionId, currency: 'VND', version: 1 }],
          source: 'postgres',
          cacheHit: false,
          ttlSeconds: 60,
          databaseReadCount: 1,
        },
      })
    }
    if (path.startsWith('/api/v1/billing/wallets/')) {
      return route.fulfill({
        json: { ownerType: 'CLINIC', ownerId: clinicAlpha, environment: 'TEST', balance: walletBalance },
      })
    }
    if (path === '/api/v1/billing/orders' && request.method() === 'POST') {
      expect(request.headers()['idempotency-key']).toMatch(/^[0-9a-f-]{36}$/)
      expect(request.postDataJSON().billingOwner).toEqual({ type: 'CLINIC', id: clinicAlpha })
      return route.fulfill({
        status: 201,
        json: {
          orderId,
          status: 'PENDING',
          amount: 50000,
          currency: 'VND',
          credits: 10,
          packageName: 'Gói Phòng Khám Sandbox',
          priceVersionId,
          paymentUrl: '',
          createdAt: '2026-11-27T12:15:00Z',
        },
      })
    }
    if (path === `/api/v1/billing/orders/${orderId}`) {
      return route.fulfill({
        json: {
          id: orderId,
          billingOwnerType: 'CLINIC',
          billingOwnerId: clinicAlpha,
          packageNameSnapshot: 'Gói Phòng Khám Sandbox',
          priceAmountSnapshot: 50000,
          currencyCodeSnapshot: 'VND',
          creditsSnapshot: 10,
          environment: 'TEST',
          status: orderStatus,
        },
      })
    }
    if (path === '/api/v1/billing/sandbox/pay') {
      payCalls++
      if (payCalls === 1) {
        return route.abort('failed')
      }
      orderStatus = 'COMPLETED'
      walletBalance = 10
      return route.fulfill({
        json: {
          orderId,
          transactionId: 'synthetic-tx-w7',
          status: 'COMPLETED',
          message: '',
          creditsAdded: 10,
          balanceAfter: 10,
          replayed: false,
        },
      })
    }

    throw new Error(`Unexpected CLINIC_ADMIN synthetic request: ${request.method()} ${path}`)
  })

  // 1. Positive: Clinic member view
  await page.goto('/clinics/members')
  await expect(page.getByRole('heading', { name: 'Quản lý Thành viên Phòng khám' })).toBeVisible()
  const membersTable = page.getByRole('table', { name: 'Bảng thành viên phòng khám' })
  await expect(membersTable.getByText('Synthetic Clinic Admin W7', { exact: true })).toBeVisible()

  // 2. Partial invalid file rejection + transient PUT drop + retry recovery (NFR-5, FR-24)
  await page.goto('/clinic-upload')
  await expect(page.getByRole('heading', { name: 'Tải ảnh phòng khám' })).toBeVisible()
  await page.getByLabel('Tìm bệnh nhân theo tên').waitFor()
  await page.locator('#clinic-images').setInputFiles([
    { name: 'bad-payload.txt', mimeType: 'text/plain', buffer: Buffer.from('not-an-image') },
    { name: 'valid-fundus.png', mimeType: 'image/png', buffer: syntheticPng },
  ])
  await expect(page.getByRole('alert', { name: 'Ảnh không hợp lệ' })).toContainText('bad-payload.txt')
  await page.getByRole('combobox', { name: 'Bệnh nhân ảnh1' }).selectOption(patientId)
  await page.getByRole('button', { name: 'Gửi ảnh phòng khám' }).click()
  const retryUpload = page.getByRole('button', { name: 'Thử lại valid-fundus.png' })
  await expect(retryUpload).toBeEnabled()
  await retryUpload.click()
  await expect(page.getByRole('heading', { name: 'Đã tiếp nhận lượt tải phòng khám' })).toBeVisible()

  // 3. Sandbox Clinic Billing: UNKNOWN failure locks duplicate submit -> GET reload recovers -> Sandbox pay succeeds & survives F5 (FR-28)
  await page.goto('/billing/packages')
  await page.getByRole('radio', { name: 'Ví tổ chức' }).check()
  await page.getByRole('button', { name: 'Mua gói', exact: true }).click()
  await expect(page).toHaveURL(new RegExp(`/billing/pay/${orderId}$`))
  await expect(page.getByText('Môi trường: TEST')).toBeVisible()

  await page.getByRole('button', { name: 'Thanh toán thành công (Sandbox)' }).click()
  await expect(page.getByText(/Phản hồi thanh toán không rõ ràng/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Thanh toán thành công (Sandbox)' })).toBeDisabled()
  await page.getByRole('button', { name: 'Đọc lại trạng thái từ backend (GET)' }).click()
  await expect(page.getByRole('button', { name: 'Thanh toán thành công (Sandbox)' })).toBeEnabled()
  await page.getByRole('button', { name: 'Thanh toán thành công (Sandbox)' }).click()
  await expect(page).toHaveURL(new RegExp(`/billing/success/${orderId}$`))
  await expect(page.getByText('Thanh toán đã được backend xác nhận')).toBeVisible()
  await page.reload()
  await expect(page.getByRole('status', { name: 'Thông tin Credit' }).getByText('10', { exact: true })).toBeVisible()

  // 4. Negative cross-clinic control
  await page.goto(`/clinic-upload?clinicContextId=${clinicBeta}`)
  await expect(page.getByRole('alert')).toBeVisible()
})

test('SYNTHETIC TC-W7-M6-04 [SYSTEM_ADMIN]: clinic approve/suspend, account disable, non-PHI audit, 409/self-lockout guard', async ({ page }) => {
  const sysAdminId = id(3)
  const targetUserId = id(4)
  const token = await signInSyntheticRole(page, {
    uid: 'w7-sysadmin-uid',
    email: 'synthetic-sysadmin@example.invalid',
    accountId: sysAdminId,
    roles: ['SYSTEM_ADMIN'],
    displayName: 'Synthetic System Admin W7',
  })

  let clinicRecord = {
    clinicId: clinicBeta,
    tenantId: id(12),
    name: 'Synthetic Clinic Beta',
    taxId: '0109999999',
    address: 'Synthetic Address',
    representativeName: 'Dr. Synthetic',
    phone: '0900000000',
    status: 'PENDING',
    version: 1,
    auditReason: null as string | null,
    createdAt: '2026-11-20T00:00:00Z',
    updatedAt: '2026-11-20T00:00:00Z',
  }
  let targetAccount = {
    accountId: targetUserId,
    firebaseUid: 'w7-target-user-uid',
    displayName: 'Synthetic User Target',
    status: 'ACTIVE',
    roles: ['PATIENT'],
    version: 1,
  }
  const selfAccount = {
    accountId: sysAdminId,
    firebaseUid: 'w7-sysadmin-uid',
    displayName: 'Synthetic System Admin W7',
    status: 'ACTIVE',
    roles: ['SYSTEM_ADMIN'],
    version: 3,
  }
  let trigger409OnClinic = false

  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname
    if (path === '/api/v1/identity/bootstrap' || path === '/api/v1/profiles/me' || path === '/api/v1/notifications/inbox/unread-count') {
      return route.fallback()
    }
    expect(request.headers().authorization).toBe(`Bearer ${token}`)

    if (path === '/api/v1/admin/clinics' && request.method() === 'GET') {
      return route.fulfill({ json: { items: [clinicRecord], nextCursor: null } })
    }
    if (path === `/api/v1/admin/clinics/${clinicBeta}/status` && request.method() === 'PATCH') {
      const body = request.postDataJSON() as { status: string; expectedVersion: number; reason: string }
      if (trigger409OnClinic) {
        return route.fulfill({ status: 409, json: { error: { code: 'ERR_CONCURRENT_UPDATE', message: 'Stale version' } } })
      }
      clinicRecord = { ...clinicRecord, status: body.status, version: clinicRecord.version + 1, auditReason: body.reason }
      return route.fulfill({ json: clinicRecord })
    }
    if (path === '/api/v1/admin/accounts' && request.method() === 'GET') {
      return route.fulfill({ json: { items: [selfAccount, targetAccount], nextCursor: null } })
    }
    if (path === `/api/v1/admin/accounts/${targetUserId}/status` && request.method() === 'PATCH') {
      const body = request.postDataJSON() as { status: string; reason: string }
      targetAccount = { ...targetAccount, status: body.status, version: targetAccount.version + 1 }
      return route.fulfill({ json: targetAccount })
    }
    if (path === `/api/v1/admin/accounts/${sysAdminId}/status` && request.method() === 'PATCH') {
      return route.fulfill({ status: 400, json: { error: { code: 'ERR_SELF_LOCKOUT', message: 'Cannot disable own admin account' } } })
    }
    if (path === '/api/v1/admin/audit-events' && request.method() === 'GET') {
      return route.fulfill({
        json: {
          items: [
            {
              eventId: id(800),
              occurredAt: '2026-11-27T12:20:00Z',
              action: 'CLINIC_STATUS_UPDATED',
              resourceType: 'CLINIC',
              resourceIdHash: '9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08',
              correlationId: id(801),
              outcome: 'ALLOW',
              sourceService: 'AURA.Profile.Api',
            },
          ],
          nextCursor: null,
        },
      })
    }

    throw new Error(`Unexpected SYSTEM_ADMIN synthetic request: ${request.method()} ${path}`)
  })

  // 1. Positive: Approve PENDING clinic -> Suspend clinic -> Disable user -> Verify non-PHI audit
  await page.goto('/admin')
  await expect(page.getByRole('heading', { name: 'Quản trị hệ thống (SuperAdmin)' })).toBeVisible()
  await page.getByRole('button', { name: 'Duyệt (ACTIVE)' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Hồ sơ phòng khám hợp lệ (TC-W7-M6-04)')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('ACTIVE')

  // Negative 409 version conflict on Clinic status without overwriting
  trigger409OnClinic = true
  await page.getByRole('button', { name: 'Tạm ngưng' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Kiểm tra xung đột phiên bản 409')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('alert')).toContainText('409 Version Conflict')
  await page.getByRole('button', { name: 'Hủy' }).click()

  trigger409OnClinic = false
  await page.getByRole('button', { name: 'Tạm ngưng' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Tạm ngưng kiểm tra thu hồi')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('SUSPENDED')

  // Accounts tab: disable target user (positive), block self-lockout (negative)
  await page.getByRole('tab', { name: 'Quản lý Tài khoản' }).click()
  const targetRow = page.locator('tr', { hasText: 'Synthetic User Target' })
  await targetRow.getByRole('button', { name: 'Tạm khóa' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Khóa tài khoản vi phạm kiểm thử')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('DISABLED')

  const selfRow = page.locator('tr', { hasText: 'Synthetic System Admin W7' })
  await selfRow.getByRole('button', { name: 'Tạm khóa' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Kiểm tra tự khóa admin')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('alert')).toContainText(/ERR_SELF_LOCKOUT|tự khóa/i)
  await page.getByRole('button', { name: 'Hủy' }).click()

  // Audit tab: non-PHI hashed resource identifier
  await page.getByRole('tab', { name: 'Nhật ký kiểm toán' }).click()
  await expect(page.getByText('CLINIC_STATUS_UPDATED')).toBeVisible()
  await expect(page.getByText('9f86d081884c7d659a2feaa0c55ad015a3bf4f1b2b0b822cd15d6c15b0f00a08')).toBeVisible()
})
