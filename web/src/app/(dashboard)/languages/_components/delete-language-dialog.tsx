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

import { useDeleteLanguage } from "../_hooks/use-delete-language";
import type { LanguageResponse } from "../_types/language";

type DeleteLanguageDialogProps = {
  language: LanguageResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

export function DeleteLanguageDialog({
  language,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteLanguageDialogProps) {
  const confirmId = useId();
  const { deleteLanguage, isPending } = useDeleteLanguage({ redirectToList });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const canDelete =
    Boolean(language) && confirmation.trim() === (language?.code ?? "");

  function handleConfirm() {
    if (!language || !canDelete) return;
    deleteLanguage(
      { params: { path: { languageId: language.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar idioma</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente el
            idioma{" "}
            <span className="font-medium text-foreground">
              {language?.code ?? ""}
            </span>
            . Si ya tiene reservas o traducciones asociadas, el sistema
            rechazará la operación: en ese caso archívalo en vez de eliminarlo.
          </AlertDialogDescription>
        </AlertDialogHeader>

        <Field>
          <FieldLabel htmlFor={confirmId}>
            Escribe <span className="font-medium">{language?.code}</span> para
            confirmar
          </FieldLabel>
          <Input
            id={confirmId}
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder={language?.code}
            disabled={isPending || !language}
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
