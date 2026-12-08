# Arquitectura — API Tourism Hub

Monolito modular .NET (Clean Architecture + DDD táctico). Recetas de implementación: `.claude/skills/` (`new-module`, `new-command`, `new-query`, …).

## Árbol

```
api-tourism-hub/
├── libs/            Email, Messaging, Realtime, IdentityLookup, RichContent
├── modules/common/
│   ├── Setup            Shared kernel, outbox genérico
│   ├── Auth             Cuentas, sesiones, roles, permisos
│   ├── EmailDelivery    Auditoría y reintento de correos
│   ├── Notifications    In-app, Web Push, SignalR
│   ├── I18n             Traducciones polimórficas de catálogos
│   ├── People           Ficha civil (natural/jurídica), direcciones y contactos
│   └── Storage          Archivos en Cloudflare R2 (protocolo S3), portado de abi-music-backend
├── modules/business/    Catalog (currencies, languages, tours, services, recommendations), Pricing (exchange_rates, tour_add_ons y el tarifario por variantes — ver [pricing-variants.md](pricing-variants.md)), Suppliers (supplier_categories, suppliers, supplier_services, rol 1:1 sobre Person), Sales (bookings, booking_items, booking_itineraries, customers + sellers, roles 1:1 sobre Person, y el dashboard comercial de ventas — ver [bookings.md](bookings.md)), Correspondence (buzón de correo Gmail por asesor, hilos y mensajes — ver [correspondence.md](correspondence.md)), Billing (titulares de pago y abonos — ver [billing.md](billing.md)), Purchases (órdenes de compra a proveedores generadas desde los costos del itinerario de la reserva, y pagos al proveedor: la orden es la cuenta por pagar — ver [bookings.md](bookings.md#12-los-costos-del-paquete-booking_itinerary_costs)), Assistant (asistente conversacional de solo lectura: sin esquema ni entidades, cliente OpenAI-compatible + function-calling sobre queries MediatR existentes)
└── src/
    ├── TourismHub.Infrastructure   DbContext, migraciones, DI
    └── TourismHub.Api              Host, OpenAPI, middleware
```

## Esquemas PostgreSQL

Cada módulo persiste en **su esquema en minúsculas**. Inventario: [database.md](database.md).

## Convenciones (mapa, no plantilla)

- **1 caso de uso = 1 archivo** en Application.
- Escrituras: `CommandHandler<>` (`Execute` no hace `SaveChanges`). Lecturas: `IRequestHandler`.
- HTTP: controller delgado + MediatR. Contratos compartidos en `Dtos/`.
- Identidad en handlers: `ICurrentUserContext` (no `HttpContext`). El nombre visible viene de `People`. `Auth.Application` referencia `People.Domain` para ligar cuentas, sin FK EF hacia `people`. `sales.sellers.account_id` es el mismo truco (Guid nullable unique, sin FK). `sales.customers` no tiene cuenta: solo `person_id` + idioma.
- **IdentityLookup** es una lib sin referencias a Setup. Puerto de la lib: `IIdentityLookup`. Puerto de negocio: `ISupplierIdentityLookup` (adaptador en Suppliers.Infrastructure). Ubigeo vive dentro de la lib (`NullUbigeoCatalog`).
- Eventos asíncronos: outbox (`setup.outbox_messages` y/o `email_delivery.email_outbox_messages`), workers con `SKIP LOCKED`.
- Soft-delete explícito en queries (sin `HasQueryFilter` global). FK 23503 → 422/409 vía `GlobalExceptionHandler`.
- **Branding y generación de documentos:** La paleta visual corporativa vive centralizada en `appsettings.json` bajo la sección `"Branding"`, alineada con los tokens de diseño de `globals.css` (`--brand-olive` `#3F5D4A`, `--brand-muted` `#58534E`, `--brand-ink` `#1A1817`, etc.). Es consumida dinámicamente por `libs/Documents` (`IDocumentThemeProvider` / `DocumentsOptions`) para PDFs (QuestPDF) y planillas Excel (ClosedXML) — ver [documents.md](documents.md).
- Referencias cruzadas entre módulos de negocio son unidireccionales y se agregan sólo cuando un handler necesita datos de otro módulo (nunca al revés, para no crear ciclos): `Suppliers.Application` → `Catalog.Application` (nombres i18n de servicios), `Pricing.Application` → `Suppliers.Domain` (costos de itinerario para el precio base sugerido), `Sales.Domain`/`Sales.Application` → `Suppliers.Domain` (copia de `itinerary_costs` al itinerario del paquete), `Purchases.*` → `Sales.*`/`Suppliers.Domain`/`Catalog.Domain` (órdenes desde `sales.booking_itinerary_costs`; Sales no conoce Purchases). Cuando Sales tiene que avisar algo a otro módulo emite un evento de dominio **pre-commit** y el otro lo escucha (`BookingBecameChargeableEvent`/`BookingConfirmationReversedEvent` → Billing, `BookingCancelledEvent` → Purchases), dentro de la misma transacción — ver [bookings.md §15](bookings.md#15-eventos-de-dominio-el-contrato-entre-módulos). Reusar una query existente de otro módulo vía `ISender` (no reimplementar acceso a datos) es el patrón por defecto para agregados cross-módulo — ver `GetTourBookingReadinessQuery` (Catalog, agrega 4 queries hermanas) y `GetTourTariffBasePriceSuggestionQuery` (Pricing, agrega costos de Suppliers + conversión).

Nuevo módulo: skill `new-module`. Tras añadirlo, actualizar este archivo y [database.md](database.md).
