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

import { useToggleVariantAttribute } from "../_hooks/use-variant-attributes";
import {
  type VariantAttributeResponse,
  variantAttributeDisplayName,
} from "../_types/variant-attribute";

type ActivateVariantAttributeDialogProps = {
  attribute: VariantAttributeResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateVariantAttributeDialog({
  attribute,
  open,
  onOpenChange,
}: ActivateVariantAttributeDialogProps) {
  const { activateAsync, isPending } = useToggleVariantAttribute();

  async function handleConfirm() {
    if (!attribute) return;
    await activateAsync(attribute.id);
    onOpenChange(false);
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar eje</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el eje{" "}
            <span className="font-medium text-foreground">
              {attribute ? variantAttributeDisplayName(attribute) : ""}
            </span>
            ? Volverá a ofrecerse en los tarifarios.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !attribute}
            onClick={(event) => {
              event.preventDefault();
              void handleConfirm();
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
