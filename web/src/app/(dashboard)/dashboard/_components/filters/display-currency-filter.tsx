"use client";

import { ArrowRightLeftIcon } from "lucide-react";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { DISPLAY_CURRENCIES } from "../../_constants/dashboard-filters";
import type { RateSourceKey } from "../../_types/dashboard-filters";
import { ExchangeRatePopover } from "./exchange-rate-popover";

interface DisplayCurrencyFilterProps {
  value: string;
  rateSource: RateSourceKey;
  rateSourceLabel: string;
  manualRate: string;
  onChange: (value: string) => void;
  onRateSourceChange: (source: RateSourceKey) => void;
  onManualRateChange: (rate: string) => void;
}

export function DisplayCurrencyFilter({
  value,
  rateSource,
  rateSourceLabel,
  manualRate,
  onChange,
  onRateSourceChange,
  onManualRateChange,
}: DisplayCurrencyFilterProps) {
  const isConversionActive = value !== "original";

  return (
    <div className="flex items-center gap-1">
      <Select
        items={DISPLAY_CURRENCIES}
        value={value}
        onValueChange={(val) => {
          if (typeof val === "string") onChange(val);
        }}
      >
        <SelectTrigger size="sm" className="h-8 text-xs font-medium">
          <ArrowRightLeftIcon className="text-muted-foreground mr-1 size-3.5" />
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          {DISPLAY_CURRENCIES.map((opt) => (
            <SelectItem key={opt.value} value={opt.value} className="text-xs">
              {opt.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>

      {isConversionActive ? (
        <ExchangeRatePopover
          displayCurrency={value}
          rateSource={rateSource}
          rateSourceLabel={rateSourceLabel}
          manualRate={manualRate}
          onRateSourceChange={onRateSourceChange}
          onManualRateChange={onManualRateChange}
        />
      ) : null}
    </div>
  );
}
