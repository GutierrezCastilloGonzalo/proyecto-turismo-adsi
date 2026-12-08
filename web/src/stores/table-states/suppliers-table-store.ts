import { createTableStore } from "./factory";

export type SupplierListFilters = {
  isActive?: boolean;
  categoryId?: string;
};

export const useSuppliersTableStore = createTableStore<SupplierListFilters>(
  "suppliers",
  {},
  20,
);
