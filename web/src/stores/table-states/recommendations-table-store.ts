import { createTableStore } from "./factory";

export type RecommendationListFilters = {
  isActive?: boolean;
};

export const useRecommendationsTableStore =
  createTableStore<RecommendationListFilters>("recommendations", {}, 20);
