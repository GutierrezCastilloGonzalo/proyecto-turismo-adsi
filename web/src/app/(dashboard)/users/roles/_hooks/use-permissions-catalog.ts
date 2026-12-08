"use client";

import { backend } from "@/lib/api";

export function usePermissionsCatalog() {
  return backend.useQuery("get", "/api/permissions");
}
