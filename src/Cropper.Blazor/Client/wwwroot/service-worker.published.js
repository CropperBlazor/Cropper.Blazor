// Caution! Be sure you understand the caveats before publishing an application with
// offline support. See https://aka.ms/blazor-offline-considerations

self.importScripts('./service-worker-assets.js')
self.addEventListener('install', event => {
  event.waitUntil(onInstall());
})
self.addEventListener('activate', event => {
  event.waitUntil(onActivate())
})
self.addEventListener('fetch', event => event.respondWith(onFetch(event)))

const cacheNamePrefix = 'offline-cache-'
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`
const runtimeMediaCacheName = `${cacheNamePrefix}media-${self.assetsManifest.version}`
// Precache core app shell & runtime assets only; defer large demo photos to runtime cache-first so initial WASM boot isn't throttled.
const offlineAssetsInclude = [/\.wasm$/, /\.html$/, /\.js$/, /\.json$/, /\.css$/, /\.woff2?$/, /\.ico$/, /\.svg$/, /\.blat$/, /\.dat$/]
const offlineAssetsExclude = [/^service-worker\.js$/, /^service-worker\.min\.js$/, /\.br$/, /\.gz$/]
const runtimeMediaPattern = /\.(png|jpe?g|webp|avif|gif)$/i

/* eslint-disable-next-line no-unused-vars */
async function onInstall (event) {
  console.info('Service worker: Install')

  // Fetch and cache core app shell items from the assets manifest
  const assetsRequests = self.assetsManifest.assets
    .filter(asset => offlineAssetsInclude.some(pattern => pattern.test(asset.url)))
    .filter(asset => !offlineAssetsExclude.some(pattern => pattern.test(asset.url)))
    .map(asset => new Request(asset.url, { integrity: asset.hash, cache: 'default' }))

  await caches.open(cacheName)
    .then(cache => cache.addAll(assetsRequests))
    .then(() => {
      return self.skipWaiting()
    })
}

/* eslint-disable-next-line no-unused-vars */
async function onActivate (event) {
  console.info('Service worker: Activate')

  // Delete unused caches
  const cacheKeys = await caches.keys()
  await Promise.all(cacheKeys
    .filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName && key !== runtimeMediaCacheName)
    .map(key => caches.delete(key)))
}

async function onFetch (event) {
  if (event.request.method !== 'GET') {
    return fetch(event.request)
  }

  const cache = await caches.open(cacheName)

  if (event.request.mode === 'navigate') {
    // Prefer prerendered route HTML if cached before falling back to root index.html
    const cachedRoute = await cache.match(event.request)
    if (cachedRoute) {
      return cachedRoute
    }

    const cachedIndex = await cache.match('index.html')
    return cachedIndex || fetch(event.request)
  }

  const cachedResponse = await cache.match(event.request)
  if (cachedResponse) {
    return cachedResponse
  }

  // Runtime cache-first for demo images so they don't compete with initial WASM boot
  if (runtimeMediaPattern.test(new URL(event.request.url).pathname)) {
    const mediaCache = await caches.open(runtimeMediaCacheName)
    const cachedMedia = await mediaCache.match(event.request)
    if (cachedMedia) {
      return cachedMedia
    }

    const networkMedia = await fetch(event.request)
    if (networkMedia && networkMedia.ok) {
      mediaCache.put(event.request, networkMedia.clone())
    }
    return networkMedia
  }

  return fetch(event.request)
}
