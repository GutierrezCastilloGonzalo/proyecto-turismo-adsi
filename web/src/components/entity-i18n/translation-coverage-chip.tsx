"use client";

import {
  LOCALE_LABELS,
  type TranslationCoverage,
} from "@/lib/i18n/translatable-registry";
import { cn } from "@/lib/utils";

type TranslationCoverageChipProps = {
  coverage: TranslationCoverage | null;
  /** Incluye la pill ES (referencia del admin), llena si hay texto en el form. */
  showSourceLocale?: boolean;
  hasSource?: boolean;
  onClick?: () => void;
  className?: string;
  disabled?: boolean;
};

export function TranslationCoverageChip({
  coverage,
  showSourceLocale = true,
  hasSource = true,
  onClick,
  className,
  disabled,
}: TranslationCoverageChipProps) {
  const pills: { key: string; label: string; filled: boolean }[] = [];

  if (showSourceLocale) {
    pills.push({
      key: "es",
      label: LOCALE_LABELS.es ?? "ES",
      filled: hasSource,
    });
  }

  for (const locale of coverage?.locales ?? []) {
    pills.push({
      key: locale.locale,
      label: LOCALE_LABELS[locale.locale] ?? locale.locale.toUpperCase(),
      filled: locale.complete,
    });
  }

  if (pills.length === 0) return null;

  const content = (
    <span
      className={cn(
        "inline-flex items-center gap-0.5 rounded-md border border-border bg-muted/40 p-0.5",
        onClick && !disabled && "cursor-pointer hover:bg-muted/70",
        disabled && "opacity-50",
        className,
      )}
      title="Traducir para la web"
    >
      {pills.map((pill) => (
        <span
          key={pill.key}
          className={cn(
            "rounded px-1.5 py-0.5 text-[10px] font-medium tracking-wide",
            pill.filled
              ? "bg-foreground text-background"
              : "bg-transparent text-muted-foreground",
          )}
        >
          {pill.label}
        </span>
      ))}
    </span>
  );

  if (!onClick) return content;

  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      className="inline-flex shrink-0 rounded-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring"
      aria-label="Abrir traducciones"
    >
      {content}
    </button>
  );
}
