"use client";

import type { HubConnection } from "@microsoft/signalr";
import { useEffect, useRef, useState } from "react";

import { useRealtimeInvalidation } from "@/hooks/use-realtime-invalidation";
import { useRealtimeNotifications } from "@/hooks/use-realtime-notifications";
import { startConnection } from "@/lib/realtime";

export function RealtimeBridge() {
  const [connection, setConnection] = useState<HubConnection | null>(null);
  const started = useRef(false);

  useEffect(() => {
    if (started.current) return;
    started.current = true;
    void (async () => {
      const conn = await startConnection();
      setConnection(conn);
    })();
  }, []);

  useRealtimeNotifications(connection);
  useRealtimeInvalidation(connection);
  return null;
}
