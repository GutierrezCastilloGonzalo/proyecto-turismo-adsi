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

import { useSetDefaultLanguage } from "../_hooks/use-set-default-language";
import type { LanguageResponse } from "../_types/language";

type SetDefaultLanguageDialogProps = {
  language: LanguageResponse | null;
  currentDefault: LanguageResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function SetDefaultLanguageDialog({
  language,
  currentDefault,
  open,
  onOpenChange,
}: SetDefaultLanguageDialogProps) {
  const { setDefaultLanguage, isPending } = useSetDefaultLanguage();

  function handleConfirm() {
    if (!language) return;
    setDefaultLanguage(
      { params: { path: { languageId: language.id } } },
      {
        onSuccess: () => onOpenChange(false),
      },
    );
  }

  const replaced =
    currentDefault && currentDefault.id !== language?.id
      ? currentDefault
      : null;

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Definir idioma predeterminado</AlertDialogTitle>
          <AlertDialogDescription>
            {replaced ? (
              <>
                <span className="font-medium text-foreground">
                  {replaced.name}
                </span>{" "}
                dejará de ser el predeterminado y pasará a serlo{" "}
                <span className="font-medium text-foreground">
                  {language?.name ?? ""}
                </span>
                . Sólo puede haber un idioma predeterminado a la vez.
              </>
            ) : (
              <>
                <span className="font-medium text-foreground">
                  {language?.name ?? ""}
                </span>{" "}
                pasará a ser el idioma predeterminado del sistema.
              </>
            )}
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
            Definir predeterminado
          </AlertDialogAction>
        </AlertDialogFooter>
      </AlertDialogContent>
    </AlertDialog>
  );
}
