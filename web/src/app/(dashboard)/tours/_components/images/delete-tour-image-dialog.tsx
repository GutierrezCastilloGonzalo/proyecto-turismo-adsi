"use client";

import { ConfirmDialog } from "@/components/ui/confirm-dialog";

import { useDeleteTourImage } from "../../_hooks/use-delete-tour-image";
import type { TourImageResponse } from "../../_types/tour-image";

type DeleteTourImageDialogProps = {
  tourId: string;
  image: TourImageResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function DeleteTourImageDialog({
  tourId,
  image,
  open,
  onOpenChange,
}: DeleteTourImageDialogProps) {
  const { deleteImage, isPending } = useDeleteTourImage(tourId);

  function handleConfirm() {
    if (!image) return;
    deleteImage(
      {
        params: { path: { tourId, imageId: image.id } },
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
      title="¿Eliminar la imagen?"
      description={
        image?.isCover
          ? "Es la portada del tour. Al eliminarla, la siguiente imagen del orden pasa a ser la portada."
          : "La imagen se elimina del tour y del almacenamiento. No se puede deshacer."
      }
      confirmLabel="Eliminar"
      cancelLabel="Cancelar"
      destructive
      disabled={!image}
      isPending={isPending}
      onConfirm={handleConfirm}
    />
  );
}
