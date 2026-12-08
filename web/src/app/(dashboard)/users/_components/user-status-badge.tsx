"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type UserStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function UserStatusBadge({ isActive, className }: UserStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Desactivado"}
    </Badge>
  );
}
