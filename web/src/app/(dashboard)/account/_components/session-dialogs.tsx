"use client";

import { Loader2Icon } from "lucide-react";

import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";

import { useRevokeOtherSessions } from "../_hooks/use-revoke-other-sessions";
import { useRevokeSession } from "../_hooks/use-revoke-session";
import type { SessionListItem } from "../_types/account";

type RevokeSessionDialogProps = {
  session: SessionListItem | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function RevokeSessionDialog({
  session,
  open,
  onOpenChange,
}: RevokeSessionDialogProps) {
  const { revokeSession, isPending } = useRevokeSession();

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Cerrar sesión</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Cerrar esta sesión
            {session?.isCurrent ? " (es tu sesión actual)" : ""}? Deberás
            iniciar sesión de nuevo en ese dispositivo.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !session}
            onClick={(event) => {
              event.preventDefault();
              if (!session) return;
              revokeSession(
                { params: { path: { id: session.id } } },
                { onSuccess: () => onOpenChange(false) },
              );
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Cerrar sesión
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}

type RevokeOtherSessionsDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function RevokeOtherSessionsDialog({
  open,
  onOpenChange,
}: RevokeOtherSessionsDialogProps) {
  const { revokeOtherSessions, isPending } = useRevokeOtherSessions();

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Cerrar otras sesiones</AlertDialogTitle>
          <AlertDialogDescription>
            Se cerrarán todas las sesiones activas excepto la actual. Los demás
            dispositivos tendrán que volver a iniciar sesión.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending}
            onClick={(event) => {
              event.preventDefault();
              revokeOtherSessions({}, { onSuccess: () => onOpenChange(false) });
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Cerrar otras
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
