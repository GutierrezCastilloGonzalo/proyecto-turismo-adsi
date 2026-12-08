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

export function ArchiveVariantAttributeValueDialog({
  value,
  open,
  onOpenChange,
}: Props) {
  const { deactivateAsync, isPending } = useToggleVariantAttributeValue();

  async function handleConfirm() {
    if (!value) return;
    await deactivateAsync(value.id);
    onOpenChange(false);
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar valor</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el valor{" "}
            <span className="font-medium text-foreground">
              {value?.name ?? value?.code ?? ""}
            </span>
            ? Dejará de ofrecerse para tarifarios nuevos, pero los tours que ya
            lo usan no se tocan.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !value}
            onClick={(event) => {
              event.preventDefault();
              void handleConfirm();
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
