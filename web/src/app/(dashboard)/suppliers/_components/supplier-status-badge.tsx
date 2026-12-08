"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type SupplierStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function SupplierStatusBadge({
  isActive,
  className,
}: SupplierStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
