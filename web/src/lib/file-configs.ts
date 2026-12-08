/**
 * Lectura del catálogo de file-configs que el back declara con `[FileConfig]` y
 * publica en `/static-data.json`.
 *
 * Los valores salen del JSON commiteado en `src/lib/generated/static-data.json`:
 * cero llamadas de red en runtime. Para refrescarlo después de un cambio en el
 * back, `pnpm generate` con la API levantada en Development.
 */

import {
  type FileConfigsCatalog,
  type FileContentTypesCatalog,
  STATIC_DATA,
  type StaticDataLiteral,
} from "./static-data";

export type FileConfigDescriptor = FileConfigsCatalog["configs"][string];
export type FileContentTypeDescriptor =
  FileContentTypesCatalog["entries"][string];

/**
 * Claves válidas del catálogo, derivadas del JSON real. Cuando el back agrega
 * un `[FileConfig]`, la unión se actualiza sola al regenerar — no hay una lista
 * que mantener acá.
 *
 * Sale de `StaticDataLiteral` y NO de `typeof STATIC_DATA`: ese es la
 * intersección con el tipo de OpenAPI, que trae índice de string
 * (`additionalProperties`), y `keyof` de una intersección con índice colapsa a
 * `string` — o sea, dejaría pasar cualquier clave inventada.
 *
 * Formato: `"EntityType.Property"` por convención del back, ej. `"TourImage.File"`.
 */
export type FileConfigKey =
  keyof StaticDataLiteral["FileConfigsCatalog"]["configs"];

/**
 * Guard de regresión — no lo borres, es la comprobación negativa.
 *
 * El modo de falla de esta unión es que todo se vea verde: si vuelve a
 * colapsar a `string`, una clave muerta compila igual y nadie se entera hasta
 * el runtime. Acá `string extends FileConfigKey` sólo se cumple si la unión
 * dejó de estar cerrada; en ese caso el tipo se hace `never`, la asignación de
 * abajo no compila y `tsc` falla en esta línea en vez de dejar pasar el drift
 * en silencio.
 *
 * Portado de `admin-abi-music`, que tiene el mismo catálogo y donde esta unión
 * sí estaba colapsada sin que nada lo delatara.
 */
type FileConfigKeyIsClosed = string extends FileConfigKey ? never : true;
const _fileConfigKeyIsClosed: FileConfigKeyIsClosed = true;

const CONFIGS = STATIC_DATA.FileConfigsCatalog.configs;
const CONTENT_TYPES = STATIC_DATA.FileContentTypesCatalog.entries;

/**
 * Lookup sincrónico por clave. Tira si la clave no está: eso significa que el
 * JSON commiteado quedó atrás respecto del back, y fallar nombrando el problema
 * es mejor que devolver `undefined` y romper más adelante sin explicación.
 */
export function getFileConfig(key: FileConfigKey): FileConfigDescriptor {
  const config = CONFIGS[key];
  if (!config) {
    throw new Error(
      `No hay FileConfig para la clave "${String(key)}". Corré \`pnpm generate\` para refrescarlo.`,
    );
  }
  return config;
}

/**
 * El tope de tamaño como número.
 *
 * El back lo declara `long` y `openapi-typescript` lo tipa `string | number`
 * —un entero de 64 bits no entra en un `number` de JS, así que el generador
 * deja abierta la forma de string—. Se normaliza acá y no en cada consumidor:
 * comparar un string contra `file.size` no falla, sólo da mal.
 */
export function maxSizeBytesOf(config: FileConfigDescriptor): number {
  return typeof config.maxSizeBytes === "string"
    ? Number.parseInt(config.maxSizeBytes, 10)
    : config.maxSizeBytes;
}

/** Tope de cantidad. `null` = sin tope. Mismo problema de tipado que el tamaño. */
export function maxCountOf(config: FileConfigDescriptor): number | null {
  if (config.maxCount == null) return null;
  return typeof config.maxCount === "string"
    ? Number.parseInt(config.maxCount, 10)
    : config.maxCount;
}

/** Atributo `accept` para un `<input type="file">`. */
export function buildAcceptAttribute(config: FileConfigDescriptor): string {
  return config.acceptedMimeTypes.join(",");
}

/** `5242880` → `"5 MB"`. Sin decimales cuando el número es redondo. */
export function formatMaxSize(bytes: number): string {
  const mb = bytes / (1024 * 1024);
  return `${Number.isInteger(mb) ? mb : mb.toFixed(1)} MB`;
}

/**
 * Label corto de un MIME, derivado de la extensión canónica que declara el
 * back. Si el MIME no está en el catálogo, cae al subtipo en mayúsculas.
 */
export function mimeToShortLabel(mime: string): string {
  // El índice de string del tipo de OpenAPI promete un descriptor para cualquier
  // clave; el JSON real sólo trae las que el back declaró. El `| undefined` es
  // el que hace que el chequeo de abajo no sea código muerto a ojos de TS.
  const entry: FileContentTypeDescriptor | undefined = CONTENT_TYPES[mime];
  if (entry) return entry.extension.toUpperCase();
  const subtype = mime.split("/")[1] ?? mime;
  return subtype.replace(/^x-/, "").toUpperCase();
}

/** `["image/jpeg", "image/png"]` → `"JPG, PNG"`. */
export function formatAcceptedTypesLabel(config: FileConfigDescriptor): string {
  return config.acceptedMimeTypes.map(mimeToShortLabel).join(", ");
}

/** Caption estándar: tipos aceptados y tope de tamaño. `"JPG, PNG, WebP, hasta 5 MB."` */
export function formatConfigCaption(config: FileConfigDescriptor): string {
  return `${formatAcceptedTypesLabel(config)}, hasta ${formatMaxSize(maxSizeBytesOf(config))}.`;
}

/**
 * Valida un archivo contra la config. Devuelve el mensaje de error, o `null` si
 * el archivo sirve.
 *
 * Validación de cortesía, no una segunda fuente de verdad: el servidor valida
 * lo mismo contra el `[FileConfig]` —y contra los bytes reales, que esto no
 * puede ver— y es el que manda. Acá sólo se evita el viaje con un archivo que
 * ya se sabe que va a ser rechazado.
 */
export function validateAgainstConfig(
  file: File,
  config: FileConfigDescriptor,
): string | null {
  const max = maxSizeBytesOf(config);
  if (file.size > max) {
    return `El archivo excede el tamaño máximo permitido de ${formatMaxSize(max)}.`;
  }

  if (
    config.acceptedMimeTypes.length > 0 &&
    !config.acceptedMimeTypes.includes(file.type)
  ) {
    return `El formato no está permitido. Se aceptan ${formatAcceptedTypesLabel(config)}.`;
  }

  return null;
}
