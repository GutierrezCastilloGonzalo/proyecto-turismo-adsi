"use client";

import { backend } from "@/lib/api";

export function useSupplierCategory(
  supplierCategoryId: string,
  enabled = true,
) {
  return backend.useQuery(
    "get",
    "/api/supplier-categories/{supplierCategoryId}",
    {
      params: { path: { supplierCategoryId } },
    },
    {
      enabled: Boolean(supplierCategoryId) && enabled,
    },
  );
}
