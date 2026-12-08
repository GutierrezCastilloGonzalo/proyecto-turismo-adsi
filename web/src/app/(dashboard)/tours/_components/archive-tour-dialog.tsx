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

import { useDeactivateTour } from "../_hooks/use-deactivate-tour";
import { type TourResponse, tourDisplayName } from "../_types/tour";

type ArchiveTourDialogProps = {
  tour: TourResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveTourDialog({
  tour,
  open,
  onOpenChange,
}: ArchiveTourDialogProps) {
  const { deactivateTour, isPending } = useDeactivateTour();
  const label = tour ? (tourDisplayName(tour) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!tour) return;
    deactivateTour(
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
          <AlertDialogTitle>Archivar tour</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el tour{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !tour}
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
