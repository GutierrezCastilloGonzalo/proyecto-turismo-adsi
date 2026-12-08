# Cobranzas

Qué se le cobra a quién de una reserva, y qué entró de esa plata. Vive en el esquema `billing` y depende de `sales`: Cobranzas conoce a Ventas, nunca al revés.

## Las dos piezas

| Tabla | Qué es |
| :--- | :--- |
| `payment_holders` | La cuenta por cobrar: quién responde por la reserva y por cuánto (`assigned_amount`, en la moneda de la reserva). |
| `payments` | Los movimientos de dinero de ese titular: abonos y devoluciones. |

**El titular no es "quien viaja" ni "quien compró".** Es a quién le va a cobrar la agencia. El caso normal es uno solo con el 100% del total; varios existen únicamente cuando de verdad se le va a cobrar por separado a cada uno. Repartir el gasto entre amigos es información comercial de la reserva, no una cuenta por cobrar — la agencia no persigue esos pagos individuales.

## El titular se abre solo

`Booking.RecalculateTotal` detecta el cruce de total cero a positivo y publica `BookingBecameChargeableEvent`. Billing lo escucha y crea el titular con el cliente de la reserva y el 100% del total.

Es un evento **pre-commit**, así que el titular nace dentro de la misma transacción: una reserva con líneas y sin cuenta por cobrar sería un estado intermedio que nadie debería poder observar. Y es un evento y no una llamada directa porque Ventas no puede depender de Cobranzas.

Se dispara sólo en ese cruce. Si después el total cambia, **no se reajusta nada**: mover una cuenta por cobrar sin que nadie lo pida es peor que mostrar un descuadre, así que el estado de cuenta expone `assigned` y `total` juntos y avisa cuando no coinciden.

## Multimoneda: las dos caras de cada movimiento

En turismo las tarifas están dolarizadas pero el cliente paga en soles, así que cobrar en otra divisa es la norma. Cada movimiento guarda las dos caras:

```
amount           380      ← lo que entró de verdad
currency         PEN
exchange_rate    3.80     ← congelado al registrar (soles por dólar)
converted_amount 100.00   ← en la moneda de la reserva: 380 / 3.80
```

**El tipo de cambio se congela** porque una auditoría tiene que poder reconstruir por qué esos 380 soles liquidaron 100 dólares, y la tasa de hoy no explica un abono de hace seis meses.

> **Ojo con la dirección de la tasa.** Acá se guarda la tasa **tal como la dice el voucher** (3.80 soles por dólar) y se **divide**. Es al revés que `CurrencyConversionService` y `booking_items`, que guardan un multiplicador y hacen `amount × rate`. Se eligió así porque el número de esta fila tiene que poder compararse a simple vista con el comprobante del banco, que es justamente para lo que existe el congelado — y porque un asesor conoce "3.80", no "0.2632".

**Sólo `converted_amount` mueve el saldo.** Sumar `amount` de abonos en monedas distintas daría un número sin sentido. La tasa la manda el cliente al registrar (el admin la sugiere desde `pricing.exchange_rates`); si el abono es en la moneda de la reserva, debe ser exactamente 1 — cualquier otro valor descuadraría el saldo sin que nadie lo note.

### De dónde sale la tasa sugerida (fuentes y cobertura)

El sync manual (`preview` → `apply`) prueba las fuentes en cadena y guarda la que respondió en el run:

| Fuente | Cubre | Compra/venta | Histórico |
| :--- | :--- | :--- | :--- |
| BCRP (series PD04637PD/PD04638PD, sin key) | Sólo USD/PEN | Compra y venta reales | Sí (días hábiles; finde/feriado responde `n.d.` y el run queda sin datos sin avanzar el cursor) |
| Frankfurter (BCE, sin key) | Divisas BCE (sin PEN ni mayoría LATAM) | Una sola mid-market (`buy == sell`, sin spread inventado) | Sí |
| ExchangeRate-API | Cualquiera válido | Una sola mid-market (`buy == sell`) | Sólo hoy en modo gratuito (sin `ApiKey`); por día con key de plan pago |

**Staleness: `latest` es la última ≤ fecha, no "la de hoy".** `GET /api/pricing/exchange-rates/latest` devuelve la tasa activa más reciente hasta `upToDate` (o hasta hoy si no se indica). Si la última es de hace 9 días, es la vigente igual — pero el admin debe mostrar su antigüedad ("hace N días") y no presentarla como si fuera de hoy. Antes de sugerirla en un abono, verificar cuántos días tiene.

El código de moneda se guarda como texto ISO, sin FK, igual que `bookings.main_currency` y `booking_items.original_currency`: es una foto de lo que pasó, no una referencia que alguien pueda cambiar después. Se valida contra `catalog.currencies` al registrar para que nadie escriba una divisa inexistente.

## Devoluciones: un movimiento en contra

Una devolución es **otra fila de `payments`** con `reverses_payment_id` apuntando al abono que revierte, y su monto va en **positivo** — lo que la vuelve negativa para el saldo es el vínculo, no el signo.

El original nunca se edita ni se borra. Así el estado de cuenta sigue mostrando qué entró y qué salió, con fecha, monto y comprobante de cada cosa: es como se corrige una cuenta por cobrar sin perder el rastro.

Reglas: sólo se devuelve un abono aprobado, no se devuelve una devolución, y la suma de lo devuelto no puede superar el original. **El tope se compara en la moneda de la reserva**, no en la original: devolver los mismos 380 soles a una tasa más alta saldría de más en dólares.

## Estados y quién aprueba

```
Verifying ──▶ Approved     (sólo este mueve el saldo)
          └─▶ Rejected
```

Un movimiento nace en `Verifying` porque **quien lo registra no es quien lo confirma contra el banco**. Por eso `Payment:ChangeStatus` es un permiso aparte de `Payment:Create`: sin esa separación, quien vende valida su propia cobranza. `Payment:Refund` también va aparte — autorizar que salga plata no es lo mismo que registrar que entró.

Aprobar exige comprobante en `Card` y `Transfer`. El efectivo se exime porque en caja muchas veces no hay papel digitalizable en el momento.

### Separación de funciones: propuesta, todavía NO aplicada

> **Estado: sólo recomendación.** Los permisos existen separados en el código, pero **no hay roles configurados que los separen**. Mientras un mismo rol tenga `Create` y `ChangeStatus`, la protección no existe en la práctica. Se documenta acá para poder tomarlo más adelante; hoy no es una decisión tomada.

**El riesgo que cubre.** Un asesor registra que entró un abono de 500 USD porque el cliente se lo dijo. Nadie miró el banco todavía: pudieron ser 50, o no haber llegado nunca. Si ese mismo asesor puede aprobarlo, una reserva queda marcada como pagada sin que la plata exista — por error o a propósito — y no se detecta hasta que alguien concilie contra el banco.

**Cómo se aplicaría**, en la pantalla de Roles y Permisos:

| Rol | Recibe | No recibe |
| :--- | :--- | :--- |
| Asesor / ventas | `Payment:ViewResource`, `Payment:Create`, `Payment:Update`, `PaymentHolder:*` | `Payment:ChangeStatus`, `Payment:Refund` |
| Finanzas | `Payment:ViewResource`, `Payment:ChangeStatus`, `Payment:Refund` | `Payment:Create` |

Con ese reparto, el asesor registra y adjunta el voucher, y finanzas valida contra el banco desde la bandeja `/billing`. No hace falta tocar código: es configuración de roles.

**Por qué no se aplicó.** Depende de cómo esté organizado el equipo de la agencia, y puede que para una operación chica —donde la misma persona vende y concilia— la separación sea más fricción que beneficio. La decisión es del negocio, no de la arquitectura.

## El comprobante

Es un `StoredFile` en `jsonb`, igual que la galería de tours, y no una URL suelta: así el tamaño y los tipos aceptados los declara el `[FileConfig]` de `Payment.Receipt` (imágenes y PDF, hasta 5 MB) y **el admin los lee del mismo catálogo que valida la API** — no hay forma de que discrepen.

Se sube en un paso aparte (`POST /api/payments/{paymentId}/receipt`, multipart) porque el archivo se guarda bajo `payments/{id}/receipt` y ese id no existe hasta tener el movimiento creado. Volver a subir **reemplaza** y borra el anterior del bucket.

Quitarlo no se permite si el movimiento ya está aprobado y su forma de pago lo exigía: dejaría aprobado algo que hoy no se podría aprobar.

## Qué se puede y qué no

| Acción | Regla |
| :--- | :--- |
| Editar un movimiento | Sólo en `Verifying`. Un aprobado sólo se corrige con una devolución. |
| Archivar un movimiento | Sólo si no está aprobado. Archivar un aprobado bajaría el saldo sin constancia. |
| Archivar un titular | Sólo si no tiene plata cobrada. |
| Bajar el monto asignado | No por debajo de lo ya cobrado: dejaría una deuda negativa sin devolución que la explique. |
| Aprobar de más | Se rechaza, diciendo cuánto sobra. |
| Cobrar en reserva `CANCELLED` | Se rechaza. En `QUOTE` sí se permite: el depósito suele ser lo que confirma la venta. |

## Las dos vistas transversales

Todo lo anterior cuelga de **una** reserva. Estas dos miran la agencia entera, y existen porque sin ellas dos preguntas no tenían respuesta sin abrir reserva por reserva.

| Vista | Pregunta que responde | Quién la usa |
| :--- | :--- | :--- |
| **Por verificar** (`/api/payments`) | ¿Qué abonos entraron y esperan confirmación contra el banco? | Finanzas |
| **Cuentas por cobrar** (`/api/receivables`) | ¿Qué reservas me deben plata? | Comercial / cobranza |

Una mira lo que **llegó** y hay que validar; la otra, lo que **falta que llegue**.

### Cuentas por cobrar

Cada fila es **una reserva**, no un titular ni un abono:

```
Reserva      Cliente         Viaje        Total     Cobrado    Saldo
BK-2026-001  Laura Bennett   15/10/2026   2980.00    200.00   2780.00
BK-2026-002  Thomas Whitfield 22/10/2026  4309.00   2030.00   2279.00
```

**Cómo sale el saldo.** `Saldo = bookings.total_amount − neto cobrado`, donde el neto agrupa **todos los titulares** de esa reserva: suma el `converted_amount` de los abonos aprobados y resta el de las devoluciones aprobadas. Los `Verifying` y `Rejected` no cuentan — plata que todavía nadie validó contra el banco no puede bajar una deuda.

**Qué reserva aparece.** Tiene que cumplir las tres:

1. Estar **activa**.
2. **No estar cancelada** — una reserva cancelada dejó de ser una cuenta por cobrar.
3. Tener **al menos un titular activo** — sin titular no hay a quién cobrarle, así que no es deuda de nadie. Como el titular nace solo al aparecer la primera línea, una reserva sin líneas no figura, y eso es correcto: todavía no hay nada que cobrar.

> **Reservas anteriores a este módulo.** El titular se crea con el cruce de total **cero a positivo**, y sólo en ese momento. Una reserva que ya tenía total antes de que Billing existiera nunca disparó el evento, así que **no tiene titular y no aparece** — y agregarle otra línea tampoco se lo va a crear, porque el cruce ya ocurrió. Hay que darle el titular a mano una sola vez, desde la banda de pagos de su ficha. Vale para cualquier base que traiga reservas previas: la de desarrollo y la del cliente al desplegar.

**El orden es por fecha de viaje**, no por monto ni por antigüedad (las cotizaciones sin fecha tentativa van al final). Cada fila muestra el nombre del paquete (`bookings.name`), ya no el tour. Quien viaja primero es lo más urgente: cobrarle a alguien que ya viajó es mucho más difícil que cobrarle antes de que se suba al bus.

**El interruptor "Sólo con saldo pendiente"** viene activado y filtra `total > cobrado`. Apagado lista también las saldadas, que sirve para conciliar contra el banco a fin de mes.

**La búsqueda** matchea por código de reserva o por nombre de titular, sin distinguir mayúsculas.

### Cómo se calcula, y por qué así

La agregación ocurre **en SQL**, no en la aplicación: recorrer reserva por reserva sumando sus abonos sería un N+1 sobre `payments`, que es justo la tabla que más crece con el histórico de la agencia.

Dos detalles de implementación que conviene conocer si se toca la consulta (`PaymentHolderRepository.SearchReceivablesAsync`):

- **Parte de `bookings`, no de `payment_holders` agrupados.** La versión natural —agrupar titulares por reserva y tomar la reserva del grupo— no se puede: EF no traduce un `First()` dentro de un `GroupBy` y revienta en runtime. Un doble en memoria no lo detecta, porque ahí LINQ-to-Objects sí lo resuelve; por eso esto se cubre con tests de integración contra Postgres real.
- **Materializa la página antes de armar el DTO.** `Person.DisplayName` se calcula en C# y no se puede traducir a SQL. La página ya viene recortada por `Skip`/`Take`, así que no trae filas de más.

El total del pie de la tabla en el admin es **el de la página**, no el de todas las reservas: sumar el global exigiría una consulta aparte y todavía no hace falta.

### Dónde vive en el admin

`/billing` (app **Cobranzas** del launcher), pestaña *Cuentas por cobrar*. El código de reserva enlaza a su ficha, donde está el detalle completo de titulares y movimientos.

## Superficie HTTP

```
GET  /api/bookings/{bookingId}/account            ← estado de cuenta completo
GET/POST /api/bookings/{bookingId}/payment-holders
PUT    /api/payment-holders/{holderId}
PATCH  /api/payment-holders/{holderId}/activate | deactivate

POST   /api/payment-holders/{holderId}/payments
PUT    /api/payments/{paymentId}
PATCH  /api/payments/{paymentId}/approve | reject | activate | deactivate
POST   /api/payments/{paymentId}/refund
POST   /api/payments/{paymentId}/receipt          ← multipart, reemplaza el anterior
```

El estado de cuenta viene en una sola llamada —total, asignado, cobrado, saldo, titulares y movimientos— porque la banda de pagos los muestra siempre juntos.

## Detalle corregido del diseño original

`payment_date` era la **única** columna de fecha sin zona horaria de todo el esquema (113 `TIMESTAMPTZ` contra ese `TIMESTAMP`). Quedó como `TIMESTAMPTZ`, consistente con el resto y con el `UtcDateTimeOffsetInterceptor` que ya corre.

## Límites conocidos

**No hay pasarela de pago**: `payments` es un **registro de abonos**, no un cobro en línea. Integrar Stripe/Culqi/Niubiz es otro trabajo, y cuando pase, el `reference` es donde caería el id de la transacción.

**Cuentas por cobrar no tiene totales globales** ni antigüedad de saldo (los clásicos tramos 0-30/30-60/60-90 días). Hoy muestra la página y ordena por urgencia de viaje; si hace falta reporte financiero real, eso es otra consulta.

**El saldo no distingue vencido de por vencer.** Una reserva que viaja mañana y otra que viaja en tres meses se ven igual salvo por el orden. Si la agencia define una política de plazos de pago, habría que modelarla.
