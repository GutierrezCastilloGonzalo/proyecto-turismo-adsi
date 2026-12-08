"use client";

import type { components } from "@/lib/api-types";

import { MessageContentRenderer } from "./message-content-renderer";

type MessageContent = components["schemas"]["MessageContent"];
type LinkAction = components["schemas"]["ClientUserActionLinkAction"];

interface ToastContentProps {
  content: MessageContent;
  action?: LinkAction | null;
}

export function ToastContent({ content, action }: ToastContentProps) {
  return <MessageContentRenderer content={content} action={action} />;
}
