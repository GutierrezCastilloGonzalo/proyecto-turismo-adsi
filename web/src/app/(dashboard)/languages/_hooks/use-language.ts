"use client";

import { backend } from "@/lib/api";

export function useLanguage(languageId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/languages/{languageId}",
    {
      params: {
        path: { languageId },
      },
    },
    {
      enabled: Boolean(languageId) && enabled,
    },
  );
}
