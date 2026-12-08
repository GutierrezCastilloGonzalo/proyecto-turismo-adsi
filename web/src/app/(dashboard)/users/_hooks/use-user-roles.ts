"use client";

import { backend } from "@/lib/api";

export function useUserRoles(accountId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/accounts/{accountId}/roles",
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
