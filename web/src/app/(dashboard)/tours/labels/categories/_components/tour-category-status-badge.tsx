"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type TourCategoryStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function TourCategoryStatusBadge({
  isActive,
  className,
}: TourCategoryStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
