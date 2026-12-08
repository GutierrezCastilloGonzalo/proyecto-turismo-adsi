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

import { useActivateSeller } from "../_hooks/use-activate-seller";
import type { SellerResponse } from "../_types/seller";

type ActivateSellerDialogProps = {
  seller: SellerResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateSellerDialog({
  seller,
  open,
  onOpenChange,
}: ActivateSellerDialogProps) {
  const { activateSeller, isPending } = useActivateSeller();

  function handleConfirm() {
    if (!seller) return;
    activateSeller(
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
          <AlertDialogTitle>Reactivar asesor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el asesor{" "}
            <span className="font-medium text-foreground">
              {seller?.displayName ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !seller}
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
