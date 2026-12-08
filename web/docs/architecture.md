# Arquitectura — Admin Tourism Hub

Next.js 16 (App Router), React 19, Tailwind v4, Base UI. Recetas: `.claude/skills/` (`new-feature`, `new-table`, `new-form`, `form-page-layout`, `new-app-launcher`, `contextual-help`, `sync-openapi`).

## Rutas

```
src/app/
├── (auth)/          login, forgot-password, reset-password
└── (dashboard)/
    ├── dashboard/       dashboard comercial de ventas: KPIs con comparativas, evolución diaria multimoneda, distribución de monedas, rankings de asesores y tours, demografía y mapa mundial SVG de pasajeros
    ├── account/     profile, preferences, security, sessions
    ├── users/
    ├── roles/
    ├── exchange-rates/  sync multi-fuente (BCRP, Frankfurter, ExchangeRate-API por par)
    │   └── currencies/  (moneda vive dentro de Tipos de Cambio, no como app propia)
    ├── languages/
    ├── tours/           ficha: duración + Itinerario inline (recorrido con alta/edición por día) + Precios (costos, tarifario) + Duplicar con secciones
    │   └── labels/      etiquetas del tour, pestañas de la app Tours
    │       ├── categories/
    │       ├── destinations/
    │       └── tags/    "palabras clave" en la UI
    ├── variant-attributes/  catálogo global de ejes y valores del tarifario
    ├── billing/         cobranzas transversales: abonos por verificar y cuentas por cobrar
    ├── payables/        cuentas por pagar a proveedores: saldo por vencimiento y totales por moneda
    ├── purchase-orders/ sólo [orderId]: detalle de la orden de compra (líneas, transiciones, pagos y voucher), sin listado
    ├── services/
    ├── recommendations/
    ├── suppliers/       ficha: datos + tarifario de compra anidado
    │   └── categories/
    ├── customers/
    ├── sellers/
    ├── email-deliveries/
    └── notifications/
```

> **Salidas eliminada:** la app `departures` se retiró del admin. Desaparecieron las
> rutas `/departures` y `/departures/[departureId]`, junto con el manifiesto de
> pasajeros y su exportación (fuera del admin). Se conservan Incidencias
> (`/incidents`) y Central de Reservas (`/booking-services`, luego también
> eliminada — ver nota siguiente). Gate anti-regresión:
> `bash scripts/check-no-departures.sh`.
>
> **Central de Reservas eliminada:** la app `booking-services` (kanban
> `/booking-services`) se retiró del admin, junto con la pestaña **Liquidación**
> de la ficha de reserva. Se conservan Incidencias (`/incidents`), Reservas
> (`/bookings`) y Cobranzas (`/billing`). Gate anti-regresión:
> `bash scripts/check-no-booking-services.sh`.

Feature folder: `page.tsx` delgada + `_components/` + `_hooks/` + `_schemas/`. Fichas de alta/edición y Mi cuenta: `FormLayout` a todo el ancho del main (skill `form-page-layout`). Datos de API en TanStack Query (`src/lib/api.ts`), no en Zustand. Tipos: `components["schemas"]` en `api-types.d.ts` (`pnpm generate`). Zustand solo UI (dock, launcher, table stores). El formulario de proveedores y clientes consulta `GET /api/identity-lookup/by-dni/{dni}` y `GET /api/identity-lookup/by-ruc/{ruc}`. Clientes eligen idioma de cotización; asesores son solo persona natural y pueden vincular una cuenta. En ficha de proveedor: tarifario `supplier_services` (moneda del catálogo) y, con `PurchaseOrder:ViewResource`, la sección **Órdenes de compra/servicios** (`suppliers/_components/supplier-purchases-band.tsx`): el saldo por pagar por moneda (los `totals` de `GET /api/payables?SupplierId=…`, sólo con `SupplierPayment:ViewResource`) y las órdenes del proveedor (`GET /api/purchase-orders?SupplierId=…`, anuladas incluidas, de la más nueva a la más vieja) con filtro de estado y paginación. En ficha de tour, la pestaña **Precios** tiene dos sub-pestañas, en este orden: Costos y Tarifario; la sub-pestaña activa se persiste en la URL (`?tab=rates&subtab=...`), igual que la pestaña principal (`?tab=`). Tarifario es una sola vista en tres pasos — precio base → criterios con sus opciones y ajustes → tabla de precios calculada en el cliente (`pricing/pricing-math.ts`, espejo de `VariantPricingService`) con precios por tamaño de grupo por fila; el concepto "variante" no aparece en la UI (ver `docs/work-iteraciones.md`). El precio base ya no se tipea a mano: se elige moneda y se calcula, con la última tasa disponible de cada par, sumando los costos de itinerario `PER_PERSON` (`suppliers.itinerary_costs`) convertidos con el tipo de cambio vigente — un badge "Calculado"/"Manual" distingue el origen (`basePriceSource`); al elegir la moneda calcula de una vez con la última tasa y lista arriba los pares que faltan (moneda del costo → moneda elegida), cada uno con «Sincronizar» —trae la tasa de hoy desde BCRP/Frankfurter/ExchangeRate-API con vista previa y confirmación, vía `POST /api/tours/{id}/tariff/exchange-rates/sync[/preview]` (permiso `TourTariff:Update`, solo pares que el tour necesita)— y «Cargar a mano» (`/exchange-rates/new` con el par precargado); con varios pares falta «Sincronizar todos» (`pricing/rate-sync-all-dialog.tsx`): previsualiza en tandas de 3, dice qué va a guardar y guarda un par por vez informando cuáles fallaron. Costos de itinerario: el picker de servicio sólo muestra los que ya tienen tarifa de proveedor cargada; al elegir uno, el proveedor se autocompleta (o se deja elegir si hay varios) y bloquea Monto/Moneda con su tarifa. La ficha también lleva una "hoja de ruta" lateral (`tour-booking-readiness.tsx`) que dice qué falta para que el tour sea vendible — trae su resumen de un solo endpoint agregado (`GET /api/tours/{id}/booking-readiness`, conteos y nombres, no listas completas) en vez de pedir itinerarios/imágenes/servicios/recomendaciones enteros; Tarifario y criterios de precio siguen aparte (permiso propio). Las etiquetas legibles de variante y de línea de reserva las arma el backend, no el cliente: pueden referenciar valores de un eje ya archivado que el front no sabría resolver. Etiquetas del tour (categoría/destino/palabra clave — la API las sigue llamando `Tag`): tres catálogos maestros independientes bajo `/tours/labels/*`, pestañas de la app Tours (`ToursAppTabs`: Tours · Etiquetas, igual que `SuppliersAppTabs`) y dentro de Etiquetas las sub-pestañas `LabelsTabs` (Categorías · Destinos · Palabras clave, como Precios en la ficha), mismo patrón CRUD que `/recommendations`. No son app propia del lanzador: existen para describir tours. La asignación a un tour vive dentro del tab "Datos" de su ficha (sección "Etiquetas", `FormBand` a todo el ancho), con un único botón "Guardar cambios" para el tour y las 3 clasificaciones — no hay guardado independiente por catálogo. Cada campo es un `CatalogTagsField` (tags con alta al vuelo) sobre `EntitySearchField` en modo `multiple`, con paginación server-side vía `useInfiniteQuery` (skill `new-async-picker`, opción B).

## Traducciones de catálogo

El nombre y la descripción de tours, servicios y recomendaciones **no viven en la entidad**: el
español se edita en el formulario y el backend lo espeja a `locale = 'es'`; los idiomas de landing
existen sólo en `i18n.entity_translations`.

En el admin eso es un panel lateral por entidad, no una sección propia:
`src/components/entity-i18n/` (provider, trigger con chip de cobertura, sheet),
`src/hooks/use-entity-translations.ts` y `src/lib/i18n/`. Se monta envolviendo la ficha con
`EntityI18nProvider` y colocando `EntityTranslationsTrigger`; el botón queda deshabilitado hasta
que la entidad tenga id, y el panel abre en sólo lectura sin permiso de escritura.

Qué es traducible lo decide el `TranslatableRegistry` del backend, materializado en build por
`scripts/generate-translatable.mjs` contra `GET /api/entity-translations/translatable`. Ese
endpoint emite los códigos de input en **mayúsculas** (`TEXT` / `TEXTAREA`); el generador los
normaliza y falla ruidoso ante un código desconocido.

## Tiempo real

SignalR `/hubs/realtime`, Web Push (VAPID).

## Asistente IA

Widget flotante (`src/components/assistant/`) disponible en todo `(dashboard)`:
FAB circular de 64px con icono robot que abre un panel lateral derecho de 480px
(`lg:pr-[480px]` en el layout empuja el contenido en vez de taparlo; en móvil va
a ancho completo encima). Gateado por `Assistant:UseChat` vía
`useAuthorization().canAccessPermission` — sin permiso no se renderiza nada.

Consume `POST /api/assistant/chat` por SSE con `fetch` + `ReadableStream`
propio (sin librería de streaming): burbujas con avatares, indicador de
"escribiendo" de tres puntos, spinner con nombre de la tool en curso y
`AssistantMarkdown` (`react-markdown` + GFM, **sin** `rehype-raw`: el HTML del
modelo se escapa, no se ejecuta). Los enlaces internos `/...` usan `next/link`.
Marcado como beta (`Badge variant="warning"` + `BetaBanner`), igual que
Correspondencia y Envíos de Correo. Ver permisos y tools en
`api-tourism-hub/docs/assistant.md`.

## Backend URL bakeada

`NEXT_PUBLIC_BACKEND_URL` se bakea en `next build` vía `ARG` del Dockerfile
(`src/lib/api.ts:29-33` la exige). Cambiar URL exige rebuild + repush + repull.
Ver `ARG` en Jenkins. Sin override runtime.

| Entorno | `NEXT_PUBLIC_BACKEND_URL` actual |
| ------- | -------------------------------- |
| staging | `https://staging.example.com/` |

## Contenido enriquecido

Los relatos de itinerario usan `src/components/rich-content/`: Tiptap para
edición y un renderer allowlistado para visualización. El contrato es HTML
sanitizado por la API; se permiten párrafos, saltos, énfasis y listas.

## Roadmap admin (cómo vamos, 17 set 2026)

Rama `work/iteraciones` (ambos repos, sin mergear a `develop` todavía — ver
`docs/work-iteraciones.md` para el detalle): tipo de cambio con sync multi-fuente
(BCRP/Frankfurter/ExchangeRate-API, gate de moneda al calcular), precio base del tarifario
calculado desde costos de itinerario (`Calculado`/`Manual`), diálogo de costos de itinerario con
proveedor autocompletado, hoja de ruta del tour sobre un endpoint agregado, y persistencia de la
sub-pestaña de Precios en la URL.

**Paquetes (2026-09-21, fase A, `feat/booking-packages`):** la reserva ya no es de un tour. El alta (`booking-form.tsx`) pide nombre del paquete (opcional: vacío = el backend lo arma "X + W" con los tours de las líneas; el automático se muestra como placeholder para que vaciar el campo vuelva al automático), cliente, vendedor, idioma, moneda y **fecha tentativa** (opcional en cotización). La ficha titula con `name`, muestra el código y "Fecha tentativa"/"Viaja el" según estado, y avisa en ámbar si falta fecha. `booking-items-band.tsx` agrupa las líneas por tour en el orden del paquete (cabecera con pax y subtotal del tour) y muestra por línea el chip de tipo de cambio congelado ("1 USD = 3.3809 PEN · 14/09/26"). `booking-item-dialog.tsx` tiene un paso previo de **tour**: busca cualquier tour activo y después se elige la combinación de la variante. Confirmar se deshabilita, con tooltip, si falta fecha o no hay línea de tour — las mismas reglas del backend. Listado y cuentas por cobrar muestran "Paquete" en vez de tour. **Fase B:** la ficha gana la pestaña **Itinerario** (`bookings/_components/itinerary/booking-itinerary-tab.tsx`): los días que trajo cada tour (badge con el tour; "Agregado a mano" si no viene de ninguno; "Editado" si difiere de la plantilla), con la misma placa + sendero + tarjeta de la línea de tiempo del tour, editables inline (`booking-itinerary-day-editor.tsx`, sin i18n), reordenables por arrastre (`@dnd-kit/sortable`) o con ↑/↓, "Agregar un día", borrar día, "Volver a la plantilla · Tour" por línea (avisa cuántos días editados se pierden) y, dentro de cada día, sus costos (reusa `ItineraryCostDialog` de tours con `onSubmit` propio). Todo sólo en cotización. Quitar un tour desde Venta avisa si tiene días editados. Confirmar cotización avisa en ámbar si el itinerario está vacío (no bloquea: sin días no se generarán tareas de compra). Hooks en `_hooks/use-booking-itineraries.ts`, que invalidan también la reserva porque reordenar puede cambiar el nombre del paquete. **Fase C (`feat/booking-services-recommendations`):** la ficha de reserva suma las pestañas **Servicios** (`bookings/_components/services/booking-services-tab.tsx`, dos columnas Incluidos/No incluidos con el mismo patrón visual de `CatalogPickerColumn` que `TourServicesTab`) y **Recomendaciones** (`bookings/_components/recommendations/booking-recommendations-tab.tsx`, alineada con `TourRecommendationsTab`): snapshots informativos congelados en el idioma de la reserva al agregar cada tour, editables inline, reordenables con ↑/↓ y con alta desde catálogo o texto libre mientras la reserva esté en `QUOTE`. **Compras desde el itinerario (2026-11-11, `feat/purchases-itinerary`):** cada costo lleva un badge con su compra (Sin compra / Sin proveedor / Borrador · Enviada · Confirmada + código de la orden), derivado de `GET /api/bookings/{bookingId}/purchase-orders` cruzando `lines[].bookingItineraryCostId` con el costo y descartando las órdenes `CANCELLED` (no hay endpoint por costo; los badges esperan a que la lista cargue); "Generar compra" por costo y "Generar compras" en la cabecera llaman a `POST .../purchase-orders/generate` (con `costIds: [id]`, o `{}` = todos los elegibles) y muestran toast o un resumen de órdenes nuevas, borradores ampliados y omitidos (sin proveedor / gratis / ya comprado). Generar sólo aparece con la reserva `CONFIRMED` (la API responde 409 en cotización o cancelada); los badges se ven en cualquier estado, porque una reserva revertida a cotización puede tener órdenes vivas. Permisos `PurchaseOrder:ViewResource` (badges) y `PurchaseOrder:Create` (botones; ambos piden además ver, para no ofrecer lo ya comprado), en `src/lib/purchase-permissions.ts`. Borrar un costo o un día, o "volver a la plantilla", con un costo ya comprado devuelve 422 y el toast del hook muestra el `detail` de la API (sólo pasa si una reserva confirmada con órdenes vivas se revierte a cotización, que es cuando el itinerario vuelve a editarse). Hooks en `_hooks/use-itinerary-purchases.ts`. **Detalle de la orden y cuentas por pagar (2026-11-12, `feat/purchases-orders`):** el código de la orden en el badge del costo es un enlace a `/purchase-orders/[orderId]`, y la ficha de la reserva gana la pestaña **Por pagar** (`?tab=purchases`) (`PurchaseOrder:ViewResource`, en cualquier estado de la reserva; badge con las órdenes que piden hablar con el proveedor) con la misma lista `GET …/purchase-orders`. La pestaña activa de la reserva va en `?tab=` (como en el tour), así volver desde la orden cae en Por pagar; cancelar o revivir la reserva invalida también sus compras. El detalle (`purchase-orders/`) muestra cabecera, avisos (`bookingCancelled`, `requiresSupplierRefund`, motivo de anulación), líneas editables sólo en borrador (`PurchaseOrder:Update`), Enviar / Confirmar con código del proveedor (`:ChangeStatus`), Anular con motivo (`:Cancel`), notas y vencimiento (`:Update`, mientras no esté anulada) y los pagos: registrar (`SupplierPayment:Create`, sólo enviada o confirmada y hasta el saldo), anular con motivo (`:Void`) y adjuntar o reemplazar el voucher (`:Create`, config `SupplierPayment.Receipt`). Sin permisos `SupplierPayment:*` (el Asesor) los pagos se ven en lectura. Toda mutación invalida el detalle, la lista de la reserva, `/api/payables` y `/api/purchase-orders` (sección "Órdenes de compra/servicios" del proveedor) (`PURCHASE_ORDER_INVALIDATES`); generar compras y cancelar o revivir la reserva también invalidan `/api/purchase-orders`. `/payables` es la vista transversal (permiso `SupplierPayment:ViewResource`).

## Ayuda contextual auto-instructiva

Una sola guía por pantalla: botón flotante abajo a la izquierda (`PageHelpPopover`, montado en `(dashboard)/layout.tsx`, también en el lanzador). Skill `contextual-help`.
- **Contenido** en `src/lib/help/content/<módulo>.ts` (`defineGuides`, `defineTabsHelp`), reunido en `registry.ts`. `getHelpGuide(key)` es el único punto de lectura: traducir o servir los textos desde el backend solo cambia esa función.
- **Rutas** en `routes.ts`: una fila por `page.tsx` con el patrón de Next (`/tours/[tourId]`); el segmento estático gana al dinámico. `routes.test.ts` falla si hay páginas sin guía, filas de rutas inexistentes o guías huérfanas.
- **Pestañas**: cada barra llama `useHelpTabs({ id, title, level, tabs, active, help })` con sus pestañas visibles (ya filtradas por permisos) y la activa. La guía usa esos labels reales; TypeScript exige ayuda para cada `value`. `HelpTabsProvider` vive en `(dashboard)/layout.tsx`.
- **Secciones**: `FormSection`/`FormBand` aceptan `help` (clave tipada de `SECTION_HELP` o contenido en línea).
