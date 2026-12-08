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

import { useActivateTag } from "../_hooks/use-activate-tag";
import { type TagResponse, tagDisplayName } from "../_types/tag";

type ActivateTagDialogProps = {
  tag: TagResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateTagDialog({
  tag,
  open,
  onOpenChange,
}: ActivateTagDialogProps) {
  const { activateTag, isPending } = useActivateTag();
  const label = tag ? (tagDisplayName(tag) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!tag) return;
    activateTag(
      { params: { path: { tagId: tag.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar palabra clave</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar la palabra clave{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !tag}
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
