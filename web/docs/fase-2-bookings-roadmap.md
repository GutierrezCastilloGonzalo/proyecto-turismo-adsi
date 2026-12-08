# Roadmap — refactor/bookings fase 2 (cotizaciones)

Rama: `refactor/bookings-fase-2` · PR admin #48 · PR api #58 · Plazo: 7 oct.

Todo verificado como asesor en móvil salvo indicación contraria. Sin mergear.

## 1. Tipos de cambio

- Un par, una dirección: crear y sincronizar bloquean el inverso existente con
  409 (`c7624a8`, `51e5bd6` en api).
- Display fuerte-primero solo visual: `1 {fuerte} = X {débil}` (`38afbb8`).
- Preview de lectura + aviso de spread negativo en alta/edición (`ab41a8c`).
- Skill `exchange-rate-display` (`ca5b606`).
- Montos convertidos en costos del itinerario a la moneda de la cotización
  (`7f84f98` en api + `6b84bd5` en admin).

## 2. Tabla arbórea de líneas e incluidos (`booking-items-band.tsx`)

- Una sola tabla: Concepto | Cant. | Monto x pax | Monto x grupo | Monto
  (moneda) | Subtotal | Acciones. Total solo al pie.
- Tours de una línea en fila fusionada (nombre + tasa + badges).
- Grupos colapsables; toggle solo si hay incluidos; detalle agrupado por día
  (Día N / Sin día asignado). Blancos donde no aplica.
- Columnas ocultables (dropdown, `sessionStorage`; grupo oculto por defecto).
- Badges de variante con color estable por valor; sin badge `Tour`;
  `Precio base` no se muestra.
- Resumen de conversiones agrupadas arriba de la tabla.
- Switch de recálculo único arriba; diálogo de snapshot reducido a textos +
  notas; `DialogContent` global responsive (`bdfe85b`).
- Fix refresco: mutar líneas invalida el itinerario, adiós F5 (`ee6baba`).

## 3. Agregar línea (`booking-item-dialog.tsx`)

- Cotiza con cualquier subconjunto de ejes (vacío = base); error inline en el
  diálogo (no toast tapado).
- Cantidad con tope duro: pasajeros menos lo ya cotizado del tour (también
  extras). Backend acepta subconjuntos (`4062d49` en api) y congela
  `"Precio base"`.

## 4. Retiro de incluidos con recálculo (`RemoveBookingItemService`)

- `?recalculate=true` (default): descuenta el share (grupo ÷ pax, persona
  directo; otra moneda convertida), actualiza total, nota automática +
  breakdown (`adbe007` en api).

## 5. PAX / pasajeros

- Bloqueado con aviso amarillo si hay líneas (`booking-form.tsx`).
- Textos sin "PAX" (pasajeros).

## Pendiente / deuda conocida

- BK-2026-0008: línea en 0.00 por pruebas de recálculo (costos repuestos).
- Tabla de tipos de cambio desactualizada (USD→PEN al 14/09): revisar sync
  Frankfurter/BCRP.
- Endurecer tope de cantidad en backend si se quiere (hoy solo avisa
  `PAX_EXCEEDED`; el bloqueo es front).
