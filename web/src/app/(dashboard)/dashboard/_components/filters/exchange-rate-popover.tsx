"use client";

import { CheckIcon, ChevronDownIcon, HistoryIcon, ZapIcon } from "lucide-react";
import { useId, useMemo, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Skeleton } from "@/components/ui/skeleton";
import { backend } from "@/lib/api";
import { RATE_SOURCES } from "../../_constants/dashboard-filters";
import type { RateSourceKey } from "../../_types/dashboard-filters";

interface ExchangeRatePopoverProps {
  displayCurrency: string;
  rateSource: RateSourceKey;
  rateSourceLabel: string;
  manualRate: string;
  onRateSourceChange: (source: RateSourceKey) => void;
  onManualRateChange: (rate: string) => void;
}

export function ExchangeRatePopover({
  displayCurrency,
  rateSource,
  rateSourceLabel,
  manualRate,
  onRateSourceChange,
  onManualRateChange,
}: ExchangeRatePopoverProps) {
  const fieldId = useId();
  const [isOpen, setIsOpen] = useState(false);

  // Consulta la tasa más reciente registrada (USD -> PEN)
  const latestQuery = backend.useQuery(
    "get",
    "/api/pricing/exchange-rates/latest",
    {
      params: {
        query: {
          baseCurrency: "USD",
          targetCurrency: "PEN",
        },
      },
    },
    {
      enabled: isOpen,
    },
  );

  // Consulta el historial de las últimas 5 tasas registradas en el sistema
  const historyQuery = backend.useQuery(
    "get",
    "/api/pricing/exchange-rates",
    {
      params: {
        query: {
          Page: 1,
          PageSize: 5,
          IncludeInactive: false,
        },
      },
    },
    {
      enabled: isOpen,
    },
  );

  const latest = latestQuery.data;
  const recentRates = useMemo(
    () => historyQuery.data?.items ?? [],
    [historyQuery.data?.items],
  );

  const handleSelectPredefinedRate = (
    rateValue: number,
    _mode: "sell" | "buy",
  ) => {
    onRateSourceChange("manual");
    onManualRateChange(rateValue.toFixed(4));
  };

  return (
    <Popover open={isOpen} onOpenChange={setIsOpen}>
      <PopoverTrigger
        render={
          <Button
            variant="outline"
            size="sm"
            className="border-dashed h-8 gap-1 px-2 text-xs font-normal text-muted-foreground hover:text-foreground"
            title="Ajustar tipo de cambio"
          />
        }
      >
        <span className="text-foreground font-medium">TC:</span>
        <span>{rateSourceLabel}</span>
        <ChevronDownIcon className="size-3 opacity-60" />
      </PopoverTrigger>
      <PopoverContent align="start" className="w-80 space-y-3.5 p-3.5">
        <div className="space-y-1">
          <div className="flex items-center justify-between">
            <h4 className="text-foreground text-xs font-semibold leading-none">
              Conversión a {displayCurrency}
            </h4>
            <Badge variant="outline" className="h-4 px-1 text-[10px]">
              USD / PEN
            </Badge>
          </div>
          <p className="text-muted-foreground text-[11px] leading-snug">
            Elige qué tasa aplicar para convertir ventas multimoneda.
          </p>
        </div>

        {/* 1. Selector de fuente */}
        <div className="space-y-1.5">
          <label
            htmlFor={`${fieldId}-rate-source`}
            className="text-muted-foreground text-[11px] font-medium"
          >
            Modo de cálculo
          </label>
          <Select
            items={RATE_SOURCES}
            value={rateSource}
            onValueChange={(val) => {
              if (
                val === "historical" ||
                val === "current" ||
                val === "manual"
              ) {
                onRateSourceChange(val);
              }
            }}
          >
            <SelectTrigger
              id={`${fieldId}-rate-source`}
              size="sm"
              className="h-8 w-full text-xs"
            >
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {RATE_SOURCES.map((source) => (
                <SelectItem
                  key={source.value}
                  value={source.value}
                  className="text-xs"
                >
                  {source.label}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        {/* 2. Banner informativo de Tasa Actual Registrada */}
        {latest ? (
          <div className="bg-muted/40 border-border/60 rounded-md border p-2.5 space-y-1.5">
            <div className="flex items-center justify-between text-[11px]">
              <span className="flex items-center gap-1 font-medium text-foreground">
                <ZapIcon className="size-3 text-primary" /> Tasa actual del
                sistema:
              </span>
              <span className="text-muted-foreground font-mono text-[10px]">
                {latest.rateDate}
              </span>
            </div>
            <div className="flex items-center justify-between text-xs font-mono">
              <span className="text-muted-foreground">
                Compra:{" "}
                <strong className="text-foreground">
                  S/ {Number(latest.buyRate).toFixed(3)}
                </strong>
              </span>
              <span className="text-muted-foreground">
                Venta:{" "}
                <strong className="text-foreground">
                  S/ {Number(latest.sellRate).toFixed(3)}
                </strong>
              </span>
            </div>
            <div className="flex gap-1.5 pt-1">
              <Button
                type="button"
                variant="secondary"
                size="sm"
                className="h-6 flex-1 text-[10px] px-1.5"
                onClick={() =>
                  handleSelectPredefinedRate(Number(latest.sellRate), "sell")
                }
              >
                Usar Venta ({Number(latest.sellRate).toFixed(3)})
              </Button>
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="h-6 flex-1 text-[10px] px-1.5"
                onClick={() =>
                  handleSelectPredefinedRate(Number(latest.buyRate), "buy")
                }
              >
                Usar Compra ({Number(latest.buyRate).toFixed(3)})
              </Button>
            </div>
          </div>
        ) : latestQuery.isLoading ? (
          <Skeleton className="h-16 w-full rounded-md" />
        ) : null}

        {/* 3. Selección entre tasas del historial registrado */}
        <div className="space-y-1.5 pt-1 border-t border-border/50">
          <div className="flex items-center justify-between">
            <label className="text-muted-foreground text-[11px] font-medium flex items-center gap-1">
              <HistoryIcon className="size-3" /> Tasas recientes del sistema
            </label>
          </div>

          {historyQuery.isLoading ? (
            <div className="space-y-1">
              <Skeleton className="h-6 w-full" />
              <Skeleton className="h-6 w-full" />
            </div>
          ) : recentRates.length === 0 ? (
            <p className="text-muted-foreground text-[11px]">
              Sin tasas registradas.
            </p>
          ) : (
            <div className="space-y-1 max-h-36 overflow-y-auto pr-0.5">
              {recentRates.map((item) => {
                const sellNum = Number(item.sellRate);
                const isCurrentManual =
                  rateSource === "manual" &&
                  manualRate &&
                  Math.abs(Number(manualRate) - sellNum) < 0.0001;

                return (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => handleSelectPredefinedRate(sellNum, "sell")}
                    className="flex w-full items-center justify-between rounded px-2 py-1 text-xs hover:bg-muted/80 transition-colors text-left"
                  >
                    <div className="flex items-center gap-1.5">
                      {isCurrentManual ? (
                        <CheckIcon className="size-3 text-primary shrink-0" />
                      ) : (
                        <span className="size-3" />
                      )}
                      <span className="font-mono text-[11px] text-muted-foreground">
                        {item.rateDate}
                      </span>
                      <span className="text-[11px] text-foreground font-medium">
                        {item.baseCurrency}/{item.targetCurrency}
                      </span>
                    </div>
                    <div className="font-mono font-semibold text-foreground text-xs">
                      S/ {sellNum.toFixed(3)}
                    </div>
                  </button>
                );
              })}
            </div>
          )}
        </div>

        {/* 4. Campo de entrada manual personalizada */}
        {rateSource === "manual" && (
          <div className="space-y-1.5 pt-1 border-t border-border/50">
            <div className="flex items-center justify-between">
              <label
                htmlFor={`${fieldId}-manual-rate`}
                className="text-muted-foreground text-[11px] font-medium"
              >
                Tasa manual personalizada
              </label>
              {manualRate && (
                <button
                  type="button"
                  onClick={() => onManualRateChange("")}
                  className="text-muted-foreground hover:text-foreground text-[10px] underline"
                >
                  Limpiar
                </button>
              )}
            </div>
            <Input
              id={`${fieldId}-manual-rate`}
              type="number"
              inputMode="decimal"
              step="0.0001"
              placeholder="Ej: 3.7500"
              value={manualRate}
              onChange={(e) => onManualRateChange(e.target.value)}
              className="h-8 text-xs font-mono"
            />
          </div>
        )}
      </PopoverContent>
    </Popover>
  );
}
