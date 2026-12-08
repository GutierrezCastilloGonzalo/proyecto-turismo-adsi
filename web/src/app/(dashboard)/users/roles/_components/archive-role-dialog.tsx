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

import { useDeactivateRole } from "../_hooks/use-deactivate-role";
import type { RoleDto } from "../_types/role";

type ArchiveRoleDialogProps = {
  role: RoleDto | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveRoleDialog({
  role,
  open,
  onOpenChange,
}: ArchiveRoleDialogProps) {
  const { deactivateRole, isPending } = useDeactivateRole();

  function handleConfirm() {
    if (!role) return;
    deactivateRole(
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
          <AlertDialogTitle>Archivar rol</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el rol{" "}
            <span className="font-medium text-foreground">
              {role?.name ?? ""}
            </span>
            ? Dejará de poder asignarse a nuevas cuentas, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !role}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Archivar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
