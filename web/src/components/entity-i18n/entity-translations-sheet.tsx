"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useMemo, useState } from "react";
import { RichTextEditor } from "@/components/rich-content/rich-text-editor";
import { RichTextRenderer } from "@/components/rich-content/rich-text-renderer";
import { Button } from "@/components/ui/button";
import { Field, FieldGroup, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import type { EntityTranslationDto } from "@/hooks/use-entity-translations";
import {
  LOCALE_LABELS,
  LOCALE_NAMES,
  type TranslatableEntityConfig,
  type TranslationCoverage,
} from "@/lib/i18n/translatable-registry";
import { cn } from "@/lib/utils";

import type { SourceValues } from "./entity-i18n-context";

/** Tope de I18n.Application: CreateEntityTranslationCommandValidator MaximumLength(2000). */
const VALUE_MAX_LENGTH = 10000;

type EntityTranslationsSheetProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  sourceValues: SourceValues;
  config: TranslatableEntityConfig;
  coverage: TranslationCoverage;
  findRow: (locale: string, field: string) => EntityTranslationDto | undefined;
  upsertLocale: (input: {
    locale: string;
    values: Record<string, string>;
  }) => Promise<unknown>;
  isSaving: boolean;
  canEdit: boolean;
  isLoading: boolean;
};

export function EntityTranslationsSheet({
  open,
  onOpenChange,
  sourceValues,
  config,
  coverage,
  findRow,
  upsertLocale,
  isSaving,
  canEdit,
  isLoading,
}: EntityTranslationsSheetProps) {
  const defaultLocale = config.locales[0] ?? "en";
  const [locale, setLocale] = useState(defaultLocale);
  const [draft, setDraft] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!open) return;
    setLocale(defaultLocale);
  }, [open, defaultLocale]);

  useEffect(() => {
    if (!open) return;
    const next: Record<string, string> = {};
    for (const field of config.fields) {
      next[field.field] = findRow(locale, field.field)?.value ?? "";
    }
    setDraft(next);
  }, [open, locale, config.fields, findRow]);

  const localeCoverage = coverage.locales.find((l) => l.locale === locale);
  const progressLabel =
    coverage.total > 0
      ? `${coverage.filled} de ${coverage.total} textos listos`
      : null;

  const referenceRows = useMemo(
    () =>
      config.fields.map((field) => ({
        ...field,
        value: (sourceValues[field.field] ?? "").toString().trim(),
      })),
    [config.fields, sourceValues],
  );

  async function handleSave() {
    if (!canEdit) return;
    try {
      await upsertLocale({ locale, values: draft });
      onOpenChange(false);
    } catch {
      // El toast de error lo emite el hook.
    }
  }

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        side="right"
        className="flex w-full flex-col gap-0 p-0 sm:max-w-md"
      >
        <SheetHeader className="border-b border-border pr-12">
          <SheetTitle>Traducir · {config.label}</SheetTitle>
          <SheetDescription>
            Textos para la web en otros idiomas. El español del formulario queda
            como referencia.
          </SheetDescription>
          {progressLabel ? (
            <p className="text-xs text-muted-foreground">{progressLabel}</p>
          ) : null}
        </SheetHeader>

        <div className="flex min-h-0 flex-1 flex-col gap-5 overflow-y-auto p-4">
          <section className="space-y-3 border-b border-border pb-4">
            <h3 className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Referencia (ES)
            </h3>
            <div className="space-y-3">
              {referenceRows.map((row) => (
                <div key={row.field} className="space-y-1">
                  <p className="text-xs text-muted-foreground">{row.label}</p>
                  {row.input === "richtext" && row.value ? (
                    <RichTextRenderer value={row.value} />
                  ) : (
                    <p
                      className={cn(
                        "text-sm whitespace-pre-wrap",
                        row.value
                          ? "font-medium text-foreground"
                          : "text-muted-foreground italic",
                      )}
                    >
                      {row.value || "Sin texto en el formulario"}
                    </p>
                  )}
                </div>
              ))}
            </div>
          </section>

          <section className="space-y-3">
            <div className="flex items-center justify-between gap-2">
              <h3 className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                Idioma destino
              </h3>
              {localeCoverage ? (
                <span className="text-xs text-muted-foreground tabular-nums">
                  {localeCoverage.filled}/{localeCoverage.total}
                </span>
              ) : null}
            </div>
            <Tabs
              value={locale}
              onValueChange={(value) => setLocale(String(value))}
              className="gap-0"
            >
              <TabsList
                variant="line"
                className="h-auto w-full justify-start gap-0"
              >
                {config.locales.map((code) => (
                  <TabsTrigger key={code} value={code} className="px-3">
                    {LOCALE_LABELS[code] ?? code.toUpperCase()}
                    <span className="ml-1.5 text-muted-foreground">
                      {LOCALE_NAMES[code] ?? code}
                    </span>
                  </TabsTrigger>
                ))}
              </TabsList>
            </Tabs>
          </section>

          <section className="space-y-3">
            {isLoading ? (
              <div className="flex items-center gap-2 text-sm text-muted-foreground">
                <Loader2Icon className="size-4 animate-spin" />
                Cargando traducciones…
              </div>
            ) : (
              <FieldGroup className="gap-4">
                {config.fields.map((field) => (
                  <Field key={field.field}>
                    <FieldLabel htmlFor={`i18n-${locale}-${field.field}`}>
                      {field.label}
                    </FieldLabel>
                    {field.input === "richtext" ? (
                      <RichTextEditor
                        value={draft[field.field] ?? ""}
                        disabled={!canEdit || isSaving}
                        onChange={(value) =>
                          setDraft((prev) => ({
                            ...prev,
                            [field.field]: value,
                          }))
                        }
                      />
                    ) : field.input === "textarea" ? (
                      <Textarea
                        id={`i18n-${locale}-${field.field}`}
                        value={draft[field.field] ?? ""}
                        disabled={!canEdit || isSaving}
                        placeholder="Sin traducción aún"
                        rows={4}
                        maxLength={VALUE_MAX_LENGTH}
                        onChange={(event) =>
                          setDraft((prev) => ({
                            ...prev,
                            [field.field]: event.target.value,
                          }))
                        }
                      />
                    ) : (
                      <Input
                        id={`i18n-${locale}-${field.field}`}
                        value={draft[field.field] ?? ""}
                        disabled={!canEdit || isSaving}
                        placeholder="Sin traducción aún"
                        maxLength={VALUE_MAX_LENGTH}
                        onChange={(event) =>
                          setDraft((prev) => ({
                            ...prev,
                            [field.field]: event.target.value,
                          }))
                        }
                      />
                    )}
                  </Field>
                ))}
              </FieldGroup>
            )}
          </section>
        </div>

        <SheetFooter className="border-t border-border">
          <Button
            type="button"
            variant="outline"
            disabled={isSaving}
            onClick={() => onOpenChange(false)}
          >
            Cancelar
          </Button>
          {canEdit ? (
            <Button
              type="button"
              disabled={isSaving || isLoading}
              onClick={() => {
                void handleSave();
              }}
            >
              {isSaving ? <Loader2Icon className="animate-spin" /> : null}
              Guardar {LOCALE_LABELS[locale] ?? locale.toUpperCase()}
            </Button>
          ) : null}
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}
