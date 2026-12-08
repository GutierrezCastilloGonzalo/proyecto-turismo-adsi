import { createTableStore } from "./factory";

export type ServiceListFilters = {
  isActive?: boolean;
};

export const useServicesTableStore = createTableStore<ServiceListFilters>(
  "services",
  {},
  20,
);
