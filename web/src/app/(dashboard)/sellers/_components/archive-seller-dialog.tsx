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

import { useDeactivateSeller } from "../_hooks/use-deactivate-seller";
import type { SellerResponse } from "../_types/seller";

type ArchiveSellerDialogProps = {
  seller: SellerResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveSellerDialog({
  seller,
  open,
  onOpenChange,
}: ArchiveSellerDialogProps) {
  const { deactivateSeller, isPending } = useDeactivateSeller();

  function handleConfirm() {
    if (!seller) return;
    deactivateSeller(
      {
        params: {
          path: { sellerId: seller.id },
        },
      },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar asesor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el asesor{" "}
            <span className="font-medium text-foreground">
              {seller?.displayName ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !seller}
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
