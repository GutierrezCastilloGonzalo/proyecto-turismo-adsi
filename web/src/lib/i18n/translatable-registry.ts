/**
 * Registry tipado de entidades/campos traducibles.
 * SSOT: TranslatableRegistry del backend → materializado en
 * TRANSLATABLE_ENTITIES_CATALOG por `pnpm generate:translatable`.
 */

import { TRANSLATABLE_ENTITIES_CATALOG } from "@/lib/generated/translatable-entities";

export type TranslatableField = {
  field: string;
  label: string;
  input: "text" | "textarea" | "richtext";
};

export type TranslatableEntityConfig = {
  entityType: string;
  label: string;
  fields: readonly TranslatableField[];
  /** Locales de destino (landing). El ES del admin es la referencia, no se edita acá. */
  locales: readonly string[];
};

function toConfig(
  entry: (typeof TRANSLATABLE_ENTITIES_CATALOG)[number],
): TranslatableEntityConfig {
  return {
    entityType: entry.entityType,
    label: entry.label,
    fields: entry.fields.map((f) => ({
      field: f.field,
      label: f.label,
      // El generador ya normaliza a minúsculas; el toLowerCase acá es la
      // segunda red por si alguien regenera el archivo a mano.
      input:
        f.input.toLowerCase() === "textarea"
          ? "textarea"
          : f.input.toLowerCase() === "richtext"
            ? "richtext"
            : "text",
    })),
    locales: [...entry.locales],
  };
}

export const TRANSLATABLE_ENTITIES: readonly TranslatableEntityConfig[] =
  TRANSLATABLE_ENTITIES_CATALOG.map(toConfig);

const BY_TYPE = new Map(
  TRANSLATABLE_ENTITIES.map((entry) => [entry.entityType, entry]),
);

export function isTranslatable(entityType: string): boolean {
  return BY_TYPE.has(entityType);
}

export function getTranslatableConfig(
  entityType: string,
): TranslatableEntityConfig | undefined {
  return BY_TYPE.get(entityType);
}

export function requireTranslatableConfig(
  entityType: string,
): TranslatableEntityConfig {
  const found = getTranslatableConfig(entityType);
  if (!found) {
    throw new Error(`Entidad no traducible: ${entityType}`);
  }
  return found;
}

export type EntityTranslationLike = {
  locale: string;
  field: string;
  value: string;
};

export type LocaleCoverage = {
  locale: string;
  /** Campos del config con valor no vacío para este locale. */
  filled: number;
  total: number;
  complete: boolean;
};

export type TranslationCoverage = {
  locales: LocaleCoverage[];
  filled: number;
  total: number;
  complete: boolean;
};

function fieldEquals(a: string, b: string): boolean {
  return a.toLowerCase() === b.toLowerCase();
}

export function coverageFor(
  translations: readonly EntityTranslationLike[],
  config: TranslatableEntityConfig,
): TranslationCoverage {
  const locales = config.locales.map((locale) => {
    let filled = 0;
    for (const field of config.fields) {
      const row = translations.find(
        (t) =>
          t.locale === locale &&
          fieldEquals(t.field, field.field) &&
          t.value.trim().length > 0,
      );
      if (row) filled += 1;
    }
    const total = config.fields.length;
    return {
      locale,
      filled,
      total,
      complete: filled === total && total > 0,
    };
  });

  const filled = locales.reduce((sum, loc) => sum + loc.filled, 0);
  const total = locales.reduce((sum, loc) => sum + loc.total, 0);

  return {
    locales,
    filled,
    total,
    complete: total > 0 && filled === total,
  };
}

export const LOCALE_LABELS: Record<string, string> = {
  es: "ES",
  en: "EN",
};

export const LOCALE_NAMES: Record<string, string> = {
  es: "Español",
  en: "English",
};
