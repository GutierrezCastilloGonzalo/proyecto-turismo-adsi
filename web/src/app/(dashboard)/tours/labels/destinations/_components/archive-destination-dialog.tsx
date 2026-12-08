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

import { useDeactivateDestination } from "../_hooks/use-deactivate-destination";
import {
  type DestinationResponse,
  destinationDisplayName,
} from "../_types/destination";

type ArchiveDestinationDialogProps = {
  destination: DestinationResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveDestinationDialog({
  destination,
  open,
  onOpenChange,
}: ArchiveDestinationDialogProps) {
  const { deactivateDestination, isPending } = useDeactivateDestination();
  const label = destination
    ? (destinationDisplayName(destination) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!destination) return;
    deactivateDestination(
      { params: { path: { destinationId: destination.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar destino</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el destino{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !destination}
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
