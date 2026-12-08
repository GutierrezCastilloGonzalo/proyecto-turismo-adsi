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

import { useDeactivateTag } from "../_hooks/use-deactivate-tag";
import { type TagResponse, tagDisplayName } from "../_types/tag";

type ArchiveTagDialogProps = {
  tag: TagResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveTagDialog({
  tag,
  open,
  onOpenChange,
}: ArchiveTagDialogProps) {
  const { deactivateTag, isPending } = useDeactivateTag();
  const label = tag ? (tagDisplayName(tag) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!tag) return;
    deactivateTag(
      { params: { path: { tagId: tag.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar palabra clave</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar la palabra clave{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !tag}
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
