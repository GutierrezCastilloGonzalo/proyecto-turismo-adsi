import type { Option } from "@/components/ui/autocomplete";

/**
 * Opciones BCP 47 derivadas de Intl.DisplayNames, no de una tabla seedeada.
 *
 * El conjunto es combinatorio: 190 idiomas ISO 639-1 x 280 regiones ISO 3166-1 = 53.200
 * combinaciones. Ninguna tabla razonable las enumera, y el validador del backend
 * (^[a-z]{2}(-[A-Z]{2})?$) acepta exactamente ese espacio, así que estos dos selects lo
 * cubren entero sin necesidad de escribir el código a mano.
 *
 * Se construyen una sola vez al cargar el módulo (~11 ms) y sólo en la vista de alta.
 */

const LANGUAGE_NAMES_ES = new Intl.DisplayNames(["es"], { type: "language" });
const REGION_NAMES_ES = new Intl.DisplayNames(["es"], { type: "region" });

function buildOptions(
  from: number,
  to: number,
  display: Intl.DisplayNames,
): Option<string>[] {
  const options: Option<string>[] = [];

  for (let first = from; first <= to; first++) {
    for (let second = from; second <= to; second++) {
      const code = String.fromCharCode(first) + String.fromCharCode(second);
      let name: string | undefined;
      try {
        name = display.of(code);
      } catch {
        continue;
      }
      // Intl devuelve el código tal cual cuando no conoce ese valor: así se descartan
      // los ~500 pares de letras que no son idiomas ni regiones reales.
      if (!name || name === code) continue;
      options.push({ value: code, label: `${name} (${code})` });
    }
  }

  return options.sort((a, b) => a.label.localeCompare(b.label, "es"));
}

/** 190 idiomas ISO 639-1, etiquetados en español para que el admin los encuentre buscando. */
export const LANGUAGE_OPTIONS: Option<string>[] = buildOptions(
  97,
  122,
  LANGUAGE_NAMES_ES,
);

/** 280 regiones ISO 3166-1. Opcional: sin región el código queda como 'pt'. */
export const REGION_OPTIONS: Option<string>[] = buildOptions(
  65,
  90,
  REGION_NAMES_ES,
);

/**
 * Nombre del idioma *en ese idioma* (endónimo), que es el criterio que ya usa
 * LanguageCatalogSeeder: siembra "Español" y "English", no "español" e "inglés".
 *
 * Ojo con la capitalización: NO viene de Intl. Los idiomas que no capitalizan sus propios
 * nombres devuelven minúscula —'es' da "español", 'fr' da "français", 'pt-BR' da
 * "português (Brasil)"— mientras que 'en' da "English" y 'de' da "Deutsch". La mayúscula
 * inicial la pone la línea de abajo, y es obligatoria: sin ella los idiomas creados desde el
 * admin no coinciden con los que siembra el seeder.
 *
 * El toLocaleUpperCase(code) en vez de toUpperCase() es defensivo para locales con reglas de
 * caso propias (la i turca capitaliza a İ). Verificado sobre los 190 idiomas: hoy no cambia
 * el resultado en ninguno, porque sólo se toca el primer carácter.
 */
export function languageEndonym(code: string): string {
  try {
    const name = new Intl.DisplayNames([code], { type: "language" }).of(code);
    if (!name || name === code) return "";
    return name.charAt(0).toLocaleUpperCase(code) + name.slice(1);
  } catch {
    return "";
  }
}

/** Parte el código canonicalizado en sus dos subtags. 'pt-BR' → ['pt', 'BR']. */
export function splitLanguageCode(code: string): [string, string] {
  const dash = code.indexOf("-");
  if (dash < 0) return [code, ""];
  return [code.slice(0, dash), code.slice(dash + 1)];
}

/** Une los subtags en un código BCP 47. ('pt', 'BR') → 'pt-BR'; ('pt', '') → 'pt'. */
export function joinLanguageCode(language: string, region: string): string {
  if (!language) return "";
  return region ? `${language}-${region}` : language;
}
