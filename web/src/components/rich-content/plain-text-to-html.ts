/**
 * Los relatos anteriores al editor son texto plano con saltos de línea. Tiptap y
 * el renderer los leerían como HTML y colapsarían las líneas, así que se
 * convierten a un párrafo con <br>, igual que hace el sanitizador del API.
 */
export function toRichHtml(value: string): string {
  if (!value) return "";
  if (value.includes("<")) return value;
  const escaped = value
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;");
  return `<p>${escaped.split(/\r\n|\n|\r/).join("<br>")}</p>`;
}
