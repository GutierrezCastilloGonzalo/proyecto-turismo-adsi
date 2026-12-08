"use client";

import type { ComponentProps } from "react";

import { FieldLabel } from "@/components/ui/field";
import { cn } from "@/lib/utils";

import { useEntityI18nOptional } from "./entity-i18n-context";
import { TranslationCoverageChip } from "./translation-coverage-chip";

type TranslatableFieldLabelProps = ComponentProps<typeof FieldLabel> & {
  /** Si true, muestra el chip sólo cuando hay provider i18n. */
  showCoverage?: boolean;
};

export function TranslatableFieldLabel({
  children,
  className,
  showCoverage = true,
  ...props
}: TranslatableFieldLabelProps) {
  const i18n = useEntityI18nOptional();

  return (
    <FieldLabel
      className={cn("inline-flex w-full items-center gap-2", className)}
      {...props}
    >
      <span className="min-w-0 flex-1">{children}</span>
      {showCoverage && i18n?.canView ? (
        <TranslationCoverageChip
          coverage={i18n.coverage}
          hasSource={Boolean(
            Object.values(i18n.sourceValues).some(
              (v) => typeof v === "string" && v.trim().length > 0,
            ),
          )}
          onClick={i18n.entityId ? i18n.openSheet : undefined}
          disabled={!i18n.entityId || i18n.isLoading}
        />
      ) : null}
    </FieldLabel>
  );
}
