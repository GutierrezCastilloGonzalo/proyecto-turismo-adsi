"use client";

import type { LucideIcon } from "lucide-react";
import { Toggle } from "@/components/ui/toggle";
import { cn } from "@/lib/utils";

interface ServerToggleFacetedFilterProps {
  title: string;
  pressed: boolean;
  onPressedChange: (pressed: boolean) => void;
  icon?: LucideIcon;
  variant?: "default" | "inline";
}

/**
 * Toggle-style faceted filter for boolean states like "Mostrar archivados".
 * Integrates into the FilterGroup bar alongside single/multi faceted filters.
 */
export default function ServerToggleFacetedFilter({
  title,
  pressed,
  onPressedChange,
  icon: IconComponent,
  variant = "default",
}: ServerToggleFacetedFilterProps) {
  return (
    <Toggle
      variant="outline"
      size="sm"
      pressed={pressed}
      onPressedChange={onPressedChange}
      className={cn(
        "gap-1.5 text-xs font-normal",
        variant === "inline" && "border-0 shadow-none rounded-none h-full",
        pressed && "bg-primary/10 text-primary border-primary",
      )}
    >
      {IconComponent && <IconComponent className="size-3.5" />}
      {title}
    </Toggle>
  );
}
