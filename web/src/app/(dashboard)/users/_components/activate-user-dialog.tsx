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

import { useActivateUser } from "../_hooks/use-activate-user";
import type { PanelUserListItemDto } from "../_types/user";

type ActivateUserDialogProps = {
  user: PanelUserListItemDto | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateUserDialog({
  user,
  open,
  onOpenChange,
}: ActivateUserDialogProps) {
  const { activateUser, isPending } = useActivateUser();

  function handleConfirm() {
    if (!user) return;
    activateUser(
      { params: { path: { accountId: user.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  const label = user?.displayName || user?.email || "";

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar usuario</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar a{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a poder iniciar sesión en el panel.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !user}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Reactivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
