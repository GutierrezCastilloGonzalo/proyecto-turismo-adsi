"use client";

import { TrendingUpIcon } from "lucide-react";
import { useMemo } from "react";
import { Area, AreaChart, CartesianGrid, XAxis, YAxis } from "recharts";

import { Badge } from "@/components/ui/badge";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import {
  type ChartConfig,
  ChartContainer,
  ChartTooltip,
  ChartTooltipContent,
} from "@/components/ui/chart";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";
import { useSalesEvolution } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";

interface SalesTrendCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

const chartConfig = {
  totalSales: {
    label: "Ventas",
    color: "var(--primary)",
  },
  bookingCount: {
    label: "Reservas",
    color: "var(--chart-2)",
  },
  paxCount: {
    label: "Pasajeros",
    color: "var(--chart-4)",
  },
} satisfies ChartConfig;

function getCurrencySymbol(code?: string): string {
  if (code === "PEN") return "S/";
  if (code === "EUR") return "€";
  return "$";
}

export function SalesTrendCard({ filters, className }: SalesTrendCardProps) {
  const { data = [], isLoading } = useSalesEvolution(filters);

  // Moneda activa de consolidación para el gráfico y el eje Y
  const activeCurrencyCode = useMemo(() => {
    if (filters.displayCurrency !== "original") {
      return filters.displayCurrency;
    }
    if (filters.saleCurrency !== "all") {
      return filters.saleCurrency;
    }
    return "USD";
  }, [filters.displayCurrency, filters.saleCurrency]);

  const currencySymbol = useMemo(
    () => getCurrencySymbol(activeCurrencyCode),
    [activeCurrencyCode],
  );

  const currencyBadgeLabel = useMemo(() => {
    if (filters.displayCurrency !== "original") {
      return `Eje Y en ${filters.displayCurrency}`;
    }
    if (filters.saleCurrency !== "all") {
      return `Filtro ${filters.saleCurrency}`;
    }
    return "Consolidado en USD";
  }, [filters.displayCurrency, filters.saleCurrency]);

  const formattedData = useMemo(() => {
    return (data ?? []).map((item) => {
      let dateLabel = item.date;
      if (item.date) {
        const parts = item.date.split("-");
        if (parts.length === 3) {
          const d = new Date(
            Number(parts[0]),
            Number(parts[1]) - 1,
            Number(parts[2]),
          );
          dateLabel = d.toLocaleDateString("es-PE", {
            day: "2-digit",
            month: "short",
          });
        }
      }

      return {
        ...item,
        dateLabel,
        totalSales: Number(item.totalSales ?? 0),
        bookingCount: Number(item.bookingCount ?? 0),
        paxCount: Number(item.paxCount ?? 0),
        byCurrency: item.byCurrency ?? [],
      };
    });
  }, [data]);

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between p-3.5 pb-1">
        <div className="space-y-0.5">
          <div className="flex items-center gap-1.5">
            <CardTitle className="text-sm font-semibold">
              Evolución de ventas
            </CardTitle>
            <Badge
              variant="outline"
              className="text-muted-foreground h-4 px-1 font-mono text-[9px]"
            >
              {currencyBadgeLabel}
            </Badge>
          </div>
          <CardDescription className="text-[11px]">
            Ingresos diarios y volumen de reservas confirmadas.
          </CardDescription>
        </div>
        <div className="bg-primary/10 text-primary flex size-7 items-center justify-center rounded-md">
          <TrendingUpIcon className="size-3.5" />
        </div>
      </CardHeader>

      <CardContent className="p-3.5 pt-1">
        {isLoading ? (
          <div className="flex h-36 flex-col justify-end gap-2 pt-2">
            <Skeleton className="h-28 w-full" />
            <div className="flex justify-between">
              <Skeleton className="h-3 w-10" />
              <Skeleton className="h-3 w-10" />
              <Skeleton className="h-3 w-10" />
            </div>
          </div>
        ) : formattedData.length === 0 ? (
          <div className="border-border/60 bg-muted/20 flex h-36 flex-col items-center justify-center rounded-lg border border-dashed p-3 text-center">
            <TrendingUpIcon className="text-muted-foreground/40 mb-1 size-6" />
            <p className="text-foreground text-xs font-medium">
              Sin actividad registrada
            </p>
            <p className="text-muted-foreground mt-0.5 max-w-xs text-[11px]">
              No hay reservas confirmadas en el rango seleccionado.
            </p>
          </div>
        ) : (
          <ChartContainer config={chartConfig} className="h-36 w-full">
            <AreaChart
              data={formattedData}
              margin={{ top: 6, right: 6, left: -20, bottom: 0 }}
            >
              <defs>
                <linearGradient id="fillSales" x1="0" y1="0" x2="0" y2="1">
                  <stop
                    offset="5%"
                    stopColor="var(--primary)"
                    stopOpacity={0.4}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--primary)"
                    stopOpacity={0.0}
                  />
                </linearGradient>
              </defs>
              <CartesianGrid
                strokeDasharray="3 3"
                vertical={false}
                stroke="var(--border)"
              />
              <XAxis
                dataKey="dateLabel"
                tickLine={false}
                axisLine={false}
                tickMargin={4}
                fontSize={10}
              />
              <YAxis
                tickLine={false}
                axisLine={false}
                tickMargin={4}
                fontSize={10}
                tickFormatter={(val) =>
                  `${currencySymbol} ${val >= 1000 ? `${(val / 1000).toFixed(0)}k` : val}`
                }
              />
              <ChartTooltip
                cursor={{ stroke: "var(--border)", strokeWidth: 1 }}
                content={
                  <ChartTooltipContent
                    labelFormatter={(label, payload) => {
                      const item = payload?.[0]?.payload;
                      return item?.date ? `Fecha: ${item.date}` : label;
                    }}
                    formatter={(value, name, item) => {
                      const payload = item?.payload;

                      if (name === "totalSales") {
                        const byCurr = payload?.byCurrency ?? [];
                        const hasMultiple = byCurr.length > 1;

                        return (
                          <div className="flex w-full flex-col gap-1.5 font-mono text-xs">
                            <div className="flex items-center justify-between gap-3">
                              <span className="text-muted-foreground">
                                Total ({activeCurrencyCode}):
                              </span>
                              <span className="text-foreground font-semibold">
                                {currencySymbol}{" "}
                                {Number(value).toLocaleString("es-PE", {
                                  minimumFractionDigits: 2,
                                  maximumFractionDigits: 2,
                                })}
                              </span>
                            </div>

                            {/* Desglose por moneda original si existen varias */}
                            {hasMultiple && (
                              <div className="border-border/60 space-y-0.5 border-t pt-1 text-[11px]">
                                <span className="text-muted-foreground block text-[10px]">
                                  Desglose original:
                                </span>
                                {byCurr.map(
                                  (c: {
                                    currency: string;
                                    amount: number;
                                    bookingCount: number;
                                  }) => (
                                    <div
                                      key={c.currency}
                                      className="flex items-center justify-between text-muted-foreground"
                                    >
                                      <span>
                                        {c.currency} ({c.bookingCount} res.):
                                      </span>
                                      <span className="text-foreground font-medium">
                                        {getCurrencySymbol(c.currency)}{" "}
                                        {Number(c.amount).toLocaleString(
                                          "es-PE",
                                          {
                                            minimumFractionDigits: 2,
                                          },
                                        )}
                                      </span>
                                    </div>
                                  ),
                                )}
                              </div>
                            )}
                          </div>
                        );
                      }
                      if (name === "bookingCount") {
                        return (
                          <div className="flex w-full items-center justify-between gap-2 font-mono text-xs">
                            <span className="text-muted-foreground">
                              Reservas:
                            </span>
                            <span className="text-foreground font-semibold">
                              {value}
                            </span>
                          </div>
                        );
                      }
                      if (name === "paxCount") {
                        return (
                          <div className="flex w-full items-center justify-between gap-2 font-mono text-xs">
                            <span className="text-muted-foreground">
                              Pasajeros:
                            </span>
                            <span className="text-foreground font-semibold">
                              {value} Pax
                            </span>
                          </div>
                        );
                      }
                      return value;
                    }}
                  />
                }
              />
              <Area
                type="monotone"
                dataKey="totalSales"
                stroke="var(--primary)"
                strokeWidth={2}
                fillOpacity={1}
                fill="url(#fillSales)"
              />
            </AreaChart>
          </ChartContainer>
        )}
      </CardContent>
    </Card>
  );
}
