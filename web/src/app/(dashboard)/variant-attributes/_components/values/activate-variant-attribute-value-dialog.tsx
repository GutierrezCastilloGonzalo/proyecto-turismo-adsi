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

import { useToggleVariantAttributeValue } from "../../_hooks/use-variant-attribute-values";
import type { VariantAttributeValueResponse } from "../../_types/variant-attribute";

type Props = {
  value: VariantAttributeValueResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateVariantAttributeValueDialog({
  value,
  open,
  onOpenChange,
}: Props) {
  const { activateAsync, isPending } = useToggleVariantAttributeValue();

  async function handleConfirm() {
    if (!value) return;
    await activateAsync(value.id);
    onOpenChange(false);
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar valor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el valor{" "}
            <span className="font-medium text-foreground">
              {value?.name ?? value?.code ?? ""}
            </span>
            ? Volverá a ofrecerse en los tarifarios.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !value}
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
