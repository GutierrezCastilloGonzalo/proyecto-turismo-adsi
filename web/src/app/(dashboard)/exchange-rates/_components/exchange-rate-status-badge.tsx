"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type ExchangeRateStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function ExchangeRateStatusBadge({
  isActive,
  className,
}: ExchangeRateStatusBadgeProps) {
  return (
    <Badge
      variant={isActive ? "success" : "outline"}
      className={cn(!isActive && "text-muted-foreground", className)}
    >
      {isActive ? "Activo" : "Inactivo"}
    </Badge>
  );
}
