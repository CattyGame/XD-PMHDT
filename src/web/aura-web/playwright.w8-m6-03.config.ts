import { defineConfig } from '@playwright/test'
import base from './playwright.batch-mock.config'

export default defineConfig({
  ...base,
  testMatch: ['**/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts'],
  workers: 1,
  outputDir: 'test-results/w8-m6-03',
})
