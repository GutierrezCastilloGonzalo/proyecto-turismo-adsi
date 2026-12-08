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

import { useActivateRole } from "../_hooks/use-activate-role";
import type { RoleDto } from "../_types/role";

type ActivateRoleDialogProps = {
  role: RoleDto | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateRoleDialog({
  role,
  open,
  onOpenChange,
}: ActivateRoleDialogProps) {
  const { activateRole, isPending } = useActivateRole();

  function handleConfirm() {
    if (!role) return;
    activateRole(
      { params: { path: { roleId: role.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar rol</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el rol{" "}
            <span className="font-medium text-foreground">
              {role?.name ?? ""}
            </span>
            ? Volverá a estar disponible para asignarse a cuentas.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !role}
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
