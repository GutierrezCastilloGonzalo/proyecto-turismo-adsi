"use client";

import { backend } from "@/lib/api";

/** Asesor ligado a la cuenta autenticada, si tiene uno — usado para autoseleccionar "quién vende". */
export function useMySeller(enabled = true) {
  return backend.useQuery("get", "/api/sellers/me", {
    enabled,
    retry: false,
  });
}
