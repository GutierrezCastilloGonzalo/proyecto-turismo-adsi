import { createTableStore } from "./factory";

export type IncidentListFilters = {
  status?: string;
};

export const useIncidentsTableStore = createTableStore<IncidentListFilters>(
  "incidents",
  {},
  20,
);
