"use client";

import { BotIcon, Loader2Icon, SendHorizonalIcon, XIcon } from "lucide-react";
import { usePathname } from "next/navigation";
import { useEffect, useRef, useState } from "react";
import { BetaBanner } from "@/components/common/beta-banner";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useAuthorization } from "@/hooks/use-authorization";
import { cn } from "@/lib/utils";
import { useAssistantPanelStore } from "@/stores/assistant-panel-store";
import { useDockStore } from "@/stores/dock-store";
import { AssistantMarkdown } from "./assistant-markdown";
import { useAssistantChat } from "./use-assistant-chat";

const TOOL_LABELS: Record<string, string> = {
  get_sales_kpis: "ventas",
  search_bookings: "reservas",
  get_booking_by_id: "detalle de la reserva",
};

function toolLabel(name: string): string {
  return TOOL_LABELS[name] ?? "datos";
}

export function AssistantChatWidget() {
  const pathname = usePathname();
  const { canAccessPermission, isLoading } = useAuthorization();
  const isDockVisible = useDockStore((state) => state.isVisible);
  const isDockActive = isDockVisible && pathname !== "/";
  const open = useAssistantPanelStore((state) => state.isOpen);
  const setOpen = useAssistantPanelStore((state) => state.setOpen);
  const [draft, setDraft] = useState("");
  const { messages, isStreaming, error, send } = useAssistantChat();
  const scrollRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const el = scrollRef.current;
    if (el) el.scrollTop = el.scrollHeight;
  }, [messages, open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") setOpen(false);
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open]);

  if (isLoading || !canAccessPermission("Assistant", "UseChat")) {
    return null;
  }

  function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!draft.trim() || isStreaming) return;
    setDraft("");
    void send(draft);
  }

  return (
    <>
      {!open && (
        <Button
          type="button"
          size="icon"
          aria-label="Abrir asistente"
          onClick={() => setOpen(true)}
          className={cn(
            "fixed right-4 z-40 size-12 rounded-full shadow-xl transition-all duration-300 ease-out sm:right-6 sm:size-14 md:size-16",
            isDockActive
              ? "bottom-[calc(4.75rem+env(safe-area-inset-bottom,0px))] lg:bottom-[max(1.25rem,env(safe-area-inset-bottom,0px))]"
              : "bottom-[max(1rem,env(safe-area-inset-bottom,0px))] sm:bottom-6",
          )}
        >
          <BotIcon className="size-6 sm:size-7 md:size-8" />
        </Button>
      )}

      {open && (
        <aside
          aria-label="Asistente"
          className="fixed inset-y-0 right-0 z-50 flex w-full flex-col border-l bg-card shadow-2xl duration-200 animate-in slide-in-from-right sm:w-[440px] lg:w-[480px]"
        >
          <div className="flex items-center gap-3 border-b p-4">
            <div className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-primary/10 text-primary">
              <BotIcon className="size-5" />
            </div>
            <div className="min-w-0 flex-1">
              <h2 className="flex items-center gap-2 font-heading text-base font-medium text-foreground">
                Asistente
                <Badge variant="warning">Beta</Badge>
              </h2>
              <p className="truncate text-sm text-muted-foreground">
                Pregunta por ventas, reservas y cómo usar la app.
              </p>
            </div>
            <Button
              type="button"
              variant="ghost"
              size="icon"
              aria-label="Cerrar asistente"
              onClick={() => setOpen(false)}
            >
              <XIcon className="size-4" />
            </Button>
          </div>

          <div className="shrink-0 px-4 pt-3">
            <BetaBanner />
          </div>

          <div ref={scrollRef} className="flex-1 space-y-3 overflow-y-auto p-4">
            {messages.length === 0 ? (
              <p className="text-sm text-muted-foreground">
                Prueba con “¿Cuánto vendimos este mes?” o “busca la reserva de
                García”.
              </p>
            ) : (
              messages.map((message, index) =>
                message.role === "assistant" ? (
                  <div
                    key={index}
                    className="flex max-w-[90%] items-start gap-2"
                  >
                    <div className="flex size-7 shrink-0 items-center justify-center rounded-full bg-primary/10 text-primary">
                      <BotIcon className="size-4" />
                    </div>
                    <div className="min-w-0 rounded-xl bg-muted px-3 py-2 text-sm break-words text-foreground">
                      {message.pendingTool ? (
                        <span className="flex items-center gap-2 text-muted-foreground">
                          <Loader2Icon className="size-3.5 shrink-0 animate-spin" />
                          Consultando {toolLabel(message.pendingTool)}…
                        </span>
                      ) : message.text ? (
                        <AssistantMarkdown text={message.text} />
                      ) : (
                        <span
                          className="flex items-center gap-1.5 px-1 py-1.5"
                          role="status"
                          aria-label="El asistente está escribiendo"
                        >
                          <span className="size-2 animate-bounce rounded-full bg-current opacity-70 [animation-delay:0ms]" />
                          <span className="size-2 animate-bounce rounded-full bg-current opacity-70 [animation-delay:150ms]" />
                          <span className="size-2 animate-bounce rounded-full bg-current opacity-70 [animation-delay:300ms]" />
                        </span>
                      )}
                    </div>
                  </div>
                ) : (
                  <div
                    key={index}
                    className="ml-auto w-fit max-w-[90%] rounded-xl bg-primary px-3 py-2 text-sm break-words whitespace-pre-wrap text-primary-foreground"
                  >
                    {message.text}
                  </div>
                ),
              )
            )}
            {error ? <p className="text-sm text-destructive">{error}</p> : null}
          </div>

          <form
            onSubmit={handleSubmit}
            className="flex items-center gap-2 border-t p-3"
          >
            <Input
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
              placeholder="Escribe tu pregunta…"
              aria-label="Pregunta para el asistente"
              disabled={isStreaming}
              className="flex-1"
            />
            <Button
              type="submit"
              size="icon"
              aria-label="Enviar pregunta"
              disabled={!draft.trim() || isStreaming}
            >
              <SendHorizonalIcon className="size-4" />
            </Button>
          </form>
        </aside>
      )}
    </>
  );
}
