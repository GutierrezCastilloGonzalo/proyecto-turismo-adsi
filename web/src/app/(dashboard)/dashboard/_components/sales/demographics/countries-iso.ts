import iso3166 from "iso-3166-1";
import { getCountryDisplayName } from "@/lib/countries";

// Mapeos especiales para nombres de territorios en Natural Earth TopoJSON
const SPECIAL_TERRITORIES: Record<string, { iso2: string; esName: string }> = {
  Somaliland: { iso2: "SO", esName: "Somalilandia" },
  Kosovo: { iso2: "XK", esName: "Kosovo" },
  "N. Cyprus": { iso2: "CY", esName: "Chipre del Norte" },
  "W. Sahara": { iso2: "EH", esName: "Sahara Occidental" },
  "Dem. Rep. Congo": {
    iso2: "CD",
    esName: "República Democrática del Congo",
  },
  Congo: { iso2: "CG", esName: "República del Congo" },
  "Central African Rep.": {
    iso2: "CF",
    esName: "República Centroafricana",
  },
  "Eq. Guinea": { iso2: "GQ", esName: "Guinea Ecuatorial" },
  "Dominican Rep.": { iso2: "DO", esName: "República Dominicana" },
  "Bosnia and Herz.": { iso2: "BA", esName: "Bosnia y Herzegovina" },
  "S. Sudan": { iso2: "SS", esName: "Sudán del Sur" },
  "Solomon Is.": { iso2: "SB", esName: "Islas Salomón" },
  "Falkland Is.": { iso2: "FK", esName: "Islas Malvinas" },
  "Cook Is.": { iso2: "CK", esName: "Islas Cook" },
  "Cayman Is.": { iso2: "KY", esName: "Islas Caimán" },
  "Marshall Is.": { iso2: "MH", esName: "Islas Marshall" },
  "N. Mariana Is.": { iso2: "MP", esName: "Islas Marianas del Norte" },
  "U.S. Virgin Is.": {
    iso2: "VI",
    esName: "Islas Vírgenes de EE. UU.",
  },
  "British Virgin Is.": {
    iso2: "VG",
    esName: "Islas Vírgenes Británicas",
  },
  "Turks and Caicos Is.": {
    iso2: "TC",
    esName: "Islas Turcas y Caicos",
  },
  "Fr. S. Antarctic Lands": {
    iso2: "TF",
    esName: "Tierras Australes Francesas",
  },
  "Faeroe Is.": { iso2: "FO", esName: "Islas Feroe" },
  "Pitcairn Is.": { iso2: "PN", esName: "Islas Pitcairn" },
};

/**
 * Resuelve el código ISO-2 (alpha-2) a partir del ID numérico del atlas o del nombre del feature
 */
export function getIso2FromGeo(
  numericId?: string,
  geoName?: string,
): string | undefined {
  if (numericId) {
    const raw = iso3166.whereNumeric(numericId);
    if (raw?.alpha2) return raw.alpha2;

    const padded = numericId.padStart(3, "0");
    const foundPadded = iso3166.whereNumeric(padded);
    if (foundPadded?.alpha2) return foundPadded.alpha2;
  }

  if (geoName) {
    if (SPECIAL_TERRITORIES[geoName]) {
      return SPECIAL_TERRITORIES[geoName].iso2;
    }
    const foundByName = iso3166.whereCountry(geoName);
    if (foundByName?.alpha2) return foundByName.alpha2;
  }

  return undefined;
}

/**
 * Retorna el nombre del país en Español
 */
export function getCountryName(iso2OrName: string): string {
  if (!iso2OrName) return "";

  const clean = iso2OrName.trim();

  // Comprobar territorios especiales de mapas TopoJSON
  if (SPECIAL_TERRITORIES[clean]) {
    return SPECIAL_TERRITORIES[clean].esName;
  }

  return getCountryDisplayName(clean);
}
