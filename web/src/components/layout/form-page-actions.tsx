"use client";

import { Loader2Icon } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";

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
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";

type FormPageActionsProps = {
  /** Si falta, no se muestran Cancelar ni Volver al listado (p. ej. Mi cuenta). */
  listHref?: string;
  isView?: boolean;
  isPending?: boolean;
  submitLabel: string;
  isDirty?: boolean;
  submitDisabled?: boolean;
  submitVariant?: "default" | "outline" | "secondary";
  className?: string;
  /** `flush`: pie de FormLayout, sin línea. */
  variant?: "inset" | "flush" | "panel";
};

export function FormPageActions({
  listHref,
  isView = false,
  isPending = false,
  submitLabel,
  isDirty = false,
  submitDisabled = false,
  submitVariant = "default",
  className,
  variant = "flush",
}: FormPageActionsProps) {
  const router = useRouter();
  const [showLeaveDialog, setShowLeaveDialog] = useState(false);

  function handleLeaveAttempt() {
    if (!listHref) return;
    if (isDirty) {
      setShowLeaveDialog(true);
      return;
    }
    router.push(listHref);
  }

  const barClass =
    variant === "panel"
      ? "flex flex-wrap items-center gap-2 rounded-2xl border border-brand-border bg-card px-5 py-4"
      : variant === "inset"
        ? "flex flex-wrap items-center gap-2 border-t border-brand-border pt-6"
        : "flex flex-wrap items-center gap-2";

  if (isView) {
    return (
      <div className={cn(barClass, className)}>
        {listHref ? (
          <Button
            type="button"
            variant="outline"
            nativeButton={false}
            render={<Link href={listHref} />}
          >
            Volver al listado
          </Button>
        ) : null}
      </div>
    );
  }

  return (
    <>
      <div className={cn(barClass, className)}>
        <Button
          type="submit"
          variant={submitVariant}
          disabled={isPending || submitDisabled}
        >
          {isPending ? <Loader2Icon className="animate-spin" /> : null}
          {submitLabel}
        </Button>
        {listHref ? (
          <>
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={handleLeaveAttempt}
            >
              Cancelar
            </Button>
            <Button
              type="button"
              variant="ghost"
              disabled={isPending}
              onClick={handleLeaveAttempt}
              className="sm:ml-auto"
            >
              Volver al listado
            </Button>
          </>
        ) : null}
      </div>

      {listHref ? (
        <AlertDialog open={showLeaveDialog} onOpenChange={setShowLeaveDialog}>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle>¿Descartar cambios?</AlertDialogTitle>
              <AlertDialogDescription>
                Tienes cambios sin guardar en este formulario. Si sales ahora,
                la información modificada se perderá.
              </AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel>Continuar editando</AlertDialogCancel>
              <AlertDialogAction
                variant="destructive"
                onClick={() => {
                  setShowLeaveDialog(false);
                  router.push(listHref);
                }}
              >
                Descartar y salir
              </AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      ) : null}
    </>
  );
}
