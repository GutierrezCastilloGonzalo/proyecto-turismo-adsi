import { createTableStore } from "./factory";

export type DestinationListFilters = {
  isActive?: boolean;
};

export const useDestinationsTableStore =
  createTableStore<DestinationListFilters>("destinations", {}, 20);
