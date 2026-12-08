"use client";

import { backend } from "@/lib/api";
import { identityLookupQueryOptions } from "@/lib/identity-lookup";

/** Lookup DNI (8 dígitos). Solo corre cuando `enabled` es true (p. ej. click en buscar). */
export function useIdentityLookupByDni(dni: string, enabled: boolean) {
  const normalized = dni.replace(/\D/g, "");
  const canLookup = enabled && normalized.length === 8;

  return backend.useQuery(
    "get",
    "/api/identity-lookup/by-dni/{dni}",
    {
      params: { path: { dni: normalized } },
    },
    {
      ...identityLookupQueryOptions,
      enabled: canLookup,
    },
  );
}
