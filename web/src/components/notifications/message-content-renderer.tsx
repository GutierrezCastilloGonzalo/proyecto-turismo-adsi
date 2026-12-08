"use client";

import { useRouter } from "next/navigation";

import { Button } from "@/components/ui/button";
import type { components } from "@/lib/api-types";

type MessageContent = components["schemas"]["MessageContent"];
type LinkAction = components["schemas"]["ClientUserActionLinkAction"];

interface MessageContentRendererProps {
  content: MessageContent;
  action?: LinkAction | null;
  /** Si el padre ya muestra `notification.title`, no repetir el título de composed. */
  hideTitle?: boolean;
  /** Si el padre renderiza el CTA fuera del line-clamp. */
  hideAction?: boolean;
}

/**
 * Renderiza el cuerpo de MessageContent por $type.
 * Sin react-markdown: markdown se muestra como texto plano.
 */
export function MessageContentRenderer({
  content,
  action,
  hideTitle = false,
  hideAction = false,
}: MessageContentRendererProps) {
  switch (content.$type) {
    case "simple":
      return (
        <SimpleRenderer
          text={content.text}
          action={action}
          hideAction={hideAction}
        />
      );
    case "composed":
      return (
        <ComposedRenderer
          content={content}
          action={action}
          hideTitle={hideTitle}
          hideAction={hideAction}
        />
      );
    case "markdown":
      return (
        <SimpleRenderer
          text={content.text}
          action={action}
          hideAction={hideAction}
        />
      );
    case "richtext":
      return (
        <SimpleRenderer
          text={content.plainText ?? "[Contenido enriquecido]"}
          action={action}
          hideAction={hideAction}
        />
      );
    default:
      return (
        <SimpleRenderer
          text={
            "plainText" in content && typeof content.plainText === "string"
              ? content.plainText
              : ""
          }
          action={action}
          hideAction={hideAction}
        />
      );
  }
}

function SimpleRenderer({
  text,
  action,
  hideAction,
}: {
  text: string;
  action?: LinkAction | null;
  hideAction?: boolean;
}) {
  return (
    <div className="flex flex-col gap-1.5">
      <p className="text-sm leading-snug">{text}</p>
      {!hideAction ? <ActionButton action={action} /> : null}
    </div>
  );
}

function ComposedRenderer({
  content,
  action,
  hideTitle,
  hideAction,
}: {
  content: Extract<MessageContent, { $type?: "composed" }>;
  action?: LinkAction | null;
  hideTitle?: boolean;
  hideAction?: boolean;
}) {
  const resolvedAction =
    action ??
    (content.actionUrl
      ? ({
          $type: "Link" as const,
          url: content.actionUrl,
          label: content.actionLabel ?? "Ver detalle",
        } satisfies LinkAction)
      : null);

  const showTitle = !hideTitle && Boolean(content.title);
  const description = content.description ?? null;

  return (
    <div className="flex flex-col gap-1.5">
      <div>
        {showTitle ? (
          <p className="text-sm font-medium leading-snug">{content.title}</p>
        ) : null}
        {description ? (
          <p
            className={
              showTitle
                ? "mt-0.5 text-sm text-muted-foreground"
                : "text-sm leading-snug text-muted-foreground"
            }
          >
            {description}
          </p>
        ) : null}
      </div>
      {!hideAction ? <ActionButton action={resolvedAction} /> : null}
    </div>
  );
}

export function NotificationActionButton({
  action,
}: {
  action?: LinkAction | null;
}) {
  return <ActionButton action={action} />;
}

function ActionButton({ action }: { action?: LinkAction | null }) {
  const router = useRouter();

  if (!action?.url) return null;

  return (
    <Button
      variant="outline"
      size="sm"
      className="w-fit text-xs"
      onClick={(e) => {
        e.stopPropagation();
        router.push(action.url);
      }}
    >
      {action.label ?? "Ver detalle"}
    </Button>
  );
}
