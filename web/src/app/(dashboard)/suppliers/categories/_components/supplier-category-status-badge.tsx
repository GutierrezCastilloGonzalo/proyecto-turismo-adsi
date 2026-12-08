"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type SupplierCategoryStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function SupplierCategoryStatusBadge({
  isActive,
  className,
}: SupplierCategoryStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activa" : "Archivada"}
    </Badge>
  );
}
