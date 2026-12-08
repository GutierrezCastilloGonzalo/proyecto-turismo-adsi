"use client";

import { CalendarRangeIcon } from "lucide-react";
import { useId } from "react";

import { DatePickerField } from "@/components/ui/date-picker-field";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { PRESET_OPTIONS } from "../../_constants/dashboard-filters";
import type { PresetKey } from "../../_types/dashboard-filters";

interface PeriodFilterProps {
  preset: PresetKey;
  from: string;
  to: string;
  isRangeInvalid?: boolean;
  onPresetChange: (next: PresetKey) => void;
  onFromChange: (val: string) => void;
  onToChange: (val: string) => void;
}

export function PeriodFilter({
  preset,
  from,
  to,
  isRangeInvalid = false,
  onPresetChange,
  onFromChange,
  onToChange,
}: PeriodFilterProps) {
  const fieldId = useId();

  return (
    <div className="flex items-center gap-1.5">
      <Select
        items={PRESET_OPTIONS}
        value={preset}
        onValueChange={(val) => {
          if (typeof val === "string") onPresetChange(val as PresetKey);
        }}
      >
        <SelectTrigger size="sm" className="h-8 text-xs font-medium">
          <CalendarRangeIcon className="text-muted-foreground mr-1 size-3.5" />
          <SelectValue />
        </SelectTrigger>
        <SelectContent>
          {PRESET_OPTIONS.map((opt) => (
            <SelectItem key={opt.value} value={opt.value} className="text-xs">
              {opt.label}
            </SelectItem>
          ))}
        </SelectContent>
      </Select>

      {preset === "custom" ? (
        <div className="flex items-center gap-1">
          <DatePickerField
            id={`${fieldId}-from`}
            value={from}
            onChange={onFromChange}
            placeholder="Desde"
            className="w-28 sm:w-32"
            aria-invalid={isRangeInvalid}
          />
          <span className="text-muted-foreground px-0.5 text-xs">—</span>
          <DatePickerField
            id={`${fieldId}-to`}
            value={to}
            onChange={onToChange}
            placeholder="Hasta"
            className="w-28 sm:w-32"
            aria-invalid={isRangeInvalid}
          />
        </div>
      ) : null}
    </div>
  );
}
