/**
 * Sugiere un código estable a partir de un nombre escrito por el usuario
 * ("Habitación simple" → "HABITACION_SIMPLE"). Lo usan los formularios donde
 * conviven `code` (clave del sistema) y `name` (texto traducible); el usuario
 * siempre puede pisar la sugerencia.
 */
export function toCodeCase(value: string) {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-zA-Z0-9\s_-]/g, "")
    .trim()
    .replace(/[\s-]+/g, "_")
    .toUpperCase()
    .slice(0, 50);
}
