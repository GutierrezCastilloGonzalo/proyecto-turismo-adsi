# Tourism Hub — Arquitectura y Modelo de Datos (PostgreSQL)

Este documento describe la arquitectura de la base de datos relacional para el sistema **Tourism Hub / Agencia de Viajes**. El modelo está estructurado en **esquemas modulares (Bounded Contexts)** en PostgreSQL (auth, people, catalog, pricing, suppliers, sales, billing, passengers, operations, i18n) con soporte nativo de **internacionalización (i18n)**, trazabilidad de **ventas congeladas**, auditoría de **documentos de pasajeros** y **ejecución operativa en campo**.

---

## Diagramas y Visualizadores

* **Visualizador Interactivo de Dependencias y Avance (Local):** [diagrama_dependencias_db.html](./diagrama_dependencias_db.html)
  > Permite ver el árbol genealógico completo de dependencias (Foreign Keys) por niveles y el estado de avance por desarrollador (**Roger, Gonzalo, Raúl**).
* **Diagrama Entidad-Relación Global (Web):** [Ver Diagrama ER en línea](https://n9.cl/47u8wh)
  > **Nota:** El enlace web muestra el diagrama global unificado. Si deseas visualizarlo modularizado por esquema (`catalog`, `sales`, `operations`, etc.), abre la conexión en **DBeaver** y revisa la pestaña **ER Diagram** de cada esquema.

> [!IMPORTANT]
> ### Regla de Sincronización del Modelo de Datos (Roger, Gonzalo, Raúl)
> Cualquier avance, adición de tablas, modificación de campos o cambio en las relaciones de Foreign Keys debe **actualizarse de manera sincronizada** en los 3 componentes del módulo:
> 1. 🗄️ **Script SQL ([`schema.sql`](./schema.sql)):** Definición de tablas, tipos, índices y constraints de clave foránea.
> 2. 📖 **Documentación ([`README.md`](./README.md)):** Explicación funcional de las entidades y contexto de negocio.
> 3. 📊 **Tablero de Dependencias ([`diagrama_dependencias_db.html`](./diagrama_dependencias_db.html)):** Actualización de la lista de tablas, prerrequisitos (niveles) y asignación del desarrollador responsable.

### Qué está en código vs este README

Este README (y [`schema.sql`](./schema.sql)) son el **modelo objetivo completo**. No todo existe aún en EF / API.

**Ya en API (20 sep 2026):** `auth`, `people`, `identity_lookup`, `catalog` (currencies, languages, tours, services, recommendations, tour_categories, destinations, tags, itineraries, `tour_*` puente/imágenes), `i18n.entity_translations`, **todo `pricing`** (el tarifario por variantes completo + `tour_add_ons` + `exchange_rates`), `suppliers` (categorías, rol, `supplier_services`, `itinerary_costs`), `sales` (customers, sellers, `bookings`, `booking_items`), **todo `passengers`** (`passengers` + `passenger_documents`), `operations` (`incidents`; `booking_services` eliminado en `chore/remove-booking-services`; `tour_departures` y `passenger_departures` eliminados en `chore/remove-salidas` — `departure_id` restante es histórico sin FK), `correspondence`. Tarifas vivas: `currency_id` → `catalog.currencies`.

**No en API todavía:** las vistas analíticas (`vw_operational_schedule`, `vw_booking_profitability`). **`billing` ya está en API** (titulares, abonos, devoluciones y estado de cuenta).

El mapa de sprints (hecho / en proceso / siguiente): [`docs/database.md`](../docs/database.md#roadmap-mapa-de-estado).

---

## Principios de Diseño Arquitectónico

1. **Estructura en esquemas modulares:**
   - En lugar de saturar el esquema `public`, la base de datos se organiza por dominios de negocio.
   - Ideal para **Entity Framework Core (.NET)** y arquitecturas limpias/modulares.
   - `people` es el directorio compartido (natural / jurídica + contactos). Los roles `suppliers`, `sales.customers` y `sales.sellers` apuntan 1:1 a `people.people`. `auth.accounts.person_id` y `sales.sellers.account_id` son enlaces lógicos **sin FK** (Auth no depende de People ni de Sales).
2. **Dependencias Unidireccionales (Grafo Acíclico Dirigido - DAG):**
   - El flujo de información viaja en una sola dirección:
     $$\text{auth} \longrightarrow \text{people} \longrightarrow \text{catalog / pricing} \longrightarrow \text{suppliers} \longrightarrow \text{sales} \longrightarrow \{\text{billing},\ \text{passengers}\} \longrightarrow \text{operations}$$
   - `billing` y `passengers` son **hermanos**, no una cadena: los dos cuelgan de `sales` y ninguno conoce al otro. Quién paga y quién viaja son preguntas distintas sobre la misma venta.
   - El catálogo no conoce la existencia de ventas ni de operaciones.
3. **Internacionalización Polimórfica (una sola tabla):**
   - No se usan columnas JSON anidadas ni sufijos (`_es`, `_en`), ni una tabla de traducción por entidad.
   - Todo el texto traducible vive en `i18n.entity_translations`, con `UNIQUE (entity_type, entity_id, locale, field)`.
   - El SSOT de qué es traducible es el `TranslatableRegistry` del módulo `I18n`, no el esquema de la base.
   - Todo el texto vive ahí, el español incluido: las tablas base no tienen columnas de texto.
   - Agregar un catálogo traducible o un idioma nuevo no requiere migración.
4. **Congelamiento Comercial (Inmutabilidad Histórica):**
   - Los precios, descripciones y tipos de cambio se copian como **snapshots** en las líneas de venta (`sales.booking_items` y `sales.bookings`). Cambios futuros en tarifas no alteran el histórico contable.
5. **Molde Teórico vs. Presupuesto de la venta:**
   - `suppliers.itinerary_costs` define la **plantilla/receta teórica** de costos de un tour.
   - `sales.booking_itinerary_costs` es el **presupuesto operativo de la venta concreta** (copia por día del paquete). El clonado a `operations.booking_services` al confirmar se eliminó en `chore/remove-booking-services`.
6. **Integración Auth <-> Ventas:**
   - `sales.sellers` puede llevar `account_id` unique nullable (sin FK EF) para atribuir ventas a un usuario del panel. La misma persona puede ser customer, supplier, seller y tener account.

---

## Detalle de los esquemas

```mermaid
graph TD
    subgraph auth ["1. auth (Seguridad y UI)"]
        accounts & roles & permissions & sessions & preferences
    end

    subgraph people ["2. people (Directorio)"]
        people_tbl["people"] & natural_persons & legal_entities
        addresses & phones & contact_emails
    end

    subgraph catalog ["3. catalog (Oferta Turística)"]
        languages & currencies
        tours & services & itineraries
        tour_categories & destinations & tags
    end

    subgraph pricing ["4. pricing (Tarifario)"]
        variant_attributes & variant_attribute_values
        tour_tariffs & tour_attribute_lines & tour_attribute_values
        tour_variants & tour_variant_values & variant_price_tiers
        tour_add_ons & exchange_rates
    end

    subgraph suppliers ["5. suppliers (Rol de compra y plantillas)"]
        suppliers_tbl["suppliers"] & supplier_services & itinerary_costs
    end

    subgraph sales ["6. sales (Comercial)"]
        customers & sellers & bookings & booking_items & booking_item_values
    end

    subgraph billing ["7. billing (Recaudación)"]
        payment_holders & payments
    end

    subgraph passengers ["8. passengers (Viajeros)"]
        passengers_tbl["passengers"] & passenger_documents
    end

    subgraph operations ["9. operations (Logística en Campo)"]
        incidents
        vw_operational_schedule & vw_booking_profitability
    end

    subgraph i18n ["10. i18n (Traducciones)"]
        entity_translations
    end

    people --> suppliers
    auth --> sales
    catalog --> pricing & suppliers & sales
    pricing --> sales
    sales --> billing & passengers & operations
    passengers --> operations
    catalog --> i18n
    pricing --> i18n
```

---

### 1. `auth` (Autenticación y Preferencias)
Administra las cuentas de login, roles de seguridad RBAC, tokens de API y la persistencia de preferencias de interfaz.
* **`accounts`**: Credenciales de usuario, estado activo y flags de seguridad. `person_id` opcional (enlace lógico a `people.people`, sin FK en EF); unique filtrado si la cuenta está activa.
* **`account_preferences`**: Configuración de tema (`light`/`dark`), orden del App Launcher y apps ancladas al Dock.
* **`roles`**, **`account_roles`**, **`role_permissions`**: Matriz de permisos por rol (`resource` + `action`).
* **`sessions`**, **`api_tokens`**: Sesiones concurrentes y tokens de autenticación/refresh.

### 2. `people` (Directorio de personas)
Identidad reutilizable. TPT: una fila en `people` y exactamente una extensión natural o jurídica.
* **`people`**: Agregado base (activo / auditoría).
* **`natural_persons`**: Nombre + DNI/pasaporte (único por tipo + número normalizado).
* **`legal_entities`**: Razón social + RUC 11 (único).
* **`addresses`**, **`phones`**, **`contact_emails`**: Contactos 1:N con `person_id` (un primario / dirección por defecto).

### 3. `catalog` (Catálogo Maestro)
Define la oferta comercial base y los estándares internacionales.
* **`languages`**: Catálogo ISO 639-1 / BCP 47 (`es`, `en`, `pt-BR`, etc.) con índice parcial único para `is_default = TRUE`.
* **`currencies`**: Catálogo ISO 4217 (`USD`, `PEN`, `EUR`, etc.) con nombres y símbolos para renderizado UI.
* **`tours`**: Paquetes turísticos (días/noches estructurales). Nombre y descripción en `i18n.entity_translations`.
* **`services`**: Servicios atómicos (entradas a monumentos, guiados, traslados). Nombre en `i18n.entity_translations`.
* **`itineraries`**: Días de itinerario paso a paso. Título y descripción en `i18n.entity_translations`.
* **`tour_categories`**, **`destinations`**, **`tags`**: Clasificación del tour (tipo/lugar/etiqueta libre) para búsqueda y filtrado. Tres catálogos maestros independientes, puramente estructurales (nombre en `i18n.entity_translations`), sin jerarquía entre ellos — mismo patrón que `recommendations`.
* **`tour_services`**, **`tour_recommendations`**, **`tour_category_links`**, **`tour_destination_links`**, **`tour_tag_links`**, **`tour_images`**: Inclusiones, exclusiones, recomendaciones, clasificación y galería.

### 4. `pricing` (Tarifario de Venta)

Modelo de **variantes de producto** (tipo Odoo) adaptado a que todos los precios son **por pasajero**. Reemplaza la matriz plana `rates`: en vez de una fila por combinación, se declara por qué ejes varía cada tour y cuánto suma cada valor. Detalle completo en [`docs/pricing-variants.md`](../docs/pricing-variants.md).

* **`variant_attributes`** / **`variant_attribute_values`**: Vocabulario global de ejes (modalidad, tipo de pasajero, nacionalidad, acomodación) y sus valores. Solo guardan un `code` estable; el nombre visible vive en `i18n.entity_translations`.
* **`tour_tariffs`**: Cabecera 1:1 con el tour: precio base **por pasajero** y la moneda de todo el tarifario (`currency_id` → `catalog.currencies`, Restrict). Los extras y tramos heredan esa moneda — no se suman importes de monedas distintas.
* **`tour_attribute_lines`**: Por qué ejes varía *ese* tour, y en qué modo (`Dynamic` / `Always` / `Never`). Es lo que hace que un full day simplemente no tenga eje de acomodación.
* **`tour_attribute_values`**: Valores habilitados en la línea + `price_extra` por pasajero. **Admite negativos** a propósito ("estudiante −89").
* **`tour_variants`** / **`tour_variant_values`**: La combinación concreta y vendible. `combination_signature` (ids de valores ordenados, único por tour) es la identidad: un conjunto de filas hijas no se puede indexar como único, y sin ella dos ventas simultáneas de una combinación nueva la duplicarían.
* **`variant_price_tiers`**: Tramos por volumen → precio/pax. No son un eje: un privado para 2 pax no cuesta por cabeza lo mismo que para 8, y esa diferencia no es separable por atributo.
* **`tour_add_ons`**: Extras cobrables (almuerzo, entrada opcional, tren Vistadome). **No son ejes de variante**: se venden como línea aparte. `code` + `unit_price` + `currency_id`; nombre en `i18n.entity_translations`.
* **`exchange_rates`**: Histórico diario de tipo de cambio (par ISO `VARCHAR(3)`; snapshot, no FK).

### 5. `suppliers` (Rol de proveedor y costos base)
* **`supplier_categories`**: Tipo de tercero (hotel, guía, transporte, …).
* **`suppliers`**: Rol 1:1 sobre `people.people` (`person_id` único) + categoría. Nombre, documento y contactos no se duplican aquí.
* **`supplier_services`**: Tarifario de compra pactado. `currency_id` → `catalog.currencies`.
* **`itinerary_costs`** (El Molde): Plantilla teórica de costos por día. `currency_id` → `catalog.currencies`.

### 6. `sales` (Ventas y Cotizaciones)
* **`customers`**: Rol 1:1 sobre `people.people` (natural o jurídica) + `language_id` de cotización. Identidad y contactos viven en People, no embebidos.
* **`sellers`**: Rol 1:1 sobre persona natural + `account_id` opcional unique (sin FK a Auth).
* **`bookings`**: Cabecera de la venta. Congela `language_id`, `main_currency` (ISO snapshot, no FK) y `exchange_rate_used`.
* **`booking_items`**: Líneas de venta congeladas. Cada línea es una variante del tour (`tour_variant_id`) **o** un extra (`tour_add_on_id`), nunca ambos. `variant_label` guarda la combinación tal como se vendió ("PRIVATE · ADULT"), porque los valores del tarifario se pueden renombrar o archivar después. `quantity` es el número de pasajeros: el precio unitario es por pax.
* **`booking_item_values`**: Opciones elegidas al reservar de ejes marcados `Never` en el tarifario (restricción alimentaria, punto de recojo). No cambian precio ni variante — por eso no son parte de la combinación — pero operaciones las necesita. Una sola por eje, con su etiqueta congelada.

### 7. `billing` (Cobranzas)
* **`payment_holders`**: La cuenta por cobrar real de la agencia sobre una reserva: quién responde y por cuánto (`assigned_amount`, en la moneda principal de la reserva). El caso normal es **un** titular con el 100%, creado solo cuando la reserva pasa a tener algo que cobrar. Varios titulares existen sólo si la agencia va a cobrarle por separado a cada uno — repartir el gasto entre amigos es información comercial, no una cuenta por cobrar. La suma de los titulares activos no puede superar `bookings.total_amount`.
* **`payments`**: Movimientos de dinero del titular, abonos y devoluciones. Guarda **las dos caras**: `amount`/`currency` es lo que entró de verdad (380 PEN) y `converted_amount` su equivalente en la moneda de la reserva (100 USD), con `exchange_rate` congelado. En turismo las tarifas están dolarizadas pero el cliente paga en moneda local, así que cobrar en otra divisa es la norma, no la excepción.

**Tres reglas que conviene tener presentes:**

1. **Sólo `converted_amount` mueve el saldo.** Sumar `amount` de abonos en monedas distintas daría un número sin sentido. La vista financiera ya lo hace así.
2. **Una devolución es otra fila**, con `reverses_payment_id` apuntando al abono que revierte y su monto en **positivo**: lo que la vuelve negativa para el saldo es el vínculo, no el signo. El original nunca se edita ni se borra — la cuenta se corrige sumando un movimiento en contra, que es como se corrige una cuenta por cobrar sin perder el rastro.
3. **Sólo los `Approved` cuentan.** Un abono nace en `Verifying` porque quien lo registra (el asesor) no es quien lo confirma contra el banco; aprobar exige comprobante en `Card` y `Transfer`, no en `Cash`. El comprobante es un `StoredFile` en `jsonb` (como `catalog.tour_images.file`), no una URL suelta: así los límites de tamaño y tipo salen del mismo `[FileConfig]` que consume el admin.

### 8. `passengers` (Pasajeros y Documentos)
* **`passengers`**: Ficha nominativa de cada viajero — documento, nacionalidad, fecha de nacimiento, contacto de emergencia, y la logística que el guía necesita (`pickup_location`, restricciones alimentarias, notas médicas).
  * **Cuelga de `sales.booking_items`, no del titular de pago.** El pasajero consume un asiento concreto: si la reserva vendió 1 adulto y 2 estudiantes, se sabe cuál de los tres usa el boleto de estudiante. Atarlo al titular obligaba a mover pasajeros cada vez que cambiaba quién paga, y el pasajero no tiene responsabilidad de cobro alguna.
  * **El tipo de pasajero no se guarda**: sale de `booking_items.variant_label`, que ya congeló la combinación vendida (`'PRIVATE · ADULT'`). Guardarlo de nuevo como enum garantizaba que se desincronizara el día que una agencia agregue un eje nuevo.
  * **Todo salvo el nombre es opcional.** El asesor anota nombres cuando el titular se los dicta y completa pasaportes días después; la venta y el cobro nunca esperan por esto. *"Pendiente de datos"* se deriva de las columnas, no se guarda como estado.
  * Dos reglas viven en la aplicación porque la base no puede expresarlas: sólo se nomina sobre líneas de tour (un extra no lleva pasajero), y no puede haber más pasajeros activos que `quantity` de esa línea.
* **`passenger_documents`**: Control de archivos adjuntos (pasaportes, carnés de estudiante) y **fecha de vencimiento** para evitar bloqueos en frontera/aeropuerto.

### 9. `operations` (Logística de Campo y Rentabilidad)
* **`booking_services`** — eliminado en `chore/remove-booking-services` (migración `RemoveBookingServices`: tabla borrada y permiso `BookingService` revocado). (`tour_departures` / `passenger_departures` eliminados en `chore/remove-salidas`; `departure_id` restante en `incidents` es histórico sin FK.)
* **`incidents`**: Registro de retrasos, quejas o emergencias en ruta y su sobrecosto asumido.

### 10. `i18n` (Traducciones)
Tabla única polimórfica que guarda el texto traducible de cualquier catálogo.
* **`entity_translations`**: `(entity_type, entity_id, locale, field, value)` con índice único.
  Los `locale` son códigos ISO 639-1 / BCP 47 iguales a `catalog.languages.code`. Acá vive todo el
  texto de los catálogos, el español incluido: las tablas base no tienen columnas de texto.

---

## Vistas Analíticas de Negocio

### 1. `vw_operational_schedule` (La Biblia Operativa)
Muestra a los coordinadores de operaciones qué servicios deben comprarse, confirmarse u operarse para una fecha, con teléfonos de proveedores y localizadores:
```sql
SELECT * FROM operations.vw_operational_schedule WHERE service_date = CURRENT_DATE + 1;
```

### 2. `vw_booking_profitability` (Rentabilidad por Reserva)
Calcula el estado financiero en tiempo real:
$$\text{Gross Margin} = \text{Total Sold} - \text{Total Actual Cost}$$
$$\text{Pending Balance} = \text{Total Sold} - \text{Total Approved Payments}$$

Donde *Total Approved Payments* es el **neto en la moneda de la reserva**: suma de `converted_amount` de los abonos aprobados, menos el de las devoluciones aprobadas.

> **Nota (`chore/remove-booking-services`):** ambas vistas se definieron contra `operations.booking_services` (tarea de compra por servicio, hoy eliminada). `vw_operational_schedule` quedó sin fuente y `Total Actual Cost` de `vw_booking_profitability` pierde su insumo: pendientes de redefinir cuando operaciones tenga nueva fuente de costo real.
