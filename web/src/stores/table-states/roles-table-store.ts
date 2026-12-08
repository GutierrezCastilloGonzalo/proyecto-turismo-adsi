import { createTableStore } from "./factory";

export type RoleListFilters = {
  isActive?: boolean;
};

export const useRolesTableStore = createTableStore<RoleListFilters>(
  "roles",
  {},
  20,
);
