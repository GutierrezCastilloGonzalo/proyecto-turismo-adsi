"use client";

import { CoinsIcon } from "lucide-react";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { SALE_CURRENCIES } from "../../_constants/dashboard-filters";

interface SaleCurrencyFilterProps {
  value: string;
  onChange: (value: string) => void;
}

export function SaleCurrencyFilter({
  value,
  onChange,
}: SaleCurrencyFilterProps) {
  return (
    <Select
      items={SALE_CURRENCIES}
      value={value}
      onValueChange={(val) => {
        if (typeof val === "string") onChange(val);
      }}
    >
      <SelectTrigger size="sm" className="h-8 text-xs font-medium">
        <CoinsIcon className="text-muted-foreground mr-1 size-3.5" />
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        {SALE_CURRENCIES.map((opt) => (
          <SelectItem key={opt.value} value={opt.value} className="text-xs">
            {opt.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
