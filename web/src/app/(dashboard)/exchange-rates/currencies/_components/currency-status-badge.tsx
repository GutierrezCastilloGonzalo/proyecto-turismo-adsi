"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type CurrencyStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function CurrencyStatusBadge({
  isActive,
  className,
}: CurrencyStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
