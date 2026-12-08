"use client";

import { UsersIcon } from "lucide-react";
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

interface PaxEvolutionCardProps {
  filters: DashboardFiltersState;
  className?: string;
}

const chartConfig = {
  paxCount: {
    label: "Pasajeros",
    color: "var(--chart-1)",
  },
} satisfies ChartConfig;

export function PaxEvolutionCard({
  filters,
  className,
}: PaxEvolutionCardProps) {
  const { data = [], isLoading } = useSalesEvolution(filters);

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
        paxCount: Number(item.paxCount ?? 0),
      };
    });
  }, [data]);

  return (
    <Card className={cn("flex flex-col", className)}>
      <CardHeader className="flex flex-row items-center justify-between p-3.5 pb-1">
        <div className="space-y-0.5">
          <div className="flex items-center gap-1.5">
            <CardTitle className="text-sm font-semibold">
              Evolución de pasajeros
            </CardTitle>
            <Badge
              variant="outline"
              className="text-muted-foreground h-4 px-1 font-mono text-[9px]"
            >
              Filtros aplicados
            </Badge>
          </div>
          <CardDescription className="text-[11px]">
            Pasajeros diarios confirmados en el rango seleccionado.
          </CardDescription>
        </div>
        <div className="bg-chart-1/10 text-chart-1 flex size-7 items-center justify-center rounded-md">
          <UsersIcon className="size-3.5" />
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
            <UsersIcon className="text-muted-foreground/40 mb-1 size-6" />
            <p className="text-foreground text-xs font-medium">
              Sin actividad de pasajeros
            </p>
            <p className="text-muted-foreground mt-0.5 max-w-xs text-[11px]">
              No hay pasajeros registrados en el rango seleccionado.
            </p>
          </div>
        ) : (
          <ChartContainer config={chartConfig} className="h-36 w-full">
            <AreaChart
              data={formattedData}
              margin={{ top: 6, right: 6, left: -20, bottom: 0 }}
            >
              <defs>
                <linearGradient id="fillPax" x1="0" y1="0" x2="0" y2="1">
                  <stop
                    offset="5%"
                    stopColor="var(--chart-1)"
                    stopOpacity={0.4}
                  />
                  <stop
                    offset="95%"
                    stopColor="var(--chart-1)"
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
              />
              <ChartTooltip
                cursor={{ stroke: "var(--border)", strokeWidth: 1 }}
                content={
                  <ChartTooltipContent
                    labelFormatter={(label, payload) => {
                      const item = payload?.[0]?.payload;
                      return item?.date ? `Fecha: ${item.date}` : label;
                    }}
                    formatter={(value) => {
                      return `${value} Pax`;
                    }}
                  />
                }
              />
              <Area
                type="monotone"
                dataKey="paxCount"
                stroke="var(--chart-1)"
                strokeWidth={2}
                fillOpacity={1}
                fill="url(#fillPax)"
              />
            </AreaChart>
          </ChartContainer>
        )}
      </CardContent>
    </Card>
  );
}
