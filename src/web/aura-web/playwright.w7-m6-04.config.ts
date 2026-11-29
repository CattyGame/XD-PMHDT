import { defineConfig } from '@playwright/test'
import base from './playwright.batch-mock.config'

export default defineConfig({
  ...base,
  testMatch: ['**/w7-m6-04-four-role-regression.mock.e2e.ts'],
  workers: 1,
  outputDir: 'test-results/w7-m6-04',
})
