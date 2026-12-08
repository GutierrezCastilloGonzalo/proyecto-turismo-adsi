"use client";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

type SellerStatusBadgeProps = {
  isActive: boolean;
  className?: string;
};

export function SellerStatusBadge({
  isActive,
  className,
}: SellerStatusBadgeProps) {
  return (
    <Badge variant={isActive ? "success" : "outline"} className={cn(className)}>
      {isActive ? "Activo" : "Archivado"}
    </Badge>
  );
}
