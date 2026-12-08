"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type DestinationStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function DestinationStatusBadge({
  isActive,
  className,
}: DestinationStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
