"use client";

import { CompassIcon, SparklesIcon } from "lucide-react";
import { useMemo } from "react";

import { Badge } from "@/components/ui/badge";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";
import { useSalesTopTours } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";

interface TopToursCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

function getCurrencySymbol(code?: string): string {
  if (code === "PEN") return "S/";
  if (code === "EUR") return "€";
  return "$";
}

export function TopToursCard({ filters, className }: TopToursCardProps) {
  const { data = [], isLoading } = useSalesTopTours(filters);

  const maxRevenue = useMemo(() => {
    if (!data || data.length === 0) return 1;
    return Math.max(...data.map((t) => Number(t.totalRevenue ?? 0)), 1);
  }, [data]);

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between p-3.5 pb-1">
        <div>
          <CardTitle className="text-sm font-semibold">
            Tours más demandados
          </CardTitle>
          <CardDescription className="text-[11px]">
            Experiencias con mayor facturación y pasajeros.
          </CardDescription>
        </div>
        <div className="bg-chart-2/15 text-chart-2 flex size-7 items-center justify-center rounded-md">
          <CompassIcon className="size-3.5" />
        </div>
      </CardHeader>

      <CardContent className="p-3.5 pt-1">
        {isLoading ? (
          <div className="space-y-2 py-1">
            {[1, 2, 3].map((i) => (
              <div key={i} className="space-y-1">
                <div className="flex justify-between">
                  <Skeleton className="h-3 w-36" />
                  <Skeleton className="h-3 w-14" />
                </div>
                <Skeleton className="h-1.5 w-full" />
              </div>
            ))}
          </div>
        ) : data.length === 0 ? (
          <div className="border-border/60 bg-muted/20 flex h-28 flex-col items-center justify-center rounded-lg border border-dashed p-3 text-center">
            <CompassIcon className="text-muted-foreground/40 mb-1 size-5" />
            <p className="text-foreground text-xs font-medium">
              Sin tours registrados
            </p>
            <p className="text-muted-foreground text-[10px]">
              No hay tours confirmados en este periodo.
            </p>
          </div>
        ) : (
          <div className="space-y-2">
            {data.slice(0, 3).map((tour, index) => {
              const revenue = Number(tour.totalRevenue ?? 0);
              const percentage = Math.min(
                Math.round((revenue / maxRevenue) * 100),
                100,
              );
              const sym = getCurrencySymbol(tour.currency);
              const isCustomized = Number(tour.customizedCount ?? 0) > 0;

              return (
                <div key={tour.tourId} className="space-y-1">
                  <div className="flex items-center justify-between text-xs">
                    <div className="min-w-0 pr-2">
                      <div className="flex items-center gap-1.5 truncate">
                        <span className="text-muted-foreground font-mono text-[10px]">
                          #{index + 1}
                        </span>
                        <span className="font-medium text-foreground text-[11px] truncate">
                          {tour.tourName}
                        </span>
                        {isCustomized && (
                          <Badge
                            variant="outline"
                            className="text-primary border-primary/30 h-3.5 gap-0.5 px-1 text-[8px]"
                          >
                            <SparklesIcon className="size-2" />A medida
                          </Badge>
                        )}
                      </div>
                      <span className="text-muted-foreground text-[10px]">
                        {tour.bookingCount} res. · {tour.totalPax} Pax
                      </span>
                    </div>

                    <div className="text-right shrink-0">
                      <span className="font-mono text-[11px] font-semibold text-foreground">
                        {sym}{" "}
                        {revenue.toLocaleString("es-PE", {
                          minimumFractionDigits: 0,
                          maximumFractionDigits: 0,
                        })}
                      </span>
                    </div>
                  </div>

                  <div className="bg-muted/70 h-1 w-full overflow-hidden rounded-full">
                    <div
                      className="bg-chart-2 h-full transition-all duration-300"
                      style={{ width: `${Math.max(percentage, 2)}%` }}
                    />
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </CardContent>
    </Card>
  );
}
