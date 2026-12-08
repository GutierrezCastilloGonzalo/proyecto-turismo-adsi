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

import { useDeactivateUser } from "../_hooks/use-deactivate-user";
import type { PanelUserListItemDto } from "../_types/user";

type DeactivateUserDialogProps = {
  user: PanelUserListItemDto | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function DeactivateUserDialog({
  user,
  open,
  onOpenChange,
}: DeactivateUserDialogProps) {
  const { deactivateUser, isPending } = useDeactivateUser();

  function handleConfirm() {
    if (!user) return;
    deactivateUser(
      { params: { path: { accountId: user.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  const label = user?.displayName || user?.email || "";

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Desactivar usuario</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Desactivar a{" "}
            <span className="font-medium text-foreground">{label}</span>? No
            podrá iniciar sesión. Sus reservas y datos operativos se conservan.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !user}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Desactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
