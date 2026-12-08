"use client";

import { ConfirmDialog } from "@/components/ui/confirm-dialog";

import { useDeleteTourItinerary } from "../../_hooks/use-delete-tour-itinerary";
import {
  type ItineraryResponse,
  itineraryDayNumber,
  itineraryDisplayTitle,
} from "../../_types/itinerary";

type DeleteItineraryDialogProps = {
  tourId: string;
  itinerary: ItineraryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function DeleteItineraryDialog({
  tourId,
  itinerary,
  open,
  onOpenChange,
}: DeleteItineraryDialogProps) {
  const { deleteItinerary, isPending } = useDeleteTourItinerary(tourId);

  const title = itinerary ? itineraryDisplayTitle(itinerary) : null;
  const day = itinerary ? itineraryDayNumber(itinerary) : null;

  function handleConfirm() {
    if (!itinerary) return;
    deleteItinerary(
      {
        params: { path: { tourId, itineraryId: itinerary.id } },
      },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <ConfirmDialog
      open={open}
      onOpenChange={onOpenChange}
      title="Eliminar día"
      description={
        <>
          Esta acción no se puede deshacer. Se eliminará permanentemente el{" "}
          <span className="font-medium text-foreground">
            día {day ?? "?"}
            {title ? ` — ${title}` : ""}
          </span>{" "}
          junto con sus traducciones, en todos los idiomas.
        </>
      }
      confirmLabel="Eliminar"
      cancelLabel="Cancelar"
      destructive
      disabled={!itinerary}
      isPending={isPending}
      onConfirm={handleConfirm}
    />
  );
}
