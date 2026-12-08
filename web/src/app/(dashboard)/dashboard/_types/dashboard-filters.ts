export type PresetKey =
  | "today"
  | "yesterday"
  | "last7"
  | "thisMonth"
  | "lastMonth"
  | "thisYear"
  | "custom";

export type ComparisonKey = "previous" | "lastYear" | "none";

export type RateSourceKey = "historical" | "current" | "manual";

export interface DashboardFiltersState {
  preset: PresetKey;
  from: string;
  to: string;
  saleCurrency: string;
  displayCurrency: string;
  rateSource: RateSourceKey;
  manualRate: string;
  comparison: ComparisonKey;
}

export interface DateRange {
  from: string;
  to: string;
}
