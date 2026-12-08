"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type RoleStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function RoleStatusBadge({ isActive, className }: RoleStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
