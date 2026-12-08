"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useRef } from "react";

import { backend } from "@/lib/api";

import type {
  EmailDeliveryQueryState,
  EmailDeliveryStatus,
} from "../_types/email-deliveries.types";

const PAGE_SIZE = 25;

export function useEmailDeliveryList(
  state: EmailDeliveryQueryState,
  enabled = true,
) {
  const statusFilter = getStatusFilter(state.view);
  const query = backend.useInfiniteQuery(
    "get",
    "/api/email-deliveries",
    {
      _infinite: true,
      params: {
        query: {
          PageSize: PAGE_SIZE,
          Search:
            state.search && state.search.length >= 3 ? state.search : undefined,
          MessageTypeCodes: state.type ? [state.type] : undefined,
          Statuses: statusFilter,
          AttentionOnly: state.view === "attention" ? true : undefined,
          SortBy: ["createdAt"],
          SortDir: ["Desc"],
        },
      },
    },
    {
      enabled,
      pageParamName: "Page",
      initialPageParam: 1,
      getNextPageParam: (lastPage) => {
        if (!lastPage?.hasNext) return undefined;
        return Number(lastPage.page ?? 1) + 1;
      },
    },
  );

  const hasNextPageRef = useRef(false);
  const isFetchingNextPageRef = useRef(false);
  hasNextPageRef.current = Boolean(query.hasNextPage);
  isFetchingNextPageRef.current = query.isFetchingNextPage;

  const fetchNextPage = useCallback(() => {
    if (hasNextPageRef.current && !isFetchingNextPageRef.current) {
      void query.fetchNextPage();
    }
  }, [query.fetchNextPage]);

  return {
    query,
    items: query.data?.pages.flatMap((page) => page?.items ?? []) ?? [],
    fetchNextPage,
    isLoading: query.isLoading,
    isError: query.isError,
    isFetchingNextPage: query.isFetchingNextPage,
    refetch: query.refetch,
  };
}

export function useEmailDeliveryInboxSummary(enabled = true) {
  return backend.useQuery(
    "get",
    "/api/email-deliveries/inbox-summary",
    undefined,
    {
      enabled,
      refetchOnWindowFocus: true,
      staleTime: 30_000,
    },
  );
}

export function useEmailDeliveryDetail(
  deliveryId: string | undefined,
  enabled = true,
  includePreview = false,
) {
  return backend.useQuery(
    "get",
    "/api/email-deliveries/{id}",
    {
      params: {
        path: { id: deliveryId ?? "" },
        query: includePreview ? { includePreview: true } : undefined,
      },
    },
    { enabled: enabled && Boolean(deliveryId) },
  );
}

export function useEmailDeliveryRetry() {
  const queryClient = useQueryClient();

  return backend.useMutation("post", "/api/email-deliveries/{id}/retry", {
    onSuccess: async () => {
      await queryClient.invalidateQueries({
        predicate: (query) => isEmailDeliveryQuery(query.queryKey),
      });
    },
  });
}

function getStatusFilter(
  view: EmailDeliveryQueryState["view"],
): EmailDeliveryStatus[] | undefined {
  if (view === "in-progress") return ["Pending", "Sending", "RetryScheduled"];
  if (view === "completed") return ["Sent", "Skipped"];
  return undefined;
}

function isEmailDeliveryQuery(queryKey: readonly unknown[]): boolean {
  return queryKey.some(
    (part) =>
      typeof part === "string" && part.includes("/api/email-deliveries"),
  );
}
