"use client";

import { backend } from "@/lib/api";

export function useTag(tagId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/tags/{tagId}",
    { params: { path: { tagId } } },
    { enabled: Boolean(tagId) && enabled },
  );
}
