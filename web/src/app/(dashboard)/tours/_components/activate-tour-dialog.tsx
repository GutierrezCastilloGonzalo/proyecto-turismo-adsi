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

import { useActivateTour } from "../_hooks/use-activate-tour";
import { type TourResponse, tourDisplayName } from "../_types/tour";

type ActivateTourDialogProps = {
  tour: TourResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateTourDialog({
  tour,
  open,
  onOpenChange,
}: ActivateTourDialogProps) {
  const { activateTour, isPending } = useActivateTour();
  const label = tour ? (tourDisplayName(tour) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!tour) return;
    activateTour(
      { params: { path: { tourId: tour.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar tour</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el tour{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !tour}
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
