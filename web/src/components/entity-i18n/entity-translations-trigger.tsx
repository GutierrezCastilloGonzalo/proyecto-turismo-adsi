"use client";

import { LanguagesIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

import { useEntityI18nOptional } from "./entity-i18n-context";
import { TranslationCoverageChip } from "./translation-coverage-chip";

type EntityTranslationsTriggerProps = {
  className?: string;
  label?: string;
  size?: "default" | "sm";
  variant?: "outline" | "ghost" | "secondary";
};

export function EntityTranslationsTrigger({
  className,
  label = "Traducir para la web",
  size = "sm",
  variant = "outline",
}: EntityTranslationsTriggerProps) {
  const i18n = useEntityI18nOptional();

  if (!i18n?.canView) return null;

  const progress =
    i18n.coverage && i18n.coverage.total > 0
      ? `${i18n.coverage.filled} de ${i18n.coverage.total}`
      : null;

  const disabled = !i18n.entityId;

  return (
    <Button
      type="button"
      variant={variant}
      size={size}
      className={cn("gap-2", className)}
      disabled={disabled}
      title={
        disabled
          ? "Guarda primero para traducir"
          : "Editar textos para la web en otros idiomas"
      }
      onClick={i18n.openSheet}
    >
      <LanguagesIcon className="size-3.5" />
      <span className="truncate">{label}</span>
      <TranslationCoverageChip
        coverage={i18n.coverage}
        hasSource={Boolean(
          Object.values(i18n.sourceValues).some(
            (v) => typeof v === "string" && v.trim().length > 0,
          ),
        )}
        className="pointer-events-none"
      />
      {progress ? (
        <span className="text-xs text-muted-foreground tabular-nums">
          {progress}
        </span>
      ) : null}
    </Button>
  );
}
