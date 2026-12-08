"use client";

import { Badge } from "@/components/ui/badge";

import { isSystemSeedUser } from "../_lib/system-seed";
import type { PanelUserListItemDto } from "../_types/user";
import { UserStatusBadge } from "./user-status-badge";

type UserSummarySectionProps = {
  user: PanelUserListItemDto;
};

export function UserSummarySection({ user }: UserSummarySectionProps) {
  const protectedUser = isSystemSeedUser(user);

  return (
    <div className="space-y-4">
      <div>
        <div className="flex flex-wrap items-center gap-2">
          <h2 className="text-sm font-medium">Identidad</h2>
          <UserStatusBadge isActive={user.isActive} />
          {protectedUser ? (
            <Badge variant="outline" className="text-[10px]">
              sistema
            </Badge>
          ) : null}
          {user.mustChangePassword ? (
            <Badge variant="outline" className="text-[10px]">
              Debe cambiar password
            </Badge>
          ) : null}
        </div>
        <p className="text-sm text-muted-foreground">
          El nombre sale de la ficha de persona. No se edita desde la cuenta.
        </p>
      </div>

      {protectedUser ? (
        <p className="rounded-lg border border-dashed bg-muted/40 px-3 py-2 text-sm text-muted-foreground">
          Esta es una cuenta de sistema: no se puede desactivar ni alterar de
          forma destructiva.
        </p>
      ) : null}

      <dl className="grid gap-3 text-sm sm:grid-cols-2">
        <div>
          <dt className="text-muted-foreground">Nombre</dt>
          <dd className="font-medium">{user.displayName || "Sin nombre"}</dd>
        </div>
        <div>
          <dt className="text-muted-foreground">Creado</dt>
          <dd>
            {(() => {
              try {
                return new Intl.DateTimeFormat("es-PE", {
                  dateStyle: "medium",
                  timeStyle: "short",
                }).format(new Date(user.createdAt));
              } catch {
                return user.createdAt;
              }
            })()}
          </dd>
        </div>
      </dl>
    </div>
  );
}
