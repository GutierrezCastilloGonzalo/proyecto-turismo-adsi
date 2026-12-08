import { createTableStore } from "./factory";

export type ExchangeRateListFilters = {
  baseCurrency?: string;
  targetCurrency?: string;
  fromRateDate?: string;
  toRateDate?: string;
  isActive?: boolean;
};

export const useExchangeRatesTableStore =
  createTableStore<ExchangeRateListFilters>("exchange-rates", {}, 20);
