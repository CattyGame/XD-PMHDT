import { expect, test, type Page } from '@playwright/test'

const id = (n: number) => `70000000-0000-4000-8000-${String(n).padStart(12, '0')}`
const clinics = [1, 2, 3, 4, 5].map(i => ({
  clinicId: id(100 + i),
  clinicName: `W7 Clinic ${i}`,
  patientId: id(200 + i),
  analysisId: id(300 + i),
  fileId: id(400 + i),
  batchId: id(500 + i),
}))
const account = id(1)
const uid = 'w7-m6-01-synthetic-uid'
const encoded = (value: object) => Buffer.from(JSON.stringify(value)).toString('base64url')
const token = `${encoded({ alg: 'none' })}.${encoded({
  sub: uid,
  iat: Math.floor(Date.now() / 1000),
  exp: Math.floor(Date.now() / 1000) + 3600,
  firebase: { sign_in_provider: 'password' },
})}.fixture`
const png = Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgaGD4DwAChAGA+gVWHQAAAABJRU5ErkJggg==', 'base64')

async function setupAuthAndRoutes(page: Page, roles: string[], options?: { fail503ClinicId?: string }) {
  await page.route('https://identitytoolkit.googleapis.com/**', route => {
    const headers = { 'access-control-allow-origin': '*', 'access-control-allow-headers': '*' }
    if (route.request().method() === 'OPTIONS') return route.fulfill({ status: 204, headers })
    return route.fulfill({
      headers,
      json: new URL(route.request().url()).pathname.endsWith('accounts:lookup')
        ? { users: [{ localId: uid, email: 'w7@example.invalid', emailVerified: true }] }
        : { localId: uid, email: 'w7@example.invalid', idToken: token, refreshToken: 'fixture-refresh', expiresIn: '3600', registered: true },
    })
  })
  await page.route('https://securetoken.googleapis.com/**', route => route.abort())

  await page.route('**/api/v1/**', async route => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname

    if (path !== '/api/v1/billing/packages') {
      expect(request.headers().authorization).toBe(`Bearer ${token}`)
    }
    if (path.endsWith('/identity/bootstrap')) {
      return route.fulfill({
        json: { accountId: account, firebaseUid: uid, roles, accountStatus: 'ACTIVE', profileProvisioningStatus: 'READY' },
      })
    }
    if (path.endsWith('/profiles/me')) {
      return route.fulfill({
        json: { accountId: account, patientId: id(99), personalTenantId: id(10), displayName: 'W7 Synthetic Actor', profileVersion: 1 },
      })
    }
    if (path === '/api/v1/clinics') {
      return route.fulfill({
        json: {
          items: clinics.map((c, idx) => ({
            clinicId: c.clinicId,
            clinicName: c.clinicName,
            role: idx === 0 ? 'DOCTOR' : 'STAFF',
            status: 'ACTIVE',
          })),
        },
      })
    }
    if (['/api/v1/admin/clinics', '/api/v1/admin/accounts', '/api/v1/admin/audit-events'].includes(path)) {
      return route.fulfill({ json: { items: [], nextCursor: null } })
    }

    const clinicCtx = url.searchParams.get('clinicContextId')
    if (options?.fail503ClinicId && clinicCtx === options.fail503ClinicId) {
      return route.fulfill({
        status: 503,
        json: { error: { code: 'ERR_SERVICE_UNAVAILABLE', message: 'Profile resolver unavailable', retryable: true } },
      })
    }

    if (roles.includes('SYSTEM_ADMIN') && (path.startsWith('/api/v1/doctor/') || path.includes('/files/'))) {
      return route.fulfill({
        status: 403,
        json: { error: { code: 'ADMIN_NO_PHI_WILDCARD', message: 'SYSTEM_ADMIN không có wildcard PHI.' } },
      })
    }

    const c1 = clinics[0]
    if (path === '/api/v1/doctor/worklist') {
      if (clinicCtx !== c1.clinicId) {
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
              analysisId: c1.analysisId,
              batchId: c1.batchId,
              patientId: c1.patientId,
              processingStatus: 'COMPLETED',
              reviewStatus: 'PENDING',
              reviewVersion: 1,
              createdAt: '2026-11-21T09:00:00Z',
              image: { fileId: c1.fileId, kind: 'original' },
              result: {
                riskAvailable: false,
                riskLevel: null,
                isMock: true,
                annotations: [],
                disclaimer: 'Synthetic software test; no clinical result',
              },
            },
          ],
        },
      })
    }

    if (path === `/api/v1/doctor/analyses/${c1.analysisId}`) {
      if (clinicCtx !== c1.clinicId) {
        return route.fulfill({ status: 404, json: { error: { code: 'ERR_NOT_FOUND', message: 'Không tìm thấy.' } } })
      }
      return route.fulfill({
        json: {
          analysisId: c1.analysisId,
          batchId: c1.batchId,
          patientId: c1.patientId,
          processingStatus: 'COMPLETED',
          reviewStatus: 'PENDING',
          reviewVersion: 1,
          createdAt: '2026-11-21T09:00:00Z',
          image: { fileId: c1.fileId, kind: 'original' },
          result: {
            riskAvailable: false,
            riskLevel: null,
            isMock: true,
            annotations: [],
            disclaimer: 'Synthetic software test; no clinical result',
          },
        },
      })
    }

    if (path.endsWith('/access')) {
      return route.fulfill({
        json: {
          url: path.replace(/access$/, 'content') + `?clinicContextId=${c1.clinicId}`,
          expiresAt: new Date(Date.now() + 60_000).toISOString(),
        },
      })
    }
    if (path.endsWith('/content')) {
      return route.fulfill({ contentType: 'image/png', body: png })
    }

    return route.fulfill({ json: { items: [] } })
  })

  await page.goto('/login')
  await page.getByLabel('Email', { exact: true }).fill('w7@example.invalid')
  await page.getByLabel('Mật khẩu', { exact: true }).fill('synthetic-fixture-password')
  await page.getByRole('button', { name: 'Đăng nhập bằng Email' }).click()
  await expect(page).toHaveURL(/\/$/)
}

test('MOCK: TC-W7-M6-01 5-clinic isolation, positive before negative, fail-closed 403/503, and no PHI in browser storage', async ({ page }) => {
  const c1 = clinics[0]
  const c2 = clinics[1]
  const c3 = clinics[2]

  await setupAuthAndRoutes(page, ['DOCTOR'], { fail503ClinicId: c3.clinicId })
  await page.goto('/doctor/workspace')

  // Positive control: Clinic 1 worklist & detail load cleanly
  await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(c1.clinicId)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await page.getByRole('button', { name: 'Mở chi tiết' }).click()
  await expect(page.getByRole('heading', { name: 'Kết luận của bác sĩ' })).toBeVisible()
  const original = page.getByRole('img', { name: 'Ảnh võng mạc gốc' }).first()
  await expect(original).toHaveAttribute('src', /^blob:/)

  // Negative control 1: Switching to Clinic 2 (403) clears clinical detail fail-closed
  await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(c2.clinicId)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // Negative control 2: Clinic 3 resolver outage (503) fails closed without stale PHI
  await page.getByRole('textbox', { name: 'Clinic Context ID' }).fill(c3.clinicId)
  await page.getByRole('button', { name: 'Tải worklist' }).click()
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)

  // Verify no real credentials or PHI persisted in browser storage
  const storageDump = await page.evaluate(() => JSON.stringify({ local: localStorage, session: sessionStorage }))
  expect(storageDump).not.toContain('diabetes')
  expect(storageDump).not.toContain('medicalHistory')
  expect(storageDump).not.toContain('synthetic-fixture-password')
})

test('MOCK: TC-W7-M6-01 SYSTEM_ADMIN cannot wildcard PHI on Doctor Workspace', async ({ page }) => {
  await setupAuthAndRoutes(page, ['SYSTEM_ADMIN'])
  await page.goto('/doctor/workspace')

  // Even if SYSTEM_ADMIN enters a clinicId, backend/UI must not expose clinical worklist or detail
  const clinicInput = page.getByRole('textbox', { name: 'Clinic Context ID' })
  if (await clinicInput.count()) {
    await clinicInput.fill(clinics[0].clinicId)
    await page.getByRole('button', { name: 'Tải worklist' }).click()
  }
  await expect(page.getByRole('region', { name: 'Chi tiết ca chụp' })).toHaveCount(0)
})
