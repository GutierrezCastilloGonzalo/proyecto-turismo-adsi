"use client";

import { ArrowDownRightIcon, ArrowUpRightIcon } from "lucide-react";
import type { ElementType, ReactNode } from "react";

import { Card } from "@/components/ui/card";
import { cn } from "@/lib/utils";

interface KpiCardProps {
  title: string;
  icon: ElementType;
  iconClassName?: string;
  iconBgClassName?: string;
  value: ReactNode;
  subtitle?: ReactNode;
  isLoading?: boolean;
  variation?: {
    percentage: number;
    comparisonLabel?: string | null;
  } | null;
  className?: string;
}

export function KpiCard({
  title,
  icon: Icon,
  iconClassName = "text-primary",
  iconBgClassName = "bg-primary/10",
  value,
  subtitle,
  isLoading = false,
  variation,
  className,
}: KpiCardProps) {
  const isPositive = (variation?.percentage ?? 0) >= 0;

  return (
    <Card
      className={cn("flex flex-col justify-between gap-2 p-3.5", className)}
    >
      <div className="flex items-center justify-between gap-1.5">
        <span className="text-muted-foreground text-xs font-medium leading-tight">
          {title}
        </span>
        <div
          className={cn(
            "flex size-7 shrink-0 items-center justify-center rounded-md",
            iconBgClassName,
            iconClassName,
          )}
        >
          <Icon className="size-3.5" />
        </div>
      </div>

      <div className="my-0.5">
        {isLoading ? (
          <div className="space-y-1.5 py-0.5">
            <div className="bg-muted h-6 w-24 animate-pulse rounded" />
          </div>
        ) : typeof value === "string" ? (
          <div className="font-heading text-xl font-bold tracking-tight">
            {value}
          </div>
        ) : (
          value
        )}
      </div>

      {subtitle && !isLoading && (
        <div className="text-muted-foreground text-[11px] leading-tight truncate">
          {subtitle}
        </div>
      )}

      {isLoading ? (
        <div className="bg-muted mt-0.5 h-3 w-16 animate-pulse rounded" />
      ) : variation?.comparisonLabel ? (
        <div className="text-muted-foreground flex items-center gap-1.5 text-[11px]">
          <span
            className={cn(
              "flex items-center font-medium shrink-0",
              isPositive ? "text-primary" : "text-destructive",
            )}
          >
            {isPositive ? (
              <ArrowUpRightIcon className="size-3" />
            ) : (
              <ArrowDownRightIcon className="size-3" />
            )}
            {isPositive
              ? `+${variation.percentage}%`
              : `${variation.percentage}%`}
          </span>
          <span className="truncate">{variation.comparisonLabel}</span>
        </div>
      ) : (
        <div className="text-muted-foreground text-[11px]">Sin variación</div>
      )}
    </Card>
  );
}
