# Bookings (Reservas / Cotizaciones)

> **Para quién es este documento.** Es la referencia del dominio de reservas **tras el refactor del
> Sprint 7** (`refactor/bookings`, Roger + Raúl; spec en
> `docs/superpowers/specs/2026-09-23-booking-refactor-design.md`, planes R1–R3 en
> `docs/superpowers/plans/`). Describe qué es una booking, de qué se compone, qué modelos están
> relacionados y cómo funciona en la API y en el admin. Si vas a tocar `sales.bookings` o cualquier
> cosa que cuelgue de una reserva, lee esto primero.
>
> Alcance: cubre `sales` (paquete, líneas, itinerario del paquete), `pricing` (tarifario y variantes
> en lo que toca a la venta), `billing` (cuenta por cobrar y pagos), `passengers` (quién viaja),
> `operations` (sólo incidentes: la Central de Reservas / `booking_services` se eliminó en
> `chore/remove-booking-services`) y la UI del admin (`bookings`). No cubre el catálogo en sí
> (ver `docs/tours/`) ni el tarifario a fondo (ver `docs/pricing-variants.md`).

---

## Tabla de contenido

1. [Qué es una booking (en una frase y en cinco)](#1-qué-es-una-booking-en-una-frase-y-en-cinco)
2. [Ciclo de vida y estados](#2-ciclo-de-vida-y-estados)
3. [La cabecera: `sales.bookings`](#3-la-cabecera-salesbookings)
4. [Las líneas: `sales.booking_items`](#4-las-líneas-salesbooking_items)
5. [El precio congelado: `LinePrice`](#5-el-precio-congelado-lineprice)
6. [Los datos `Never`: `sales.booking_item_values`](#6-los-datos-never-salesbooking_item_values)
7. [Pre-requisito: el tarifario por variantes (pricing)](#7-pre-requisito-el-tarifario-por-variantes-pricing)
8. [Cotizar sin materializar vs vender materializando](#8-cotizar-sin-materializar-vs-vender-materializando)
9. [Agregar una línea, paso a paso (`AddBookingItem`)](#9-agregar-una-línea-paso-a-paso-addbookingitem)
10. [Editar y quitar líneas](#10-editar-y-quitar-líneas)
11. [El itinerario del paquete (`booking_itineraries`)](#11-el-itinerario-del-paquete-booking_itineraries)
12. [Los costos del paquete (`booking_itinerary_costs`)](#12-los-costos-del-paquete-booking_itinerary_costs)
13. [Nombre del paquete y total: `BookingPackageRules`](#13-nombre-del-paquete-y-total-bookingpackagerules)
14. [Confirmar y cancelar](#14-confirmar-y-cancelar)
15. [Eventos de dominio (el contrato entre módulos)](#15-eventos-de-dominio-el-contrato-entre-módulos)
16. [Billing: la cuenta por cobrar (`payment_holders`)](#16-billing-la-cuenta-por-cobrar-payment_holders)
17. [Billing: los movimientos (`payments`)](#17-billing-los-movimientos-payments)
18. [Billing: aprobación, devoluciones y consultas](#18-billing-aprobación-devoluciones-y-consultas)
19. [Passengers: quién viaja](#19-passengers-quién-viaja)
20. [Passengers: roster, mover y documentos](#20-passengers-roster-mover-y-documentos)
21. [Operations: `booking_services` (eliminado)](#21-operations-booking_services-eliminado)
22. [Operations: salidas y manifiesto (eliminado)](#22-operations-salidas-y-manifiesto-eliminado)
23. [Operations: incidentes](#23-operations-incidentes)
24. [Mapa completo de tablas relacionadas](#24-mapa-completo-de-tablas-relacionadas)
25. [Endpoints de la API](#25-endpoints-de-la-api)
26. [El admin: rutas y vistas](#26-el-admin-rutas-y-vistas)
27. [El admin: vender (cabecera + líneas)](#27-el-admin-vender-cabecera--líneas)
28. [El admin: confirmar y cancelar](#28-el-admin-confirmar-y-cancelar)
29. [El admin: itinerario](#29-el-admin-itinerario)
30. [El admin: cobranzas](#30-el-admin-cobranzas)
31. [El admin: pasajeros](#31-el-admin-pasajeros)
32. [El admin: liquidación y central de reservas (eliminado)](#32-el-admin-liquidación-y-central-de-reservas-eliminado)
33. [El admin: hooks, schemas y permisos](#33-el-admin-hooks-schemas-y-permisos)
34. [Flujo punta a punta (un ejemplo narrado)](#34-flujo-punta-a-punta-un-ejemplo-narrado)
35. [Reglas transversales (léelas dos veces)](#35-reglas-transversales-léelas-dos-veces)
36. [Casos borde y errores conocidos](#36-casos-borde-y-errores-conocidos)
37. [Refactor Sprint 7 (spec + planes)](#37-refactor-sprint-7-spec--planes)
38. [Configuración EF y constraints físicos](#38-configuración-ef-y-constraints-físicos)
39. [Payloads de ejemplo](#39-payloads-de-ejemplo-forma-no-datos-reales)
40. [Checklist para el refactor](#40-checklist-para-el-refactor-definition-of-done-del-s7)
41. [Glosario](#41-glosario)

---

## 1. Qué es una booking (en una frase y en cinco)

**En una frase:** una booking es un paquete cotizado que agrupa uno o más tours (y sus extras) para
un cliente, con su precio congelado, que al confirmarse dispara la cobranza y la operación.

**En cinco:**

1. **Es un paquete, no un tour.** La cabecera (`sales.bookings`) no contiene ningún tour: los tours
   van en las líneas (`sales.booking_items`). Un paquete puede mezclar varios tours (Cusco + Arequipa)
   y cada línea congela lo que se vendió.
2. **Es una cotización antes que una venta.** Nace en estado `QUOTE`, editable; al confirmarse pasa a
   `CONFIRMED` y congela casi todo; `CANCELLED` es el único final alternativo. No hay borrado físico.
3. **Es una foto, no una ventana al catálogo.** Nombre del tour, etiqueta de la combinación, precios,
   tasa de cambio, textos de días: todo se congela en la reserva en el idioma de la cotización. Si
   mañana el catálogo cambia, el papel que ya se le dio al cliente no se reescribe.
4. **Es el disparador de la cobranza.** Al tener algo que cobrar abre la cuenta por cobrar (billing),
   que reacciona a eventos, nunca a llamadas directas. Confirmar ya no genera nada en operaciones
   (`booking_services` eliminado en `chore/remove-booking-services`).
5. **Es el perchero de todo lo demás.** Pasajeros cuelgan de las líneas, pagos cuelgan de los
   titulares, incidentes cuelgan de la reserva. Si
   entiendes la booking, entiendes el sistema.

---

## 2. Ciclo de vida y estados

```
                        ┌─────────────────────────────────────────────┐
                        │                    QUOTE                     │
                        │  editable: cabecera, líneas, itinerario      │
                        │  travelDate tentativa · total recalculable   │
                        └──────┬──────────────────────────┬───────────┘
                               │ confirm                  │ cancel
              (exige fecha +    │                          │
               1 línea tour)    ▼                          ▼
                        ┌──────────────┐           ┌──────────────┐
                        │  CONFIRMED   │──cancel──▶│  CANCELLED   │
                        │  fecha fija  │           │  reversible  │
                        │  + eventos   │           │  a QUOTE     │
                        └──────┬───────┘           └──────┬───────┘
                               │ revertir                │ revivir
                               │ (tedioso + motivo       │ (tedioso + motivo
                               │  + cascada)             │  + auditoría)
                               └──────────┬──────────────┘
                                          ▼
                                   (vuelve a QUOTE)
```

- `Booking.StatusQuote = "QUOTE"`, `StatusConfirmed = "CONFIRMED"`,
  `StatusCancelled = "CANCELLED"` (`Sales.Domain/Entities/Booking.cs`).
- `CanEdit` es `Status == QUOTE`. Todo lo editable (cabecera, líneas, itinerario del paquete) lo
  exige antes de operar; si no, `ConflictException`.
- **Revertir** (`POST .../reverse`, permiso `Booking:ReverseStatus`): CONFIRMED→QUOTE con wizard
  tedioso (resumen de cascada + motivo de catálogo + detalle + código tipeado). Anula titulares y
  pagos en verificación; los aprobados se conservan con `requiresManualRefund` + rastro.
- **Revivir** (`POST .../revive`): CANCELLED→QUOTE con el mismo proceso; lo anulado no revive solo.
- Toda transición escribe `sales.booking_status_transitions` (motivo + detalle + quién + cuándo +
  snapshot de la cascada). Hasta confirm/cancel registran rastro.
- Los pasajeros **no** bloquean nada: se pueden cargar antes o después de confirmar, y cero pasajeros
  no frena ni la confirmación ni el cobro.

---

## 3. La cabecera: `sales.bookings`

Entidad `Sales.Domain/Entities/Booking.cs`, `AggregateRoot`, tabla `sales.bookings`.

### Campos

| Campo | Tipo | Qué es |
| :-- | :-- | :-- |
| `Code` | `text` único | Código legible `BK-2026-0007`. Secuencia por año con advisory lock (`booking-code-gen`) para que dos altas simultáneas no repitan número. |
| `Name` | `text` ≤ 200 | Nombre del paquete. Lo escribe el asesor (`NameIsCustom`) o se genera desde las líneas; sin líneas es el `Code`. Nunca queda en blanco. |
| `NameIsCustom` | `bool` | Si el asesor lo escribió a mano, las líneas no lo regeneran. |
| `CustomerId` | FK `sales.customers` | Quién compra (rol 1:1 sobre `people`). |
| `SellerId` | FK `sales.sellers` | Quién vende (rol 1:1 sobre persona natural + `account_id` opcional). |
| `LanguageId` | FK `catalog.languages` | Idioma de la cotización: define en qué lengua se congelan todos los textos. |
| `TravelDate` | `date?` | Fecha tentativa en `QUOTE`; obligatoria y definitiva al confirmar. |
| `PaxCount` | `int > 0` | **PAX rector**: total de viajeros del paquete, rige los cálculos de las líneas. Cambiarlo con líneas revalida avisos (no toca líneas). |
| `MainCurrency` | `varchar(3)` snapshot | Moneda principal, código ISO plano **sin FK**. Si la moneda se edita o desactiva después, la cotización histórica no se mueve. |
| `Status` | `text` | `QUOTE` / `CONFIRMED` / `CANCELLED` (con reversiones, ver §2). |
| `TotalAmount` | `numeric` | Suma de subtotales de líneas, en `MainCurrency`. Lo recalcula el servidor, nunca el cliente. |

### Creación (`Bookings/Commands/CreateBooking.cs`)

`CreateBookingCommand(CustomerId? | NewCustomer?, SellerId?(ignorado), LanguageId, CurrencyId, PaxCount, TravelDate?)`:

1. Cliente por XOR: `customerId` existente **o** `newCustomer { fullName, email?, phone? }` (persona natural + rol customer en la misma transacción; duplicado nombre+email → 409 con candidato).
2. **Vendedor = logueado** (`GetMySeller`): cualquier `sellerId` mandado se ignora. Sin perfil seller → warning `SELLER_WITHOUT_PROFILE`, no bloqueo.
3. Idioma y moneda validados (404 si faltan); `PaxCount > 0` obligatorio.
4. Genera el código con lock transaccional + `CountByYear`; nace en `QUOTE` con total `0`.
5. Responde con `paxCount` + `warnings[]` vía `BookingResponseComposer` (ver §13).

Notar: se pide `CurrencyId` (Guid) pero se guarda `currency.Code` (texto). Es el primer snapshot del sistema:
el Guid sirve para validar, el texto para congelar.

### Edición (`Bookings/Commands/UpdateBooking.cs`)

- Exige `CanEdit`. **Sin `SellerId`** (quitado del contrato: el vendedor no se reasigna).
- **Prohíbe cambiar la moneda si ya hay líneas**: los congelados quedarían en una moneda y la
  cabecera en otra.
- `PaxCount?`: al cambiarlo revalida las líneas y devuelve avisos (las que excedan no se tocan).
- Si `Name` viene vacío → `ClearCustomName()` + regenera automático; si viene con texto → `Rename()`.
  (El admin no muestra el campo hasta que hay líneas — ver §27.)
- No toca líneas, total ni estado.

### Reglas del agregado que vale la pena memorizar

- `ValidateCurrency`: ISO de exactamente 3 letras, en mayúsculas.
- `SetGeneratedName`: no pisa nombre custom; vacío → `Code`; trunca a 200.
- `SetTravelDate`: sólo en `QUOTE`.
- `Confirm(bool hasTourLine)`: sólo desde `QUOTE` + fecha + al menos una línea de tour. El booleano lo
  decide el handler (las líneas no se cargan en el agregado — ver §37, es uno de los dolores).
- `Cancel()`: idempotencia parcial — cancelar dos veces da error la segunda.
- `RecalculateTotal(decimal)`: total negativo prohibido; detecta el cruce `0 → >0` y ahí publica
  `BookingBecameChargeableEvent` (ver §15). Si el total vuelve a 0 y sube de nuevo, **no** re-dispara:
  la cuenta por cobrar ya existe.

---

## 4. Las líneas: `sales.booking_items`

Entidad `Sales.Domain/Entities/BookingItem.cs`, `AggregateRoot`, tabla `sales.booking_items`.

### La regla de oro: exactamente una referencia

```csharp
// Una línea es una variante O un extra, nunca ambos ni ninguno.
var count = (tourVariantId.HasValue ? 1 : 0) + (tourAddOnId.HasValue ? 1 : 0);
// count debe ser == 1
```

- **Línea de tour** (`TourVariantId != null`, `IsTourLine == true`): una variante concreta de un tour
  (ej. "Privado · Adulto") con `Quantity` pasajeros. Factoría `ForVariant`.
- **Línea de extra** (`TourAddOnId != null`): un opcional de un tour (ej. "Vistadome"), con `Quantity`.
  Factoría `ForAddOn`. Exige que el tour del extra ya esté en el paquete (ver §9).

### Campos

| Campo | Qué es |
| :-- | :-- |
| `BookingId` | FK a la cabecera. |
| `TourId` | FK a `catalog.tours`. Explícito porque el paquete mezcla varios tours. |
| `TourName` | **Congelado**: nombre del tour en el idioma de la reserva. |
| `TourVariantId?` | FK a `pricing.tour_variants` (sólo línea tour). Referencia viva para trazabilidad. |
| `VariantLabel?` | **Congelada**: "Privado · Adulto". Si el tarifario se renombra o archiva, la reserva vieja sigue explicando qué se vendió. |
| `TourAddOnId?` | FK a `pricing.tour_add_ons` (sólo línea extra). |
| `Quantity` | Número de pasajeros de esta línea. Puede ser menor que el PAX de cabecera (4 de 5); si lo **excede**, aviso `PAX_EXCEEDED` sin bloqueo. El precio unitario es **por pax**. `> 0`. |
| `OriginalAmount` / `OriginalCurrency` | Precio en la moneda de origen (la del tarifario o del extra). Congelados. |
| `UnitAmount` | Precio unitario convertido a `MainCurrency`. Congelado. **Lo único editable después es la cantidad, nunca el unitario.** |
| `Subtotal` | `Round(UnitAmount × Quantity, 2)`. Recalculado al cambiar cantidad. |
| `ExchangeRateUsed?` / `RateDate?` | Tasa y fecha con que se convirtió. Van juntas (ambas null o ambas con valor). Congeladas. |
| `SortOrder` | Posición del tour en el paquete. Los extras heredan el de su tour. Define el orden de los días del itinerario y del nombre auto. |
| `IsCustomized` | Marca de modificado: cualquier edición del snapshot (textos, días, costos, incluidos) la enciende automáticamente. Los reportes agrupan por este flag: un tour modificado nunca se reporta como el base. No se apaga sola. |
| `CustomizationNotes` | Notas del asesor ("sin tren a pedido del cliente"). Acumulables. |

### Qué se puede editar

En `QUOTE`: `Quantity` (`UpdateQuantity`), `SortOrder`, textos (`PUT .../texts`: nombre, etiqueta,
labels `Never`), días y costos del paquete, notas de personalización, quitar incluidos
(`DELETE .../services/{serviceId}`, cascada local). Todo marca `IsCustomized`. **Lo único que no
se edita directo es `UnitAmount`**: el precio se cambia editando sus componentes (ver explotado en
§9), y cada línea expone `priceBreakdown` para entender de dónde sale todo.

---

## 5. El precio congelado: `LinePrice`

Value-object `Sales.Domain/Entities/LinePrice.cs` (no es tabla, vive dentro de la línea):

- `OriginalAmount ≥ 0`, `OriginalCurrency` ISO3, `UnitAmount ≥ 0`, `ExchangeRateUsed? > 0`, `RateDate?`.
- Invariante: tasa y fecha van juntas.
- `Same()` si origen y destino son la misma moneda (en ese caso la tasa es 1 y `RateDate` igual
  puede ir, según el servicio de conversión).

La conversión se hace **al tipo de cambio de hoy** (`DateOnly.FromDateTime(DateTime.UtcNow)`), no al
de la fecha de viaje: se cotiza al cambio del día, y una fecha futura rara vez tiene tasa cargada.
Tasa y fecha quedan congeladas en la línea para auditoría.

---

## 6. Los datos `Never`: `sales.booking_item_values`

Entidad `Sales.Domain/Entities/BookingItemValue.cs`, tabla `sales.booking_item_values`.

Algunos ejes del tarifario están marcados `Never` (ver §7): no generan variante, no cambian el precio
ni el cupo, pero operaciones los necesita (dieta, punto de recojo). Esos valores viajan en esta tabla,
colgando de la línea:

- `BookingItemId`, `TourAttributeValueId`, `VariantAttributeId` (desnormalizado para el único
  `(línea, eje)` — impide "vegano + celíaco" en el mismo eje), `ValueLabel` congelada.
- Todo obligatorio. Se crean junto con la línea y mueren con ella.

---

## 7. Pre-requisito: el tarifario por variantes (pricing)

Para vender hay que entender el modelo de variantes tipo Odoo (detalle completo en
`docs/pricing-variants.md`; acá lo mínimo para seguir la venta).

### Vocabulario

- **Eje** (`pricing.variant_attributes`): dimensión reutilizable entre tours (modalidad, tipo de
  pasajero, nacionalidad, acomodación). Código único, nombre visible en i18n.
- **Valor de eje** (`pricing.variant_attribute_values`): cada opción (compartido/privado,
  adulto/niño). Código único por eje, extra por pax opcional (admite negativos: "estudiante −20").
- **Línea de atributo** (`pricing.tour_attribute_lines`): qué ejes usa **este** tour y en qué modo:
  `Dynamic` (genera variante), `Always` (variante pre-creada), `Never` (sólo dato, ver §6). Un eje no
  se repite en el mismo tour.
- **Tarifario** (`pricing.tour_tariffs`): 1:1 por tour. `BasePrice` por pax + `CurrencyId`. Los extras
  y tramos heredan esta moneda.
- **Variante** (`pricing.tour_variants`): la combinación concreta (`Privado · Adulto · Extranjero`).
  Firma única por tour (`ids ordenados unidos por |`, índice único). **Nace al vender, no antes**:
  no se precalcula el cartesiano.
- **Tramo por volumen** (`pricing.variant_price_tiers`): precio por pax según tamaño del grupo
  (2–3 vs 7–12). Sin solapes. Si no hay tramo aplicable, manda base + extras.
- **Extra** (`pricing.tour_add_ons`): opcional con monto y moneda propios (`Code`, `UnitPrice`,
  `CurrencyId`). Nombre visible en i18n. Es línea de venta aparte, no eje.

### Los tres servicios que usa la venta

1. **`IVariantPricingService.CalculateAsync(tourId, valueIds, pax)`** — sólo lectura, no materializa.
   Fórmula: si la variante existe y tiene tramo que cubre `pax` → precio del tramo (`FromTier=true`);
   si no → `tariff.BasePrice + Σ extras` (`FromTier=false`). Moneda: siempre la del tarifario.
2. **`ITourVariantProvisioner.GetOrCreateAsync(tourId, combination)`** — materializa bajo demanda.
   Busca por firma, reutiliza o crea `TourVariant` + `TourVariantValue`. No hace `SaveChanges` (lo
   cierra el handler). Concurrencia: el índice único `(TourId, CombinationSignature)` es el garante;
   el perdedor falla y reintenta. `BuildLabel(nameOf)` congela la etiqueta ordenada por `SortOrder`.
3. **`ITourVariantCombinationResolver`** — qué es una combinación válida (una sola regla usada por
   cotización y alta para no divergir). `ResolveAsync`: ejes `Never` fuera, un valor por eje, todos
   los ejes requeridos presentes, todo activo y del tour. `ResolveOptionalAsync`: sólo ejes `Never`,
   opcional y repetible en validación inversa.

### Cotizar sin materializar

`POST /api/tours/{tourId}/variants/quote {tourAttributeValueIds, paxCount}` devuelve precio por pax,
total y moneda **sin crear nada** (`CalculateVariantPriceQuery`). El admin lo usa como live-quote en
el diálogo de línea (ver §27). Ojo documentado: una combinación nueva cotiza por base+extras aunque
el negocio piense cobrarla por tramo, porque los tramos cuelgan de la variante que aún no existe.

---

## 8. Cotizar sin materializar vs vender materializando

| | Cotizar (`quote`) | Vender (`POST items`) |
| :-- | :-- | :-- |
| Crea variante | No | Sí (`GetOrCreateAsync`) |
| Precio | Calculado al vuelo | Congelado en la línea |
| Tramos | Sólo si la variante ya existe | Idem (una variante nueva no tiene tramos) |
| Efecto | Ninguno en BD | Línea + valores + días + costos + total + posible evento de cobro |

El orden dentro del alta es intencional: **primero se calcula, después se provisiona**. El cálculo
busca la variante por firma en base y la recién provisionada aún no está guardada; da igual porque
una variante nueva no puede tener tramos configurados.

---

## 9. Agregar una línea, paso a paso (`AddBookingItem`)

Comando `Sales.Application/BookingItems/Commands/AddBookingItem.cs`. Es el corazón de la venta; cada
sub-paso existe por un motivo.

`AddBookingItemCommand(BookingId, TourId?, TourAttributeValueIds?, OptionalValueIds?, TourAddOnId?, Quantity)`:

1. **Guards.** Reserva existe y `CanEdit` (sólo `QUOTE`); `Quantity > 0`; XOR tour|extra; si tour,
   combinación presente.
2. **Rama variante** (`BuildVariantLineAsync`):
   - Tour existe y activo (no se vende lo archivado).
   - `pricing.CalculateAsync` → precio por pax en moneda del tarifario.
   - `provisioner.GetOrCreateAsync` → variante (nueva o reutilizada).
   - `combinations.ResolveOptionalAsync` → valores `Never` validados.
   - `ConvertAsync` → `LinePrice` en `MainCurrency` con TC de hoy congelado.
   - `BookingTextResolver` → `TourName` y nombres de valores en el idioma de la reserva, con
     fallback (preferido → locale admin → cualquiera). Sin traducción cae al `Code`; tour sin nombre
     en ningún idioma deja constancia (`"Tour {id8}"`) y sigue.
   - `BookingItem.ForVariant(...)` con `SortOrder = NextTourSortOrder` (después de la última) +
     filas `BookingItemValue` por cada opcional.
3. **Rama extra** (`BuildAddOnLineAsync`):
   - Extra existe. **Exige una línea de tour del mismo `TourId` ya en el paquete** ("Agrega primero
     el tour de este extra al paquete"): sin tour no hay itinerario ni pasajeros donde caer.
   - Hereda `TourName` y `SortOrder` de esa línea; precio del extra convertido igual que arriba.
4. **Persistencia.** Agrega línea (+ valores), y si es línea de tour clona itinerario
   (`CloneForItemAsync` — el tour nuevo trae sus días al final; un extra no trae nada).
5. **Refresco.** `BookingPackageRules.Refresh`: total + nombre auto. Si el total cruzó `0 → >0`, el
   `RecalculateTotal` publica `BookingBecameChargeableEvent` y Billing abre el titular **en la misma
   transacción** (ver §15–16).

Además cada línea responde con `warnings[]` (PAX excedido), `priceBreakdown` (explotado por pax:
base + extras + grupales/PAX + add-ons — los grupales se dividen entre el PAX de la línea porque ya
se conoce), `isCustomized` y `missingTranslations[]` (textos sin traducción en el idioma de venta,
con fallback español por defecto + banner en admin — ver §27/§31).

Todo lo anterior ocurre en **una transacción** (el `CommandHandler<>` base + outbox). O se vende la
línea completa (línea, valores, días, costos, total, titular) o no se vende nada.

---

## 10. Editar y quitar líneas

### `UpdateBookingItemCommand(BookingId, Id, Quantity)`

Sólo la cantidad. Verifica pertenencia (`línea.BookingId == booking.Id`) + `CanEdit`, guarda el
subtotal previo, `UpdateQuantity`, y recalcula el total por diferencia
(`total − prev + nuevo`) en vez de re-sumar todo. El unitario no se toca aunque el tarifario haya
cambiado: lo vendido, vendido está.

### `DeleteBookingItemCommand(BookingId, Id)`

Borrado **físico** (una cotización en curso no necesita historial):

1. Pertenencia + `CanEdit`.
2. Si es la última variante de un tour y quedan extras huérfanos → `409 "Quita primero los extras"`.
   (No se dejan extras flotando sin tour.)
3. Si es línea de tour → `RemoveForItemAsync`: quita los días que trajo y renumera el hueco. (El FK
   cascadearía igual; el método existe para renumerar, no para borrar.)
4. `Remove` + `Refresh` con las hermanas restantes (el total puede volver a 0; el titular de billing
   **no** se borra — ver §16).

---

## 11. El itinerario del paquete (`booking_itineraries`)

Entidad `Sales.Domain/Entities/BookingItinerary.cs`, tabla `sales.booking_itineraries`.

Cada día del paquete es una **foto** del día de plantilla del tour, copiada al agregar la línea, en
el idioma de la cotización y en una sola lengua (sin i18n):

| Campo | Qué es |
| :-- | :-- |
| `BookingId` | A qué paquete pertenece. |
| `BookingItemId?` | Qué línea lo trajo; `null` si el asesor lo agregó a mano. |
| `DayNumber` | Numeración corrida 1..N en **todo** el paquete, sin importar de qué tour venga. El asesor decide el orden del viaje. |
| `Title` / `Description` | Copia editable (HTML saneado igual que la plantilla). |
| `SourceItineraryId?` | De qué día de plantilla salió. **Sin FK**: sólo trazabilidad. |
| `IsEdited` | Si título, relato o costos difieren de la plantilla. Al quitar la línea, el admin avisa que se pierden; "volver a la plantilla" lo limpia. |

Operaciones sobre los días (`Bookings/Itineraries/Commands/`):

- `CreateBookingItinerary` (día manual), `UpdateBookingItinerary` (marca `IsEdited`),
  `DeleteBookingItemItinerary` (quita día + costos y renumera),
  `ReorderBookingItineraries` (`PUT .../order {orderedIds}`),
  `ResetBookingItemItineraries` (`POST .../items/{itemId}/itineraries/reset`: borra los días de esa
  línea y los recopia de la plantilla **al final**).
- La renumeración usa un truco documentado: el índice único `(reserva, día)` no admite intercambios
  directos, así que primero se pasa todo a `1_000_000 + i` (positivo por el CHECK) con
  `SaveChanges` intermedio, y luego al número final (`BookingItineraryCloner.RenumberAsync`).

El clonado copia también los costos de cada día (ver §12) y resuelve títulos/relatos con el mismo
`BookingTextResolver` con fallback.

---

## 12. Los costos del paquete (`booking_itinerary_costs`)

Entidad `Sales.Domain/Entities/BookingItineraryCost.cs`, tabla `sales.booking_itinerary_costs`.

Copia de `suppliers.itinerary_costs` al agregar la línea, editable en cotización. Es el **presupuesto
operativo de esta venta** y lo que alimenta las **órdenes de compra** (módulo Purchases, esquema
`purchases`): `POST /api/bookings/{bookingId}/purchase-orders/generate` agrupa los costos con proveedor
y precio por (proveedor, moneda) y copia cada uno como línea de la orden (foto), sólo si la reserva está
`CONFIRMED`; `QUOTE` y `CANCELLED` responden 409 ("Sólo se generan compras de una reserva confirmada."
y "No se generan compras de una reserva cancelada.", respectivamente). Un costo con orden viva no se
puede borrar — ni quitando el costo, ni el día, ni con "volver a la plantilla": FK Restrict → 422
*"No se puede quitar este costo: ya tiene una orden de compra. Anula la orden o quita la línea primero."*.
Como el itinerario sólo se edita en `QUOTE`, ese 422 sólo ocurre después de revertir la reserva a
cotización; anular la orden o quitar la línea libera el costo.

- `BookingItineraryId`, `ServiceId` (FK viva), `SupplierId?` (sugerencia), `ChargeType`
  (`PER_PERSON` / `PER_GROUP` / `FREE`), `CostAmount?`, `CurrencyId?`, `SourceItineraryCostId?`
  (sin FK, trazabilidad).
- Misma regla que la plantilla: `FREE` no lleva monto ni moneda; los otros exigen ambos; monto ≥ 0.
- CRUD completo por día (`POST|PUT|DELETE .../{dayId}/costs[/{costId}]`) + `MarkEdited()` en el día
  cuando un costo cambia.

---

## 13. Nombre del paquete y total: `BookingPackageRules`

Clase interna `Sales.Application/Bookings/BookingPackageRules.cs`. Lo que hay que rehacer sobre la
cabecera cada vez que cambian las líneas; lo comparten los tres comandos de línea para que ninguno
se olvide de nada:

```csharp
booking.RecalculateTotal(items.Sum(x => x.Subtotal));
booking.SetGeneratedName(BookingNameGenerator.Generate(toursEnOrden));
```

- `BookingNameGenerator.Generate`: trim, filtra vacíos, distinct case-insensitive, join `" + "`.
  Sin tours → `null` (y el agregado cae al `Code`). No pisa nombre custom.
- `NextTourSortOrder`: `max + 1` (o 0 si no hay).
- `BookingResponseComposer.ComposeAsync`: arma la respuesta listando líneas (compartido por
  Create/Update/Confirm/Cancel/GetById; no re-resuelve i18n porque los nombres ya están congelados).

---

## 14. Confirmar y cancelar

### `ConfirmBookingCommand(Id)`

1. Reserva existe.
2. Lista las líneas y exige `hasTourLine` (alguna con `IsTourLine`). La fecha la exige el agregado.
3. `entity.Confirm(...)` → `CONFIRMED` + `BookingConfirmedEvent` pre-commit.

Efectos de confirmar:

- La fecha pasa a definitiva; cabecera, líneas e itinerario dejan de ser editables.
- Confirmar ya no clona nada a operaciones (`booking_services` eliminado en
  `chore/remove-booking-services`; ver §21). Los costos quedan como presupuesto en
  `sales.booking_itinerary_costs`.
- El admin congela el formulario a `view` y desactiva agregar/quitar líneas y editar itinerario.

### `CancelBookingCommand(Id)`

`entity.Cancel()` → `CANCELLED` desde `QUOTE` o `CONFIRMED`, con auditoría (`BookingStatusTransition`
sin motivo). Los titulares, pagos y pasajeros ya generados **no** se tocan: quedan como
rastro histórico. Emite `BookingCancelledEvent` (§15): Compras anula los **borradores** de órdenes de
compra de la reserva; las enviadas o confirmadas siguen vivas y salen marcadas `BookingCancelled`
para anularlas con el proveedor. Desde `CANCELLED` se puede **revivir** a `QUOTE` (proceso tedioso + motivo, §2):
vuelve editable con todo intacto; lo anulado no revive solo.

### `ReverseBookingConfirmationCommand(Id, ReasonId, Detail, ExpectedCode)`

`POST /api/bookings/{id}/reverse` (permiso `Booking:ReverseStatus`): CONFIRMED→QUOTE con cascada
nuestra (titulares anulados, `Verifying`→`Rejected`, aprobados conservados con
`requiresManualRefund`) + `BookingConfirmationReversedEvent` (lo escucha Billing; el handler de
operations se fue con `booking_services`, ver §21) + auditoría
completa. El `ExpectedCode` (código tipeado) y el motivo de catálogo + detalle son obligatorios.

### Motivos y auditoría

- `sales.reversal_reasons`: catálogo global con CRUD (`ReversalReason:*`), seed inicial incluido.
- `sales.booking_status_transitions`: append-only (`BookingId, From, To, ReasonId?, Detail ≤ 1000,
  CreatedBy, CreatedAt, SnapshotJson?`). Se escribe en TODA transición, incluidas confirm/cancel.
- Lectura: `GET /api/bookings/{id}/transitions`.

---

## 15. Eventos de dominio (el contrato entre módulos)

Todos **pre-commit** (se publican dentro de la transacción que los origina, para que nadie
observe estados intermedios), todos con la dependencia apuntando hacia Sales, nunca al revés:

| Evento | Cuándo | Quién escucha | Para qué |
| :-- | :-- | :-- | :-- |
| `BookingBecameChargeableEvent(BookingId, CustomerId, TotalAmount)` | Cruce de total `0 → >0` (primera línea, una sola vez) | `Billing/.../OpenReceivableOnBookingChargeable` | Abrir la cuenta por cobrar con el cliente y el 100% |
| `BookingConfirmedEvent(BookingId)` | Paso a `CONFIRMED` | Nadie (el handler `GenerateBookingServicesOnBookingConfirmed` se eliminó con `booking_services` en `chore/remove-booking-services`) | Sin efecto operativo |
| `BookingConfirmationReversedEvent(BookingId, ReversalAuditId)` | Reversión CONFIRMED→QUOTE | `Billing/.../AnnulReceivableOnBookingReversed` | Anular titulares y pagos en verificación; idempotente |
| `BookingCancelledEvent(BookingId)` | Paso a `CANCELLED` (revivir no emite nada) | `Purchases/.../CancelDraftOrdersOnBookingCancelled` | Anular las órdenes de compra en `DRAFT` con motivo automático (soltando sus costos); las `SENT`/`CONFIRMED` no se tocan; idempotente |

Los handlers son **defensivos e idempotentes**: si ya hay titulares, no hacen
nada. Si el cliente no existe (caso raro), el de billing no hace nada en vez de reventar la venta.

Esta dirección de dependencias es ley del proyecto: **Sales no sabe que Billing, Purchases ni
Operations existen**. Si el refactor mueve lógica, esta regla no se negocia (ver `docs/architecture.md`).

---

## 16. Billing: la cuenta por cobrar (`payment_holders`)

Esquema `billing`, tabla `billing.payment_holders`, entidad `Billing.Domain/Entities/PaymentHolder.cs`.
(Detalle de filosofía en `docs/billing.md`; acá lo operativo.)

- **Qué es:** quién responde por el pago y por cuánto (`AssignedAmount`, siempre en la moneda de la
  reserva). No es quien viaja ni quien compró: es a quién le cobra la agencia.
- **Caso normal:** un titular con el 100%, creado solo al cruzar a cobrable. **N titulares** sólo si
  de verdad se cobra por separado a cada uno; repartir gastos entre amigos no se modela acá.
- **No se auto-ajusta:** si el total cambia después, el estado de cuenta muestra `assigned` vs `total`
  y avisa del descuadre para decisión humana. Mover plata sin que nadie lo pida es peor que mostrar
  el descuadre.
- `FullName` 1–255, `AssignedAmount > 0` (sin monto no es cuenta por cobrar). `Update` /
  `Deactivate` / `Activate` con `PaymentHolderPolicy.EnsureAssignmentFitsAsync`: lo ya asignado más
  lo nuevo no puede superar el total (mira a los hermanos, por eso vive en Application).
- Comandos: `CreatePaymentHolder(BookingId, FullName, AssignedAmount)`,
  `UpdatePaymentHolder`, `TogglePaymentHolder` (archivar oculto en UI si ya tiene cobrado, y el
  backend también lo rechaza).
- Consultas: `GetBookingAccount(BookingId)` → `BookingAccountResponse(bookingId, currency, total,
  assigned, paid, balance = total − paid, isFullyAssigned, holders[], payments[])` — **una sola
  llamada** alimenta la banda de pagos del admin. `SearchReceivables` → cartera con o sin saldo.

---

## 17. Billing: los movimientos (`payments`)

Tabla `billing.payments`, entidad `Billing.Domain/Entities/Payment.cs` (`AggregateRoot + IFileStorable`).

### Las dos caras de cada movimiento

```text
amount            380      ← lo que entró de verdad
currency          PEN
exchange_rate     3.80     ← congelado al registrar (soles por dólar, como lo dice el voucher)
converted_amount  100.00   ← en la moneda de la reserva: 380 / 3.80
```

- **Se divide, no se multiplica.** Al revés que `booking_items` y `CurrencyConversionService`: acá la
  tasa se guarda como la dice el voucher para compararla a ojo con el comprobante del banco.
- **Sólo `converted_amount` mueve el saldo.** Sumar `amount` en monedas distintas no significa nada.
- Moneda como texto ISO (snapshot, validada contra `catalog.currencies` al registrar).
- Si el abono es en la moneda de la reserva, la tasa debe ser exactamente `1`.

### Registro (`RegisterPaymentCommand`)

`RegisterPaymentCommand(HolderId, Amount > 0, Currency ISO3, ExchangeRate > 0, PaymentDate, Method,
Reference?)`:

1. Titular y reserva existen; `PaymentPolicy.EnsureBookingAcceptsPayments` (bloquea `CANCELLED`;
   **permite `QUOTE`**: un depósito puede confirmar la venta).
2. Moneda existe y activa; regla tasa-1 si misma moneda.
3. `Payment.Register(...)` → nace en `Verifying` con `ConvertedAmount = Round(amount / rate, 2)`.

### Métodos y comprobantes

`PaymentMethod`: `Card | Transfer | Cash` (string en EF para reportes). `RequiresReceiptToApprove`:
`Transfer` y `Card` exigen comprobante para aprobarse; el efectivo está exento. Comprobante: máx 5MB,
sólo imágenes + PDF, path `payments/{id}/receipt`. Se puede adjuntar incluso sobre un pago aprobado
(mejora el expediente sin mover saldo); quitarlo está prohibido si está aprobado y el método lo exigía.

---

## 18. Billing: aprobación, devoluciones y consultas

### Estados

```text
Verifying ──▶ Approved     (sólo este mueve el saldo)
         └─▶ Rejected
```

- Nace `Verifying` porque **quien registra no es quien confirma contra el banco**. Por eso
  `Payment:ChangeStatus` es un permiso aparte de `Payment:Create`, y `Payment:Refund` otro más.
- `CountsTowardsBalance = IsActive && Approved`. `BalanceEffect`: `+ConvertedAmount` abono,
  `−ConvertedAmount` devolución, `0` si no aprobado.
- `Update` sólo si pendiente (editar un aprobado movería saldo sin rastro).
- `ReviewPaymentCommand(PaymentId, Approve)`: rechazar es directo; aprobar suma lo ya aprobado del
  titular y exige que `yaPagado + movimiento ≤ asignado` (`EnsureApprovalFitsAssignment`) — evita
  saldos a favor silenciosos. Las devoluciones siempre bajan, no pasan ese control.
- `AttachPaymentReceipt` (multipart), `TogglePayment` (archivar sólo si no aprobado).

### Devoluciones: otra fila, nunca una edición

`RefundPaymentCommand(PaymentId, Amount > 0, ExchangeRate > 0, Date, Method, Ref)`:

- Crea un movimiento en contra que también pasa por verificación. Moneda heredada del original.
- Reglas (`Payment.Reverse`): no reversar una reversión; original `Approved` + activo; monto en
  positivo (el signo lo da el vínculo); `yaDevuelto + nueva ≤ original.ConvertedAmount` comparado
  **en la moneda de la reserva** (devolver los mismos soles a otra tasa podría salir de más en dólares).
- El original nunca se edita ni se borra: el estado de cuenta muestra qué entró y qué salió.

---

## 19. Passengers: quién viaja

> **Sin cambios en el refactor.** Titulares separan cuentas por familia (como hoy); pasajeros
> opcionales y mínimos, sin vínculo a titulares. Modelo y endpoints intactos.

Esquema `passengers`, tabla `passengers.passengers`, entidad `Passengers.Domain/Entities/Passenger.cs`.

- **Cuelga de la línea vendida, no del titular de pago.** El pasajero consume un asiento concreto
  (cuál de los tres usa el boleto de estudiante) y no tiene responsabilidad de cobro. El tipo
  (adulto/niño/estudiante) sale de `BookingItem.VariantLabel`, no se guarda de nuevo.
- **Sólo el nombre es obligatorio.** La venta y el cobro nunca esperan pasaportes: el resto llega
  cuando el titular manda las fotos.
- Campos: identidad (`Nationality ≤ 50, DocumentType ≤ 20, DocumentNumber ≤ 50, BirthDate`) y
  logística (`PickupLocation ≤ 255, DietaryRestrictions, MedicalNotes, EmergencyContactName ≤ 255,
  EmergencyContactPhone ≤ 50`). Par documento tipo+número van juntos o nada; fecha no futura; blancos
  se guardan `null`.
- `IsComplete` es calculado en memoria (nombre + nacionalidad + tipo + número + fecha), no columna.
- `MoveTo(newItem)`: corrige cupo equivocado (adulto en boleto de estudiante). Blancos→null,
  soft-delete.

### `PassengerPolicy` (las dos reglas que importan)

1. `EnsureLineAcceptsPassengersAsync`: la línea existe, es de tour (`IsTourLine`, los extras no llevan
   pasajero propio — evita doble nominación) y la reserva no está `CANCELLED`.
2. `EnsureSeatAvailableAsync`: `cargados < line.Quantity`, si no `409 "«label» vendió Q y tiene L,
   agrega asiento antes"`. **El roster y lo cobrado no pueden divergir**: si viaja uno más,
   primero se corrige la venta (más cantidad en la línea).

---

## 20. Passengers: roster, mover y documentos

- `CreatePassengerCommand(BookingItemId, FullName + resto opcional)`: aplica ambas policies y crea.
- `MovePassengerCommand(PassengerId, BookingItemId)`: exige misma reserva en origen y destino (si no,
  fantasma en una venta que no lo compró) + asiento libre excluyendo al propio.
- `TogglePassenger` (archivar/reactivar; archivados no ocupan asiento).
- `GetBookingRosterQuery(BookingId)` → `BookingRosterResponse(bookingId, code, status,
  canEdit = status != CANCELLED, totalSeats, loaded, complete, lines[])` con
  `BookingSeatLineResponse(itemId, variantLabel, quantity, loaded, remaining, seated[], archived[])`.
  Dos consultas (cupos en SQL + pasajeros enteros, agrupación en memoria); archivados viajan también
  para reactivar sin tocar base.
- `passenger_documents`: adjuntar pasaporte/DNI escaneado (`UploadPassengerDocument` multipart +
  metadata). Sólo metadata en BD; el archivo vive en Storage/R2. FK a passenger.
- Lookup DNI: `GET /api/identity-lookup/by-dni/{dni}` autocompleta el nombre desde RENIEC/SUNAT
  (caché `identity_lookup`, ver diagrama de dependencias).

---

## 21. Operations: `booking_services` (eliminado)

> **Eliminado en `chore/remove-booking-services`.** La tabla `operations.booking_services` se dio de
> baja (migración `RemoveBookingServices`: suelta sus FK, borra la tabla y revoca el permiso
> `BookingService`; entidad, casos de uso y endpoints `booking-services` borrados). Confirmar ya no
> clona nada: los costos quedan como presupuesto en `sales.booking_itinerary_costs`. No hay endpoints
> ni Kanban ni tab de liquidación.
>
> Pedirle el servicio al proveedor y pagarle lo cubre ahora el módulo **Purchases**: órdenes de compra
> generadas desde `sales.booking_itinerary_costs` (§12), con su propio ciclo `DRAFT → SENT → CONFIRMED`
> (o `CANCELLED`) y los pagos al proveedor colgando de la orden: `POST /api/purchase-orders/{id}/payments`
> (sólo `SENT`/`CONFIRMED`, nunca más que el saldo), `POST /api/supplier-payments/{id}/void` y el voucher en
> `POST /api/supplier-payments/{id}/receipt`. La orden es la cuenta por pagar: `GET /api/payables` lista las
> que tienen saldo, con totales por moneda. `GET /api/purchase-orders?SupplierId&Status&Page&PageSize`
> (`PurchaseOrder:ViewResource`) lista las órdenes en cualquier estado, anuladas incluidas, de la más nueva
> a la más vieja, con pagado, saldo y avisos: es la sección "Órdenes de compra/servicios" de la ficha del
> proveedor.

---

## 22. Operations: salidas y manifiesto (eliminado)

> **Eliminado en `chore/remove-salidas`.** Las tablas `operations.tour_departures` y
> `operations.passenger_departures` se dieron de baja (migración `RemoveTourDepartures`; endpoints
> `TourDepartures`/`PassengerDepartures`, casos de uso y permiso `TourDeparture` borrados).
> No hay endpoints ni tablas de salidas/manifiesto. `DepartureId?` que sobrevive en
> `incidents` es dato histórico sin FK.

---

## 23. Operations: incidentes

Tabla `operations.incidents`, entidad `Operations.Domain/Entities/Incident.cs`. Libro de reclamaciones
interno: lo que se rompe en ruta, cuánto costó de más, quién lo ve, si ya se cerró.

- `BookingId` **siempre obligatorio** (el sobrecosto afecta la rentabilidad de la venta);
  `DepartureId?` es histórico sin FK (salidas eliminadas), `PassengerId?` sólo contexto adicional.
- `IncidentType` enum, `Description ≤ 2000` obligatoria, `IncidentDate = UtcNow` al crear,
  `Status {OPEN, IN_PROGRESS, RESOLVED, CLOSED}` inicial `OPEN`, `ActionTaken ≤ 2000`,
  `IncidentCost? ≥ 0`, `Currency` default `PEN` ISO3, `ResponsiblePerson ≤ 255`.
- Regla de cierre: `ChangeStatus` es el único punto; `RESOLVED | CLOSED` exigen `actionTaken` no
  vacío; costo/moneda completables en cualquier transición (el costo real suele saberse al resolver).
- Comandos `CreateIncident` (exige booking) / `UpdateIncidentStatus` (validador espeja la entidad).

---

## 24. Mapa completo de tablas relacionadas

Lectura: `X → Y` = X tiene FK a Y. `(foto)` = dato congelado sin FK. `(origen)` = se copió de ahí al
crearse y luego vive solo.

```text
NIVEL 0 — prerequisitos de la venta
  catalog.tours ──→ (existe y activo para vender)
  pricing.tour_tariffs ──→ catalog.tours, catalog.currencies
  pricing.tour_variants ──→ catalog.tours (+ tour_variant_values)
  pricing.tour_add_ons ──→ catalog.tours, catalog.currencies
  catalog.itineraries ──→ catalog.tours (plantilla de días)
  suppliers.itinerary_costs ──→ itineraries, services, suppliers, currencies
  sales.customers ──→ people (rol 1:1) + languages
  sales.sellers ──→ people naturales + accounts (opcional, sin FK EF)

NIVEL 1 — la venta (QUOTE)
  sales.bookings ──→ customers, sellers, languages + (foto) main_currency + pax_count
  sales.booking_items ──→ bookings, tours, tour_variants?, tour_add_ons?
                         + (foto) tour_name, variant_label, precios, tasa
                         + is_customized + customization_notes
  sales.booking_item_values ──→ booking_items, variant_attribute_values (+foto label)
  sales.booking_itineraries ──→ bookings, booking_items? (origen: catalog.itineraries)
  sales.booking_itinerary_costs ──→ booking_itineraries (origen: suppliers.itinerary_costs)
  sales.reversal_reasons ──→ (catálogo global, sin padres)
  sales.booking_status_transitions ──→ bookings + reversal_reasons? (append-only)

NIVEL 2 — al tener algo que cobrar (cruce 0 → >0)
  billing.payment_holders ──→ bookings (+foto nombre cliente, assigned_amount)
  billing.payments ──→ payment_holders (+foto doble cara amount/converted)

NIVEL 3 — al confirmar (CONFIRMED)
  (sin efecto operativo: `operations.booking_services` eliminado en
  `chore/remove-booking-services`; los costos quedan como presupuesto en
  `sales.booking_itinerary_costs`)

NIVEL 4 — post-venta (cuelgan de lo anterior, no de la cabecera)
  passengers.passengers ──→ sales.booking_items (NO del titular ni de la cabecera)
  passengers.passenger_documents ──→ passengers
  operations.incidents ──→ bookings (+passenger?; departure_id histórico sin FK)
```

Ver también `database/diagrama_dependencias_db.html` (diagrama interactivo, SSOT visual) y
`docs/database.md`.

---

## 25. Endpoints de la API

Base `api/bookings`, `[Authorize]` global. Entre paréntesis el permiso (`AuthorizePermission`).

### Cabecera

| Método | Ruta | Comando | Permiso |
| :-- | :-- | :-- | :-- |
| `GET` | `/api/bookings` | `GetBookingsQuery` (paginado, `Search`, `Status`, ordena `code\|travelDate\|status\|createdAt`) | `Booking:ViewResource` |
| `GET` | `/api/bookings/{id}` | `GetBookingByIdQuery` | `Booking:ViewResource` |
| `POST` | `/api/bookings` | `CreateBookingCommand` → 201 (cliente `customerId` XOR `newCustomer`, vendedor `sellerId` si Superadmin o vendedor logueado si asesor, `paxCount`) | `Booking:Create` |
| `PUT` | `/api/bookings/{id}` | `UpdateBookingCommand` (sin `sellerId`, con `paxCount?`) | `Booking:Update` |
| `POST` | `/api/bookings/{id}/confirm` | `ConfirmBookingCommand` (+ auditoría) | `Booking:ChangeStatus` |
| `POST` | `/api/bookings/{id}/cancel` | `CancelBookingCommand` (+ auditoría) | `Booking:ChangeStatus` |
| `POST` | `/api/bookings/{id}/reverse` | `ReverseBookingConfirmationCommand {reasonId, detail, expectedCode}` | `Booking:ReverseStatus` |
| `POST` | `/api/bookings/{id}/revive` | `ReviveBookingCommand {reasonId, detail, expectedCode}` | `Booking:ReverseStatus` |
| `GET` | `/api/bookings/{id}/transitions` | `GetBookingTransitionsQuery` (auditoría) | `Booking:ViewResource` |

CRUD `/api/reversal-reasons` (permiso `ReversalReason:*`).

### Líneas

| Método | Ruta | Comando | Permiso |
| :-- | :-- | :-- | :-- |
| `POST` | `/api/bookings/{id}/items` | `AddBookingItemCommand` → 201 (responde `warnings[]`, `priceBreakdown`, `missingTranslations[]`) | `BookingItem:Create` |
| `PUT` | `/api/bookings/{id}/items/{itemId}` | `UpdateBookingItemCommand {quantity}` | `BookingItem:Update` |
| `PUT` | `/api/bookings/{id}/items/{itemId}/texts` | `UpdateBookingItemTextsCommand` (marca `IsCustomized`) | `BookingItem:Update` |
| `PUT` | `/api/bookings/{id}/items/{itemId}/customization` | `UpdateBookingItemCustomizationCommand {note?}` | `Booking:Update` |
| `DELETE` | `/api/bookings/{id}/items/{itemId}/services/{serviceId}` | `RemoveBookingItemServiceCommand` (quitar incluido, cascada local) | `BookingItem:Delete` |
| `DELETE` | `/api/bookings/{id}/items/{itemId}` | `DeleteBookingItemCommand` → 204 | `BookingItem:Delete` |
| `POST` | `/api/bookings/{id}/items/{itemId}/itineraries/reset` | `ResetBookingItemItinerariesCommand` | `Booking:Update` |

### Itinerario del paquete

| Método | Ruta |
| :-- | :-- |
| `GET` / `POST` | `/api/bookings/{bookingId}/itineraries` |
| `PUT` / `DELETE` | `/api/bookings/{bookingId}/itineraries/{dayId}` |
| `PUT` | `/api/bookings/{bookingId}/itineraries/order {orderedIds}` |
| `POST` / `PUT` / `DELETE` | `/api/bookings/{bookingId}/itineraries/{dayId}/costs[/{costId}]` |

### Cobranza (controladores `PaymentHolders` / `Payments`)

| Método | Ruta |
| :-- | :-- |
| `GET` | `/api/bookings/{bookingId}/account` (estado de cuenta completo) |
| `POST` | `/api/bookings/{bookingId}/payment-holders` |
| `PUT` / `PATCH …/deactivate\|activate` | `/api/payment-holders/{holderId}` |
| `POST` | `/api/payment-holders/{holderId}/payments` |
| `PUT` | `/api/payments/{paymentId}` (sólo `Verifying`) |
| `PATCH` | `/api/payments/{paymentId}/approve\|reject` (`Payment:ChangeStatus`) |
| `POST` | `/api/payments/{paymentId}/refund` (`Payment:Refund`) |
| `POST` | `/api/payments/{paymentId}/receipt` (multipart) |
| `GET` | `/api/receivables` (cartera, `OnlyWithBalance`) |

### Pasajeros y documentos

| Método | Ruta |
| :-- | :-- |
| `GET` | `/api/bookings/{bookingId}/passengers` (roster) |
| `POST` | `/api/booking-items/{bookingItemId}/passengers {fullName}` |
| `PUT` | `/api/passengers/{passengerId}` (ficha entera) |
| `PATCH` | `/api/passengers/{passengerId}/move {bookingItemId}` |
| `PATCH` | `/api/passengers/{passengerId}/deactivate\|activate` |
| `GET` / `POST` (multipart) | `/api/passengers/{passengerId}/documents` |
| `PUT` / `DELETE` | `/api/passengers/{passengerId}/documents/{documentId}` |
| `GET` | `/api/identity-lookup/by-dni/{dni}` (autocompletar RENIEC) |

### Operación (sólo incidentes; `booking-services` eliminado en `chore/remove-booking-services`)

| Método | Ruta |
| :-- | :-- |
| CRUD | `/api/incidents` + `PATCH /api/incidents/{id}/status` |

### Apoyo a la venta (tarifario)

| Método | Ruta |
| :-- | :-- |
| `GET` | `/api/tours/{tourId}/attribute-lines` (ejes del tour para el picker) |
| `GET` | `/api/tours/{tourId}/add-ons` (extras activos) |
| `POST` | `/api/tours/{tourId}/variants/quote {tourAttributeValueIds, paxCount}` (live-quote, no materializa) |

### Dashboard Comercial de Ventas

Base `/api/dashboard/sales/`, gate `Booking:ViewResource`. Admite filtros de rango (`startDate`, `endDate`), rango comparativo previo (`compareStartDate`, `compareEndDate`), asesor (`sellerId`), moneda de venta (`saleCurrency`), moneda de consolidación (`displayCurrency` = `original` o moneda base) y tipo de cambio manual (`exchangeRate`).

| Método | Ruta | Handler | Descripción |
| :-- | :-- | :-- | :-- |
| `GET` | `/api/dashboard/sales/kpis` | `GetSalesKpisQuery` | Total ventas, reservas confirmadas, ticket promedio y pasajeros, con deltas % contra el periodo previo. |
| `GET` | `/api/dashboard/sales/evolution` | `GetSalesEvolutionQuery` | Serie temporal diaria. En modo consolidado unifica montos a USD para permitir la curva continua y retorna en `byCurrency` el desglose por moneda. |
| `GET` | `/api/dashboard/sales/currency-distribution` | `GetSalesCurrencyDistributionQuery` | Distribución porcentual y conteo de ventas por divisa transaccional. |
| `GET` | `/api/dashboard/sales/sellers` | `GetTopSellersQuery` | Ranking de asesores comerciales por volumen y monto confirmado. |
| `GET` | `/api/dashboard/sales/top-tours` | `GetTopToursQuery` | Ranking de tours más demandados por número de pasajeros y facturación. |
| `GET` | `/api/dashboard/sales/demographics` | `GetCustomerDemographicsQuery` | Tipo de cliente (Directo vs Agencia) y top nacionalidades de pasajeros. |

---

## 26. El admin: rutas y vistas

Módulo `src/app/(dashboard)/bookings/` y `/dashboard`. Convenciones: páginas shell delgadas,
lógica en `_components`, datos en `_hooks`, validación en `_schemas`, tipos generados del OpenAPI
(`_types/booking.ts` — prohibido tipar a mano), permisos en `_constants/booking-permissions.ts`.

| Ruta | Qué renderiza |
| :-- | :-- |
| `/dashboard` | `SalesDashboardView`: gate `Booking:ViewResource` → Dashboard Comercial con KPIs comparativos, evolución de ventas multimoneda, donut de monedas, ranking de asesores y tours, demografía y mapa coroplético SVG interactivo con `countries-50m.json`. |
| `/bookings` | `BookingsListView`: gate `Booking:ViewResource` → tabla servidora (`BookingsDataTable` + `BookingsFilters` por estado + búsqueda con debounce 500ms + paginación de servidor + visibilidad de columnas persistida). Click en fila hace prefetch y navega si `canView`. Botón `Nueva cotización` si `canCreate`. Columnas: code (link), name, customer, travelDate (`Por definir` si null), total + moneda, estado, createdAt. |
| `/bookings/new` | `BookingCreateView`: gate `Booking:Create` → `BookingForm mode=create`. **Sin campo nombre**; PAX obligatorio; vendedor seleccionable para Superadmin y fijo (logueado) para asesores; cliente con toggle Existente (búsqueda por nombre que rellena) / Nuevo (nombre+email+teléfono, aviso de duplicado). |
| `/bookings/[bookingId]` | `BookingEditView`: gate view/update + `Incident:Create` (botón `Reportar incidencia`). `useBooking` + `QueryPageErrorBoundary` con retry. Header: nombre + badge de estado, `code · cliente · fecha` (`Fecha tentativa` en QUOTE, `Viaja el` en confirmada, aviso ámbar `Sin fecha…` si QUOTE sin fecha). `canEdit = canUpdate && status == QUOTE`. Render: `BookingTabs` + `BookingStatusActions` fuera de tabs. |
| Tabs (`booking-tabs.tsx`) | 4 tabs por permiso: `sale` e `itinerary` siempre; `passengers` si `Passenger:ViewResource`; `billing` si `PaymentHolder:ViewResource`. Badges sin costo extra (reusan queries): `PassengersBadge loaded/total` ámbar si incompleto; `BalanceBadge` oculto si `≤ 0`. Contenido: `sale` = form + líneas; `itinerary` = días; `passengers` = roster; `billing` = cuenta. |

---

## 27. El admin: vender (cabecera + líneas)

### `booking-form.tsx` (cabecera)

`react-hook-form + zod(bookingSchema)`, modos `create|edit|view`:

- **Sin campo `name`** en creación: aparece en la ficha con la primera línea de tour (auto editable).
- `paxCount` obligatorio (`int ≥ 1`); cambiarlo revalida avisos de líneas.
- Vendedor fijo en lectura (logueado; aviso persistente si no tiene perfil seller).
- Cliente con toggle: Existente (`AsyncSearchPicker` por nombre que rellena email/teléfono) / Nuevo
  (nombre+email+teléfono; el 409 con candidato muestra sugerencia de existente).
- `travelDate` (`DatePickerField YYYY-MM-DD`): opcional en QUOTE, obligatoria para confirmar.
- `languageId`: `AsyncSearchPicker`; `currencyId`: `CurrencySearchField` (resuelve Guid desde el
  código ISO con `GET /api/currencies?Search={mainCurrency}`).
- Submit: `POST /api/bookings` → `router.push(/bookings/{id})` + invalida `[/api/bookings, /api/bookings/{id}]`; edit: `PUT` (sin vendedor).

### `booking-items-band.tsx` + `booking-item-dialog.tsx` (líneas)

La banda agrupa por `tourId` (orden `sortOrder`): header por tour (`tourName` + pax sumados + subtotal),
filas con badge `Tour/Extra` (+ badge `Modificado` con notas si `isCustomized`), etiqueta congelada
(editable vía `PUT .../texts`), explotado `priceBreakdown` siempre visible, valores opcionales, chip
de cambio (`1 ORIG = tasa MAIN · rateDate (de originalAmount)`), cantidad (sugiere el PAX de
cabecera; aviso ámbar `PAX_EXCEEDED` si lo excede), unitario, subtotal; pie con total.
`showAdd` exige `canEdit && BookingItem:Create`; borrar extra es directo, borrar tour abre
`ConfirmDialog` (advierte que arrastra días + `N` editados a mano, contados vía `useBookingItineraries`).
Quitar un incluido (`DELETE .../services/{serviceId}`) advierte cascada local (sus costos salen del
paquete, el tour base intacto). Banners ámbar por `missingTranslations[]` ("Falta X en inglés, se
usó español").

El diálogo tiene toggle `Tour|Extra`:

- **Tour**: buscador global de tours → `GET /api/tours/{tourId}/attribute-lines` →
  `CombinationPicker` (ejes con precio) + selects de ejes `Never` (uno por eje, "operaciones lo
  necesita"). `quantity` = pasajeros. **Live-quote**: si la combinación está completa →
  `POST .../variants/quote` muestra `precio × pax = total` + badge `Base+extras | Tramo por volumen`
  + aviso de recálculo exacto en `mainCurrency`. Submit → `POST /api/bookings/{id}/items`
  `{tourId, tourAttributeValueIds, optionalValueIds?, tourAddOnId: null, quantity}`.
- **Extra**: tour acotado a los ya cotizados (`bookedTours`; si vacío: "Agrega primero un tour" —
  espejo del 409 del backend) + `GET .../add-ons` filtrado `isActive` (`name|code · precio moneda`).
  Estimación `unitPrice × pax`. Submit → `{tourId: null, tourAddOnId, quantity}`.
- Zod (`booking-item-schema.ts`): `quantity int ≥ 1`, uuids, refine de extra.

---

## 28. El admin: confirmar y cancelar

`booking-status-actions.tsx`, fuera de los tabs, requiere `Booking:ChangeStatus` (si no, `null`).
Reversiones y revivir requieren `Booking:ReverseStatus` y abren el wizard tedioso
(`booking-reverse-wizard.tsx`): (1) resumen de cascada (titulares, pagos por estado,
`requiresManualRefund` si hay aprobados), (2) motivo de catálogo + detalle obligatorio + checkbox
de consecuencias, (3) código de la reserva tipeado a mano. `POST .../reverse` / `.../revive`.

- `CANCELLED` → texto + botón Revivir (con permiso); sin acciones de venta.
- `QUOTE` → `Confirmar cotización` + `Cancelar reserva`; confirmada → Revertir + Cancelar.
- Bloqueo espejo del backend: `hasTourLine = items.some(tourVariantId)`, `hasTravelDate`; botón
  deshabilitado con motivo (`Agrega tour` / `Define fecha`).
- Confirmar abre `ConfirmDialog`: "la fecha pasa a definitiva y ya no podrás editar cliente, vendedor
  ni tours". Cancelar registra auditoría y congela todo en `CANCELLED` (revivable).

Endpoints: `POST /api/bookings/{id}/confirm`, `POST /api/bookings/{id}/cancel`,
`POST /api/bookings/{id}/reverse`, `POST /api/bookings/{id}/revive`,
`GET /api/bookings/{id}/transitions` (todos invalidan `[/api/bookings, /api/bookings/{id}]`).

## 29. El admin: itinerario

`itinerary/booking-itinerary-tab.tsx` — copia editable del recorrido (no toca la plantilla del tour),
editable sólo si `canEdit` (`Booking:Update && QUOTE`); lectura siempre:

- `GET /api/bookings/{bookingId}/itineraries` → `BookingItineraryResponse{id, dayNumber, title,
  description, tourName, bookingItemId, isEdited, sourceItineraryId, costs[]}`.
- Reordenar con drag (`dnd-kit` vertical, handle + botones subir/bajar accesibles, orden local
  optimista) → `PUT .../itineraries/order {orderedIds}`.
- Por línea de tour: botón `Volver a la plantilla · tourName` + badge `N editados` → `ConfirmDialog`
  → `POST /api/bookings/{id}/items/{itemId}/itineraries/reset` (borra los días de esa línea y los
  recopia de la plantilla **al final**).
- CRUD de día: crear (`{title, description?}`), editar inline (`booking-itinerary-day-editor.tsx`:
  `title` requerido + `RichTextEditor` para el relato, con los límites importados de
  `tours/_schemas/itinerary-schema`; sin i18n porque es lengua única de cotización), borrar con
  `ConfirmDialog` (quita día + costos y renumera).
- Costos por día: lista `serviceName · supplierName | chargeType | costAmount currencyCode`;
  `ItineraryCostDialog(itineraryId = sourceItineraryId)` + `POST .../{dayId}/costs`,
  `PUT .../{dayId}/costs/{costId}`, `DELETE ...`.
- Todo invalida `[itineraries, /api/bookings/{id}]` (el orden y los días cambian el nombre del
  paquete y el presupuesto que verá operaciones).

## 30. El admin: cobranzas

`billing/booking-payments-band.tsx` — requiere `PaymentHolder:ViewResource` (si no, `null`).
Fuente única: `GET /api/bookings/{bookingId}/account → BookingAccountResponse{totalAmount,
assignedAmount, paidAmount, balance, currency, isFullyAssigned, holders[], payments[]}`.
`404` = "Todavía no hay nada que cobrar. La cuenta se abre sola al agregar la primera línea"
(¡el 404 acá es estado válido, no error!); otro error → `QueryError`.

- `AccountSummary`: 4 cards (Total / Asignado / Cobrado / Saldo) + alerta ámbar si `!isFullyAssigned`
  ("lo asignado no coincide con el total… ajusta el titular").
- Por titular (`HolderCard`): nombre, Asignado / Cobrado / Saldo, marca de archivado; pagos filtrados
  `payments.filter(paymentHolderId)`.
- Acciones por permiso: titular (`PaymentHolder:Create|Update|Archive`; archivar oculto si
  `paidAmount != 0` aunque el backend también lo rechaza), pago (`Payment:Create`, `Update` sólo
  `Verifying`, `ChangeStatus`, `Refund`, `Archive`).
- Diálogos: `HolderDialog` crear (propone lo `unassigned`) / editar (`unassigned + propio`);
  `PaymentDialog` corregir (`toPaymentForm`, sólo `Verifying`; un aprobado se corrige con devolución);
  `RegisterPaymentDialog(holderId)` (queda en verificación); `PaymentDialog` de devolución (moneda
  bloqueada, crea movimiento en contra, no toca el original). `datetime-local → ISO` vía `toIsoDate`.

`payment-dialog.tsx`: `amount > 0`, `currency` ISO3 (disabled si `lockedCurrency`), `exchangeRate > 0`
(auto = 1 y oculto si misma moneda — el backend lo exige), `method Cash|Transfer|Card`, `paymentDate`
datetime-local, `reference ≤ 255`. Conversión viva `toConverted = round(amount / tasa, 2)` con texto
"X currency ÷ tasa = Y bookingCurrency. Ese es el monto que mueve el saldo". Aviso: tarjeta y
transferencia necesitan comprobante para aprobarse (se sube después).

`payment-row.tsx`: `±convertedAmount bookingCurrency` (+ original ÷ tasa si difiere), marca de
devolución, `methodLabel · fecha · reference · archivado?`, badge `Verifying|Approved|Rejected`,
link de comprobante, aviso `Falta comprobante para aprobar` si `Transfer/Card && !receiptUrl &&
Verifying`. Botones: Editar (sólo `Verifying`), Comprobante/Reemplazar (input file
jpg/png/webp/pdf), Aprobar/Rechazar (sólo `Verifying`), Devolver (sólo `Approved` sin reversión),
Archivar (sólo no aprobado), Reactivar (si inactivo).

Endpoints: `GET /api/bookings/{bookingId}/account`, `POST /api/bookings/{bookingId}/payment-holders`,
`PUT /api/payment-holders/{holderId}`, `PATCH .../deactivate|activate`,
`POST /api/payment-holders/{holderId}/payments`, `PUT /api/payments/{paymentId}`,
`PATCH /api/payments/{paymentId}/approve|reject|deactivate|activate`,
`POST /api/payments/{paymentId}/refund`, `POST /api/payments/{paymentId}/receipt` (multipart).
Invalidan `[account, /api/payments, /api/receivables]`.

## 31. El admin: pasajeros

`passengers/booking-passengers-band.tsx` — no bloquea venta, cobro ni confirmación. Requiere
`Passenger:ViewResource`. `GET /api/bookings/{bookingId}/passengers → BookingRosterResponse` con
counts normalizados a `Number`. Sin líneas de tour → "Agrega línea…".

- `RosterSummary`: `N de M pasajeros` + `N con datos completos` + badges por línea
  (`variantLabel loaded/quantity`).
- Por línea de tour: filas (`passenger-row.tsx`), crear con input + Agregar (sólo si `canCreate &&
  editable && missingCount > 0`), `Copiar del titular (customerName)` si la línea está vacía,
  archivados colapsados (no ocupan asiento, reactivables si hay cupo).
- `editable = data.canEdit` (falso si la reserva está confirmada) **y** permisos.

`passenger-row.tsx`: ficha inline con borrador local; guardado `onBlur` de la **ficha completa** (no
por campo — evita revertir pares de documento a medias). Campos: nombre, nacionalidad, tipo de
documento (`DNI|PASSPORT|CE|OTHER`) + número (juntos o nada), fecha de nacimiento (`DatePickerField`),
colapsable de logística (recojo, dieta, salud, contacto de emergencia). Validación UI: `Falta nombre
| Falta número | Falta tipo`. `SaveIndicator`: Guardando / Guardado / No se pudo guardar / Bloqueado /
Sin guardar / Falta nacionalidad, documento, fecha. Acciones: Mover (a otras líneas con cupo),
Documentos (diálogo), Archivar. DNI: si `DNI + 8 dígitos`, botón lupa →
`GET /api/identity-lookup/by-dni/{dni}` (manual, no al tipear, `retry: false`) autocompleta el nombre
RENIEC. Documentos: `PassengerDocumentsDialog` con gate
`PassengerDocument:ViewResource|Upload|Delete`; CRUD `GET|POST` (multipart file + tipo + número? +
vencimiento?) y `PUT|DELETE .../{documentId}`, con preview/dropzone/card.

Endpoints: `GET /api/bookings/{bookingId}/passengers`,
`POST /api/booking-items/{bookingItemId}/passengers {fullName}`,
`PUT /api/passengers/{passengerId}` (ficha entera), `PATCH .../move {bookingItemId}`,
`PATCH .../deactivate|activate`. Invalida sólo el roster.

## 32. El admin: liquidación y central de reservas (eliminado)

> **Eliminado en `chore/remove-booking-services`.** El tab Liquidación (`booking-services-band.tsx`,
> `GET /api/booking-services/by-booking/{bookingId}`) y la Central de Reservas (`/booking-services`,
> `GET /api/booking-services` + `PATCH /api/booking-services/{id}/status`, permiso
> `BookingService:ViewResource|ChangeStatus`) se dieron de baja con la tabla. La ficha de reserva
> queda con 4 tabs (`sale`, `itinerary`, `passengers`, `billing`).

## 33. El admin: hooks, schemas y permisos

| Hook | Endpoints |
| :-- | :-- |
| `use-booking.ts` | `GET /api/bookings/{id}` |
| `use-bookings.ts` (create/update/confirm/cancel) | `POST /api/bookings`, `PUT /api/bookings/{id}`, `POST .../confirm`, `POST .../cancel` |
| `use-booking-items.ts` | `POST /api/bookings/{id}/items`, `PUT .../items/{itemId} {quantity}`, `DELETE ...` |
| `use-booking-itineraries.ts` | `GET\|POST .../itineraries`, `PUT\|DELETE .../{dayId}`, `PUT .../order {orderedIds}`, `POST .../items/{itemId}/itineraries/reset`, `POST\|PUT\|DELETE .../{dayId}/costs[/{costId}]` |
| `use-booking-account.ts` | `GET .../account`, `POST .../payment-holders`, `PUT /api/payment-holders/{holderId}`, `PATCH .../deactivate\|activate` |
| `use-payments.ts` | `POST /api/payment-holders/{holderId}/payments`, `PUT /api/payments/{paymentId}`, `PATCH .../approve\|reject`, `POST .../refund`, `PATCH .../deactivate\|activate` |
| `use-bookings-list.ts` | `GET /api/bookings?Page,PageSize,Search,Status,SortBy,SortDir` + debounce 500ms + store en sessionStorage |
| `use-passengers.ts` | roster, crear, ficha entera, mover, archivar/reactivar |
| `use-passenger-dni-lookup.ts` | `GET /api/identity-lookup/by-dni/{dni}` |
| `use-passenger-documents.ts` | `GET\|POST` (multipart) y `PUT\|DELETE .../{documentId}` |
| `use-upload-payment-receipt.ts` | `POST /api/payments/{paymentId}/receipt` (`FormData`, fetch crudo) |
| Apoyo variante/extra | `GET /api/tours/{tourId}/attribute-lines`, `GET .../add-ons`, `POST .../variants/quote` |

Schemas (`zod`): `booking-schema.ts` (nombre ≤ 200 vacío = auto, uuids, `travelDate YYYY-MM-DD|"" →
null`); `booking-item-schema.ts` (tipo, uuids, `quantity ≥ 1`, refine de extra);
`payment-schema.ts` (`PAYMENT_METHODS`, `METHODS_REQUIRING_RECEIPT`, `STATUS_LABELS`,
`exchangeRate = 1` si misma moneda, `toConverted`); `passenger-schema.ts` (`DOCUMENT_TYPES` fijos,
borrador con strings no-null, `toDraft/toPassengerBody` con `"" → null`, `missingFields`).

Permisos: `Booking ViewResource|Create|Update|ChangeStatus|ReverseStatus`;
`BookingItem ViewResource|Create|Update|Delete`; `ReversalReason ViewResource|Create|Update|Archive`;
`BookingItem ViewResource|Create|Update|Delete`; `Passenger ViewResource|Create|Update|Archive`;
`PassengerDocument ViewResource|Upload|Delete`; `PaymentHolder ViewResource|Create|Update|Archive`;
`Payment ViewResource|Create|Update|ChangeStatus|Refund|Archive`
(registrar ≠ aprobar ≠ devolver);
`Incident:Create` (botón de la ficha). (`BookingService ViewResource|ChangeStatus` revocado en
`chore/remove-booking-services`.)

## 34. Flujo punta a punta (un ejemplo narrado)

Familia Quispe, 4 personas, quiere Cusco en octubre. María (vendedora) hace esto:

1. **Crear** (`/bookings/new`): PAX 4 + cliente (nuevo in-situ con nombre+email+tel o existente
   que rellena) + ella como vendedora fija + español + USD + fecha tentativa 12-oct →
   `POST /api/bookings` → `BK-2026-0007` en `QUOTE`, total 0, sin nombre visible todavía, sin cuenta
   por cobrar (el `GET /account` da 404 válido).
2. **Línea tour**: tab Venta → Agregar línea → tour "Cusco Esencial" → combinación
   Privado + Adulto × 4 pax. El live-quote dice 320 USD c/u (base + extras). Al guardar, el backend
   provisiona la variante, congela nombre/etiqueta/precios con TC de hoy, clona los 3 días del tour
   con sus costos al final del itinerario, recalcula total = 1280 y **abre el titular** (Familia
   Quispe, 1840… no: 1280, 100%).
3. **Extra**: Vistadome × 4 (140 c/u) → total 1840. El titular sigue en 1280: **descuadre visible**
   (`assigned ≠ total`) hasta que alguien lo ajusta — el sistema avisa, no corrige solo.
4. **Itinerario**: tab Itinerario — los 3 días copiados; María reordena uno con drag, edita un título
   (queda `IsEdited`), agrega el costo del tren que faltaba en el día 2.
5. **Pasajeros** (paralelo): tab Pasajeros — crea 4 con nombre + "Copiar del titular" para el primero;
   dos suben DNI y completan ficha; Kroger… perdón, nadie más. `3 de 4`, badge ámbar.
6. **Cobranza** (paralelo): tab Cobranzas — ajusta el titular a 1840, registra abono de 3496 PEN a
   3.80 (`Verifying`, no mueve saldo), sube el voucher, lo aprueba (`ChangeStatus`) → `paid 920`,
   `balance 920`.
7. **Confirmar**: `Confirmar cotización` (hay tour + fecha) → `CONFIRMED`. Se congela la edición;
   los costos quedan como presupuesto en `sales.booking_itinerary_costs` (el clonado a
   `booking_services` se eliminó en `chore/remove-booking-services`).
8. **En ruta**, un huaico obliga a cambiar un tren: incidente `OPEN` con costo extra, se resuelve
   con `actionTaken` y pasa a `CLOSED`. (Las salidas y el manifiesto se eliminaron en
   `chore/remove-salidas`; la Central de Reservas en `chore/remove-booking-services`).

## 35. Reglas transversales (léelas dos veces)

1. **Snapshots, no referencias vivas.** Monedas, nombres, etiquetas, precios, tasas, textos de días,
   doble cara de pagos: congelados como texto/número. Las FK vivas son para trazabilidad, no para
   mostrar. Si tu cambio re-resuelve catálogo sobre una reserva vieja, está mal.
2. **i18n se congela en el idioma de la venta.** Con fallback preferido → admin → cualquiera, y
   constancia si no hay nombre (`"Tour {id8}"`). Después, ni se mira i18n para esa reserva.
3. **Pre-commit o nada.** Los dos eventos nacen en la misma transacción que los origina. Un handler
   que falle revienta la venta completa (mejor que un estado intermedio observable).
4. **Idempotencia defensiva.** El handler pregunta "¿ya existe?" antes de crear. Los reintentos
   del outbox no duplican titulares.
5. **Sin delete físico (casi).** Todo es `IsActive` + filtros explícitos, salvo líneas de cotización
   (borrado físico a propósito). El 404 de
   `/account` sin líneas es estado válido.
6. **El total lo calcula el servidor.** El cliente nunca manda totales ni subtotales; sólo cantidades.
   El unitario no se edita jamás.
7. **Cupo = cantidad vendida.** Pasajeros ≤ `Quantity` por línea; extras no nominan; `Never` no afecta
   precio. Roster y cobro no divergen por diseño.
8. **Separación de funciones en dinero.** Registrar ≠ aprobar ≠ devolver, con permisos distintos.
   Sólo `Approved` mueve saldo; las devoluciones son filas nuevas.
9. **Sales no conoce a nadie.** Billing y Operations dependen de Sales. Cualquier refactor que invierta
   una flecha rompe la arquitectura (ver `docs/architecture.md`).
10. **Errores con mensaje humano.** `409` para reglas de negocio (sin tour, sin fecha, sin cupo, sin
    comprobante), `404`/`422` para entidad/FK vía `ForeignKeyDeleteConstraintMap`. Mantener el mapa
    si cambian FKs.

## 36. Casos borde y errores conocidos

- **Confirmar sin itinerario.** Permitido; aviso ámbar en UI. Confirmar ya no genera nada en
  operaciones (`booking_services` eliminado en `chore/remove-booking-services`); los costos, si los
  hay, quedan como presupuesto en `sales.booking_itinerary_costs`.
- **Titular descuadrado tras agregar líneas.** Esperado (§16): ajustar a mano. El `BalanceBadge` y la
  alerta lo gritan.
- **Variante nueva sin tramos.** Cotiza por base + extras aunque el negocio "piense" en tramo (§8).
  Si el precio cotizado difiere del esperado, mirar `fromTier`.
- **Tour archivado a mitad de venta.** `AddBookingItem` lo rechaza; las líneas ya creadas siguen
  válidas (foto).
- **Doble devolución.** Bloqueada por suma de hermanas vs original en moneda de reserva (§18).
- **Mover pasajero a otra reserva.** Bloqueado (misma reserva o nada).
- **Cambiar moneda con líneas.** Bloqueado en `UpdateBooking`.
- **Quitar tour con extras.** `409`: primero los extras.
- **Quitar línea deja titular con monto viejo.** No se borra ni ajusta (rastro + descuadre visible).
- **Cancelar con pagos aprobados.** Permitido; los pagos quedan como rastro. La devolución es manual.
- **Día manual sin línea.** Usa `totalPax` para estimar costos y no genera etiqueta de variante.
- **Renumeración y concurrencia.** El truco `1_000_000 + i` + `SaveChanges` intermedio evita violar el
  único `(BookingId, DayNumber)`; dos reordenamientos simultáneos pueden colisionar (sin lock).
- **Código de reserva duplicado.** Respaldo en advisory lock + único en BD; ante colisión, reintentar
  ("Otra reserva se está generando, intenta de nuevo").

## 37. Refactor Sprint 7 (spec + planes)

Implementación según `docs/superpowers/specs/2026-09-23-booking-refactor-design.md` y planes
`2026-09-23-booking-refactor-R1|R2|R3.md` (R1: cabecera + estados + motivos + auditoría; R2: líneas +
snapshot + PAX + i18n; R3: admin). Los dolores que motivaron el refactor, ya resueltos en el diseño:

1. ~~Agregado sin líneas~~ → PAX rector + avisos sin tocar líneas desde el agregado.
2. ~~`Refresh` manual en tres comandos~~ → se mantiene el helper pero la auditoría y los avisos salen
   de los handlers nuevos; el refactor futuro puede mover la colección al agregado.
3. ~~Pricing en dos pasos~~ → orden encapsulado y documentado en el spec §8.
4. ~~Clonado + renumber frágil~~ → sin cambios de mecanismo (documentado §11); mejora futura.
5. ~~Conversión duplicada~~ → vive en el alta de línea; `SaleTextFreezer` centraliza los textos.
6. ~~Textos congelados dispersos~~ → `SaleTextFreezer` único + `missingTranslations[]`.
7. ~~Respuestas que re-consultan~~ → `priceBreakdown` compuesto en el mapper, sin N+1 nuevos.
8. **No tocar:** dirección de eventos, snapshots, cupos, separación de funciones, estados (ver §40).

## 38. Configuración EF y constraints físicos

Todo el modelo usa `IEntityTypeConfiguration<T>` con esquema explícito (`ToTable("x", "esquema")`,
regla del proyecto). Relevante porque varios invariantes viven en la BD y no sólo en C#:

- `sales.bookings`: `Code` único (respaldo del advisory lock); `MainCurrency varchar(3)`;
  `Status` validado en dominio (`AllowedStatuses`); `TotalAmount numeric(18,2)`; soft-delete vía
  `IsActive` **sin** `HasQueryFilter` global — cada query filtra explícito. Olvidar el filtro es un
  bug clásico.
- `sales.booking_items`: FKs con `Restrict` salvo cascadas explícitas en cotización; `Quantity`
  check `> 0`; `Subtotal numeric(18,2)`.
- `sales.booking_item_values`: único `(BookingItemId, VariantAttributeId)` — impide dos valores del
  mismo eje por línea.
- `sales.booking_itineraries`: único `(BookingId, DayNumber)` — obliga al truco de renumeración
  (§11). `DayNumber > 0`; `Title ≤ 2000`, `Description ≤ 10000`.
- `sales.booking_itinerary_costs`: `ChargeType` en lista cerrada; `CostAmount ≥ 0`; `FREE` exige
  monto y moneda `NULL`.
- `billing.payment_holders`: `AssignedAmount > 0`; FK a bookings `Restrict`.
- `billing.payments`: `Amount > 0`, `ExchangeRate > 0`; `ReversesPaymentId` auto-FK nullable;
  `Status`/`Method` como texto; índice `(PaymentHolderId, Status)` para el neto de aprobados.
- `passengers.passengers`: índice por `BookingItemId` (roster).
- `operations.booking_services`: eliminado en `chore/remove-booking-services` (migración
  `RemoveBookingServices`; `tour_departures` / `passenger_departures` eliminados en
  `chore/remove-salidas`; `departure_id` en `incidents` es histórico sin FK).
- `operations.incidents`: `BookingId` obligatorio con índice; `IncidentDate` default `now()`.
- Errores FK (`23503`) → `422/409` con mensajes amigables vía `ForeignKeyDeleteConstraintMap`.
  Mantener el mapa si cambian FKs.

Migraciones: `make ef-add NAME=...` / `make ef-update` (multiesquema). Seeders por `IStartupSeeder`
+ `__SeedHistory` (hash SHA-256), nunca en migraciones. SQL suelto no es Done.

## 39. Payloads de ejemplo (forma, no datos reales)

### `GET /api/bookings/{id}` (resumido)

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "code": "BK-2026-0007",
  "name": "Cusco Esencial + Valle Sagrado",
  "nameIsCustom": false,
  "customerName": "Familia Quispe",
  "sellerName": "María Torres",
  "mainCurrency": "USD",
  "travelDate": "2026-10-12",
  "status": "QUOTE",
  "totalAmount": 1840.00,
  "items": [
    {
      "tourName": "Cusco Esencial",
      "tourVariantId": "…",
      "variantLabel": "Privado · Adulto",
      "tourAddOnId": null,
      "quantity": 4,
      "originalAmount": 320.00,
      "originalCurrency": "USD",
      "unitAmount": 320.00,
      "subtotal": 1280.00,
      "exchangeRateUsed": 1,
      "rateDate": "2026-09-23",
      "sortOrder": 0,
      "optionalValues": [{ "label": "Punto de recojo: Plaza de Armas" }]
    },
    {
      "tourName": "Cusco Esencial",
      "tourVariantId": null,
      "tourAddOnId": "…",
      "quantity": 4,
      "unitAmount": 140.00,
      "subtotal": 560.00,
      "sortOrder": 0
    }
  ]
}
```

El extra hereda `tourName` y `sortOrder` de su tour; `unitAmount` ya está en `mainCurrency`; el
opcional `Never` viaja como etiqueta dentro de la línea de tour.

### `GET /api/bookings/{bookingId}/account` (resumido)

```json
{
  "currency": "USD",
  "totalAmount": 1840.00,
  "assignedAmount": 1840.00,
  "paidAmount": 920.00,
  "balance": 920.00,
  "isFullyAssigned": true,
  "holders": [
    { "fullName": "Familia Quispe", "assignedAmount": 1840.00,
      "paidAmount": 920.00, "balance": 920.00, "isActive": true }
  ],
  "payments": [
    { "amount": 3496.00, "currency": "PEN", "exchangeRate": 3.80,
      "convertedAmount": 920.00, "status": "Approved", "method": "Transfer",
      "reference": "OP-88231", "hasReceipt": true, "reversesPaymentId": null }
  ]
}
```

Se lee así: entraron 3496 soles a 3.80 y liquidaron 920 dólares; el saldo es `total − paid`, y
`assigned` vs `total` delata descuadres de reparto.

### `GET /api/bookings/{bookingId}/passengers` (resumido)

```json
{
  "code": "BK-2026-0007",
  "status": "CONFIRMED",
  "canEdit": true,
  "totalSeats": 4,
  "loadedCount": 3,
  "completeCount": 2,
  "lines": [
    { "variantLabel": "Privado · Adulto", "quantity": 4,
      "loadedCount": 3, "remaining": 1, "seated": ["…"], "archived": [] }
  ]
}
```

### `POST /api/bookings/{id}/items` (variante) y abono

```json
// línea variante
{ "tourId": "…", "tourAttributeValueIds": ["…", "…"],
  "optionalValueIds": ["…"], "tourAddOnId": null, "quantity": 4 }

// abono
{ "amount": 3496.00, "currency": "PEN", "exchangeRate": 3.80,
  "paymentDate": "2026-09-23T15:30:00-05:00", "method": "Transfer",
  "reference": "OP-88231" }
```

## 40. Checklist para el refactor (Definition of Done del S7)

1. **Contrato intacto.** Mismos endpoints, bodies, responses, permisos y códigos (`409` negocio,
   `422/404` entidad/FK). El admin no se rompe en ningún paso intermedio.
2. **Snapshots intactos.** Todo lo congelado sigue congelado con igual semántica. Ninguna query nueva
   re-resuelve catálogo sobre una reserva vieja.
3. **Eventos intactos.** Pre-commit, idempotentes, dependencia hacia Sales. Billing y Operations no
   conocen a Sales.
4. **Cupos intactos.** Pasajeros ≤ cantidad, extras huérfanos bloqueados, `Never` sin efecto en
   precio, `SortOrder` coherente.
5. **Migraciones limpias.** `make ef-add` / `ef-update`; seeders por `IStartupSeeder`; nada de SQL
   suelto.
6. **Docs al día.** Este archivo se actualiza en el mismo PR que cambie comportamiento (regla
   `sync-docs`).
7. **Sin DevOps.** Fuera de alcance hasta nuevo aviso.

## 41. Glosario

| Término | Qué es (en este proyecto) |
| :-- | :-- |
| Booking / reserva / cotización / paquete | Lo mismo: `sales.bookings` + sus líneas. "Cotización" enfatiza `QUOTE`, "paquete" enfatiza multi-tour. |
| Línea | `sales.booking_items`: una variante o un extra con cantidad. |
| Variante | Combinación concreta de valores de ejes (`pricing.tour_variants`). |
| Eje | Dimensión del tarifario (modalidad, tipo de pasajero…). |
| Extra / add-on | Opcional con precio propio (`pricing.tour_add_ons`), línea aparte. |
| Tramo | Precio por pax según tamaño del grupo (`variant_price_tiers`). |
| Foto / congelado / snapshot | Dato copiado a la reserva que ya no sigue al catálogo. |
| Titular | `payment_holders`: quién responde por el pago. |
| Cuenta / estado de cuenta | `GetBookingAccount`: total, asignado, cobrado, saldo. |
| Roster | Lista de pasajeros por línea (`passengers`, cuelgan de `booking_items`). |
| Día del paquete | `booking_itineraries`: foto editable del día de plantilla. |
| Costo del paquete | `booking_itinerary_costs`: presupuesto operativo de la venta. |
| Servicio (operativo) | Eliminado en `chore/remove-booking-services` (tabla `operations.booking_services` dada de baja; los costos quedan como presupuesto en `sales.booking_itinerary_costs`). |
| Salida / manifiesto | Eliminado en `chore/remove-salidas` (tablas `tour_departures` / `passenger_departures` dadas de baja; `departure_id` restante es histórico sin FK). |
| Pre-commit | Evento publicado dentro de la transacción que lo origina. |
| Live-quote | Precio calculado al vuelo en el diálogo de línea, sin persistir. |
| CxC | Cuenta por cobrar (`payment_holders` + `payments` aprobados). |
