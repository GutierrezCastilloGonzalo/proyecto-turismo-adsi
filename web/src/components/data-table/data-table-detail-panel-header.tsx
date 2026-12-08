"use client";

import { X } from "lucide-react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

interface DataTableDetailPanelHeaderProps {
  title: React.ReactNode;
  subtitle?: React.ReactNode;
  /** Optional action buttons rendered on the right side (before the close button). */
  actions?: React.ReactNode;
  /** Callback to close/collapse the detail panel. */
  onClose: () => void;
  className?: string;
}

export function DataTableDetailPanelHeader({
  title,
  subtitle,
  actions,
  onClose,
  className,
}: DataTableDetailPanelHeaderProps) {
  return (
    <div
      className={cn(
        "sticky top-0 z-10 flex items-center justify-between gap-4 border-b bg-background px-4 py-3",
        className,
      )}
    >
      <div className="min-w-0">
        <h3 className="text-sm font-semibold leading-tight truncate">
          {title}
        </h3>
        {subtitle && (
          <p className="text-xs text-muted-foreground mt-0.5 truncate">
            {subtitle}
          </p>
        )}
      </div>
      <div className="flex items-center gap-2 shrink-0">
        {actions}
        <Button
          variant="ghost"
          size="icon"
          className="size-8"
          onClick={onClose}
        >
          <X className="size-4" />
          <span className="sr-only">Cerrar panel</span>
        </Button>
      </div>
    </div>
  );
}
