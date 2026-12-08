"use client";

import { backend } from "@/lib/api";

export function useRole(roleId: string, enabled = true) {
  return backend.useQuery(
    "get",
    "/api/roles/{roleId}",
    {
      params: {
        path: { roleId },
      },
    },
    {
      enabled: Boolean(roleId) && enabled,
    },
  );
}
