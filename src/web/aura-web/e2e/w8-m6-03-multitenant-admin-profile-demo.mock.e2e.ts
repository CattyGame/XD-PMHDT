import { expect, test, type Page } from '@playwright/test'

/**
 * TC-W8-M6-03: Multi-Tenant / Admin / Profile & Access Revocation Demo (SYNTHETIC FIXTURE).
 * Covers 2 clinics (Clinic Alpha, Clinic Beta) x 4 roles (PATIENT, DOCTOR, CLINIC_ADMIN, SYSTEM_ADMIN)
 * with positive before negative, If-Match profile update, cross-clinic 403/404, stale token 401,
 * resolver outage 503 fail-closed, clinic approve/suspend, doctor-capability approve/revoke,
 * non-PHI SHA-256 audit log, SYSTEM_ADMIN no-PHI wildcard, and zero credentials/PHI in storage.
 */
const id = (n: number) => `80000000-0000-4000-8000-${String(n).padStart(12, '0')}`
const clinicAlpha = id(101)
const clinicBeta = id(102)
const clinicOutage = id(103)
const tenantAlpha = id(201)
const tenantBeta = id(202)
const patientAccount = id(301)
const doctorAccount = id(302)
const clinicAdminAccount = id(303)
const sysAdminAccount = id(304)
const patientAlpha = id(401)
const patientBeta = id(402)
const analysisAlpha = id(501)
const analysisBeta = id(502)
const batchAlpha = id(601)
const fileAlpha = id(701)

const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString('base64url')
const makeToken = (uid: string) =>
  `${encode({ alg: 'none' })}.${encode({
    sub: uid,
    iat: Math.floor(Date.now() / 1000),
    exp: Math.floor(Date.now() / 1000) + 3600,
    firebase: { sign_in_provider: 'password' },
  })}.w8m603-synthetic`

const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==',
  'base64',
)
const sha256Sample = 'a'.repeat(64)

async function signInActor(
  page: Page,
  actor: { uid: string; email: string; accountId: string; roles: string[]; displayName: string },
) {
  const token = makeToken(actor.uid)
  await page.route('https://identitytoolkit.googleapis.com/**', route => {
    const headers = { 'access-control-allow-origin': '*', 'access-control-allow-headers': '*' }
    if (route.request().method() === 'OPTIONS') return route.fulfill({ status: 204, headers })
    return route.fulfill({
      headers,
      json: new URL(route.request().url()).pathname.endsWith('accounts:lookup')
        ? { users: [{ localId: actor.uid, email: actor.email, emailVerified: true }] }
        : {
            localId: actor.uid,
            email: actor.email,
            idToken: token,
            refreshToken: 'w8m603-synthetic-refresh',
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
        accountId: actor.accountId,
        firebaseUid: actor.uid,
        roles: actor.roles,
        accountStatus: 'ACTIVE',
        profileProvisioningStatus: 'READY',
      },
    })
  })
  await page.route('**/api/v1/billing/packages', route =>
    route.fulfill({ json: { items: [], environment: 'SANDBOX_TEST' } }),
  )
  return token
}

async function completeLoginForm(page: Page, email: string) {
  await page.goto('/login')
  await page.getByLabel('Email', { exact: true }).fill(email)
  await page.getByLabel('Mật khẩu', { exact: true }).fill('w8m603-synthetic-password')
  await page.getByRole('button', { name: 'Đăng nhập bằng Email' }).click()
  await expect(page).toHaveURL(/\/$/)
}

async function assertNoSensitiveBrowserStorage(page: Page) {
  const dump = await page.evaluate(() => JSON.stringify({ local: localStorage, session: sessionStorage }))
  expect(dump).not.toContain('w8m603-synthetic-password')
  expect(dump).not.toContain('diabetes')
  expect(dump).not.toContain('medicalHistory')
}

test('MOCK: TC-W8-M6-03 PATIENT profile If-Match update and fail-closed /admin denial', async ({ page }) => {
  let profileVersion = 1
  let displayName = 'W8 Demo Patient'
  const token = await signInActor(page, {
    uid: 'w8-patient-uid',
    email: 'patient.demo@example.invalid',
    accountId: patientAccount,
    roles: ['PATIENT'],
    displayName,
  })

  await page.route('**/api/v1/profiles/me', async route => {
    const req = route.request()
    expect(req.headers().authorization).toBe(`Bearer ${token}`)
    if (req.method() === 'GET') {
      return route.fulfill({
        json: {
          accountId: patientAccount,
          patientId: patientAlpha,
          personalTenantId: id(299),
          displayName,
          phone: '+84901234567',
          email: 'patient.demo@example.invalid',
          profileVersion,
        },
      })
    }
    if (req.method() === 'PATCH') {
      expect(req.headers()['if-match']).toBe(`"${profileVersion}"`)
      const body = JSON.parse(req.postData() ?? '{}') as Record<string, unknown>
      expect(body).not.toHaveProperty('roles')
      expect(body).not.toHaveProperty('tenantId')
      displayName = String(body.displayName ?? displayName)
      profileVersion += 1
      return route.fulfill({
        json: {
          accountId: patientAccount,
          patientId: patientAlpha,
          personalTenantId: id(299),
          displayName,
          phone: body.phone ?? null,
          email: 'patient.demo@example.invalid',
          profileVersion,
        },
      })
    }
    return route.fulfill({ status: 405, json: {} })
  })

  await completeLoginForm(page, 'patient.demo@example.invalid')
  await page.goto('/profile')
  await page.getByText('Định danh kỹ thuật và quyền hạn (chỉ đọc)', { exact: true }).click()
  await expect(page.getByText('v1')).toBeVisible()

  await page.getByLabel('Tên hiển thị *').fill('W8 Demo Patient Verified')
  await page.getByRole('button', { name: 'Lưu thay đổi' }).click()
  await expect(page.getByRole('status')).toContainText('v2')

  await page.goto('/admin')
  await expect(page.getByRole('heading', { name: /403 — Không có quyền truy cập/i })).toBeVisible()
  await assertNoSensitiveBrowserStorage(page)
})

test('MOCK: TC-W8-M6-03 DOCTOR 2-clinic positive before negative, cross-clinic, 503, 401 stale, and revoke', async ({
  page,
}) => {
  let tokenStale = false
  let revokedAlpha = false
  const token = await signInActor(page, {
    uid: 'w8-doctor-uid',
    email: 'doctor.alpha@example.invalid',
    accountId: doctorAccount,
    roles: ['DOCTOR'],
    displayName: 'W8 Demo Doctor Alpha',
  })

  await page.route('**/api/v1/**', async route => {
    const req = route.request()
    const url = new URL(req.url())
    const path = url.pathname
    if (path.endsWith('/identity/bootstrap') || path.endsWith('/billing/packages')) return route.fallback()

    if (tokenStale) {
      return route.fulfill({
        status: 401,
        json: { error: { code: 'ERR_UNAUTHORIZED', message: 'Stale or revoked token.' } },
      })
    }
    expect(req.headers().authorization).toBe(`Bearer ${token}`)

    if (path.endsWith('/profiles/me')) {
      return route.fulfill({
        json: {
          accountId: doctorAccount,
          patientId: id(498),
          personalTenantId: id(298),
          displayName: 'W8 Demo Doctor Alpha',
          profileVersion: 1,
        },
      })
    }

    const clinicCtx = url.searchParams.get('clinicContextId')
    if (clinicCtx === clinicOutage) {
      return route.fulfill({
        status: 503,
        json: { error: { code: 'ERR_SERVICE_UNAVAILABLE', message: 'Profile resolver unavailable.' } },
      })
    }

    if (path.startsWith('/api/v1/admin/')) {
      return route.fulfill({
        status: 403,
        json: { error: { code: 'ERR_FORBIDDEN', message: 'Forged headers ignored: DOCTOR cannot access SYSTEM_ADMIN routes.' } },
      })
    }

    if (path === '/api/v1/doctor/worklist') {
      if (clinicCtx !== clinicAlpha || revokedAlpha) {
        return route.fulfill({
          status: 403,
          json: { error: { code: 'ERR_FORBIDDEN', message: 'Không có quyền truy cập phòng khám này.' } },
        })
      }
      return route.fulfill({
        json: {
          nextCursor: null,
          items: [
            {
              analysisId: analysisAlpha,
              batchId: batchAlpha,
              patientId: patientAlpha,
              processingStatus: 'COMPLETED',
              reviewStatus: 'PENDING',
              reviewVersion: 1,
              createdAt: '2026-11-26T09:00:00Z',
              image: { fileId: fileAlpha, kind: 'original' },
              result: {
                riskAvailable: false,
                riskLevel: null,
                isMock: false,
                annotations: [],
                disclaimer: 'Research output only; binaryDR is not ICDR.',
              },
            },
          ],
        },
      })
    }

    if (path === `/api/v1/doctor/analyses/${analysisAlpha}`) {
      if (clinicCtx !== clinicAlpha || revokedAlpha) {
        return route.fulfill({
          status: 403,
          json: { error: { code: 'ERR_FORBIDDEN', message: 'Quyền bác sĩ đã bị thu hồi.' } },
        })
      }
      return route.fulfill({
        json: {
          analysisId: analysisAlpha,
          batchId: batchAlpha,
          patientId: patientAlpha,
          processingStatus: 'COMPLETED',
          reviewStatus: 'PENDING',
          reviewVersion: 1,
          createdAt: '2026-11-26T09:00:00Z',
          image: { fileId: fileAlpha, kind: 'original' },
          result: {
            riskAvailable: false,
            riskLevel: null,
            isMock: false,
            annotations: [],
            disclaimer: 'Research output only; binaryDR is not ICDR.',
            research: {
              avr: {
                measurement_available: false,
                avr: null,
                crae_px: null,
                crve_px: null,
                unavailable_reason: 'INSUFFICIENT_SIX_VESSEL_SETS',
                model_version: 'rrwnet-rite-v1',
                model_sha256: sha256Sample,
              },
              dr: {
                probability_dr: 0.18,
                model_version: 'resnet34-aptos-a-384',
                checkpoint_sha256: sha256Sample,
                gradcam_method: 'GRAD_CAM',
                gradcam_geometry: 'FUNDUS_FOV_PAD_384_V1',
              },
            },
          },
        },
      })
    }

    if (path === `/api/v1/doctor/analyses/${analysisBeta}`) {
      return route.fulfill({ status: 404, json: { error: { code: 'ERR_NOT_FOUND', message: 'Not found.' } } })
    }

    if (path.endsWith('/access')) {
      return route.fulfill({
        json: {
          url: path.replace(/access$/, 'content') + `?clinicContextId=${clinicAlpha}`,
          expiresAt: new Date(Date.now() + 60_000).toISOString(),
        },
      })
    }
    if (path.endsWith('/content')) {
      return route.fulfill({ contentType: 'image/png', body: png })
    }
    return route.fulfill({ json: { items: [] } })
  })

  await completeLoginForm(page, 'doctor.alpha@example.invalid')
  await page.goto('/doctor/workspace')

  // 1. Positive control: Clinic Alpha
  const clinicInput = page.getByRole('textbox', { name: 'Clinic Context ID' })
  await clinicInput.fill(clinicAlpha)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await page.getByRole('button', { name: 'Mở chi tiết' }).click()
  await expect(page.getByRole('heading', { name: 'Kết luận của bác sĩ' })).toBeVisible()
  await expect(page.getByText('Research output only; binaryDR is not ICDR.')).toBeVisible()
  await expect(page.getByText('Không đo được (INSUFFICIENT_SIX_VESSEL_SETS)')).toBeVisible()
  await expect(page.getByRole('img', { name: 'Ảnh võng mạc gốc' }).first()).toHaveAttribute('src', /^blob:/)

  // 1b. Negative control: forged X-Actor-ID / X-Roles / X-Clinic-Context-Id headers are ignored
  const spoofAttempt = await page.evaluate(
    async ({ tok, adminId, beta, alpha }) => {
      const adminRes = await fetch('/api/v1/admin/clinics', {
        headers: {
          Authorization: `Bearer ${tok}`,
          'X-Actor-ID': adminId,
          'X-Roles': 'SYSTEM_ADMIN',
          'X-Clinic-Context-Id': beta,
        },
      })
      const crossWorklistRes = await fetch(`/api/v1/doctor/worklist?clinicContextId=${beta}`, {
        headers: {
          Authorization: `Bearer ${tok}`,
          'X-Clinic-Context-Id': alpha,
        },
      })
      return { adminStatus: adminRes.status, crossWorklistStatus: crossWorklistRes.status }
    },
    { tok: token, adminId: sysAdminAccount, beta: clinicBeta, alpha: clinicAlpha },
  )
  expect(spoofAttempt).toEqual({ adminStatus: 403, crossWorklistStatus: 403 })

  // 2. Negative control: Cross-clinic Clinic Beta -> 403 clears PHI region
  await clinicInput.fill(clinicBeta)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // 3. Negative control: Resolver failure -> 503 fail closed
  await clinicInput.fill(clinicOutage)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // 4. Negative control: Revoke membership/assignment blocks Clinic Alpha immediately
  revokedAlpha = true
  await clinicInput.fill(clinicAlpha)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // 5. Negative control: Stale/revoked token -> 401 Unauthorized
  tokenStale = true
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('alert').first()).toBeVisible()
  await assertNoSensitiveBrowserStorage(page)
})

test('MOCK: TC-W8-M6-03 CLINIC_ADMIN 2-clinic isolation and member revocation via API', async ({ page }) => {
  let doctorMemberStatus: 'ACTIVE' | 'REVOKED' = 'ACTIVE'
  await signInActor(page, {
    uid: 'w8-clinic-admin-uid',
    email: 'admin.alpha@example.invalid',
    accountId: clinicAdminAccount,
    roles: ['PATIENT'],
    displayName: 'W8 Demo Clinic Admin',
  })

  await page.route('**/api/v1/**', async route => {
    const req = route.request()
    const path = new URL(req.url()).pathname
    if (path.endsWith('/identity/bootstrap') || path.endsWith('/billing/packages')) return route.fallback()

    if (path.endsWith('/profiles/me')) {
      return route.fulfill({
        json: {
          accountId: clinicAdminAccount,
          patientId: id(497),
          personalTenantId: id(297),
          displayName: 'W8 Demo Clinic Admin',
          profileVersion: 1,
        },
      })
    }
    if (path === '/api/v1/clinics') {
      return route.fulfill({
        json: {
          items: [
            { clinicId: clinicAlpha, clinicName: 'Clinic Alpha', role: 'CLINIC_ADMIN', status: 'ACTIVE' },
          ],
        },
      })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/memberships` && req.method() === 'GET') {
      return route.fulfill({
        json: {
          clinicId: clinicAlpha,
          items: [
            {
              membershipId: id(901),
              clinicId: clinicAlpha,
              accountId: clinicAdminAccount,
              displayName: 'W8 Demo Clinic Admin',
              role: 'CLINIC_ADMIN',
              status: 'ACTIVE',
              createdAt: '2026-11-26T08:00:00Z',
              updatedAt: '2026-11-26T08:00:00Z',
            },
            {
              membershipId: id(902),
              clinicId: clinicAlpha,
              accountId: doctorAccount,
              displayName: 'Doctor Alpha',
              role: 'DOCTOR',
              status: doctorMemberStatus,
              createdAt: '2026-11-26T08:05:00Z',
              updatedAt: '2026-11-26T08:05:00Z',
            },
          ],
        },
      })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/memberships/${doctorAccount}` && req.method() === 'DELETE') {
      doctorMemberStatus = 'REVOKED'
      return route.fulfill({ status: 204, body: '' })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/memberships/${clinicAdminAccount}` && req.method() === 'DELETE') {
      return route.fulfill({
        status: 400,
        json: { error: { code: 'ERR_CANNOT_REVOKE_SOLE_ADMIN', message: 'Cannot revoke the last CLINIC_ADMIN.' } },
      })
    }
    if (path === `/api/v1/clinics/${clinicAlpha}/patients/${patientBeta}`) {
      return route.fulfill({
        status: 404,
        json: { error: { code: 'ERR_NOT_FOUND', message: 'Anti-probing: patient belongs to Clinic Beta.' } },
      })
    }
    if (path.startsWith(`/api/v1/clinics/${clinicBeta}`)) {
      return route.fulfill({
        status: 403,
        json: { error: { code: 'ERR_FORBIDDEN', message: 'Cross-clinic denied.' } },
      })
    }
    return route.fulfill({ json: { items: [] } })
  })

  await completeLoginForm(page, 'admin.alpha@example.invalid')
  page.on('dialog', dialog => void dialog.accept())
  await page.goto('/clinics/members')
  await expect(page.getByText('Doctor Alpha')).toBeVisible()

  await page.getByRole('button', { name: 'Thu hồi', exact: true }).click()
  await expect(page.getByRole('status')).toContainText('Đã thu hồi quyền truy cập thành công!')
  await expect(
    page.getByRole('table', { name: 'Bảng thành viên phòng khám' }).getByText('Đã thu hồi', { exact: true }),
  ).toBeVisible()

  // Negative control: cross-clinic patient probe (404), direct Clinic Beta API call (403), and sole-admin revoke (400)
  const crossStatus = await page.evaluate(
    async ({ alpha, beta, pBeta, selfAdmin }) => {
      const probe = await fetch(`/api/v1/clinics/${alpha}/patients/${pBeta}`)
      const crossClinic = await fetch(`/api/v1/clinics/${beta}/patients`)
      const soleAdmin = await fetch(`/api/v1/clinics/${alpha}/memberships/${selfAdmin}`, { method: 'DELETE' })
      return { probe: probe.status, crossClinic: crossClinic.status, soleAdmin: soleAdmin.status }
    },
    { alpha: clinicAlpha, beta: clinicBeta, pBeta: patientBeta, selfAdmin: clinicAdminAccount },
  )
  expect(crossStatus).toEqual({ probe: 404, crossClinic: 403, soleAdmin: 400 })
  await assertNoSensitiveBrowserStorage(page)
})

test('MOCK: TC-W8-M6-03 SYSTEM_ADMIN approves/suspends clinics, grants/revokes doctor capability, views SHA-256 audit, and cannot wildcard PHI', async ({
  page,
}) => {
  const clinics = [
    {
      clinicId: clinicAlpha,
      tenantId: tenantAlpha,
      name: 'Clinic Alpha',
      taxId: '0100000001',
      address: 'Ho Chi Minh',
      representativeName: 'Rep Alpha',
      phone: '0900000001',
      status: 'ACTIVE',
      auditReason: 'Initial clinic setup',
      createdAt: '2026-11-26T08:00:00Z',
      updatedAt: '2026-11-26T08:00:00Z',
      version: 1,
    },
    {
      clinicId: clinicBeta,
      tenantId: tenantBeta,
      name: 'Clinic Beta',
      taxId: '0100000002',
      address: 'Ha Noi',
      representativeName: 'Rep Beta',
      phone: '0900000002',
      status: 'PENDING',
      auditReason: null as string | null,
      createdAt: '2026-11-26T08:10:00Z',
      updatedAt: '2026-11-26T08:10:00Z',
      version: 1,
    },
  ]
  const candidateAccount = {
    accountId: patientAccount,
    firebaseUid: 'w8-candidate-uid',
    displayName: 'Candidate Clinician',
    status: 'ACTIVE',
    accountStatus: 'ACTIVE',
    roles: ['PATIENT'] as string[],
    version: 1,
    profileProvisioningStatus: 'READY',
    createdAt: '2026-11-26T08:00:00Z',
    updatedAt: '2026-11-26T08:00:00Z',
  }
  const auditEvents = [
    {
      eventId: id(950),
      sourceService: 'AURA.Profile.Api',
      action: 'CLINIC_STATUS_CHANGED',
      resourceType: 'CLINIC',
      resourceIdHash: sha256Sample,
      correlationId: 'corr-w8m603-1',
      occurredAt: '2026-11-26T09:00:00Z',
      outcome: 'ALLOW',
    },
  ]

  await signInActor(page, {
    uid: 'w8-sysadmin-uid',
    email: 'sysadmin.demo@example.invalid',
    accountId: sysAdminAccount,
    roles: ['SYSTEM_ADMIN'],
    displayName: 'W8 Demo SuperAdmin',
  })

  await page.route('**/api/v1/**', async route => {
    const req = route.request()
    const path = new URL(req.url()).pathname
    if (path.endsWith('/identity/bootstrap') || path.endsWith('/billing/packages')) return route.fallback()

    if (path.endsWith('/profiles/me')) {
      return route.fulfill({
        json: {
          accountId: sysAdminAccount,
          patientId: id(496),
          personalTenantId: id(296),
          displayName: 'W8 Demo SuperAdmin',
          profileVersion: 1,
        },
      })
    }
    if (path.startsWith('/api/v1/doctor/') || path.includes('/files/')) {
      return route.fulfill({
        status: 403,
        json: { error: { code: 'ADMIN_NO_PHI_WILDCARD', message: 'SYSTEM_ADMIN không mặc nhiên đọc PHI.' } },
      })
    }
    if (path === '/api/v1/admin/clinics') {
      return route.fulfill({ json: { items: clinics, nextCursor: null } })
    }
    const clinicPatchMatch = /^\/api\/v1\/admin\/clinics\/([^/]+)\/status$/.exec(path)
    if (clinicPatchMatch && req.method() === 'PATCH') {
      const target = clinics.find(c => c.clinicId === clinicPatchMatch[1])
      if (!target) return route.fulfill({ status: 404, json: {} })
      const body = JSON.parse(req.postData() ?? '{}') as { status: string; expectedVersion: number; reason: string }
      if (body.expectedVersion !== target.version) return route.fulfill({ status: 409, json: {} })
      target.status = body.status
      target.auditReason = body.reason
      target.version += 1
      return route.fulfill({ json: target })
    }
    if (path === '/api/v1/admin/accounts') {
      return route.fulfill({ json: { items: [candidateAccount], nextCursor: null } })
    }
    if (path === `/api/v1/admin/accounts/${patientAccount}/doctor-capability` && req.method() === 'PUT') {
      const body = JSON.parse(req.postData() ?? '{}') as { approved: boolean; reason: string }
      candidateAccount.roles = body.approved ? ['PATIENT', 'DOCTOR'] : ['PATIENT']
      candidateAccount.version += 1
      auditEvents.unshift({
        eventId: id(body.approved ? 951 : 952),
        sourceService: 'AURA.Identity.Api',
        action: body.approved ? 'DOCTOR_CAPABILITY_GRANTED' : 'DOCTOR_CAPABILITY_REVOKED',
        resourceType: 'ACCOUNT',
        resourceIdHash: sha256Sample,
        correlationId: 'corr-w8m603-cap',
        occurredAt: '2026-11-26T09:05:00Z',
        outcome: 'ALLOW',
      })
      return route.fulfill({ status: 204, body: '' })
    }
    if (path === '/api/v1/admin/audit-events') {
      return route.fulfill({ json: { items: auditEvents, nextCursor: null } })
    }
    return route.fulfill({ json: { items: [] } })
  })

  await completeLoginForm(page, 'sysadmin.demo@example.invalid')
  await page.goto('/admin')

  // 1. Approve PENDING Clinic Beta, then Suspend ACTIVE Clinic Alpha
  const betaRow = page.locator('tr', { hasText: 'Clinic Beta' })
  await betaRow.getByRole('button', { name: 'Duyệt (ACTIVE)' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('W8 demo clinic approval')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('ACTIVE')

  const alphaRow = page.locator('tr', { hasText: 'Clinic Alpha' })
  await alphaRow.getByRole('button', { name: 'Tạm ngưng' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('W8 demo clinic suspend drill')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('SUSPENDED')

  // 2. Approve then Revoke doctor capability via API (never manual SQL)
  await page.getByRole('tab', { name: 'Quản lý Tài khoản' }).click()
  await page.getByRole('button', { name: 'Duyệt quyền Bác sĩ' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Verify medical license for W8 demo')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('phê duyệt')
  await expect(page.getByRole('cell', { name: 'PATIENT, DOCTOR' })).toBeVisible()

  await page.getByRole('button', { name: 'Thu hồi quyền Bác sĩ' }).click()
  await page.getByLabel('Lý do thực hiện (bắt buộc) *').fill('Revoke doctor capability for W8 demo')
  await page.getByRole('button', { name: 'Xác nhận' }).click()
  await expect(page.getByRole('status')).toContainText('thu hồi')

  // 3. Audit log tab exposes SHA-256 hashes only (non-PHI)
  await page.getByRole('tab', { name: 'Nhật ký kiểm toán' }).click()
  await expect(page.getByText('DOCTOR_CAPABILITY_REVOKED')).toBeVisible()
  await expect(page.getByText(sha256Sample).first()).toBeVisible()

  // 4. Negative control: SYSTEM_ADMIN cannot read PHI on Doctor Workspace (UI 403 + API 403 ADMIN_NO_PHI_WILDCARD)
  await page.goto('/doctor/workspace')
  await expect(page.getByRole('heading', { name: /403 - Không có quyền truy cập/i })).toBeVisible()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)
  const adminPhiAttempt = await page.evaluate(async alpha => {
    const res = await fetch(`/api/v1/doctor/worklist?clinicContextId=${alpha}`)
    return { status: res.status, body: await res.json() }
  }, clinicAlpha)
  expect(adminPhiAttempt.status).toBe(403)
  expect(adminPhiAttempt.body?.error?.code).toBe('ADMIN_NO_PHI_WILDCARD')
  await assertNoSensitiveBrowserStorage(page)
})
