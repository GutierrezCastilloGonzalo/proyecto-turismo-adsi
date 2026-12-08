# Autenticación y autorización

Cómo agregar un permiso: skill `new-permission`.

## Autenticación dual

1. **Browser:** cookie HttpOnly (`SessionAuthenticationHandler`) para `admin-tourism-hub`.
2. **API:** Bearer opaco; `access_token` (~30 min) y `refresh_token` (~14 días) hasheados SHA-256 en `auth.api_tokens`.

## Preferencias (`auth.account_preferences`)

`LauncherAppOrder`, `PinnedDockAppIds`, `MaxPinnedDockApps` (8), `Theme`, `IsDockVisible` (default `false` si no hay fila), `DockTransparency` (0–100, default **20** = aspecto actual del Dock: fondo 90% + blur-2xl). Endpoints bajo `/api/auth/preferences` (`PUT dock-transparency`).

## Flujos

- Password reset: `POST /api/auth/request-password-reset` → token DataProtection 1 h → `POST /api/auth/reset-password`.
- Sesiones: `GET /api/auth/sessions`, `DELETE .../{id}`, `DELETE .../others`.
- Cierre: `POST /api/auth/close-account` (password, `IsActive = false`, revoca sesiones).
- Alta de usuario del panel: crea o reutiliza `NaturalPerson` (DNI/PASSPORT) y liga `accounts.person_id`. 409 si esa persona ya tiene cuenta activa.
- Perfil: `GET /api/auth/me` (incluye ficha) y `PUT /api/auth/profile` (completar/editar ficha). Las cuentas sembradas (`AdminSeed`, `SellerSeed`) traen su ficha desde `Person:{FirstName,…,DocumentNumber}` en configuración: `SeedPersonLinker` busca la persona por documento o la crea, le cuelga el email y enlaza; sin `DocumentNumber` la cuenta queda sin ficha.

## Permisos

Claim persistido: **`{Resource}:{Action}`** (ej. `Account:ViewResource`). Atributo: `[AuthorizePermission("Account", "ViewResource")]`. Definición: `IResourceDefinition` + `PermissionsCatalog`. Superadmin: `*:*`.

### Roles sembrados

| Rol | Seeder | Config | Qué hace |
| :--- | :--- | :--- | :--- |
| `Superadmin` | `AdminSeedSeeder` (`Auth.AdminSeed`) | `AdminSeed:{Email,Password}` | Comodín `*:*`; crea la cuenta de sistema con sesión activa. |
| `Asesor` | `SellerSeedSeeder` (`Auth.SellerSeed`) | `SellerSeed:{Email,Password}` (opcional) | Vender sin administrar catálogos: reservas, clientes, pasajeros, abonos (crear, no devolver), órdenes de compra (ver, generar, editar, enviar/confirmar y anular; los pagos a proveedores no) y lectura de tours, tarifas, servicios y monedas. Con `Email` crea una cuenta demo normal (`MustChangePassword`) con su persona, y `Sales.SellerRecord` (orden 12) registra el `Seller` para que aparezca en Asesores. |

El rol Asesor **solo se crea si no existe**: los permisos que se ajusten desde Accesos › Roles no se pisan en el siguiente arranque. La lista vive en `SellerSeedSeeder.Permissions` y se valida contra `PermissionsCatalog` al sembrar, así un permiso mal escrito rompe el arranque en vez de perderse en silencio.

### Agregar un recurso de permisos: hay que tocar dos lugares

**Los dos catálogos no funcionan igual, y ésta es la trampa del módulo.**

| Catálogo | Cómo se arma | Qué pasa si falta |
| :--- | :--- | :--- |
| `GET /api/permissions` | **Lista escrita a mano** en `PermissionsCatalog.AllResources` | El recurso no existe para el picker: nadie puede asignarlo |
| `GET /api/permissions/modules` | **Reflexión** sobre `IPermissionModule` + `IModuleScopedResource` | — se arma solo |

Declarar el `IResourceDefinition` **no alcanza**: esa clase da las constantes que usa `[AuthorizePermission]`, pero el endpoint que alimenta el picker del admin no la lee. Si sólo se declara la clase, el módulo aparece en el catálogo de módulos **con el recurso adentro** mientras `/api/permissions` no lo conoce — el picker muestra el grupo vacío y nadie se entera de por qué.

Checklist:

1. `IResourceDefinition` + `IModuleScopedResource` en el Domain del módulo (las constantes de `[AuthorizePermission]`).
2. `IPermissionModule` del módulo, si es nuevo.
3. **La entrada a mano en `PermissionsCatalog.AllResources`**, con el mismo `ResourceName` y las mismas acciones.
4. Comprobarlo con la API levantada: `GET /api/permissions` tiene que devolver el recurso, y `GET /api/permissions/modules` listarlo bajo su módulo.
5. Correr el guard: `dotnet test --filter "CatalogConsistencyTests"` — falla si el paso 3 falta (recurso en reflexión ausente en el catálogo manual).

No hay error de compilación si te olvidás del paso 3.

### Al desplegar un permiso nuevo

Un recurso nuevo, una vez registrado en los dos catálogos, **entra desmarcado en todos los roles existentes**. Un rol es una lista explícita: nadie hereda lo que no tenía.

La consecuencia operativa, que sorprende cada vez: se despliega la funcionalidad y **los usuarios no la ven**. No es un bug, es que su rol nunca dijo que puede. **Superadmin sí la ve de entrada**, porque el comodín `*:*` corta antes de mirar la lista — así que probar con esa cuenta no prueba nada sobre el resto.

Asignarlos es configuración, no código: **Roles → editar el rol → picker agrupado por módulo → guardar**. Los permisos se resuelven **contra la base en cada request**, así que toma efecto en la siguiente llamada: no hay que reiniciar la API ni volver a iniciar sesión, como mucho un F5 en el admin.

Agrupación en el picker de roles: **módulo de dominio** (`IPermissionModule` + `IModuleScopedResource`), no app del launcher ni nombre de esquema. Suele coincidir 1 módulo = 1 esquema PostgreSQL. Catálogo: `GET /api/permissions/modules`. Huérfanos → sección «Otros».

Metadata anónima, consumida por el admin en tiempo de build (`pnpm generate`): `GET /api/permissions`, `GET /api/permissions/modules` y `GET /api/entity-translations/translatable`. Describen la forma del catálogo —qué recursos, módulos y campos traducibles existen—, no devuelven datos. El CRUD de traducciones sí exige permisos de `EntityTranslation`.

Lookup DNI/RUC (sesión autenticada, sin permiso extra): `GET /api/identity-lookup/by-dni/{dni}`, `GET /api/identity-lookup/by-ruc/{ruc}`.

Asesor propio (sesión autenticada, sin permiso extra): `GET /api/sellers/me` — resuelve el `Seller` ligado a la cuenta autenticada vía `ICurrentUserContext`, `null` (no 404) si no tiene uno. Solo por `AccountId` del token, nunca por un id arbitrario de terceros. Lo usa el admin para autoseleccionar "quién vende" al crear una reserva.

| Recurso | Acciones |
| :--- | :--- |
| `Account` | `ViewResource`, `Create`, `Update`, `Archive` |
| `Role` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `EmailDelivery` | `ViewResource`, `Retry` |
| `Currency` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete`, `Sync` |
| `ExchangeRate` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete`, `Sync` |
| `Language` | `ViewResource`, `Create`, `Update`, `SetDefault`, `Archive`, `Delete` |
| `Person` | `ViewResource`, `Create`, `Update` |
| `SupplierCategory` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Supplier` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `EntityTranslation` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Tour` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Service` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Recommendation` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `SupplierService` | `ViewResource`, `Create`, `Update`, `Delete` |
| `TourAddOn` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `VariantAttribute` | `ViewResource`, `Create`, `Update`, `Archive` |
| `TourTariff` | `ViewResource`, `Create`, `Update`, `Archive` |
| `Customer` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Seller` | `ViewResource`, `Create`, `Update`, `Archive`, `Delete` |
| `Booking` | `ViewResource`, `Create`, `Update`, `ChangeStatus` |
| `BookingItem` | `ViewResource`, `Create`, `Update`, `Delete` |
| `PaymentHolder` | `ViewResource`, `Create`, `Update`, `Archive` |
| `Payment` | `ViewResource`, `Create`, `Update`, `ChangeStatus`, `Refund`, `Archive` |
| `PurchaseOrder` | `ViewResource`, `Create`, `Update`, `ChangeStatus`, `Cancel` |
| `SupplierPayment` | `ViewResource`, `Create`, `Void` |
| `Assistant` | `UseChat` |

`Payment` separa `ChangeStatus` (aprobar/rechazar) y `Refund` de `Create` a propósito: quien registra un abono no debería ser quien lo da por bueno contra el banco, ni quien autoriza devolver plata.

`PurchaseOrder` (módulo `Purchases`): `Create` = generar desde los costos, `Update` = editar borrador/notas/vencimiento, `ChangeStatus` = enviar y confirmar, `Cancel` = anular. El Asesor tiene las cinco (anular incluido: el 422 al borrar un costo comprado le pide anular la orden). `SupplierPayment:*` queda para administración/contabilidad: `ViewResource` = cuentas por pagar (`GET /api/payables`; los pagos de una orden, con su voucher, viajan en el detalle de la orden, que pide `PurchaseOrder:ViewResource`), `Create` = registrar un pago (`POST /api/purchase-orders/{id}/payments`) y adjuntar su voucher (`POST /api/supplier-payments/{id}/receipt`), `Void` = anular un pago (`POST /api/supplier-payments/{id}/void`).

Asistente (`POST /api/assistant/chat`, permiso `Assistant:UseChat`): además del permiso lleva rate limiting propio (`assistant-chat`, 30 req/10min por IP). Los errores del proveedor LLM se devuelven como 502 genérico sin filtrar detalles.
