import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { registerFirebaseServiceWorker } from './serviceWorker'

class Worker extends EventTarget { state: ServiceWorkerState = 'installing' }
const register = vi.fn()
beforeEach(() => {
  vi.stubGlobal('navigator', { serviceWorker: { register } })
  vi.stubGlobal('isSecureContext', true)
  vi.spyOn(console, 'log').mockImplementation(() => undefined)
  vi.spyOn(console, 'error').mockImplementation(() => undefined)
})
afterEach(() => { vi.useRealTimers(); vi.restoreAllMocks(); vi.unstubAllGlobals(); register.mockReset() })

it('waits for the first worker to activate before allowing push subscription', async () => {
  const worker = new Worker()
  const registration = { installing: worker, waiting: null, active: null }
  register.mockResolvedValue(registration)
  let settled = false
  const pending = registerFirebaseServiceWorker().then(value => { settled = true; return value })
  await Promise.resolve(); await Promise.resolve()
  expect(settled).toBe(false)
  worker.state = 'activated'; worker.dispatchEvent(new Event('statechange'))
  expect(await pending).toBe(registration)
})

it('uses an already active worker without waiting on the page-specific ready promise', async () => {
  const worker = new Worker(); worker.state = 'activated'
  const registration = { active: worker }
  register.mockResolvedValue(registration)
  expect(await registerFirebaseServiceWorker()).toBe(registration)
})

it('fails closed when installation is redundant and removes the listener', async () => {
  const worker = new Worker(); const remove = vi.spyOn(worker, 'removeEventListener')
  register.mockResolvedValue({ installing: worker })
  const pending = registerFirebaseServiceWorker()
  await Promise.resolve(); await Promise.resolve()
  worker.state = 'redundant'; worker.dispatchEvent(new Event('statechange'))
  expect(await pending).toBeNull()
  expect(remove).toHaveBeenCalledWith('statechange', expect.any(Function))
})

it('bounds activation waiting and releases its listener on timeout', async () => {
  vi.useFakeTimers()
  const worker = new Worker(); const remove = vi.spyOn(worker, 'removeEventListener')
  register.mockResolvedValue({ installing: worker })
  const pending = registerFirebaseServiceWorker()
  await vi.advanceTimersByTimeAsync(15000)
  expect(await pending).toBeNull()
  expect(remove).toHaveBeenCalledWith('statechange', expect.any(Function))
})
