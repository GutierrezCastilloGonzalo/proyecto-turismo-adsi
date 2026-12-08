import iso3166 from "iso-3166-1";
import flags from "react-phone-number-input/flags";
import es from "react-phone-number-input/locale/es";

export type Country = {
  /** Código estándar ISO 3166-1 alpha-2 (ej: "PE", "US", "ES") */
  code: string;
  /** Nombre oficial del país en español (ej: "Perú", "Estados Unidos") */
  name: string;
  /** Si forma parte del grupo de países frecuentes para turismo en Perú */
  isPriority: boolean;
};

// Traductor nativo oficial a español para todas las regiones y países del estándar ISO
const esDisplayNames =
  typeof Intl !== "undefined" && typeof Intl.DisplayNames !== "undefined"
    ? new Intl.DisplayNames(["es"], { type: "region" })
    : null;

// Países más frecuentes en turismo receptivo y nacional en Perú
export const PRIORITY_COUNTRY_CODES: readonly string[] = [
  "PE", // Perú
  "US", // Estados Unidos
  "CL", // Chile
  "AR", // Argentina
  "BR", // Brasil
  "CO", // Colombia
  "MX", // México
  "ES", // España
  "FR", // Francia
  "DE", // Alemania
  "GB", // Reino Unido
  "IT", // Italia
  "CA", // Canadá
  "AU", // Australia
  "EC", // Ecuador
  "BO", // Bolivia
] as const;

// Mapeo exhaustivo de gentilicios y nombres alternativos comunes a su código ISO-2
export const DEMONYMS_TO_ISO2: Readonly<Record<string, string>> = {
  peruana: "PE",
  peruano: "PE",
  peru: "PE",
  perú: "PE",
  estadounidense: "US",
  americana: "US",
  americano: "US",
  usa: "US",
  eeuu: "US",
  chilena: "CL",
  chileno: "CL",
  argentina: "AR",
  argentino: "AR",
  brasileña: "BR",
  brasileño: "BR",
  brasilera: "BR",
  brasilero: "BR",
  colombiana: "CO",
  colombiano: "CO",
  mexicana: "MX",
  mexicano: "MX",
  española: "ES",
  español: "ES",
  francesa: "FR",
  francés: "FR",
  alemana: "DE",
  alemán: "DE",
  italiana: "IT",
  italiano: "IT",
  inglesa: "GB",
  inglés: "GB",
  británica: "GB",
  británico: "GB",
  canadiense: "CA",
  australiana: "AU",
  australiano: "AU",
  boliviana: "BO",
  boliviano: "BO",
  ecuatoriana: "EC",
  ecuatoriano: "EC",
  uruguaya: "UY",
  uruguayo: "UY",
  paraguaya: "PY",
  paraguayo: "PY",
  venezolana: "VE",
  venezolano: "VE",
  holandesa: "NL",
  holandés: "NL",
  neerlandesa: "NL",
  neerlandés: "NL",
  holanda: "NL",
  suiza: "CH",
  suizo: "CH",
  japonesa: "JP",
  japonés: "JP",
  japon: "JP",
  china: "CN",
  chino: "CN",
  coreana: "KR",
  coreano: "KR",
  inglaterra: "GB",
  "gran bretaña": "GB",
  rusia: "RU",
  rusa: "RU",
  ruso: "RU",
  turquia: "TR",
  turca: "TR",
  turco: "TR",
  egipto: "EG",
  egipcia: "EG",
  egipcio: "EG",
  sudafrica: "ZA",
  sudafricana: "ZA",
  sudafricano: "ZA",
  "nueva zelanda": "NZ",
  "paises bajos": "NL",
  "republica dominicana": "DO",
  "republica checa": "CZ",
  chequia: "CZ",
  dubai: "AE",
  "emiratos arabes": "AE",
  vaticano: "VA",
  palestina: "PS",
  taiwan: "TW",
  "hong kong": "HK",
  singapur: "SG",
  indonesia: "ID",
  filipinas: "PH",
  filipina: "PH",
  filipino: "PH",
  india: "IN",
  indio: "IN",
  israel: "IL",
  israeli: "IL",
  israelita: "IL",
  grecia: "GR",
  griega: "GR",
  griego: "GR",
  portugal: "PT",
  portuguesa: "PT",
  portugues: "PT",
  irlanda: "IE",
  irlandesa: "IE",
  irlandes: "IE",
  austria: "AT",
  austriaca: "AT",
  austriaco: "AT",
  belgica: "BE",
  belga: "BE",
  suecia: "SE",
  sueca: "SE",
  sueco: "SE",
  noruega: "NO",
  noruego: "NO",
  dinamarca: "DK",
  danesa: "DK",
  danes: "DK",
  finlandia: "FI",
  finlandesa: "FI",
  finlandes: "FI",
  polonia: "PL",
  polaca: "PL",
  polaco: "PL",
};

const localeMap = es as unknown as Record<string, string>;

/**
 * Catálogo completo de países ordenados alfabéticamente en español.
 */
export const ALL_COUNTRIES: readonly Country[] = Object.entries(localeMap)
  .filter(([code]) => code.length === 2)
  .map(([code, name]) => ({
    code,
    name,
    isPriority: PRIORITY_COUNTRY_CODES.includes(code),
  }))
  .sort((a, b) => a.name.localeCompare(b.name, "es"));

/**
 * Subconjunto de países prioritarios para turismo receptivo.
 */
export const PRIORITY_COUNTRIES: readonly Country[] =
  PRIORITY_COUNTRY_CODES.map((code) => ({
    code,
    name: localeMap[code] ?? code,
    isPriority: true,
  })).filter((c) => Boolean(localeMap[c.code]));

/**
 * Normaliza cualquier entrada (código ISO-2, nombre en español, nombre en inglés o gentilicio)
 * a su código oficial ISO-2 en mayúsculas ("PE", "US", etc.).
 */
export function resolveCountryCode(value?: string | null): string {
  if (!value) return "";
  const clean = value.trim();
  const upper = clean.toUpperCase();

  // 1. Ya es un código ISO-2 válido
  if (upper.length === 2 && localeMap[upper]) {
    return upper;
  }

  // 2. Coincide con diccionario de gentilicios / alias
  const lower = clean.toLowerCase();
  if (DEMONYMS_TO_ISO2[lower]) {
    return DEMONYMS_TO_ISO2[lower];
  }

  // 3. Coincide con nombre en español en localeMap
  for (const [code, name] of Object.entries(localeMap)) {
    if (code.length === 2 && name.toLowerCase() === lower) {
      return code;
    }
  }

  // 4. Búsqueda en catálogo iso-3166-1 (por nombre en inglés o alternativo)
  const match = iso3166.whereCountry(clean);
  if (match?.alpha2) {
    return match.alpha2;
  }

  return clean;
}

/**
 * Retorna el nombre en español del país dado su código ISO-2 o cualquier variante de su nombre.
 */
export function getCountryDisplayName(codeOrName?: string | null): string {
  if (!codeOrName) return "";
  const code = resolveCountryCode(codeOrName);

  if (code.length === 2) {
    // Buscar primero en el mapa local
    if (localeMap[code]) {
      return localeMap[code];
    }
    // Fallback a Intl.DisplayNames nativo
    if (esDisplayNames) {
      try {
        const localized = esDisplayNames.of(code);
        if (localized && localized !== code) {
          return localized;
        }
      } catch {
        // Fallback al código
      }
    }
  }

  return codeOrName;
}

/**
 * Retorna el componente SVG de bandera para un código o nombre de país.
 */
export function getCountryFlagComponent(country?: string | null) {
  const code = resolveCountryCode(country);
  return flags[code as keyof typeof flags];
}

const KEYWORDS_BY_CODE: Record<string, string> = {};
for (const [alias, iso] of Object.entries(DEMONYMS_TO_ISO2)) {
  KEYWORDS_BY_CODE[iso] = KEYWORDS_BY_CODE[iso]
    ? `${KEYWORDS_BY_CODE[iso]} ${alias}`
    : alias;
}

/**
 * Retorna palabras clave, gentilicios y alias asociados a un código de país para optimizar la búsqueda.
 */
export function getCountryKeywords(code: string): string {
  return KEYWORDS_BY_CODE[code] ?? "";
}
