import { createTableStore } from "./factory";

export type TourCategoryListFilters = {
  isActive?: boolean;
};

export const useTourCategoriesTableStore =
  createTableStore<TourCategoryListFilters>("tour-categories", {}, 20);
