"use client";

import { Filter, Inbox, Mail } from "lucide-react";

import type { components } from "@/lib/api-types";
import { cn } from "@/lib/utils";

type NotificationPriority = components["schemas"]["NotificationPriority"];
type NotificationCategory = components["schemas"]["NotificationCategory"];
type ViewFilter = "all" | "unread" | "mentions" | "approvals";

interface NotificationsSidebarProps {
  className?: string;
  currentView: ViewFilter;
  category: string | undefined;
  priority: NotificationPriority | undefined;
  counts: {
    total: number;
    unread: number;
    mentions: number;
    approvals: number;
  };
  categories: NotificationCategory[];
  setParam: (key: string, value: string | undefined) => void;
  setParams: (updates: Record<string, string | undefined>) => void;
}

export function NotificationsSidebar({
  className,
  currentView,
  category,
  priority,
  counts,
  categories,
  setParam,
  setParams,
}: NotificationsSidebarProps) {
  return (
    <aside className={cn("rounded-xl border bg-card p-2.5", className)}>
      <div className="px-2.5 pb-1 pt-1.5 text-[10.5px] font-semibold uppercase tracking-widest text-muted-foreground">
        Vistas
      </div>
      <nav className="flex flex-col gap-0.5">
        <SidebarItem
          active={currentView === "all" && !category && !priority}
          onClick={() =>
            setParams({
              view: undefined,
              category: undefined,
              priority: undefined,
            })
          }
          icon={<Inbox size={14} />}
          label="Todas"
          count={counts.total}
        />
        <SidebarItem
          active={currentView === "unread"}
          onClick={() => setParam("view", "unread")}
          icon={
            <span className="inline-block size-2.5 rounded-full bg-primary" />
          }
          label="No leídas"
          count={counts.unread}
        />
        <SidebarItem
          active={currentView === "mentions"}
          onClick={() => setParam("view", "mentions")}
          icon={<Mail size={14} />}
          label="Menciones"
          count={counts.mentions}
        />
        <SidebarItem
          active={currentView === "approvals"}
          onClick={() => setParam("view", "approvals")}
          icon={<Filter size={14} />}
          label="Aprobaciones"
          count={counts.approvals}
        />
      </nav>

      {categories.length > 0 ? (
        <>
          <div className="my-2 h-px bg-border" />
          <div className="px-2.5 pb-1 pt-1.5 text-[10.5px] font-semibold uppercase tracking-widest text-muted-foreground">
            Categorías
          </div>
          <nav className="flex flex-col gap-0.5">
            <SidebarItem
              active={!category}
              onClick={() => setParam("category", undefined)}
              label="Todas las categorías"
            />
            {categories.map((cat) => (
              <SidebarItem
                key={cat.code}
                active={category === cat.code}
                onClick={() => setParam("category", cat.code)}
                label={cat.label?.singular ?? cat.code}
              />
            ))}
          </nav>
        </>
      ) : null}

      <div className="my-2 h-px bg-border" />
      <div className="px-2.5 pb-1 pt-1.5 text-[10.5px] font-semibold uppercase tracking-widest text-muted-foreground">
        Prioridad
      </div>
      <nav className="flex flex-col gap-0.5">
        {(
          [
            [undefined, "Cualquier prioridad"],
            ["Urgent", "Urgente"],
            ["High", "Alta"],
            ["Normal", "Normal"],
          ] as const
        ).map(([val, label]) => (
          <SidebarItem
            key={val ?? "any"}
            active={priority === val}
            onClick={() => setParam("priority", val)}
            label={label}
            icon={
              val ? (
                <span
                  className={cn(
                    "inline-block size-2 rounded-full",
                    val === "Urgent" && "bg-rose-500",
                    val === "High" && "bg-amber-500",
                    val === "Normal" && "bg-muted-foreground",
                  )}
                />
              ) : (
                <Filter size={13} />
              )
            }
          />
        ))}
      </nav>
    </aside>
  );
}

function SidebarItem({
  active,
  onClick,
  icon,
  label,
  count,
}: {
  active: boolean;
  onClick: () => void;
  icon?: React.ReactNode;
  label: string;
  count?: number;
}) {
  return (
    <button
      type="button"
      className={cn(
        "flex w-full items-center gap-2.5 rounded-md px-2.5 py-1.5 text-[13px] text-muted-foreground transition-colors",
        active
          ? "border bg-card font-medium text-foreground shadow-sm"
          : "border border-transparent hover:bg-accent hover:text-foreground",
      )}
      onClick={onClick}
    >
      {icon}
      {label}
      {count !== undefined ? (
        <span className="ml-auto font-mono text-[11px] text-muted-foreground">
          {count}
        </span>
      ) : null}
    </button>
  );
}
