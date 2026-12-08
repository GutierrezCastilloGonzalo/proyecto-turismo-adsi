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

import { useActivateDestination } from "../_hooks/use-activate-destination";
import {
  type DestinationResponse,
  destinationDisplayName,
} from "../_types/destination";

type ActivateDestinationDialogProps = {
  destination: DestinationResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateDestinationDialog({
  destination,
  open,
  onOpenChange,
}: ActivateDestinationDialogProps) {
  const { activateDestination, isPending } = useActivateDestination();
  const label = destination
    ? (destinationDisplayName(destination) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!destination) return;
    activateDestination(
      { params: { path: { destinationId: destination.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar destino</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el destino{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !destination}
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
