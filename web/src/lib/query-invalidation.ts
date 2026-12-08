import type { Mutation, QueryClient } from "@tanstack/react-query";

import type { ApiPath } from "@/lib/api";

declare module "@tanstack/react-query" {
  interface Register {
    mutationMeta: {
      /**
       * Rutas GET cuyas queries se invalidan al completar la mutación
       * (prefijo openapi-react-query ["get", path], cubre cualquier params).
       * Lo procesa el MutationCache global en query-provider.
       */
      invalidates?: readonly ApiPath[];
    };
  }
}

/** Invalidación declarativa: ejecutada por el MutationCache global. */
export function invalidateMutationPaths(
  queryClient: QueryClient,
  mutation: Mutation<unknown, unknown, unknown, unknown>,
) {
  const paths = mutation.meta?.invalidates;
  if (!paths?.length) return;
  return Promise.all(
    paths.map((path) =>
      queryClient.invalidateQueries({ queryKey: ["get", path] }),
    ),
  );
}
