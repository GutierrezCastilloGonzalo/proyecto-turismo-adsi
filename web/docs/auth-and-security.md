# Autenticación y cuenta (admin)

Cookie HttpOnly `tourism-hub.session`. Sesión: `GET /api/auth/me` (`useSession`, incluye `person` si la cuenta está ligada). Completar ficha: `PUT /api/auth/profile`. 401 en el layout del dashboard → `/login?returnUrl=...`. Proxy Edge: `src/proxy.ts`.

Claims de UI: `Resource:Action`. Launcher: `permission` string. Nav: `permissions` array. Wildcard `*:*`. El picker de roles agrupa por módulo de dominio (`GET /api/permissions/modules`); fallback en `src/lib/static-data.ts` (incluye módulo Sales: `Customer`, `Seller`).

## Rutas de cuenta

| Ruta | Qué es |
| :--- | :--- |
| `/account/profile` | Email, roles y ficha civil (`NaturalPerson`) |
| `/account/preferences` | Pins del dock (máx. 8), visibilidad (default oculta), cristal del Dock (default 20 = aspecto actual), reset |
| `/account/security` | Cambio de password, `mustChangePassword`, close-account |
| `/account/sessions` | Listar / revocar / cerrar las demás |

Públicas: `/login` (remember me), `/forgot-password`, `/reset-password`. El matcher de `src/proxy.ts` excluye además los activos PWA (`/manifest.webmanifest`, `/sw.js`, `/icons/*`, `/images/*`, `/geo/*`).
