"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type LanguageStatusBadgeProps = {
  isActive: boolean;
  isDefault: boolean;
  className?: string;
};

/**
 * Tres estados, resueltos en este orden: Predeterminado → Archivado → Activo.
 * El orden no es ambiguo porque el backend impide que un idioma archivado sea el
 * predeterminado (Language.MarkAsDefault lanza si !IsActive).
 */
export function LanguageStatusBadge({
  isActive,
  isDefault,
  className,
}: LanguageStatusBadgeProps) {
  if (isDefault) {
    return (
      <Badge variant="default" className={cn(className)}>
        Predeterminado
      </Badge>
    );
  }

  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
