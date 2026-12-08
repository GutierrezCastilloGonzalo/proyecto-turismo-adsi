"use client";

import { Globe2Icon, MapPinIcon, Users2Icon } from "lucide-react";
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
import { useSalesDemographics } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";
import { getCountryName } from "./countries-iso";
import { WorldHeatmap } from "./world-heatmap";

interface CustomerDemographicsCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

export function CustomerDemographicsCard({
  filters,
  className,
}: CustomerDemographicsCardProps) {
  const { data, isLoading } = useSalesDemographics(filters);

  const nationalPct = Number(data?.nationalPercentage ?? 0);
  const internationalPct = Number(data?.internationalPercentage ?? 0);
  const totalCustomers =
    Number(data?.nationalCount ?? 0) + Number(data?.internationalCount ?? 0);

  const topCountries = useMemo(() => {
    return (data?.topNationalities ?? []).map((item) => ({
      ...item,
      countryName: getCountryName(item.country),
      paxCount: Number(item.paxCount ?? 0),
    }));
  }, [data]);

  const maxPaxInRanking = useMemo(() => {
    if (topCountries.length === 0) return 1;
    return Math.max(...topCountries.map((c) => c.paxCount), 1);
  }, [topCountries]);

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between pb-2">
        <div>
          <CardTitle className="text-base font-semibold">
            Clientes y Demografía
          </CardTitle>
          <CardDescription className="text-xs">
            Procedencia de pasajeros y perfil de compradores.
          </CardDescription>
        </div>
        <div className="bg-chart-1/15 text-chart-1 flex size-8 items-center justify-center rounded-md">
          <Globe2Icon className="size-4" />
        </div>
      </CardHeader>

      <CardContent className="flex flex-1 flex-col justify-between gap-3">
        {isLoading ? (
          <div className="space-y-3">
            <Skeleton className="h-44 w-full rounded-lg" />
            <div className="grid grid-cols-2 gap-3">
              <Skeleton className="h-16 w-full" />
              <Skeleton className="h-16 w-full" />
            </div>
          </div>
        ) : totalCustomers === 0 && topCountries.length === 0 ? (
          <div className="border-border/60 bg-muted/20 flex h-48 flex-col items-center justify-center rounded-lg border border-dashed p-4 text-center">
            <Users2Icon className="text-muted-foreground/40 mb-2 size-6" />
            <p className="text-foreground text-xs font-medium">
              Sin datos de clientes ni pasajeros
            </p>
            <p className="text-muted-foreground mt-0.5 text-[11px]">
              No hay reservas con pasajeros en este período.
            </p>
          </div>
        ) : (
          <div className="space-y-3">
            {/* Mapa Mundi Coroplético */}
            <div className="flex flex-col justify-center rounded-lg border border-border/60 bg-muted/10 p-2">
              <div className="mb-0.5 flex items-center justify-between px-1">
                <span className="text-[11px] font-medium text-foreground flex items-center gap-1">
                  <MapPinIcon className="size-3 text-primary" />
                  Mapa de calor
                </span>
                <span className="text-muted-foreground text-[10px]">
                  {topCountries.length}{" "}
                  {topCountries.length === 1 ? "país" : "países"}
                </span>
              </div>
              <WorldHeatmap nationalities={data?.topNationalities ?? []} />
            </div>

            {/* Sub-grid inferior: Métricas y Ranking de Países */}
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 pt-3 border-t border-border/50">
              {/* Columna 1: Tipo de Cliente */}
              <div className="space-y-1.5 flex flex-col justify-between">
                <div className="flex items-center justify-between text-xs">
                  <span className="font-medium text-foreground text-[11px]">
                    Tipo de Cliente
                  </span>
                  <span className="text-muted-foreground text-[10px]">
                    {totalCustomers} clientes
                  </span>
                </div>

                <div className="flex h-2.5 w-full overflow-hidden rounded-full bg-muted">
                  {nationalPct > 0 && (
                    <div
                      className="bg-primary h-full transition-all duration-300"
                      style={{ width: `${nationalPct}%` }}
                      title={`Nacionales: ${nationalPct}%`}
                    />
                  )}
                  {internationalPct > 0 && (
                    <div
                      className="bg-chart-1 h-full transition-all duration-300"
                      style={{ width: `${internationalPct}%` }}
                      title={`Internacionales: ${internationalPct}%`}
                    />
                  )}
                </div>

                <div className="flex items-center justify-between text-[11px]">
                  <span className="text-muted-foreground flex items-center gap-1.5">
                    <span className="bg-primary size-2 rounded-full" />
                    Nacionales: <strong>{nationalPct}%</strong>
                  </span>
                  <span className="text-muted-foreground flex items-center gap-1.5">
                    <span className="bg-chart-1 size-2 rounded-full" />
                    Internacionales: <strong>{internationalPct}%</strong>
                  </span>
                </div>
              </div>

              {/* Columna 2: Fidelización (Nuevos vs Recurrentes) */}
              <div className="border-border/60 bg-muted/20 rounded-md border p-2.5 text-xs flex flex-col justify-between">
                <span className="text-muted-foreground text-[10px] font-medium block">
                  Fidelización de Compradores
                </span>
                <div className="flex items-center justify-between pt-1">
                  <div>
                    <span className="text-muted-foreground text-[10px]">
                      Nuevos
                    </span>
                    <div className="font-mono text-base font-bold text-foreground">
                      {data?.newCustomersCount}
                    </div>
                  </div>
                  <div className="text-right">
                    <span className="text-muted-foreground text-[10px]">
                      Recurrentes
                    </span>
                    <div className="font-mono text-base font-bold text-chart-1">
                      {data?.returningCustomersCount}
                    </div>
                  </div>
                </div>
              </div>

              {/* Columna 3: Top Países por Pasajeros */}
              <div className="space-y-1.5 sm:col-span-2 lg:col-span-1">
                <span className="text-muted-foreground text-[11px] font-medium block">
                  Top Países (Pasajeros)
                </span>
                <div className="space-y-1.5">
                  {topCountries.length === 0 ? (
                    <span className="text-muted-foreground text-[11px] italic">
                      Sin nacionalidades
                    </span>
                  ) : (
                    topCountries.slice(0, 4).map((c) => {
                      const pct = Math.round(
                        (c.paxCount / maxPaxInRanking) * 100,
                      );
                      return (
                        <div key={c.country} className="space-y-0.5">
                          <div className="flex items-center justify-between text-xs">
                            <div className="flex items-center gap-1.5 truncate pr-1">
                              <Badge
                                variant="secondary"
                                className="h-4 px-1 font-mono text-[9px]"
                              >
                                {c.country}
                              </Badge>
                              <span className="text-foreground truncate text-[11px]">
                                {c.countryName}
                              </span>
                            </div>
                            <span className="font-mono font-semibold text-foreground text-[11px] shrink-0">
                              {c.paxCount} Pax
                            </span>
                          </div>
                          <div className="bg-muted/70 h-1 w-full overflow-hidden rounded-full">
                            <div
                              className="bg-chart-1 h-full transition-all duration-300"
                              style={{ width: `${Math.max(pct, 3)}%` }}
                            />
                          </div>
                        </div>
                      );
                    })
                  )}
                </div>
              </div>
            </div>
          </div>
        )}
      </CardContent>
    </Card>
  );
}
