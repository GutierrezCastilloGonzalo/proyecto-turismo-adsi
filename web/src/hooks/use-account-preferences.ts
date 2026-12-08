"use client";

import { useQueryClient } from "@tanstack/react-query";
import { backend } from "@/lib/api";
import type { components } from "@/lib/api-types";

export type AccountPreferences =
  components["schemas"]["AccountPreferencesResponse"];

// `init: undefined` en `backend.useQuery` registra la clave sin 3er elemento `{}`.
const PREFERENCES_QUERY_KEY = ["get", "/api/auth/preferences"] as const;

export function useAccountPreferences() {
  const queryClient = useQueryClient();

  const query = backend.useQuery("get", "/api/auth/preferences", undefined, {
    staleTime: 1000 * 60 * 5, // 5 min
  });

  function optimisticHandlers<TVariables>(
    patch: (vars: TVariables) => Partial<AccountPreferences>,
  ) {
    return {
      onMutate: async (vars: TVariables) => {
        await queryClient.cancelQueries({ queryKey: PREFERENCES_QUERY_KEY });

        const previous = queryClient.getQueryData<AccountPreferences>(
          PREFERENCES_QUERY_KEY,
        );

        if (previous) {
          queryClient.setQueryData<AccountPreferences>(PREFERENCES_QUERY_KEY, {
            ...previous,
            ...patch(vars),
          });
        }

        return { previous };
      },
      onError: (
        _err: unknown,
        _vars: TVariables,
        context: { previous?: AccountPreferences } | undefined,
      ) => {
        if (context?.previous) {
          queryClient.setQueryData(PREFERENCES_QUERY_KEY, context.previous);
        }
      },
      onSettled: () => {
        queryClient.invalidateQueries({ queryKey: PREFERENCES_QUERY_KEY });
      },
    };
  }

  const updateLauncherOrderMutation = backend.useMutation(
    "put",
    "/api/auth/preferences/launcher-order",
    optimisticHandlers<{ body: { launcherAppOrder: string[] } }>(
      ({ body }) => ({
        launcherAppOrder: body.launcherAppOrder,
      }),
    ),
  );

  const updateDockPinsMutation = backend.useMutation(
    "put",
    "/api/auth/preferences/dock-pins",
    optimisticHandlers<{ body: { pinnedDockAppIds: string[] } }>(
      ({ body }) => ({
        pinnedDockAppIds: body.pinnedDockAppIds,
      }),
    ),
  );

  const updateThemeMutation = backend.useMutation(
    "put",
    "/api/auth/preferences/theme",
    optimisticHandlers<{ body: { theme: string } }>(({ body }) => ({
      theme: body.theme,
    })),
  );

  const updateDockVisibilityMutation = backend.useMutation(
    "put",
    "/api/auth/preferences/dock-visibility",
    optimisticHandlers<{ body: { isDockVisible: boolean } }>(({ body }) => ({
      isDockVisible: body.isDockVisible,
    })),
  );

  const updateDockTransparencyMutation = backend.useMutation(
    "put",
    "/api/auth/preferences/dock-transparency",
    optimisticHandlers<{ body: { dockTransparency: number } }>(({ body }) => ({
      dockTransparency: body.dockTransparency,
    })),
  );

  return {
    preferences: query.data,
    isLoading: query.isLoading,
    updateLauncherOrder: (launcherAppOrder: string[]) =>
      updateLauncherOrderMutation.mutateAsync({ body: { launcherAppOrder } }),
    updateDockPins: (pinnedDockAppIds: string[]) =>
      updateDockPinsMutation.mutateAsync({ body: { pinnedDockAppIds } }),
    updateTheme: (theme: string) =>
      updateThemeMutation.mutateAsync({ body: { theme } }),
    updateDockVisibility: (isDockVisible: boolean) =>
      updateDockVisibilityMutation.mutateAsync({ body: { isDockVisible } }),
    updateDockTransparency: (dockTransparency: number) =>
      updateDockTransparencyMutation.mutateAsync({
        body: { dockTransparency: Math.round(Number(dockTransparency)) },
      }),
    isUpdatingPins: updateDockPinsMutation.isPending,
    isUpdatingTheme: updateThemeMutation.isPending,
    isUpdatingDockVisibility: updateDockVisibilityMutation.isPending,
    isUpdatingDockTransparency: updateDockTransparencyMutation.isPending,
  };
}
