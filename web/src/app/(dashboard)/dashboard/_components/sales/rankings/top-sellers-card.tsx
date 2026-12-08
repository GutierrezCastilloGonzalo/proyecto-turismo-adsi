"use client";

import { AwardIcon, UserCheckIcon } from "lucide-react";
import { useMemo } from "react";

import { Avatar, AvatarFallback } from "@/components/ui/avatar";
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
import { useSalesSellers } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";

interface TopSellersCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

function getInitials(name: string): string {
  const parts = name.trim().split(" ");
  if (parts.length >= 2) {
    return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
  }
  return name.slice(0, 2).toUpperCase();
}

function getCurrencySymbol(code?: string): string {
  if (code === "PEN") return "S/";
  if (code === "EUR") return "€";
  return "$";
}

export function TopSellersCard({ filters, className }: TopSellersCardProps) {
  const { data = [], isLoading } = useSalesSellers(filters);

  const currencySymbol = useMemo(() => {
    if (filters.displayCurrency !== "original") {
      return getCurrencySymbol(filters.displayCurrency);
    }
    if (filters.saleCurrency !== "all") {
      return getCurrencySymbol(filters.saleCurrency);
    }
    return "$";
  }, [filters.displayCurrency, filters.saleCurrency]);

  const maxSales = useMemo(() => {
    if (!data || data.length === 0) return 1;
    return Math.max(...data.map((s) => Number(s.totalSales ?? 0)), 1);
  }, [data]);

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between p-3.5 pb-1">
        <div>
          <CardTitle className="text-sm font-semibold">
            Rendimiento por Asesor
          </CardTitle>
          <CardDescription className="text-[11px]">
            Cotizaciones, conversión y ventas cerradas por ejecutivo.
          </CardDescription>
        </div>
        <div className="bg-chart-1/15 text-chart-1 flex size-7 items-center justify-center rounded-md">
          <AwardIcon className="size-3.5" />
        </div>
      </CardHeader>

      <CardContent className="p-3.5 pt-1">
        {isLoading ? (
          <div className="space-y-2 py-1">
            {[1, 2, 3].map((i) => (
              <div key={i} className="flex items-center gap-2">
                <Skeleton className="size-6 rounded-full" />
                <div className="flex-1 space-y-1">
                  <Skeleton className="h-3 w-28" />
                  <Skeleton className="h-2.5 w-36" />
                </div>
                <Skeleton className="h-4 w-14" />
              </div>
            ))}
          </div>
        ) : data.length === 0 ? (
          <div className="border-border/60 bg-muted/20 flex h-28 flex-col items-center justify-center rounded-lg border border-dashed p-3 text-center">
            <UserCheckIcon className="text-muted-foreground/40 mb-1 size-5" />
            <p className="text-foreground text-xs font-medium">
              Sin asesores activos
            </p>
            <p className="text-muted-foreground text-[10px]">
              No se registraron ventas en este período.
            </p>
          </div>
        ) : (
          <div className="space-y-2">
            {data.slice(0, 3).map((seller, index) => {
              const sales = Number(seller.totalSales ?? 0);
              const percentage = Math.min(
                Math.round((sales / maxSales) * 100),
                100,
              );
              const conversion = Number(seller.conversionRate ?? 0);

              return (
                <div key={seller.sellerId} className="space-y-1">
                  <div className="flex items-center justify-between text-xs">
                    <div className="flex items-center gap-2 min-w-0">
                      <div className="relative shrink-0">
                        <Avatar className="size-6">
                          <AvatarFallback className="bg-muted text-foreground text-[10px] font-semibold">
                            {getInitials(seller.sellerName)}
                          </AvatarFallback>
                        </Avatar>
                        {index === 0 && sales > 0 && (
                          <span className="absolute -bottom-1 -right-1 flex size-3.5 items-center justify-center rounded-full bg-primary text-[8px] font-bold text-primary-foreground shadow-xs">
                            1
                          </span>
                        )}
                      </div>
                      <div className="min-w-0">
                        <div className="flex items-center gap-1.5 truncate">
                          <span className="font-medium text-foreground text-[11px] truncate">
                            {seller.sellerName}
                          </span>
                          <Badge
                            variant="secondary"
                            className="h-3.5 px-1 text-[9px] font-normal shrink-0"
                          >
                            {conversion}% conv.
                          </Badge>
                        </div>
                        <span className="text-muted-foreground text-[10px] block">
                          {seller.confirmedBookings} cerradas ·{" "}
                          {seller.totalPax} Pax
                        </span>
                      </div>
                    </div>

                    <div className="text-right shrink-0 font-mono text-[11px] font-semibold text-foreground">
                      {currencySymbol}{" "}
                      {sales.toLocaleString("es-PE", {
                        minimumFractionDigits: 0,
                        maximumFractionDigits: 0,
                      })}
                    </div>
                  </div>

                  {/* Barra de progreso relativa al líder */}
                  <div className="bg-muted/70 h-1 w-full overflow-hidden rounded-full">
                    <div
                      className="bg-primary h-full transition-all duration-300"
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
