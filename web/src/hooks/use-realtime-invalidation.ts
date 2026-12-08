"use client";

import type { HubConnection } from "@microsoft/signalr";
import { useQueryClient } from "@tanstack/react-query";
import { useEffect } from "react";

const INVALIDATE_METHOD = "invalidate";

interface InvalidatePayload {
  paths?: string[];
}

/**
 * El backend manda el path base (`/api/notifications`), pero las queries reales
 * cuelgan de él (`/api/notifications/me`, `/api/notifications/unread-count`).
 * Por eso el match es por prefijo de segmento — no igualdad exacta, que no
 * invalidaría ninguna — y exigiendo el `/` para que `/api/sales` no arrastre a
 * un eventual `/api/sales-channels`.
 */
function matchesInvalidatedPath(
  queryKey: readonly unknown[],
  paths: readonly string[],
): boolean {
  return queryKey.some(
    (part) =>
      typeof part === "string" &&
      paths.some((path) => part === path || part.startsWith(`${path}/`)),
  );
}

/**
 * Consumidor del evento `"invalidate"` del hub: el canal por el que el backend
 * avisa que cierta ruta quedó desactualizada (`EntityChangedEventHandler` tras
 * cualquier cambio de entidad, y `PersistentChannelStrategy` al guardar una
 * notificación en la campanita).
 *
 * Es el complemento de useRealtimeNotifications: ese escucha `"notify"` y pinta
 * el toast del momento; este solo refresca caché de React Query y nunca muestra
 * nada. Sin este hook montado, todo lo que el backend emite por `"invalidate"`
 * se pierde y la UI solo se entera al recargar la página.
 */
export function useRealtimeInvalidation(connection: HubConnection | null) {
  const queryClient = useQueryClient();

  useEffect(() => {
    if (!connection) return;

    const handler = (payload: InvalidatePayload) => {
      const paths = payload?.paths;
      if (!paths?.length) return;

      void queryClient.invalidateQueries({
        predicate: (query) => matchesInvalidatedPath(query.queryKey, paths),
      });
    };

    connection.on(INVALIDATE_METHOD, handler);
    return () => {
      connection.off(INVALIDATE_METHOD, handler);
    };
  }, [connection, queryClient]);
}
