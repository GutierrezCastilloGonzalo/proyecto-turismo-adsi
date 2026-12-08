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

import { useActivateTourCategory } from "../_hooks/use-activate-tour-category";
import {
  type TourCategoryResponse,
  tourCategoryDisplayName,
} from "../_types/tour-category";

type ActivateTourCategoryDialogProps = {
  tourCategory: TourCategoryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateTourCategoryDialog({
  tourCategory,
  open,
  onOpenChange,
}: ActivateTourCategoryDialogProps) {
  const { activateTourCategory, isPending } = useActivateTourCategory();
  const label = tourCategory
    ? (tourCategoryDisplayName(tourCategory) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!tourCategory) return;
    activateTourCategory(
      { params: { path: { tourCategoryId: tourCategory.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar categoría</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la categoría{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !tourCategory}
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
