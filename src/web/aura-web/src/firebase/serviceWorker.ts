
export async function registerFirebaseServiceWorker():
  Promise<ServiceWorkerRegistration | null> {

  if (!('serviceWorker' in navigator)) {
    console.warn('Trình duyệt không hỗ trợ Service Worker')
    return null
  }

  if (!window.isSecureContext) {
    console.warn('FCM cần HTTPS hoặc localhost')
    return null
  }

  try {
    const registration = await navigator.serviceWorker.register(
      '/firebase-messaging-sw.js',
      { scope: '/firebase-messaging-scope/' }
    )

    if (registration.active?.state !== 'activated') {
      const worker = registration.installing ?? registration.waiting ?? registration.active
      if (!worker) throw new Error('Service Worker chưa sẵn sàng.')
      // ready follows the page scope; our messaging worker has its own scope.
      await new Promise<void>((resolve, reject) => {
        const finish = (error?: Error) => {
          clearTimeout(timeout)
          worker.removeEventListener('statechange', changed)
          if (error) reject(error)
          else resolve()
        }
        const changed = () => {
          if (worker.state === 'activated') finish()
          else if (worker.state === 'redundant') finish(new Error('Service Worker không thể kích hoạt.'))
        }
        const timeout = setTimeout(() => finish(new Error('Hết thời gian kích hoạt Service Worker.')), 15000)
        worker.addEventListener('statechange', changed)
        changed()
      })
    }

    console.log('Firebase Service Worker đã đăng ký')
    return registration

  } catch (error) {
    console.error('Không thể đăng ký Service Worker:', error)
    return null
  }
}
