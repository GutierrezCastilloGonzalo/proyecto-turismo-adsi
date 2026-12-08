"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type CustomerStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function CustomerStatusBadge({
  isActive,
  className,
}: CustomerStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
