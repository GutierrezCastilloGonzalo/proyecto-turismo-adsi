"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";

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
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useDeleteTour } from "../_hooks/use-delete-tour";
import { type TourResponse, tourDisplayName } from "../_types/tour";

type DeleteTourDialogProps = {
  tour: TourResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

/** Un tour sin nombre no tiene texto que copiar, así que se confirma con ELIMINAR. */
const FALLBACK_CONFIRMATION = "ELIMINAR";

export function DeleteTourDialog({
  tour,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteTourDialogProps) {
  const confirmId = useId();
  const { deleteTour, isPending } = useDeleteTour({ redirectToList });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const name = tour ? tourDisplayName(tour) : null;
  const expected = name ?? FALLBACK_CONFIRMATION;
  const canDelete = Boolean(tour) && confirmation.trim() === expected;

  function handleConfirm() {
    if (!tour || !canDelete) return;
    deleteTour(
      { params: { path: { tourId: tour.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar tour</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente el
            tour{" "}
            <span className="font-medium text-foreground">
              {name ?? "sin nombre"}
            </span>{" "}
            junto con todas sus traducciones, en todos los idiomas.
          </AlertDialogDescription>
        </AlertDialogHeader>

        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe <span className="font-medium">{expected}</span> para
            confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={expected}
            disabled={isPending || !tour}
            autoComplete="off"
          />
        </Field>

        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !canDelete}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Eliminar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
