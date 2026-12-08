"use client";

import { MonitorIcon, SmartphoneIcon, WifiOffIcon } from "lucide-react";
import { useMemo, useState } from "react";
import { FormLayout, FormSection } from "@/components/layout/form-layout";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

import { useSessions } from "../_hooks/use-sessions";
import type { SessionListItem } from "../_types/account";
import {
  RevokeOtherSessionsDialog,
  RevokeSessionDialog,
} from "./session-dialogs";

function formatDate(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", {
      dateStyle: "medium",
      timeStyle: "short",
    }).format(new Date(value));
  } catch {
    return value;
  }
}

function summarizeUserAgent(userAgent: string | null) {
  if (!userAgent) return "Dispositivo desconocido";
  const ua = userAgent;
  let browser = "Navegador";
  if (/Edg\//i.test(ua)) browser = "Edge";
  else if (/Chrome\//i.test(ua)) browser = "Chrome";
  else if (/Firefox\//i.test(ua)) browser = "Firefox";
  else if (/Safari\//i.test(ua)) browser = "Safari";

  let os = "";
  if (/Windows/i.test(ua)) os = "Windows";
  else if (/Mac OS X|Macintosh/i.test(ua)) os = "macOS";
  else if (/Android/i.test(ua)) os = "Android";
  else if (/iPhone|iPad/i.test(ua)) os = "iOS";
  else if (/Linux/i.test(ua)) os = "Linux";

  return [browser, os].filter(Boolean).join(" · ") || ua.slice(0, 60);
}

function SessionRow({
  session,
  onRevoke,
}: {
  session: SessionListItem;
  onRevoke: (session: SessionListItem) => void;
}) {
  const isMobile = /Mobile|Android|iPhone|iPad/i.test(session.userAgent ?? "");
  const Icon = isMobile ? SmartphoneIcon : MonitorIcon;

  return (
    <div
      className={cn(
        "flex flex-col gap-3 rounded-xl border p-4 sm:flex-row sm:items-center sm:justify-between",
        session.isCurrent
          ? "border-primary/40 bg-primary/5 shadow-2xs dark:bg-primary/10"
          : "border-border/60 bg-card",
      )}
    >
      <div className="flex min-w-0 gap-3">
        <div
          className={cn(
            "flex size-10 shrink-0 items-center justify-center rounded-lg",
            session.isCurrent ? "bg-primary/15 text-primary" : "bg-muted",
          )}
        >
          <Icon
            className={cn(
              "size-4",
              !session.isCurrent && "text-muted-foreground",
            )}
          />
        </div>
        <div className="min-w-0 space-y-1.5">
          <div className="flex flex-wrap items-center gap-2">
            <p className="truncate text-sm font-medium">
              {summarizeUserAgent(session.userAgent)}
            </p>
            {session.isCurrent ? (
              <Badge variant="default">Esta sesión</Badge>
            ) : null}
            {session.isPersistent ? (
              <Badge variant="outline">Recordarme</Badge>
            ) : null}
          </div>
          <div className="space-y-0.5 text-xs text-muted-foreground">
            <p>IP {session.ipAddress || "—"}</p>
            <p>
              Inicio {formatDate(session.createdAt)} · Expira{" "}
              {formatDate(session.expiresAt)}
            </p>
          </div>
        </div>
      </div>
      {!session.isCurrent ? (
        <Button
          type="button"
          variant="outline"
          size="sm"
          className="shrink-0"
          onClick={() => onRevoke(session)}
        >
          Cerrar sesión
        </Button>
      ) : (
        <p className="text-xs font-medium text-muted-foreground sm:text-right">
          Dispositivo actual
        </p>
      )}
    </div>
  );
}

export function SessionsList() {
  const { data, isLoading, isError, refetch } = useSessions();
  const sessions = data ?? [];

  const [revokeTarget, setRevokeTarget] = useState<SessionListItem | null>(
    null,
  );
  const [revokeOthersOpen, setRevokeOthersOpen] = useState(false);

  const sortedSessions = useMemo(
    () =>
      [...sessions].sort((a, b) => Number(b.isCurrent) - Number(a.isCurrent)),
    [sessions],
  );

  const otherCount = useMemo(
    () => sessions.filter((s) => !s.isCurrent).length,
    [sessions],
  );

  if (isLoading) {
    return (
      <FormLayout>
        <Skeleton className="h-6 w-48" />
        <Skeleton className="h-4 w-72" />
        <Skeleton className="h-20 w-full rounded-xl" />
        <Skeleton className="h-20 w-full rounded-xl" />
      </FormLayout>
    );
  }

  if (isError) {
    return (
      <FormLayout>
        <div className="flex flex-col items-center gap-3 py-10 text-center">
          <WifiOffIcon className="size-5 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">
            No se pudieron cargar las sesiones.
          </p>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => {
              void refetch();
            }}
          >
            Reintentar
          </Button>
        </div>
      </FormLayout>
    );
  }

  return (
    <>
      <FormLayout>
        <FormSection
          title="Sesiones activas"
          description={`${sessions.length} sesión${sessions.length === 1 ? "" : "es"} · cierra las que no reconozcas.`}
        >
          <div className="mb-4">
            <Button
              type="button"
              variant="outline"
              size="sm"
              disabled={otherCount === 0}
              onClick={() => setRevokeOthersOpen(true)}
            >
              Cerrar otras ({otherCount})
            </Button>
          </div>
          {sortedSessions.length === 0 ? (
            <div className="rounded-xl border border-dashed border-border/70 px-4 py-8 text-center text-sm text-muted-foreground">
              No hay sesiones activas.
            </div>
          ) : (
            <div className="grid grid-cols-1 gap-3 @3xl/main:grid-cols-2">
              {sortedSessions.map((session) => (
                <SessionRow
                  key={session.id}
                  session={session}
                  onRevoke={setRevokeTarget}
                />
              ))}
            </div>
          )}
        </FormSection>
      </FormLayout>

      <RevokeSessionDialog
        session={revokeTarget}
        open={Boolean(revokeTarget)}
        onOpenChange={(open) => {
          if (!open) setRevokeTarget(null);
        }}
      />
      <RevokeOtherSessionsDialog
        open={revokeOthersOpen}
        onOpenChange={setRevokeOthersOpen}
      />
    </>
  );
}
