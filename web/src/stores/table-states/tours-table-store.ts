import { createTableStore } from "./factory";

export type TourListFilters = {
  isActive?: boolean;
};

export const useToursTableStore = createTableStore<TourListFilters>(
  "tours",
  {},
  20,
);
