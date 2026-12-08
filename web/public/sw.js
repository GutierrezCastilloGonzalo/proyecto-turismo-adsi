// Service Worker de Tourism Hub (PWA + soporte Web Push)
self.addEventListener("install", () => {
  self.skipWaiting();
});

self.addEventListener("activate", (event) => {
  event.waitUntil(self.clients.claim());
});

// Manejador de notificaciones push (compatible con Web Push VAPID)
self.addEventListener("push", (event) => {
  if (!event.data) return;

  let payload = {
    title: "Tourism Hub",
    body: "",
    url: "/",
  };

  try {
    const parsed = event.data.json();
    payload = {
      title: parsed.title || "Tourism Hub",
      body: parsed.body || parsed.message || "",
      url: parsed.url || "/",
    };
  } catch {
    payload.body = event.data.text();
  }

  event.waitUntil(
    self.registration.showNotification(payload.title, {
      body: payload.body,
      icon: "/icons/icon-192x192.png",
      badge: "/icons/icon-192x192.png",
      data: { url: payload.url },
    }),
  );
});

self.addEventListener("notificationclick", (event) => {
  event.notification.close();
  const targetUrl = event.notification.data?.url || "/";

  event.waitUntil(
    self.clients
      .matchAll({ type: "window", includeUncontrolled: true })
      .then((clients) => {
        for (const client of clients) {
          if (client.url.includes(targetUrl) && "focus" in client) {
            return client.focus();
          }
        }
        return self.clients.openWindow(targetUrl);
      }),
  );
});
