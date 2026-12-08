"use client";

import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useMemo, useRef } from "react";

import { backend, backendFetch } from "@/lib/api";

import type {
  EmailCategory,
  ThreadListItem,
} from "../_types/correspondence.types";

const THREADS_PAGE_SIZE = 20;

const THREADS_INVALIDATES = [
  "/api/correspondence/threads",
  "/api/correspondence/threads/{id}/messages",
] as const;

export function useMailbox() {
  return backend.useQuery("get", "/api/correspondence/mailbox", {});
}

/**
 * La bandeja pagina server-side (20 por página) — infinita en vez de con Select de página
 * porque un panel lateral de conversaciones se navega con scroll/"cargar más", no con
 * paginador numerado como una tabla.
 */
export function useThreads(enabled: boolean, category: EmailCategory) {
  const query = useInfiniteQuery({
    // category en la key: cambiar de tab dispara una infinite query nueva de verdad, con su
    // propia paginación — no comparte cursor entre tabs. THREADS_INVALIDATES sigue funcionando
    // sin cambios porque ["get", "/api/correspondence/threads"] sigue siendo prefijo de esta key.
    queryKey: ["get", "/api/correspondence/threads", { category }] as const,
    enabled,
    initialPageParam: 1,
    queryFn: async ({ pageParam }) => {
      const { data, error } = await backendFetch.GET(
        "/api/correspondence/threads",
        {
          params: {
            query: { category, page: pageParam, pageSize: THREADS_PAGE_SIZE },
          },
        },
      );
      if (error || !data)
        throw new Error("No se pudieron cargar las conversaciones");
      return data;
    },
    getNextPageParam: (lastPage) => {
      if (!lastPage.hasNext) return undefined;
      const page = Number(lastPage.page ?? 1);
      return Number.isFinite(page) ? page + 1 : undefined;
    },
  });

  // Dedupe por id: la paginación es por offset ordenado por LastMessageAt, así que un hilo
  // puede "saltar" de página si le llega un mensaje nuevo (sube de posición) justo entre pedir
  // una página y la siguiente — sin esto, ese hilo aparece dos veces (y React tira el warning
  // de keys duplicadas).
  const items = useMemo(() => {
    const seen = new Set<string>();
    const all: ThreadListItem[] = [];
    for (const page of query.data?.pages ?? []) {
      for (const thread of page.items ?? []) {
        if (seen.has(thread.id)) continue;
        seen.add(thread.id);
        all.push(thread);
      }
    }
    return all;
  }, [query.data?.pages]);

  return {
    items,
    isLoading: query.isLoading,
    isError: query.isError,
    hasNextPage: Boolean(query.hasNextPage),
    isFetchingNextPage: query.isFetchingNextPage,
    fetchNextPage: query.fetchNextPage,
  };
}

export function useThreadMessages(threadId: string | undefined) {
  const queryClient = useQueryClient();
  const query = backend.useQuery(
    "get",
    "/api/correspondence/threads/{id}/messages",
    { params: { path: { id: threadId ?? "" } } },
    { enabled: Boolean(threadId) },
  );

  // Abrir un hilo marca sus mensajes como leídos del lado del backend (efecto de
  // ThreadsController.GetMessages → MarkThreadReadCommand), no de una mutación disparada acá —
  // así que meta.invalidates nunca aplica, y el broadcast de invalidate de EmailThread excluye
  // a propósito a quien generó el cambio (esta misma pestaña). Sin este refresco manual, el
  // badge de "no leído" en la lista se queda pegado hasta refrescar la página a mano.
  const markedReadFor = useRef<string | undefined>(undefined);
  useEffect(() => {
    if (!threadId || !query.isSuccess) return;
    if (markedReadFor.current === threadId) return;
    markedReadFor.current = threadId;
    queryClient.invalidateQueries({
      queryKey: ["get", "/api/correspondence/threads"],
    });
  }, [threadId, query.isSuccess, queryClient]);

  return query;
}

export function useReplyToThread() {
  return backend.useMutation(
    "post",
    "/api/correspondence/threads/{id}/messages",
    { meta: { invalidates: THREADS_INVALIDATES } },
  );
}

export function useStartThread() {
  return backend.useMutation("post", "/api/correspondence/threads", {
    meta: { invalidates: THREADS_INVALIDATES },
  });
}
