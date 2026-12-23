const CACHE_VERSION = "nguyetcat-pos-v1";

self.addEventListener("install", (event) => {
    self.skipWaiting();
});

self.addEventListener("activate", (event) => {
    event.waitUntil(
        caches.keys().then((keys) =>
            Promise.all(
                keys.filter((k) => k !== CACHE_VERSION).map((k) => caches.delete(k))
            )
        ).then(() => self.clients.claim())
    );
});

// Network-first minimal SW: never caches auth, HTML, API or POST responses.
self.addEventListener("fetch", (event) => {
    const req = event.request;
    if (req.method !== "GET") return;

    const url = new URL(req.url);
    if (url.origin !== self.location.origin) return;

    if (
        url.pathname.startsWith("/hubs/") ||
        url.pathname.includes("Json") ||
        url.pathname.includes("DangNhap") ||
        url.pathname.includes("DangXuat") ||
        url.pathname.includes("TraCuu") ||
        url.pathname.includes("ThanhToan")
    ) {
        return;
    }

    event.respondWith(fetch(req));
});
