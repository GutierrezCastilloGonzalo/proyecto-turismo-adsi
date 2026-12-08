"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type VariantAttributeStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function VariantAttributeStatusBadge({
  isActive,
  className,
}: VariantAttributeStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
