"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type TourStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function TourStatusBadge({ isActive, className }: TourStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
