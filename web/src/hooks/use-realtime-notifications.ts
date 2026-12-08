"use client";

import type { HubConnection } from "@microsoft/signalr";
import { createElement, useEffect } from "react";
import { toast } from "sonner";

import { ToastContent } from "@/components/notifications/toast-content";
import { useInvalidateNotifications } from "@/hooks/use-notifications";
import type { components } from "@/lib/api-types";

const NOTIFY_METHOD = "notify";

type Severity = "info" | "success" | "warning" | "error";
type MessageContent = components["schemas"]["MessageContent"];
type LinkAction = components["schemas"]["ClientUserActionLinkAction"];

interface SignalRContent {
  type?: string;
  $type?: string;
  [key: string]: unknown;
}

interface NotifyPayload {
  content: SignalRContent;
  severity: Severity;
  action?: LinkAction | null;
}

function normalizeContent(raw: SignalRContent): MessageContent {
  const normalized = { ...raw };
  if (normalized.type && !normalized.$type) {
    normalized.$type = normalized.type;
    delete normalized.type;
  }
  return normalized as unknown as MessageContent;
}

function showToast(payload: NotifyPayload) {
  const { severity, action } = payload;
  const content = normalizeContent(payload.content);
  const toastFn = toast[severity] ?? toast.info;
  toastFn(createElement(ToastContent, { content, action }));
}

export function useRealtimeNotifications(connection: HubConnection | null) {
  const invalidate = useInvalidateNotifications();

  useEffect(() => {
    if (!connection) return;

    const handler = (payload: { content?: NotifyPayload } | NotifyPayload) => {
      const data =
        payload &&
        typeof payload === "object" &&
        "content" in payload &&
        payload.content &&
        typeof payload.content === "object" &&
        "content" in (payload.content as object)
          ? (payload.content as NotifyPayload)
          : (payload as NotifyPayload);

      if (!data?.content) return;
      showToast(data);
      invalidate();
    };

    connection.on(NOTIFY_METHOD, handler);
    return () => {
      connection.off(NOTIFY_METHOD, handler);
    };
  }, [connection, invalidate]);
}
