"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type TagStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function TagStatusBadge({ isActive, className }: TagStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
