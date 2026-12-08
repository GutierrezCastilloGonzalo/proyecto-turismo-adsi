"use client";

import { CoinsIcon } from "lucide-react";
import { useMemo } from "react";
import { Cell, Pie, PieChart } from "recharts";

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
import { useSalesCurrencyDistribution } from "../../../_hooks/use-sales-dashboard";
import type { DashboardFiltersState } from "../../../_types/dashboard-filters";

interface CurrencyDistributionCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

const CURRENCY_COLORS: Record<string, string> = {
  USD: "var(--chart-2)",
  PEN: "var(--chart-1)",
  EUR: "var(--chart-3)",
};

const chartConfig = {
  USD: { label: "Dólares (USD)", color: "var(--chart-2)" },
  PEN: { label: "Soles (PEN)", color: "var(--chart-1)" },
  EUR: { label: "Euros (EUR)", color: "var(--chart-3)" },
} satisfies ChartConfig;

function getCurrencySymbol(code?: string): string {
  if (code === "USD") return "$";
  if (code === "EUR") return "€";
  if (code === "PEN") return "S/";
  return code ? `${code} ` : "";
}

export function CurrencyDistributionCard({
  filters,
  className,
}: CurrencyDistributionCardProps) {
  const { data = [], isLoading } = useSalesCurrencyDistribution(filters);

  const formattedData = useMemo(() => {
    return (data ?? []).map((item, index) => {
      const color =
        CURRENCY_COLORS[item.currency] || `var(--chart-${(index % 5) + 1})`;
      return {
        ...item,
        totalAmount: Number(item.totalAmount ?? 0),
        bookingCount: Number(item.bookingCount ?? 0),
        percentage: Number(item.percentage ?? 0),
        fill: color,
      };
    });
  }, [data]);

  const isConverted = filters.displayCurrency !== "original";

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between p-3.5 pb-1">
        <div>
          <CardTitle className="text-sm font-semibold">
            Monedas de origen
          </CardTitle>
          <CardDescription className="text-[11px]">
            Transacciones por divisa antes de conversión.
          </CardDescription>
        </div>
        <div className="bg-chart-2/15 text-chart-2 flex size-7 items-center justify-center rounded-md">
          <CoinsIcon className="size-3.5" />
        </div>
      </CardHeader>

      <CardContent className="p-3.5 pt-1">
        {isLoading ? (
          <div className="flex h-24 items-center justify-center gap-3">
            <Skeleton className="size-20 rounded-full" />
            <div className="space-y-1.5 flex-1">
              <Skeleton className="h-3 w-full" />
              <Skeleton className="h-3 w-4/5" />
            </div>
          </div>
        ) : formattedData.length === 0 ? (
          <div className="border-border/60 bg-muted/20 flex h-24 flex-col items-center justify-center rounded-lg border border-dashed p-3 text-center">
            <CoinsIcon className="text-muted-foreground/40 mb-1 size-5" />
            <p className="text-foreground text-xs font-medium">Sin ventas</p>
            <p className="text-muted-foreground text-[10px]">
              No hay divisas para este periodo.
            </p>
          </div>
        ) : (
          <div className="flex items-center gap-3">
            {/* Donut compacto al lado izquierdo */}
            <div className="shrink-0 size-22">
              <ChartContainer
                config={chartConfig}
                className="aspect-square size-22"
              >
                <PieChart>
                  <ChartTooltip
                    cursor={false}
                    content={
                      <ChartTooltipContent
                        hideLabel
                        formatter={(_value, _name, item) => {
                          const payload = item?.payload;
                          const sym = getCurrencySymbol(payload?.currency);
                          return (
                            <div className="flex flex-col gap-0.5 text-[11px]">
                              <span className="font-semibold text-foreground">
                                {payload?.currency} ({payload?.percentage}%)
                              </span>
                              <span className="text-muted-foreground">
                                {payload?.bookingCount} res. · {sym}{" "}
                                {Number(payload?.totalAmount).toLocaleString(
                                  "es-PE",
                                  { minimumFractionDigits: 2 },
                                )}
                              </span>
                            </div>
                          );
                        }}
                      />
                    }
                  />
                  <Pie
                    data={formattedData}
                    dataKey="totalAmount"
                    nameKey="currency"
                    innerRadius={26}
                    outerRadius={40}
                    paddingAngle={3}
                  >
                    {formattedData.map((entry, index) => (
                      <Cell key={`cell-${index}`} fill={entry.fill} />
                    ))}
                  </Pie>
                </PieChart>
              </ChartContainer>
            </div>

            {/* Lista detallada de divisas al lado derecho */}
            <div className="flex-1 space-y-1">
              {formattedData.map((item) => {
                const sym = getCurrencySymbol(item.currency);
                return (
                  <div
                    key={item.currency}
                    className="flex items-center justify-between text-xs py-0.5 border-b border-border/40 last:border-b-0"
                  >
                    <div className="flex items-center gap-1.5 min-w-0">
                      <span
                        className="size-2 rounded-full shrink-0"
                        style={{ backgroundColor: item.fill }}
                      />
                      <span className="font-medium text-foreground text-[11px]">
                        {item.currency}
                      </span>
                      <span className="text-muted-foreground text-[10px]">
                        ({item.bookingCount})
                      </span>
                    </div>
                    <div className="flex items-center gap-1.5 font-mono text-[11px]">
                      <span className="text-muted-foreground text-[10px]">
                        {item.percentage}%
                      </span>
                      <span className="font-semibold text-foreground">
                        {sym}{" "}
                        {item.totalAmount.toLocaleString("es-PE", {
                          minimumFractionDigits: 0,
                          maximumFractionDigits: 0,
                        })}
                      </span>
                    </div>
                  </div>
                );
              })}
            </div>
          </div>
        )}

        {isConverted ? (
          <div className="mt-2 bg-muted/40 border-border/50 rounded-md border p-1.5 text-[10px] text-muted-foreground">
            Visualización convertida a{" "}
            <strong className="text-foreground">
              {filters.displayCurrency}
            </strong>
          </div>
        ) : null}
      </CardContent>
    </Card>
  );
}
