"use client";

import { Loader2Icon } from "lucide-react";
import { useEffect, useId, useState } from "react";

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
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";

import { useDeleteTag } from "../_hooks/use-delete-tag";
import { type TagResponse, tagDisplayName } from "../_types/tag";

type DeleteTagDialogProps = {
  tag: TagResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

/** Sin nombre no hay texto que copiar, así que se confirma con ELIMINAR. */
const FALLBACK_CONFIRMATION = "ELIMINAR";

export function DeleteTagDialog({
  tag,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteTagDialogProps) {
  const confirmId = useId();
  const { deleteTag, isPending } = useDeleteTag({ redirectToList });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const name = tag ? tagDisplayName(tag) : null;
  const expected = name ?? FALLBACK_CONFIRMATION;
  const canDelete = Boolean(tag) && confirmation.trim() === expected;

  function handleConfirm() {
    if (!tag || !canDelete) return;
    deleteTag(
      { params: { path: { tagId: tag.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar palabra clave</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente el
            tag{" "}
            <span className="font-medium text-foreground">
              {name ?? "sin nombre"}
            </span>{" "}
            junto con todas sus traducciones, en todos los idiomas.
          </AlertDialogDescription>
        </AlertDialogHeader>

        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe <span className="font-medium">{expected}</span> para
            confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={expected}
            disabled={isPending || !tag}
            autoComplete="off"
          />
        </Field>

        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !canDelete}
            onClick={(event) => {
              event.preventDefault();
              handleConfirm();
            }}
          >
            {isPending ? <Loader2Icon className="animate-spin" /> : null}
            Eliminar
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
