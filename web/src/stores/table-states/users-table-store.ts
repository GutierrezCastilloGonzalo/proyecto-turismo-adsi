import { createTableStore } from "./factory";

export type UserListFilters = {
  isActive?: boolean;
};

export const useUsersTableStore = createTableStore<UserListFilters>(
  "users",
  {},
  20,
);
