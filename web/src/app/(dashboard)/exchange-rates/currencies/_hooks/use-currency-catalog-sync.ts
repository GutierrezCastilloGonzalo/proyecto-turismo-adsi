"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

export function useCurrencyCatalogSyncStatus(enabled = true) {
  return backend.useQuery(
    "get",
    "/api/currencies/sync/status",
    {},
    { enabled },
  );
}

export function useCurrencyCatalogSyncRuns(page: number, pageSize: number) {
  return backend.useQuery("get", "/api/currencies/sync/runs", {
    params: { query: { Page: page, PageSize: pageSize } },
  });
}

export function useCurrencyCatalogSyncPreview() {
  const mutation = backend.useMutation("post", "/api/currencies/sync/preview", {
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(
        err?.message || "No se pudo previsualizar la sincronización.",
      );
    },
  });

  return { preview: mutation.mutateAsync, ...mutation };
}

export function useCurrencyCatalogSyncApply() {
  const mutation = backend.useMutation("post", "/api/currencies/sync", {
    meta: {
      invalidates: [
        "/api/currencies",
        "/api/currencies/sync/status",
        "/api/currencies/sync/runs",
      ],
    },
    onError: (error) => {
      const err = error as unknown as FetchErrorResponse;
      toast.error(err?.message || "No se pudo aplicar la sincronización.");
    },
  });

  return { apply: mutation.mutateAsync, ...mutation };
}
