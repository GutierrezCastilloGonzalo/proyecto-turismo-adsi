"use client";

import { ScaleIcon } from "lucide-react";

import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { COMPARISON_OPTIONS } from "../../_constants/dashboard-filters";
import type { ComparisonKey } from "../../_types/dashboard-filters";

interface ComparisonFilterProps {
  value: ComparisonKey;
  onChange: (value: ComparisonKey) => void;
}

export function ComparisonFilter({ value, onChange }: ComparisonFilterProps) {
  return (
    <Select
      items={COMPARISON_OPTIONS}
      value={value}
      onValueChange={(val) => {
        if (val === "previous" || val === "lastYear" || val === "none") {
          onChange(val);
        }
      }}
    >
      <SelectTrigger size="sm" className="h-8 text-xs font-medium">
        <ScaleIcon className="text-muted-foreground mr-1 size-3.5" />
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        {COMPARISON_OPTIONS.map((opt) => (
          <SelectItem key={opt.value} value={opt.value} className="text-xs">
            {opt.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  );
}
