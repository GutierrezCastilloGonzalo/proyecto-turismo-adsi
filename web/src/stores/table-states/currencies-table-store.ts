import { createTableStore } from "./factory";

export type CurrencyListFilters = {
  isActive?: boolean;
};

export const useCurrenciesTableStore = createTableStore<CurrencyListFilters>(
  "currencies",
  {},
  20,
);
