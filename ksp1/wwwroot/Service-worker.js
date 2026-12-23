const CACHE_NAME = 'caricep-v1.2.0';
const AUTH_PATHS = ['/giris', '/kayit'];

const CORE_ASSETS = [
    '/',
    '/offline.html',
    '/manifest.json',
    '/css/site.css',
    '/js/site.js',
    '/lib/bootstrap/bootstrap.min.css',
    '/images/caricep-icon.svg',
    '/images/caricep-og.svg',
    '/images/icon-152x152.png',
    '/images/icon-192x192.png',
    '/images/icon-512x512.png'
];

self.addEventListener('install', event => {
    self.skipWaiting();
    event.waitUntil(
        caches.open(CACHE_NAME).then(cache => Promise.all(
            CORE_ASSETS.map(url => cache.add(url).catch(() => null))
        ))
    );
});

self.addEventListener('message', event => {
    if (event.data && event.data.type === 'SKIP_WAITING') {
        self.skipWaiting();
    }
});

self.addEventListener('activate', event => {
    event.waitUntil(
        caches.keys().then(cacheNames => Promise.all(
            cacheNames
                .filter(name => name !== CACHE_NAME)
                .map(name => caches.delete(name))
        ))
    );
    self.clients.claim();
});

self.addEventListener('fetch', event => {
    const req = event.request;
    const url = new URL(req.url);

    if (req.method !== 'GET' || url.origin !== self.location.origin) {
        return;
    }

    if (AUTH_PATHS.includes(url.pathname)) {
        event.respondWith(fetch(req, { cache: 'no-store' }));
        return;
    }

    if (req.mode === 'navigate' || req.headers.get('accept')?.includes('text/html')) {
        event.respondWith(
            fetch(req)
                .then(response => {
                    const contentType = response.headers.get('content-type') || '';

                    if (response && response.status === 200 && !response.redirected && contentType.includes('text/html')) {
                        caches.open(CACHE_NAME).then(cache => cache.put(req, response.clone()));
                    }

                    return response;
                })
                .catch(() => caches.match(req).then(cached => cached || caches.match('/offline.html')))
        );
        return;
    }

    if (url.pathname.match(/\.(css|js|png|jpg|jpeg|svg|ico|woff|woff2|ttf|webp)$/i) || url.pathname.includes('/lib/')) {
        event.respondWith(
            caches.match(req).then(cached => {
                if (cached) {
                    event.waitUntil(
                        fetch(req)
                            .then(response => {
                                if (response && response.status === 200) {
                                    return caches.open(CACHE_NAME).then(cache => cache.put(req, response.clone()));
                                }

                                return null;
                            })
                            .catch(() => null)
                    );

                    return cached;
                }

                return fetch(req)
                    .then(response => {
                        if (response && response.status === 200) {
                            caches.open(CACHE_NAME).then(cache => cache.put(req, response.clone()));
                        }

                        return response;
                    })
                    .catch(() => caches.match('/offline.html'));
            })
        );
    }
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    const targetUrl = event.notification.data?.url || '/Home/Index';

    event.waitUntil(
        clients.matchAll({ type: 'window', includeUncontrolled: true }).then(windowClients => {
            for (const client of windowClients) {
                if (client.url.startsWith(self.location.origin) && 'focus' in client) {
                    return client.focus().then(() => client.navigate ? client.navigate(targetUrl) : client);
                }
            }

            return clients.openWindow ? clients.openWindow(targetUrl) : undefined;
        })
    );
});
