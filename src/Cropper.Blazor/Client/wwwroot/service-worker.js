// In development, always fetch from the network and do not register a no-op fetch handler.
// Caching in development can serve stale fingerprinted Blazor WebAssembly assets.
self.addEventListener('install', () => {
  self.skipWaiting();
});

self.addEventListener('activate', (event) => {
  event.waitUntil(self.clients.claim());
});
