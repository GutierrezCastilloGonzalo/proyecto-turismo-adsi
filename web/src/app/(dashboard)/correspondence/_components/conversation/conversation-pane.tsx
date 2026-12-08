"use client";

import { ArrowLeftIcon, MailIcon } from "lucide-react";
import { useEffect, useRef, useSyncExternalStore } from "react";

import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";

import type {
  ThreadListItem,
  ThreadMessage,
} from "../../_types/correspondence.types";
import { MessageBubble } from "./message-bubble";
import { ReplyBox } from "./reply-box";

type Props = {
  activeThread: ThreadListItem | undefined;
  messages: ThreadMessage[];
  isLoading: boolean;
  isError: boolean;
  onClose: () => void;
};

export function ConversationPane({
  activeThread,
  messages,
  isLoading,
  isError,
  onClose,
}: Props) {
  const isWideScreen = useIsWideScreen();

  return (
    <>
      <aside className="hidden h-full min-h-0 min-w-0 flex-col rounded-xl border bg-card md:flex">
        {activeThread ? (
          <ConversationContent
            // Fuerza a remontar (y así resetear el draft de ReplyBox y el efecto de
            // scroll-al-fondo) al cambiar de hilo — sin esto, cambiar de conversación sin
            // enviar deja el borrador de la anterior pegado a la nueva.
            key={activeThread.id}
            thread={activeThread}
            messages={messages}
            isLoading={isLoading}
            isError={isError}
            onClose={onClose}
            desktop
          />
        ) : (
          <ConversationPlaceholder />
        )}
      </aside>

      {!isWideScreen ? (
        <Sheet
          open={Boolean(activeThread)}
          onOpenChange={(open) => !open && onClose()}
        >
          <SheetContent
            side="right"
            className="flex w-full flex-col overflow-hidden p-0 sm:max-w-lg"
          >
            <SheetHeader className="sr-only">
              <SheetTitle>Conversación</SheetTitle>
              <SheetDescription>
                Mensajes de la conversación seleccionada.
              </SheetDescription>
            </SheetHeader>
            {activeThread ? (
              <ConversationContent
                key={activeThread.id}
                thread={activeThread}
                messages={messages}
                isLoading={isLoading}
                isError={isError}
                onClose={onClose}
              />
            ) : null}
          </SheetContent>
        </Sheet>
      ) : null}
    </>
  );
}

function ConversationContent({
  thread,
  messages,
  isLoading,
  isError,
  onClose,
  desktop = false,
}: {
  thread: ThreadListItem;
  messages: ThreadMessage[];
  isLoading: boolean;
  isError: boolean;
  onClose: () => void;
  desktop?: boolean;
}) {
  const bottomRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    bottomRef.current?.scrollIntoView({ block: "end" });
  }, [messages.length]);

  // En desktop no hay botón para "volver": la lista sigue a la vista al lado, un clic ahí ya
  // cambia de hilo. Escape cumple el mismo rol que antes tenía la flecha (cerrar la conversación
  // activa) sin ocupar espacio en el header. En mobile el Sheet ya cierra con Escape solo.
  useEffect(() => {
    if (!desktop) return;
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") onClose();
    };
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [desktop, onClose]);

  return (
    <div className="flex h-full min-h-0 flex-1 flex-col">
      <div className="flex shrink-0 items-center gap-3 border-b px-4 py-3">
        {!desktop ? (
          <Button
            variant="ghost"
            size="icon-sm"
            onClick={onClose}
            aria-label="Volver a la lista"
          >
            <ArrowLeftIcon />
          </Button>
        ) : null}
        <div
          aria-hidden="true"
          className="flex size-9 shrink-0 items-center justify-center rounded-full bg-primary/10 text-sm font-semibold text-primary"
        >
          {thread.participantEmail.charAt(0).toUpperCase()}
        </div>
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-semibold">
            {thread.subject || "(sin asunto)"}
          </p>
          <p className="truncate text-xs text-muted-foreground">
            {thread.participantEmail}
          </p>
        </div>
      </div>

      <div className="min-h-0 flex-1 space-y-3 overflow-y-auto p-4">
        {isLoading ? (
          <div className="space-y-3">
            <Skeleton className="h-12 w-2/3" />
            <Skeleton className="ml-auto h-12 w-2/3" />
            <Skeleton className="h-12 w-1/2" />
          </div>
        ) : isError ? (
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la conversación.
          </p>
        ) : messages.length === 0 ? (
          <p className="text-sm text-muted-foreground">
            Todavía no hay mensajes en esta conversación.
          </p>
        ) : (
          messages.map((message) => (
            <MessageBubble key={message.id} message={message} />
          ))
        )}
        <div ref={bottomRef} />
      </div>

      <ReplyBox threadId={thread.id} threadSubject={thread.subject} />
    </div>
  );
}

function ConversationPlaceholder() {
  return (
    <div className="flex min-h-80 flex-1 flex-col items-center justify-center px-6 py-12 text-center">
      <div className="mb-3 flex size-11 items-center justify-center rounded-xl border bg-muted">
        <MailIcon className="size-5 text-muted-foreground" aria-hidden="true" />
      </div>
      <p className="text-sm font-semibold">Selecciona una conversación</p>
      <p className="mt-1 max-w-xs text-xs text-muted-foreground">
        Abre cualquier hilo de la lista o inicia uno nuevo.
      </p>
    </div>
  );
}

function useIsWideScreen(): boolean {
  return useSyncExternalStore(
    (onStoreChange) => {
      const mediaQuery = window.matchMedia("(min-width: 768px)");
      mediaQuery.addEventListener("change", onStoreChange);
      return () => mediaQuery.removeEventListener("change", onStoreChange);
    },
    () => window.matchMedia("(min-width: 768px)").matches,
    () => false,
  );
}
