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

import { useDeactivateTourCategory } from "../_hooks/use-deactivate-tour-category";
import {
  type TourCategoryResponse,
  tourCategoryDisplayName,
} from "../_types/tour-category";

type ArchiveTourCategoryDialogProps = {
  tourCategory: TourCategoryResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveTourCategoryDialog({
  tourCategory,
  open,
  onOpenChange,
}: ArchiveTourCategoryDialogProps) {
  const { deactivateTourCategory, isPending } = useDeactivateTourCategory();
  const label = tourCategory
    ? (tourCategoryDisplayName(tourCategory) ?? "sin nombre")
    : "";

  function handleConfirm() {
    if (!tourCategory) return;
    deactivateTourCategory(
      { params: { path: { tourCategoryId: tourCategory.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar categoría</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar la categoría{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !tourCategory}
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
