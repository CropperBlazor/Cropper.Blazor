window.updateAvailable = new Promise((resolve, reject) => {
  if (!('serviceWorker' in navigator)) {
    const errorMessage = 'This browser doesn\'t support service workers'
    console.error(errorMessage)
    reject(errorMessage)
    return
  }

  let lastUpdateCheck = Date.now()
  const UPDATE_CHECK_INTERVAL_MS = 15 * 60 * 1000

  navigator.serviceWorker.register('service-worker.min.js')
    .then(registration => {
      document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && Date.now() - lastUpdateCheck >= UPDATE_CHECK_INTERVAL_MS) {
          lastUpdateCheck = Date.now()
          registration.update().catch(() => {})
        }
      })

      registration.onupdatefound = () => {
        const installingServiceWorker = registration.installing
        if (!installingServiceWorker) {
          return
        }

        installingServiceWorker.onstatechange = () => {
          if (installingServiceWorker.state === 'installed') {
            resolve(!!navigator.serviceWorker.controller)
          }
        }
      }
    })
    .catch(error => {
      console.error('Service worker registration failed with error:', error)
      reject(error)
    })

  navigator.serviceWorker.addEventListener('controllerchange', () => {
    resolve(true)
  })
})
