import { createTableStore } from "./factory";

export type SellerListFilters = {
  isActive?: boolean;
};

export const useSellersTableStore = createTableStore<SellerListFilters>(
  "sellers",
  {},
  20,
);
