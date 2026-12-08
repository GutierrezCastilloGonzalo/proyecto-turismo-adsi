"use client";

import { keepPreviousData, useInfiniteQuery } from "@tanstack/react-query";

import { backendFetch } from "@/lib/api";
import type { RoleDto } from "../_types/user";

const PAGE_SIZE = 20;

type UseActiveRolesOptions = {
  search?: string;
  enabled?: boolean;
};

/**
 * Roles activos paginados (server-side Search + páginas).
 * No asume un tope fijo de roles: usa infinite query.
 */
export function useActiveRoles({
  search = "",
  enabled = true,
}: UseActiveRolesOptions = {}) {
  const normalizedSearch = search.trim();

  const query = useInfiniteQuery({
    queryKey: ["roles", "active-picker", normalizedSearch, PAGE_SIZE] as const,
    enabled,
    initialPageParam: 1,
    placeholderData: keepPreviousData,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET("/api/roles", {
        params: {
          query: {
            Page: pageParam,
            PageSize: PAGE_SIZE,
            Search: normalizedSearch || undefined,
            IsActive: true,
            IncludeInactive: false,
          },
        },
      });

      if (error || !data) {
        const message =
          typeof error === "object" &&
          error !== null &&
          "message" in error &&
          typeof (error as { message?: unknown }).message === "string"
            ? (error as { message: string }).message
            : "No se pudieron cargar los roles";
        throw new Error(message);
      }

      return data;
    },
    getNextPageParam: (lastPage) => {
      if (!lastPage.hasNext) return undefined;
      const page = Number(lastPage.page ?? 1);
      return Number.isFinite(page) ? page + 1 : undefined;
    },
  });

  const roles: RoleDto[] =
    query.data?.pages.flatMap((page) => page.items ?? []) ?? [];

  return {
    roles,
    isLoading: query.isLoading,
    isFetching: query.isFetching,
    isFetchingNextPage: query.isFetchingNextPage,
    isError: query.isError,
    hasNextPage: Boolean(query.hasNextPage),
    fetchNextPage: query.fetchNextPage,
    refetch: query.refetch,
    total: Number(query.data?.pages[0]?.total ?? roles.length),
  };
}
