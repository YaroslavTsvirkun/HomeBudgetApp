// Service worker «Домашнього бюджету»: застосунок відкривається без мережі й показує останні завантажені дані.
// Реєструється лише у збірці для розгортання (див. src/lib/offline.ts), у режимі розробки Vite його немає.
//
// Стратегії:
//   * сторінки (навігація) — спершу мережа, без неї — збережена оболонка index.html;
//   * /assets/* — спершу кеш: імена файлів містять хеш вмісту, тож файл за адресою не змінюється;
//   * значок, маніфест та іконки оболонки — спершу кеш, бо без них оболонка без мережі показувалася б зі зламаними зображеннями;
//   * GET /api/* — спершу мережа, без неї — остання успішна відповідь. Зміни (POST, PUT, DELETE) не кешуються
//     й без мережі завершуються помилкою, яку показує сторінка.
// Кеш відповідей API містить фінансові дані, тож сторінка видаляє його під час виходу (clearOfflineData).

const shellCache = "homebudget-shell-v1";
const assetCache = "homebudget-assets-v1";
const apiCache = "homebudget-api-v1";
const currentCaches = new Set([shellCache, assetCache, apiCache]);
const shellUrls = ["/", "/favicon.svg", "/manifest.webmanifest", "/icons/icon-192.png"];
const shellFiles = new Set(shellUrls.filter((url) => url !== "/"));

self.addEventListener("install", (event) => {
  event.waitUntil(caches.open(shellCache).then((cache) => cache.addAll(shellUrls)).then(() => self.skipWaiting()));
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((key) => key.startsWith("homebudget-") && !currentCaches.has(key)).map((key) => caches.delete(key))))
      .then(() => self.clients.claim()),
  );
});

self.addEventListener("fetch", (event) => {
  const request = event.request;
  const url = new URL(request.url);
  // Keycloak та інші сервери — повз service worker: вхід без мережі все одно неможливий.
  if (request.method !== "GET" || url.origin !== self.location.origin) {
    return;
  }
  if (url.pathname.startsWith("/api/")) {
    event.respondWith(networkFirst(request, apiCache));
  } else if (request.mode === "navigate") {
    event.respondWith(navigation(request));
  } else if (url.pathname.startsWith("/assets/")) {
    event.respondWith(cacheFirst(request, assetCache));
  } else if (shellFiles.has(url.pathname)) {
    event.respondWith(cacheFirst(request, shellCache));
  }
});

async function networkFirst(request, cacheName) {
  const cache = await caches.open(cacheName);
  try {
    const response = await fetch(request);
    if (response.ok) {
      await cache.put(request, response.clone());
    }
    return response;
  } catch (error) {
    const cached = await cache.match(request);
    if (cached) {
      return cached;
    }
    throw error;
  }
}

async function navigation(request) {
  const cache = await caches.open(shellCache);
  try {
    const response = await fetch(request);
    // Усі адреси застосунку віддають ту саму оболонку, тож зберігаємо її під «/».
    if (response.ok) {
      await cache.put("/", response.clone());
    }
    return response;
  } catch {
    return (await cache.match("/")) ?? Response.error();
  }
}

async function cacheFirst(request, cacheName) {
  const cache = await caches.open(cacheName);
  const cached = await cache.match(request);
  if (cached) {
    return cached;
  }
  const response = await fetch(request);
  if (response.ok) {
    await cache.put(request, response.clone());
  }
  return response;
}
