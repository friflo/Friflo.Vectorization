// app-sw.js
const CACHE = 'app-2026-12-07-1724';   // bump when static app/data assets change

// Precache only small, guaranteed-existing app assets (avoid 404s in addAll)
const PRECACHE = ['./timer.js', './webrtc-interop.js'];

self.addEventListener('install', (event) => {
    event.waitUntil(
        caches.open(CACHE)
            .then((cache) => cache.addAll(PRECACHE))
            .then(() => self.skipWaiting())
    );
});

self.addEventListener('activate', (event) => {
    event.waitUntil(
        caches.keys()
            // Remove older versions of this app cache
            .then((keys) => Promise.all(keys.filter((k) => k !== CACHE).map((k) => caches.delete(k))))
            .then(() => self.clients.claim())
    );
});

async function loadAssetWithBr(req, cache) {
    const url = new URL(req.url);

    // Try Brotli-compressed file (.br) first for binary/data assets and decompress via stream
    if (!/\.(m?js|html|css|json|webmanifest)$/i.test(url.pathname) && typeof DecompressionStream === 'function') {
        try {
            const brUrl = new URL(req.url);
            brUrl.pathname = `${brUrl.pathname}.br`;
            const brRes = await fetch(brUrl.toString(), { cache: req.cache });
            if (brRes.ok && brRes.status === 200 && brRes.body) {
                const decompressed = new Response(brRes.body.pipeThrough(new DecompressionStream('brotli')), {
                    headers: brRes.headers
                });
                cache.put(req, decompressed.clone());
                return decompressed;
            }
        } catch {
            // Fall back to plain file when .br is missing or decompression fails
        }
    }

    const res = await fetch(req);
    if (res.ok && res.status === 200) {
        cache.put(req, res.clone());
    }
    return res;
}

self.addEventListener('fetch', (event) => {
    const req = event.request;
    const url = new URL(req.url);

    // Only intercept same-origin GET requests; leave WebSocket/WebRTC untouched
    if (req.method !== 'GET' || url.origin !== self.location.origin) return;

    event.respondWith(
        caches.open(CACHE).then(async (cache) => {
            const cached = await cache.match(req);
            if (cached) return cached;
            return loadAssetWithBr(req, cache);
        })
    );
});