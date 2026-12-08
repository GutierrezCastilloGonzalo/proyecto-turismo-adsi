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

import { useActivateLanguage } from "../_hooks/use-activate-language";
import type { LanguageResponse } from "../_types/language";

type ActivateLanguageDialogProps = {
  language: LanguageResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateLanguageDialog({
  language,
  open,
  onOpenChange,
}: ActivateLanguageDialogProps) {
  const { activateLanguage, isPending } = useActivateLanguage();

  function handleConfirm() {
    if (!language) return;
    activateLanguage(
      { params: { path: { languageId: language.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar idioma</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el idioma{" "}
            <span className="font-medium text-foreground">
              {language?.code ?? ""}
            </span>
            ? Volverá a estar disponible para uso.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !language}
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
