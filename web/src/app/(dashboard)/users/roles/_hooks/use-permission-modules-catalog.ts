"use client";

import { backend } from "@/lib/api";

export function usePermissionModulesCatalog() {
  return backend.useQuery("get", "/api/permissions/modules");
}
