"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type ServiceStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function ServiceStatusBadge({
  isActive,
  className,
}: ServiceStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
