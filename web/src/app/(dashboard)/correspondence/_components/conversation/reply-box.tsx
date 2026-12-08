"use client";

import { SendIcon } from "lucide-react";
import { useState } from "react";
import { toast } from "sonner";

import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import type { FetchErrorResponse } from "@/lib/api";
import { useReplyToThread } from "../../_hooks/correspondence-hooks";

type Props = {
  threadId: string;
  threadSubject: string | null | undefined;
};

export function ReplyBox({ threadId, threadSubject }: Props) {
  const [body, setBody] = useState("");
  const reply = useReplyToThread();

  function handleSend() {
    const bodyText = body.trim();
    if (!bodyText) return;

    const trimmedSubject = threadSubject?.trim();
    const subject = trimmedSubject
      ? /^re:/i.test(trimmedSubject)
        ? trimmedSubject
        : `Re: ${trimmedSubject}`
      : "Re:";

    reply.mutate(
      { params: { path: { id: threadId } }, body: { subject, bodyText } },
      {
        onSuccess: () => setBody(""),
        onError: (error) => {
          const err = error as unknown as FetchErrorResponse;
          toast.error(err?.message || "No se pudo enviar el mensaje");
        },
      },
    );
  }

  return (
    <div className="flex shrink-0 items-end gap-2 border-t p-3">
      <Textarea
        value={body}
        onChange={(event) => setBody(event.target.value)}
        onKeyDown={(event) => {
          // nativeEvent.isComposing: true mientras un IME (japonés, coreano, chino) todavía
          // está resolviendo la palabra — sin este check, confirmar un candidato con Enter
          // envía el mensaje a medio escribir en vez de solo cerrar la composición.
          if (
            event.key === "Enter" &&
            !event.shiftKey &&
            !event.nativeEvent.isComposing
          ) {
            event.preventDefault();
            handleSend();
          }
        }}
        placeholder="Escribe una respuesta…"
        disabled={reply.isPending}
        className="min-h-11 flex-1 resize-none"
      />
      <Button
        type="button"
        size="icon"
        disabled={reply.isPending || !body.trim()}
        onClick={handleSend}
        aria-label="Enviar"
      >
        <SendIcon />
      </Button>
    </div>
  );
}
