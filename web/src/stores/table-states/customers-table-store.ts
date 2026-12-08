import { createTableStore } from "./factory";

export type CustomerListFilters = {
  isActive?: boolean;
};

export const useCustomersTableStore = createTableStore<CustomerListFilters>(
  "customers",
  {},
  20,
);
