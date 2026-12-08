"use client";

import {
  AlertCircleIcon,
  CheckCircle2Icon,
  InboxIcon,
  LoaderCircleIcon,
  MailIcon,
} from "lucide-react";

import { cn } from "@/lib/utils";

import type {
  EmailDeliveryInboxSummary,
  EmailDeliveryMessageTypeSummary,
  EmailDeliveryQueryState,
  EmailDeliveryView,
} from "../../_types/email-deliveries.types";

type Props = {
  state: EmailDeliveryQueryState;
  summary: EmailDeliveryInboxSummary | undefined;
  onViewChange: (view: EmailDeliveryView) => void;
  onTypeChange: (type: string | undefined) => void;
};

export function EmailDeliveriesSidebar({
  state,
  summary,
  onViewChange,
  onTypeChange,
}: Props) {
  const views: Array<{
    value: EmailDeliveryView;
    label: string;
    count: number;
    icon: typeof InboxIcon;
  }> = [
    {
      value: "all",
      label: "Todas",
      count: Number(summary?.totalCount ?? 0),
      icon: InboxIcon,
    },
    {
      value: "attention",
      label: "Requieren atención",
      count: Number(summary?.requiresAttentionCount ?? 0),
      icon: AlertCircleIcon,
    },
    {
      value: "in-progress",
      label: "En proceso",
      count: Number(summary?.inProgressCount ?? 0),
      icon: LoaderCircleIcon,
    },
    {
      value: "completed",
      label: "Finalizadas",
      count: Number(summary?.completedCount ?? 0),
      icon: CheckCircle2Icon,
    },
  ];

  const messageTypes = summary?.messageTypes ?? [];

  return (
    <aside className="rounded-xl border bg-card p-2.5">
      <SidebarSection label="Vistas">
        {views.map((view) => (
          <SidebarItem
            key={view.value}
            active={state.view === view.value && !state.type}
            count={view.count}
            icon={<view.icon className="size-4" />}
            label={view.label}
            onClick={() => onViewChange(view.value)}
          />
        ))}
      </SidebarSection>

      {messageTypes.length > 0 ? (
        <>
          <div className="my-2 h-px bg-border" />
          <SidebarSection label="Tipos de correo">
            <SidebarItem
              active={!state.type}
              icon={<MailIcon className="size-4" />}
              label="Todos los tipos"
              onClick={() => onTypeChange(undefined)}
            />
            {messageTypes.map((messageType) => (
              <MessageTypeItem
                key={messageType.code}
                messageType={messageType}
                active={state.type === messageType.code}
                onClick={() => onTypeChange(messageType.code)}
              />
            ))}
          </SidebarSection>
        </>
      ) : null}
    </aside>
  );
}

function SidebarSection({
  label,
  children,
}: {
  label: string;
  children: React.ReactNode;
}) {
  return (
    <section aria-label={label}>
      <h2 className="px-2.5 pb-1 pt-1.5 text-[10.5px] font-semibold uppercase tracking-widest text-muted-foreground">
        {label}
      </h2>
      <nav className="flex flex-col gap-0.5">{children}</nav>
    </section>
  );
}

function MessageTypeItem({
  messageType,
  active,
  onClick,
}: {
  messageType: EmailDeliveryMessageTypeSummary;
  active: boolean;
  onClick: () => void;
}) {
  return (
    <SidebarItem
      active={active}
      count={Number(messageType.count)}
      label={messageType.label || messageType.code}
      onClick={onClick}
    />
  );
}

function SidebarItem({
  active,
  count,
  icon,
  label,
  onClick,
}: {
  active: boolean;
  count?: number;
  icon?: React.ReactNode;
  label: string;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={active}
      className={cn(
        "flex w-full items-center gap-2.5 rounded-md border px-2.5 py-1.5 text-left text-[13px] transition-colors",
        active
          ? "border-border bg-card font-medium text-foreground shadow-sm"
          : "border-transparent text-muted-foreground hover:bg-accent hover:text-foreground",
      )}
      onClick={onClick}
    >
      {icon ?? <span className="size-4" aria-hidden="true" />}
      <span className="min-w-0 flex-1 truncate">{label}</span>
      {count !== undefined ? (
        <span className="font-mono text-[11px] text-muted-foreground">
          {count}
        </span>
      ) : null}
    </button>
  );
}
