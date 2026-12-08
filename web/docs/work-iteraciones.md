# Rama `work/iteraciones` — qué se está haciendo y por qué

Rama de trabajo continuo, abierta en **los dos repos** (`admin-tourism-hub` y `api-tourism-hub`)
para ir acumulando mejoras de varios módulos antes de abrir PRs a `develop`. Este documento es el
mapa de lo que ya está hecho en ella: el problema que motivó cada cambio, la decisión tomada, los
archivos que la implementan y cómo se verificó.

Commits hasta ahora:

| Repo  | Commit    | Título                                                                |
| :---- | :-------- | :-------------------------------------------------------------------- |
| api   | `7e5a379` | feat: acotar itinerario a la duración del tour                        |
| admin | `3b1333f` | feat: hoja de ruta de tour vendible + tope de días de itinerario      |
| admin | `91abb1a` | feat: fundir Tarifario y Variantes en una vista de precios en tres pasos |
| admin | `12709ed` | fix: permitir volver a agregar un criterio de precio ya quitado       |

---

## 1. Itinerario acotado a la duración del tour

### Problema

Un tour de 4 días aceptaba un "día 7" de itinerario. Nada en el backend relacionaba
`itinerary.day_number` con `tour.days`; el único chequeo era que el número fuera positivo y no
repetido.

### Decisión

Es una regla de integridad, no un aviso de UI: **va en el backend**. El admin sólo la refleja.

### API (`api-tourism-hub`)

`modules/business/Catalog/Catalog.Application/Itineraries/Commands/`

- `CreateItinerary.cs`: después del 409 de "día repetido", `if (request.DayNumber > tour.Days)`
  → `ConflictException("El tour dura N día(s); no se puede crear el día X.")`.
- `UpdateItinerary.cs`: mismo chequeo al reordenar (cambiar el número). El handler no tenía
  `ITourRepository`; se le inyecta.

Sin migración: no cambia el esquema.

### Admin (`admin-tourism-hub`)

`src/app/(dashboard)/tours/_components/itineraries/`

- `itineraries-tab.tsx`: recibe `days` y muestra `"{cargados}/{días} días cargados"`; el botón
  "Agregar día" se oculta cuando el tour ya tiene todos sus días.
- `itinerary-form.tsx`: prop `maxDay` → `max` nativo en el input de día y texto de ayuda.
  **No se agrega `.max()` al schema de Zod**, por el mismo criterio ya documentado en
  `itinerary-schema.ts` para el día repetido: la regla real vive en el servidor y el 409 se
  muestra sobre el campo vía el `handleMutationError` que ya existía.
- `itinerary-create-view.tsx` / `itinerary-edit-view.tsx`: cargan `useTour` para pasar `maxDay`.
  **(Superado más adelante en la rama: las páginas de alta/edición se eliminaron; ver §5.)**

---

## 2. Hoja de ruta: "¿puedo vender ya este tour?"

### Problema

El primer aviso de que a un tour le faltaba algo era un 422 al intentar cotizar
("La combinación está incompleta…"), o directamente una reserva con un tour a medio cargar. No
había ningún lugar que dijera qué falta.

### Qué se exige para vender

Definido con Roger:

| Sección         | Regla                                                            |
| :-------------- | :--------------------------------------------------------------- |
| Datos           | nombre y duración (siempre se cumple: el tour no existe sin eso) |
| Itinerario      | exactamente `tour.days` días cargados, sin huecos                |
| Galería         | al menos una foto                                                |
| Servicios       | al menos uno marcado como incluido (los no incluidos, opcionales)|
| Recomendaciones | al menos una                                                     |
| Precios         | tarifario base + cada criterio que afecta precio con ≥1 opción activa |

### Implementación

`src/app/(dashboard)/tours/_components/tour-booking-readiness.tsx` — 100 % admin, sin API nueva:
consume los hooks que ya usaba cada pestaña (`useTourItineraries`, `useTourImages`,
`useTourServices`, `useTourRecommendations`, `useTourTariff`, `useTourAttributeLines`).

Diseño: una **"hoja de ruta"** con seis paradas (una por pestaña), en la misma línea de "objeto
físico" que ya usa el admin:

- anillo de avance SVG con `hechas/total`;
- sendero vertical: línea sólida entre paradas hechas, punteada hacia adelante; las hechas con
  check en olivo, las pendientes con su número;
- cada parada dice **qué hay cargado con datos reales**, no "incompleto": `1/2 días cargados ·
  Falta el día 2`, `1 foto · Portada elegida`, `Base 150.00 USD · Tipo de pasajero: Adulto`;
- "Estás aquí" marca la pestaña activa; "Siguiente →" la primera pendiente; ambos navegan a la
  pestaña respetando el guard de cambios sin guardar de `tour-detail-tabs.tsx`;
- cuando no falta nada, sello rotado "APTO PARA VENTA";
- skeleton con la misma silueta mientras cargan los datos.

Ubicación: `tour-detail-tabs.tsx` la pone como **columna lateral derecha, debajo de la fila de
pestañas** (grid `1fr 300px`, sticky en `lg`). Roger la pidió primero al costado y luego "que
viva debajo de las tabs": la barra de pestañas va a todo el ancho y el grid (contenido | hoja de
ruta) arranca debajo.

Detalle de implementación: `TABS`/`TabValue` pasaron a exportarse desde `tour-detail-tabs.tsx`
para que la hoja de ruta comparta el tipo.

---

## 3. Dos bugs en "Agregar línea" de reserva

Aparecieron al probar la hoja de ruta con el tour `mapio12`: el diálogo de agregar línea mostraba
tres veces "La combinación está incompleta" **apenas se abría**, aunque la hoja de ruta decía que
el tour estaba completo.

### 3a. Cotización con combinación vacía al abrir

`src/app/(dashboard)/bookings/_components/booking-item-dialog.tsx`

El `useEffect` que auto-cotiza chequeaba `isCombinationComplete(lineRows, selection)`. Mientras
`useTourAttributeLines` está cargando, `lineRows` es `[]`, y `[].every(...)` es `true` por
vacuidad → se disparaba `POST /variants/quote` con `tourAttributeValueIds: []` antes de que el
usuario eligiera nada. **Fix**: `if (lines.isLoading) return;` antes del chequeo.

### 3b. Loop infinito de re-cotización

`src/app/(dashboard)/tours/_hooks/use-tour-variants.ts` → `useQuoteTourVariant`

`quoteAsync` era un closure nuevo en cada render; el effect del diálogo lo tenía en sus deps y
además actualiza el estado de esa mutación → cotiza → cambia `data` → re-render → nueva
`quoteAsync` → el effect la ve distinta → vuelve a cotizar. Se observaron >11 000 requests en
segundos. **Fix**: `useCallback` sobre `mutation.mutateAsync` (estable en TanStack Query) +
`tourId`.

Ambos verificados en vivo; el cálculo del cliente coincide con el backend.

---

## 4. Precios del tour: una sola vista en tres pasos

### Problema

La pestaña Precios tenía cuatro sub-pestañas: Tarifario, Variantes, Extras, Costos. Las dos
primeras hablaban en el idioma del modelo de datos:

- códigos a la vista (`PASSENGER_TYPE`), un select "Dinámico / Siempre / Nunca" que nadie
  entendía (y "Siempre" ni siquiera está implementado en el backend: se comporta como Dinámico),
  frases como "la variante nace al vender esa combinación";
- el valor `Adulto · 50` no decía que 50 es un extra sobre la base; nunca se veía el número que
  importa (*Adulto paga 200 USD*);
- Variantes listaba "combinaciones materializadas" (incluidas huérfanas de ejes ya archivados),
  un formulario de tramo vacío por variante y **dos** selectores de combinación casi idénticos
  (Crear variante y Cotizador).

Roger: "para alguien con conocimiento de software se orienta, pero uno que desconoce, le cuesta".

### Decisión

Fundir Tarifario + Variantes en **una sola sub-pestaña** que cuente la historia en el orden en que
uno piensa un precio. El concepto "variante" desaparece de la UI: es un detalle de implementación.
**Sin cambios de API**: todo se calcula en el cliente con los datos que ya existen.

### Vocabulario (aplica a toda la UI)

| Modelo (backend)       | Antes en la UI          | Ahora                                               |
| :--------------------- | :---------------------- | :-------------------------------------------------- |
| `tour_attribute_line`  | eje                     | **criterio** (ej. "Tipo de pasajero")               |
| `tour_attribute_value` | valor                   | **opción** (ej. "Adulto")                           |
| `price_extra`          | extra                   | **ajuste** (puede ser negativo)                     |
| `creation_mode`        | Dinámico/Siempre/Nunca  | switch **"Cambia el precio"** (on=Dynamic, off=Never)|
| `tour_variant`         | variante / combinación  | **combinación** (una fila de la tabla), sin nombre propio |
| `variant_price_tier`   | tramo                   | **precio por tamaño de grupo**                      |

Una línea que ya esté en `Always` se muestra como "on"; si el usuario la toca, se escribe
`Dynamic`/`Never` (nunca se vuelve a escribir `Always`).

### Los tres pasos

Todo bajo `src/app/(dashboard)/tours/_components/pricing/`.

**`tariff-workspace.tsx`** — contenedor. Un solo `FormLayout` con tres pasos numerados (círculo
con número, título en tipografía de marca, texto de ayuda). Carga `useTourTariff`,
`useTourAttributeLines` y `useTourVariants` una vez y los pasa hacia abajo. Sin tarifa, los pasos
2 y 3 se reemplazan por "Primero define el precio base" (progresión guiada).

**Paso 1 — `base-price-step.tsx`** — "Precio base". El calculado desde costos manda: moneda +
fecha de referencia + "Calcular desde costos" arma el desglose (costos PER_PERSON convertidos) y
"Guardar" lo fija como `Calculated`. Si no conviene, el lápiz junto al precio activo abre un input
inline y guarda el valor a mano (`Manual`); el tarifario conserva las dos cosas —
`basePrice` (vigente) y `calculatedBasePrice` (referencia) — y muestra "Calculado desde costos: X
· Volver al calculado" mientras difieran. Un tour sin costos puede "Definir a mano" (elige moneda
y escribe) o "Copiar de otro tour" (sólo sin tarifa previa; el backend no mezcla configuraciones).

**Paso 2 — `price-criteria-step.tsx`** — "¿Qué hace variar el precio?"

- Tarjeta por criterio: nombre (el código sólo en `title`), switch "Cambia el precio" con texto
  de estado (*"Sí: cada opción ajusta el precio base"* / *"No: solo se anota en la reserva"*),
  botón "Quitar" con `ConfirmDialog`.
- Opciones como filas: `Adulto   ajuste [ 50 ]   = 200.00 USD por pax   ×`. El "=" se recalcula
  **mientras se escribe** (estado local por fila) y se guarda en `blur`. Con el switch apagado la
  columna de ajuste se oculta.
- "Agregar criterio" ofrece los del catálogo global que **no estén activos** en el tour (fix
  `12709ed`: los quitados volvían a bloquearse como "en uso"). Se crea siempre como `Dynamic`;
  el modo se cambia después con el switch.
- Quitar una opción o apagar un criterio cuando alguna combinación con **precios por grupo** usa
  una de sus opciones → `ConfirmDialog` que dice cuántas combinaciones dejarán de aplicarlos
  (`variantsWithTiersUsing` en `pricing-math.ts`). Si no hay tramos afectados, no pregunta.

**Paso 3 — `price-matrix-step.tsx`** — "Tabla de precios"

- Arriba: **"Calcular para N pasajeros"** (default 2). No configura nada: es una calculadora.
- Tabla: *Combinación · Precio por pax · Con N pax · Total*. "Con N pax" muestra el precio
  efectivo; si vino de un tramo, lleva la etiqueta "por grupo". Fila en rojo si los ajustes dejan
  el precio en negativo (el backend rechaza esa cotización).
- Cada fila se expande (fila extra con `colSpan`) y muestra **"Precios por tamaño de grupo"**:
  lista de tramos (`2–4 pax → 180.00 USD por pax`, editar/eliminar) + formulario `TierFields`.
  Si la combinación **no existe aún como variante**, agregar el primer tramo hace
  `POST /variants` y luego `POST /tiers`: para el usuario es un solo gesto. El 409 de
  solapamiento se muestra bajo el formulario **sin borrar lo escrito** (`TierFields.onSubmit`
  devuelve `false` en error).
- Con más de 48 filas aparece una barra de filtros (un select "Todas" por criterio).
- Tour sin criterios → una sola fila "Precio único" (firma vacía, que el backend soporta).
- Variantes que ya no corresponden a ninguna combinación vigente (de criterios/opciones quitados)
  no se listan; una línea chica debajo avisa *"N combinaciones antiguas … no se muestran"* para
  que nadie crea que se perdieron.

### Cómo se calcula la tabla — `pricing-math.ts`

Módulo puro (sin React), **espejo de `VariantPricingService`** del backend
(`Pricing.Application/Variants/Services/`). Si algún día cambia la regla de precio, es el único
archivo del admin a tocar; la cotización real de una reserva sigue yendo a `POST /variants/quote`.

1. Criterios que afectan precio = `variantGeneratingLines(lines)` (activos y
   `creationMode !== "Never"`, de `combination-picker.tsx`).
2. Filas = producto cartesiano de las opciones activas de esos criterios (`combinationsOf`).
   Un criterio sin opciones → cero filas ("no hay nada que vender").
3. `precioPorPax = round2(basePrice + Σ ajuste)`; `< 0` → `null` (fila en rojo).
4. Firma de la fila (`signatureOf`) = ids de opción en formato `N` (sin guiones, minúsculas),
   ordenados, unidos por `|` — idéntico a `TourVariant.BuildSignature`. Se busca la variante con
   esa `combinationSignature`; si tiene un tramo activo con `minPax ≤ pax ≤ maxPax`, el precio
   efectivo es `tier.pricePerPax` (**reemplaza**, no suma).

Invalidación de caché: ya funcionaba. Mutaciones de criterios/opciones invalidan
`attribute-lines` + `variants`; las de tramos, `variants`; el upsert de tarifa, `tariff`. La
tabla lee las tres queries y se recalcula sola.

### Archivos

| Acción     | Archivo                                                                  |
| :--------- | :----------------------------------------------------------------------- |
| nuevo      | `pricing/pricing-math.ts`, `pricing/tariff-workspace.tsx`, `pricing/base-price-step.tsx`, `pricing/price-criteria-step.tsx`, `pricing/price-matrix-step.tsx` |
| modificado | `pricing/tour-pricing-tabs.tsx` (sub-pestañas: Tarifario · Extras · Costos), `pricing/tier-fields.tsx` (labels + `onSubmit` → `boolean`), `_hooks/use-tour-variants.ts` (toasts sin jerga; crear variante ya no avisa), `tour-booking-readiness.tsx` (criterios/opciones), `tour-detail-tabs.tsx` (comentario) |
| eliminado  | `pricing/tour-tariff-band.tsx`, `pricing/tour-attribute-lines-band.tsx`, `pricing/tour-variants-band.tsx`, `pricing/variant-quoter.tsx` |

`combination-picker.tsx` **no se tocó**: lo usa `bookings/_components/booking-item-dialog.tsx`.

### Ejemplo completo (el que usó Roger para entenderlo)

Tour "Arequipa ciudad blanca", precio base **500 USD** por pasajero.

Paso 2:

- Tipo de pasajero: Adulto `+0` (= 500), Estudiante `−50` (= 450)
- Modalidad de servicio: Compartido `+0` (= 500), Privado `+100` (= 600)

Paso 3 se arma solo:

| Combinación             | Cálculo           | Precio por pax |
| :---------------------- | :---------------- | -------------: |
| Adulto · Compartido     | 500 + 0 + 0       |            500 |
| Adulto · Privado        | 500 + 0 + 100     |            600 |
| Estudiante · Compartido | 500 − 50 + 0      |            450 |
| Estudiante · Privado    | 500 − 50 + 100    |            550 |

Los ajustes van **sobre la base**, no unos sobre otros. Opcional: abrir "Adulto · Privado" y
cargar `Desde 4 · Hasta 8 · Precio 520` → un grupo de 5 paga 520 c/u en vez de 600; fuera del
rango vuelve a 600.

### Verificación realizada

- `pnpm exec tsc --noEmit` y `biome check` limpios.
- `mapio12` (base 150 USD, Adulto +50): tabla `Adulto · 200 · Con 2 pax 200 · Total 400`.
  Tramo `2–4 → 180`: la columna pasa a `180 (por grupo)`, total 360; con 5 pax vuelve a 200.
  Tramo `3–6` → 409 inline, campos intactos. `POST /variants/quote` devuelve exactamente lo
  mismo (2 pax → 180 `fromTier`, 5 pax → 200). La variante huérfana "Compartido" no aparece y
  la nota la cuenta.
- Quitar "Adulto" con tramo configurado → `ConfirmDialog` de aviso.
- `LIMA` (sin criterios) → fila "Precio único · 100.00".
- Tour recién creado sin tarifa → pasos 2 y 3 bloqueados; los botones del paso 1 envuelven sin
  recortarse.

---

## 5. Pestaña Itinerario: bitácora + línea de tiempo

### Problema

Era una lista plana de días con lápiz y tacho, y crear/editar mandaba a una página aparte que
sólo tenía tres campos. Roger pasó una referencia visual (panel de alta a la izquierda, línea de
tiempo con "DÍA 01" a la derecha) para adaptarla a nuestro sistema.

### Implementación (`_components/itineraries/`)

- **`itinerary-composer.tsx`** — "Bitácora de viaje": tarjeta `bg-card` con micro-etiqueta, título
  serif y el form Día · Título · Relato. Crea **y edita** sin salir de la pestaña: el lápiz de una
  tarjeta pone el panel en "Editando el día 02" (form precargado, Guardar cambios / Cancelar, y el
  botón "Traducir para la web" que necesita el id del día). El Día se propone solo (primer hueco
  libre) y tras crear salta al siguiente; el 409 de día repetido cae sobre el campo; con todos los
  días cargados el form se reemplaza por un aviso.
- **`itinerary-timeline.tsx`** — "Tu recorrido": un renglón **por cada día de duración**, exista o
  no. Tres columnas: número grande en serif (`01`), sendero (pin olivo + línea sólida si hay relato,
  punteada si falta) y tarjeta. Los huecos son tarjetas punteadas con "Cargar este día", que
  precargan el número en el form y enfocan el título. Un día por encima de la duración actual se
  muestra marcado para poder borrarlo.
- **`itineraries-tab.tsx`** — compone ambos (grid `20rem | 1fr` en `xl`), maneja `editing` /
  `requestedDay` y el diálogo de borrado.
- **Eliminados**: `[tourId]/itineraries/new` y `.../[itineraryId]/edit` (páginas), 
  `itinerary-create-view.tsx`, `itinerary-edit-view.tsx`, `itinerary-form.tsx`,
  `_hooks/use-tour-itinerary.ts`. Los hooks de crear/actualizar aceptan `{ redirect: false }`.

## Pendiente / ideas que quedaron en el aire

- `VariantCreationMode.Always` sigue existiendo en el backend sin implementación. La UI ya no lo
  ofrece; queda decidir si se elimina del enum.
- `pricing-permissions.ts` sólo chequea `view` + `update`; la API usa `Create` para POST y
  `Archive` para DELETE. Hoy no rompe porque el rol admin tiene todo, pero es una deuda.
- Cuando se abran los PRs a `develop`, actualizar el párrafo de Precios en `docs/architecture.md`
  (hecho en esta rama) y `docs/pricing-variants.md` del API si se toca el modelo.
