"use client";

import { FlaskConicalIcon } from "lucide-react";

import { cn } from "@/lib/utils";

export function BetaBanner({ className }: { className?: string }) {
  return (
    <div
      role="note"
      aria-label="Módulo en versión beta"
      className={cn(
        "flex shrink-0 items-start gap-2.5 rounded-xl border border-amber-500/30 bg-amber-50 px-3 py-2 text-amber-900 dark:border-amber-400/20 dark:bg-amber-950/40 dark:text-amber-200",
        className,
      )}
    >
      <FlaskConicalIcon className="mt-0.5 size-4 shrink-0" aria-hidden />
      <p className="text-xs leading-relaxed sm:text-sm">
        <span className="font-semibold">Versión beta.</span> Este módulo está en
        pruebas y puede presentar fallos. Si algo no funciona, repórtalo al
        equipo.
      </p>
    </div>
  );
}
