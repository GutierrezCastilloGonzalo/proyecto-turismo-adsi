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

import { useDeactivateLanguage } from "../_hooks/use-deactivate-language";
import type { LanguageResponse } from "../_types/language";

type ArchiveLanguageDialogProps = {
  language: LanguageResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveLanguageDialog({
  language,
  open,
  onOpenChange,
}: ArchiveLanguageDialogProps) {
  const { deactivateLanguage, isPending } = useDeactivateLanguage();

  function handleConfirm() {
    if (!language) return;
    deactivateLanguage(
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
          <AlertDialogTitle>Archivar idioma</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el idioma{" "}
            <span className="font-medium text-foreground">
              {language?.code ?? ""}
            </span>
            ? Dejará de estar disponible para uso, pero no se eliminará y su
            código seguirá reservado.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !language}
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
