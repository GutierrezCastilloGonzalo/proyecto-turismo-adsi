import { createTableStore } from "./factory";

export type LanguageListFilters = {
  isActive?: boolean;
};

export const useLanguagesTableStore = createTableStore<LanguageListFilters>(
  "languages",
  {},
  20,
);
