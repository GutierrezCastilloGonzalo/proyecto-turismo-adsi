"use client";

import { backend } from "@/lib/api";

export function useUser(accountId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/accounts/{accountId}",
    {
      params: {
        path: { accountId },
      },
    },
    {
      enabled: Boolean(accountId) && enabled,
    },
  );
}
