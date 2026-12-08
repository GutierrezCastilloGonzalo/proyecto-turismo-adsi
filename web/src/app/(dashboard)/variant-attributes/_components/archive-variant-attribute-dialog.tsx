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

type ArchiveVariantAttributeDialogProps = {
  attribute: VariantAttributeResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveVariantAttributeDialog({
  attribute,
  open,
  onOpenChange,
}: ArchiveVariantAttributeDialogProps) {
  const { deactivateAsync, isPending } = useToggleVariantAttribute();

  async function handleConfirm() {
    if (!attribute) return;
    await deactivateAsync(attribute.id);
    onOpenChange(false);
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar eje</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el eje{" "}
            <span className="font-medium text-foreground">
              {attribute ? variantAttributeDisplayName(attribute) : ""}
            </span>
            ? Dejará de ofrecerse para tarifarios nuevos, pero los tours que ya
            lo usan no se tocan.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !attribute}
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
