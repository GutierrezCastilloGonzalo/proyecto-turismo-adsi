import type { ReactNode } from "react";

import {
  SectionHelpPopover,
  type SectionHelpProp,
} from "@/components/common/help-popover";
import { cn } from "@/lib/utils";

type FormLayoutProps = {
  children: ReactNode;
  className?: string;
};

/**
 * Una sola ficha (mismo borde/fondo). Dentro: filas a 1 o 2 columnas.
 * Mobile: apila. Desde @3xl del main: dos columnas, sin divisores.
 */
export function FormLayout({ children, className }: FormLayoutProps) {
  return (
    <div
      className={cn(
        "flex flex-col gap-8 rounded-2xl border border-brand-border bg-card p-5 sm:p-6 md:p-8",
        className,
      )}
    >
      {children}
    </div>
  );
}

type FormRowProps = {
  children: ReactNode;
  className?: string;
};

export function FormRow({ children, className }: FormRowProps) {
  return (
    <div
      className={cn("grid grid-cols-1 gap-8 @3xl/main:grid-cols-2", className)}
    >
      {children}
    </div>
  );
}

type FormSectionProps = {
  children: ReactNode;
  title?: string;
  description?: string;
  help?: SectionHelpProp;
  className?: string;
};

export function FormSection({
  children,
  title,
  description,
  help,
  className,
}: FormSectionProps) {
  return (
    <section className={cn("min-w-0 space-y-4", className)}>
      {title || description ? (
        <div className="space-y-1">
          {title ? (
            <div className="flex items-center gap-1.5">
              <h2 className="text-sm font-medium">{title}</h2>
              {help ? <SectionHelpPopover help={help} /> : null}
            </div>
          ) : null}
          {description ? (
            <p className="text-sm text-muted-foreground">{description}</p>
          ) : null}
        </div>
      ) : null}
      {children}
    </section>
  );
}

type FormBandProps = {
  children: ReactNode;
  title?: string;
  description?: string;
  help?: SectionHelpProp;
  className?: string;
};

/** Bloque a todo el ancho dentro de la misma ficha. */
export function FormBand({
  children,
  title,
  description,
  help,
  className,
}: FormBandProps) {
  return (
    <section className={cn("space-y-4", className)}>
      {title || description ? (
        <div className="space-y-1">
          {title ? (
            <div className="flex items-center gap-1.5">
              <h2 className="text-sm font-medium">{title}</h2>
              {help ? <SectionHelpPopover help={help} /> : null}
            </div>
          ) : null}
          {description ? (
            <p className="text-sm text-muted-foreground">{description}</p>
          ) : null}
        </div>
      ) : null}
      {children}
    </section>
  );
}
