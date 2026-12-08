"use client";

import { useCallback, useRef, useState } from "react";

import { getBackendUrl, getCsrfToken } from "@/lib/api";

export interface AssistantChatMessage {
  role: "user" | "assistant";
  text: string;
  /** Nombre de la tool en curso mientras llega su resultado. */
  pendingTool?: string;
}

interface SsePayload {
  text?: string;
  tool?: string;
}

function parseSseEvents(buffer: string): {
  events: SsePayload[];
  rest: string;
} {
  const events: SsePayload[] = [];
  const parts = buffer.split("\n\n");
  const rest = parts.pop() ?? "";
  for (const part of parts) {
    const lines = part.split("\n");
    for (const line of lines) {
      if (!line.startsWith("data:")) continue;
      const payload = line.slice("data:".length).trim();
      if (payload === "" || payload === "[DONE]") continue;
      try {
        events.push(JSON.parse(payload) as SsePayload);
      } catch {
        // trozo incompleto: se ignora
      }
    }
  }
  return { events, rest };
}

/**
 * Chat con el asistente vía SSE (`POST /api/assistant/chat`).
 * Sin dependencias nuevas: `fetch` + `ReadableStream`.
 */
export function useAssistantChat() {
  const [messages, setMessages] = useState<AssistantChatMessage[]>([]);
  const [isStreaming, setIsStreaming] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const messagesRef = useRef<AssistantChatMessage[]>([]);
  const conversationIdRef = useRef<string | null>(null);
  const isStreamingRef = useRef(false);

  const send = useCallback(async (message: string) => {
    const text = message.trim();
    if (!text || isStreamingRef.current) return;

    isStreamingRef.current = true;
    setIsStreaming(true);
    setError(null);

    const history = messagesRef.current;
    const next: AssistantChatMessage[] = [
      ...history,
      { role: "user", text },
      { role: "assistant", text: "" },
    ];
    messagesRef.current = next;
    setMessages(next);

    if (!conversationIdRef.current) {
      conversationIdRef.current = crypto.randomUUID();
    }

    try {
      const csrf = getCsrfToken();
      const response = await fetch(`${getBackendUrl()}/api/assistant/chat`, {
        method: "POST",
        credentials: "include",
        headers: {
          "Content-Type": "application/json",
          ...(csrf ? { "X-CSRF-Token": csrf } : {}),
        },
        body: JSON.stringify({
          // El servidor también recorta a 20, pero recortar aquí ahorra tokens (= dinero).
          message: text,
          history: history
            .slice(-20)
            .map((m) => ({ role: m.role, content: m.text })),
          conversationId: conversationIdRef.current,
        }),
      });

      if (!response.ok || !response.body) {
        let detail = "No se pudo contactar al asistente. Intenta de nuevo.";
        try {
          const problem = (await response.json()) as {
            detail?: string;
            title?: string;
          };
          detail = problem.detail ?? problem.title ?? detail;
        } catch {
          // cuerpo no-JSON: mensaje genérico
        }
        setError(detail);
        return;
      }

      const reader = response.body.getReader();
      const decoder = new TextDecoder();
      let buffer = "";

      for (;;) {
        const { done, value } = await reader.read();
        if (done) break;
        buffer += decoder.decode(value, { stream: true });
        const { events, rest } = parseSseEvents(buffer);
        buffer = rest;

        for (const event of events) {
          if (event.tool) {
            const tool = event.tool;
            messagesRef.current = messagesRef.current.map((m, i) =>
              i === messagesRef.current.length - 1
                ? { ...m, pendingTool: tool }
                : m,
            );
            setMessages([...messagesRef.current]);
          } else if (typeof event.text === "string") {
            const chunk = event.text;
            messagesRef.current = messagesRef.current.map((m, i) =>
              i === messagesRef.current.length - 1
                ? { ...m, text: m.text + chunk, pendingTool: undefined }
                : m,
            );
            setMessages([...messagesRef.current]);
          }
        }
      }
    } catch {
      setError("Se perdió la conexión con el asistente. Intenta de nuevo.");
    } finally {
      isStreamingRef.current = false;
      setIsStreaming(false);
      messagesRef.current = messagesRef.current.map((m) => ({
        ...m,
        pendingTool: undefined,
      }));
      setMessages([...messagesRef.current]);
    }
  }, []);

  return { messages, isStreaming, error, send };
}
