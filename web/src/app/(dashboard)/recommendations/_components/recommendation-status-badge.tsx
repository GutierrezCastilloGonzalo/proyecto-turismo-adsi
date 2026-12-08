"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type RecommendationStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function RecommendationStatusBadge({
  isActive,
  className,
}: RecommendationStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
