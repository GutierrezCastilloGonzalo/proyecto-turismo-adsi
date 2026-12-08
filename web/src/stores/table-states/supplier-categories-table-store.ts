import { createTableStore } from "./factory";

export type SupplierCategoryListFilters = {
  isActive?: boolean;
};

export const useSupplierCategoriesTableStore =
  createTableStore<SupplierCategoryListFilters>("supplier-categories", {}, 20);
