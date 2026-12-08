"use client";

import { backend } from "@/lib/api";
import { identityLookupQueryOptions } from "@/lib/identity-lookup";

/** Lookup RUC (11 dígitos). Solo corre cuando `enabled` es true. */
export function useIdentityLookupByRuc(ruc: string, enabled: boolean) {
  const normalized = ruc.replace(/\D/g, "");
  const canLookup = enabled && normalized.length === 11;

  return backend.useQuery(
    "get",
    "/api/identity-lookup/by-ruc/{ruc}",
    {
      params: { path: { ruc: normalized } },
    },
    {
      ...identityLookupQueryOptions,
      enabled: canLookup,
    },
  );
}
