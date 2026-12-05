import { parseArgs } from 'node:util'
import { build } from 'vite'

const { values: { mode } } = parseArgs({
  options: { mode: { type: 'string', default: 'production' } },
})
if (mode === 'development') {
  throw new Error('Use npm run dev for the development server.')
}

process.env.NODE_ENV = 'production'
await build({ mode, configFile: 'vite.firebase-sw.config.ts' })
await build({ mode })
