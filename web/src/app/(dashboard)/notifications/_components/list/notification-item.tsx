"use client";

import {
  AlertTriangle,
  CheckCircle2,
  Info,
  Trash2,
  XCircle,
} from "lucide-react";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { toast } from "sonner";

import {
  MessageContentRenderer,
  NotificationActionButton,
} from "@/components/notifications/message-content-renderer";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { useInvalidateNotifications } from "@/hooks/use-notifications";
import { backendFetch } from "@/lib/api";
import type { components } from "@/lib/api-types";
import { cn } from "@/lib/utils";
import { timeAgo } from "../../_utils/time-buckets";

type Notification = components["schemas"]["NotificationResponse"];
type NotificationAction = components["schemas"]["ClientUserAction"];
type LinkAction = components["schemas"]["ClientUserActionLinkAction"];

const severityIcons: Record<string, React.ElementType> = {
  Success: CheckCircle2,
  Info: Info,
  Warning: AlertTriangle,
  Error: XCircle,
};

const severityColors: Record<string, string> = {
  Success:
    "bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300",
  Info: "bg-sky-100 text-sky-700 dark:bg-sky-950 dark:text-sky-300",
  Warning: "bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300",
  Error: "bg-rose-100 text-rose-700 dark:bg-rose-950 dark:text-rose-300",
};

const priorityVariant: Record<string, "warning" | "danger"> = {
  High: "warning",
  Urgent: "danger",
};

function getLinkAction(
  action: NotificationAction | null | undefined,
): LinkAction | null {
  if (action?.$type !== "Link") return null;
  return action;
}

interface NotificationItemProps {
  notification: Notification;
  compact?: boolean;
  onDelete?: (id: string) => void;
  onToggleRead?: (id: string) => void;
  observeRef?: (id: string, el: HTMLElement | null) => void;
}

export function NotificationItem({
  notification: n,
  compact = false,
  onDelete,
  onToggleRead,
  observeRef,
}: NotificationItemProps) {
  const router = useRouter();
  const invalidate = useInvalidateNotifications();
  const [actionPending, setActionPending] = useState(false);
  const severity = n.severity ?? "Info";
  const Icon = severityIcons[severity] ?? Info;
  const iconBg = severityColors[severity] ?? severityColors.Info;
  const linkAction = getLinkAction(n.action);
  const isComposed = n.content?.$type === "composed";
  const heading =
    n.title ??
    (isComposed && "title" in n.content ? n.content.title : null) ??
    null;
  const isApproval = n.type?.value === "Approval";
  const isMention = n.type?.value === "Mention";

  const handleApprovalAction = async (endpoint: string) => {
    setActionPending(true);
    try {
      const { response } = await backendFetch.POST(
        // @ts-expect-error endpoint dinámico del backend
        endpoint,
        {
          body:
            n.action?.$type === "Approval" && n.action.body
              ? JSON.parse(n.action.body)
              : undefined,
        },
      );
      if (response.ok) {
        toast.success("Acción realizada");
        invalidate();
      } else {
        toast.error("Error al procesar la acción");
      }
    } catch {
      toast.error("Error al procesar la acción");
    } finally {
      setActionPending(false);
    }
  };

  const handleClick = () => {
    if (linkAction?.url) router.push(linkAction.url);
  };

  return (
    <div
      ref={!n.isRead && observeRef ? (el) => observeRef(n.id, el) : undefined}
      className={cn(
        "group relative border-b px-4 py-3 transition-colors last:border-0",
        !n.isRead && "bg-primary/[0.04] dark:bg-primary/[0.08]",
        linkAction?.url && "cursor-pointer",
      )}
      onClick={handleClick}
      data-testid="notification-row"
    >
      <div
        className={cn(
          "grid gap-3",
          compact ? "grid-cols-[auto_1fr]" : "grid-cols-[auto_1fr_auto]",
        )}
      >
        <div
          className={cn(
            "flex size-8 shrink-0 self-center items-center justify-center rounded-lg",
            iconBg,
          )}
        >
          <Icon className="size-4" />
        </div>

        <div className="min-w-0">
          <div className="mb-1 flex flex-wrap items-center gap-1.5">
            {n.category ? (
              <Badge variant="outline" className="px-1.5 py-0 text-[10.5px]">
                {n.category.label?.singular}
              </Badge>
            ) : null}
            {n.priority?.value && n.priority.value !== "Normal" ? (
              <Badge
                variant={priorityVariant[n.priority.value] ?? "warning"}
                className="px-1.5 py-0 text-[10.5px]"
              >
                {n.priority.label?.singular}
              </Badge>
            ) : null}
            {isMention ? (
              <Badge variant="info" className="px-1.5 py-0 text-[10.5px]">
                Mención
              </Badge>
            ) : null}
            {!n.isRead ? (
              <span className="ml-auto size-2 shrink-0 rounded-full bg-primary" />
            ) : null}
          </div>

          {heading ? (
            <p
              className={cn(
                "mb-0.5 text-sm leading-snug",
                !n.isRead ? "font-semibold" : "font-medium",
              )}
            >
              {heading}
            </p>
          ) : null}

          <div
            className={cn(
              "text-sm text-muted-foreground",
              compact ? "line-clamp-2" : "line-clamp-3",
            )}
          >
            <MessageContentRenderer
              content={n.content}
              action={linkAction}
              hideTitle={Boolean(heading)}
              hideAction
            />
          </div>

          {/* Fuera del line-clamp: si no, el CTA se recorta y “desaparece”. */}
          {linkAction ? (
            <div className="mt-1.5">
              <NotificationActionButton action={linkAction} />
            </div>
          ) : null}

          <div className="mt-2 flex flex-wrap items-center gap-2 text-xs text-muted-foreground">
            <span className="font-mono">{timeAgo(n.createdAt)}</span>
            {n.actor ? (
              <>
                <span>·</span>
                <span>
                  {n.actor.displayName ?? n.actor.fullName ?? n.actor.email}
                  {n.actor.orgArea ? (
                    <span className="text-muted-foreground/70">
                      {" "}
                      · {n.actor.orgArea}
                    </span>
                  ) : null}
                </span>
              </>
            ) : null}

            {isApproval && n.action?.$type === "Approval"
              ? (() => {
                  const approval = n.action;
                  return (
                    <div className="ml-auto flex gap-1.5">
                      <Button
                        variant="outline"
                        size="sm"
                        className="h-6 px-2 text-xs"
                        disabled={actionPending}
                        onClick={(e) => {
                          e.stopPropagation();
                          void handleApprovalAction(approval.approveEndpoint);
                        }}
                      >
                        Aprobar
                      </Button>
                      <Button
                        variant="outline"
                        size="sm"
                        className="h-6 px-2 text-xs text-destructive"
                        disabled={actionPending}
                        onClick={(e) => {
                          e.stopPropagation();
                          void handleApprovalAction(approval.rejectEndpoint);
                        }}
                      >
                        Rechazar
                      </Button>
                    </div>
                  );
                })()
              : null}

            {isMention && linkAction?.url ? (
              <Button
                variant="outline"
                size="sm"
                className="ml-auto h-6 px-2 text-xs"
                onClick={(e) => {
                  e.stopPropagation();
                  router.push(linkAction.url);
                }}
              >
                Ver
              </Button>
            ) : null}
          </div>
        </div>

        {!compact ? (
          <div className="flex flex-col items-end gap-1 self-center opacity-100 transition-opacity sm:opacity-0 group-hover:opacity-100">
            {onToggleRead ? (
              <Button
                variant="ghost"
                size="icon-xs"
                className="text-muted-foreground"
                title={n.isRead ? "Marcar como no leída" : "Marcar como leída"}
                onClick={(e) => {
                  e.stopPropagation();
                  onToggleRead(n.id);
                }}
              >
                <CheckCircle2 className="size-3.5" />
              </Button>
            ) : null}
            {onDelete ? (
              <Button
                variant="ghost"
                size="icon-xs"
                className="text-muted-foreground hover:bg-destructive/10 hover:text-destructive"
                title="Eliminar"
                onClick={(e) => {
                  e.stopPropagation();
                  onDelete(n.id);
                }}
              >
                <Trash2 className="size-3.5" />
              </Button>
            ) : null}
          </div>
        ) : null}
      </div>
    </div>
  );
}
