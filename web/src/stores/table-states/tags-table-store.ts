import { createTableStore } from "./factory";

export type TagListFilters = {
  isActive?: boolean;
};

export const useTagsTableStore = createTableStore<TagListFilters>(
  "tags",
  {},
  20,
);
