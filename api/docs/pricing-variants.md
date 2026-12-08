# Tarifario por variantes

Un tour no se vende a un solo precio: cambia según la modalidad (compartido/privado), el tipo de pasajero (adulto/estudiante/niño), la nacionalidad y la acomodación. El modelo sigue el de **variantes de producto de Odoo** — plantilla, atributos, valores y variantes — adaptado a que acá **todos los precios son por pasajero**.

## Piezas

| Tabla | Qué es |
| :--- | :--- |
| `variant_attributes` | Eje de variación reutilizable entre tours. Solo `code`; el nombre vive en i18n. |
| `variant_attribute_values` | Valor posible del eje (`SHARED`, `ADULT`…). Vocabulario global. |
| `tour_tariffs` | Cabecera: precio base **por pasajero** y la moneda de todo el tarifario. 1:1 con el tour. |
| `tour_attribute_lines` | Por qué ejes varía *ese* tour, y en qué modo. Es lo que hace que un full day no tenga eje de acomodación. |
| `tour_attribute_values` | Valores habilitados en esa línea + `price_extra` por pax. |
| `tour_variants` | La combinación concreta y vendible. |
| `tour_variant_values` | Los valores que componen la combinación. |
| `variant_price_tiers` | Tramos por volumen de una variante → precio/pax. |
| `tour_add_ons` | Extras cobrables (almuerzo, entrada opcional). **No son ejes**: se venden como línea aparte. |

Todo vive en el esquema `pricing`, no en `catalog`, aunque las tablas se llamen `tour_*`: llevan precios, y `catalog` es de Gonzalo, que por contrato de equipo no toca dinero. Además `Pricing → Catalog` ya es la dirección de dependencia existente; al revés habría que invertirla.

## Cómo se calcula el precio

```
precio_pax = tramo que cubra ese nº de pax, si la variante existe y lo tiene configurado
           = si no, tour_tariffs.base_price + Σ price_extra de los valores elegidos
```

Los `price_extra` **admiten negativos** a propósito: "estudiante −89" es un caso real, y es la razón por la que esto no reutiliza `tour_add_ons`, que exige montos no negativos.

**Los tramos por pax no son un eje.** Odoo los resolvería con una lista de precios; acá son `variant_price_tiers` con rango `[min_pax, max_pax]`. Modelarlos como valores de atributo (`"4 a 8 pax"`) rompería la consulta por rango y obligaría a mapear a mano el número real de pasajeros a una etiqueta.

Dos tramos que cubran el mismo nº de pax harían que el precio dependa de cuál lea primero la consulta, así que `CreateVariantPriceTier` los rechaza por solapamiento en vez de resolverlos con un desempate arbitrario.

## Cuándo nace una variante

`creation_mode` de la línea decide cómo participa el eje:

- **`Dynamic`** (default) — la variante se crea recién al vender esa combinación. Evita materializar el producto cartesiano de todos los ejes.
- **`Always`** — se pre-crea. Sirve cuando hace falta configurarle tramos o cupos desde el día uno.
- **`Never`** — el valor nunca entra en la variante: se elige al reservar y se guarda en `sales.booking_item_values` (restricción alimentaria, punto de recojo). No cambia precio ni identidad de la variante, pero operaciones lo necesita. Se valida igual contra el tarifario —tiene que ser un valor de un eje `Never` activo de ese tour, y uno solo por eje— y se congela su etiqueta, por la misma razón que `variant_label`.

**Cotizar no crea la variante.** `POST /api/tours/{tourId}/variants/quote` es de solo lectura; Odoo sí la crearía ahí, pero eso llenaría la tabla de combinaciones que alguien miró en un dropdown y nunca compró. La variante se materializa al vender (`TourVariantProvisioner`) o a mano (`POST .../variants`, que es como se le configuran tramos antes de la primera venta).

Consecuencia a tener presente: como los tramos cuelgan de la variante, una combinación que todavía no se vendió cotiza siempre por base + extras.

## Orden de ejes y valores

El catálogo global (`variant_attributes`, `variant_attribute_values`) **no tiene `sort_order`**: lo tuvo, pero era un número que el usuario tenía que escribir a mano y nadie piensa "esto es orden 2". Se ordena por `created_at` y luego `code`, que es estable y coincide con el orden en que se cargaron (el seeder inserta *Adulto, Estudiante, Niño, Infante* en ese orden, así que sale como se piensa la tarifa).

El único `sort_order` que queda es `tour_attribute_lines.sort_order`: los ejes **dentro de un tour**, que decide en qué orden se le pregunta al asesor al armar la combinación y cómo se lee la etiqueta ("Privado · Adulto" vs "Adulto · Privado"). Es por tour a propósito —dos tours pueden preguntar los mismos ejes en distinto orden— y el admin lo asigna solo al agregar la línea. Nada de esto afecta el precio ni la identidad de la variante.

**Cuidado con no confundirlo con `combination_signature`**, que también habla de "ordenados": esa firma ordena por **id** y es un detalle de unicidad, no de presentación.

### Límite conocido

Las dos etiquetas no usan el mismo criterio de orden: `TourVariantProvisioner.BuildLabel` (la que se congela en la línea de reserva) ordena por `tour_attribute_lines.sort_order`, mientras que `ListTourVariants` ordena por `variant_attributes.created_at`. Si un tour configura sus ejes en distinto orden que el global, la etiqueta congelada puede quedar con las partes en otra secuencia que la que muestra el listado. Es sólo cosmético —precio e identidad no dependen del orden— pero conviene unificarlo por el orden del tour, que es el que el asesor efectivamente ve.

## Identidad de la combinación

`tour_variants.combination_signature` guarda los ids de `tour_attribute_values` ordenados, con único `(tour_id, combination_signature)` filtrado por `is_active`. Existe porque **un conjunto de filas hijas no se puede indexar como único**: sin esa columna, dos ventas simultáneas de una combinación nueva crearían duplicados. Firma vacía = el tour no varía por nada y tiene una sola variante.

`tour_variant_values` lleva `variant_attribute_id` desnormalizado solo para poder poner único `(variante, eje)`: sin él nada impediría una variante que declare `SHARED` y `PRIVATE` a la vez.

## Qué se congela al vender

`booking_items` referencia `tour_variant_id` **o** `tour_add_on_id`, nunca ambos, y guarda `variant_label` con la combinación tal como se vendió ("PRIVATE · ADULT"). Las opciones `Never` elegidas cuelgan de la línea en `booking_item_values`, también con su etiqueta congelada. Se congela porque los valores del tarifario se pueden renombrar o archivar después, y una reserva vieja tiene que seguir explicando qué se vendió. `quantity` es el número de pasajeros, y el monto unitario queda congelado desde el alta.

Archivar una línea de atributo (`DELETE .../attribute-lines/{id}`) es soft-delete: las variantes ya vendidas siguen apuntando a sus valores y el histórico se conserva; lo que se bloquea es vender combinaciones nuevas con ese eje.

## Nombres: `code` manda, `name` se traduce

Los ejes y sus valores guardan solo `code` (`MODALITY`, `SHARED`), que es la clave estable del sistema. Lo que ve el asesor vive en `i18n.entity_translations`, igual que el resto de catálogos, y los comandos de alta/edición reciben ambos: el `code` va a la tabla y el `name` al registro de traducciones.

Por eso `TourVariantResponse` trae `label` ya armado ("Privado · Adulto") desde el backend en vez de dejar que el frontend cruce ids: una variante puede referenciar valores de un eje **ya archivado**, que no vienen en la configuración actual del tour y dejarían la fila en blanco. Cuando un valor no tiene traducción cargada, el label cae a su `code` — es preferible mostrar `SHARED` que una celda vacía.

## Copiar un tarifario

`POST /api/tours/{tourId}/tariff/copy` con `{ sourceTourId, percentageAdjustment }` recrea en el tour destino el tarifario completo del origen: precio base, ejes con su `creation_mode`, valores con su `price_extra`, y también las variantes ya materializadas con sus tramos. El ajuste porcentual aplica a **todos** los importes; los extras negativos escalan como negativos (−100 con +10% queda −110).

Se copian variantes y tramos a propósito: un tarifario a medias sería una trampa — el tour destino parecería configurado pero cobraría distinto justo en los casos donde el tramo manda sobre base + extras.

Dos reglas que conviene tener presentes:

- **No pisa un tarifario existente.** Si el destino ya tiene uno, responde `409`: copiar encima dejaría ejes y variantes mezclados de dos configuraciones, que es peor que fallar.
- **Las variantes se recrean apuntando a los valores nuevos**, vía un mapa id-origen → id-destino. Si algún valor de la combinación estaba archivado en el origen no se copió, y esa variante se omite entera en vez de crearse incompleta.

## Límite conocido

El cupo es por línea vendida (`sales.booking_items.quantity`), no por variante. Las salidas grupales (`operations.tour_departures`) se eliminaron en `chore/remove-salidas`, así que el cruce pendiente con Operations por cupo por combinación —que es justamente para lo que existe el modo `Always` en Odoo— queda sin objeto hasta que exista un reemplazo.
