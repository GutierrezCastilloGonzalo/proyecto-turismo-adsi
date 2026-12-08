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

import { useDeleteService } from "../_hooks/use-delete-service";
import { type ServiceResponse, serviceDisplayName } from "../_types/service";

type DeleteServiceDialogProps = {
  service: ServiceResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
  redirectToList?: boolean;
};

/** Sin nombre no hay texto que copiar, así que se confirma con ELIMINAR. */
const FALLBACK_CONFIRMATION = "ELIMINAR";

export function DeleteServiceDialog({
  service,
  open,
  onOpenChange,
  redirectToList = false,
}: DeleteServiceDialogProps) {
  const confirmId = useId();
  const { deleteService, isPending } = useDeleteService({ redirectToList });
  const [confirmation, setConfirmation] = useState("");

  useEffect(() => {
    if (!open) setConfirmation("");
  }, [open]);

  const name = service ? serviceDisplayName(service) : null;
  const expected = name ?? FALLBACK_CONFIRMATION;
  const canDelete = Boolean(service) && confirmation.trim() === expected;

  function handleConfirm() {
    if (!service || !canDelete) return;
    deleteService(
      { params: { path: { serviceId: service.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent size="default">
        <AlertDialogHeader>
          <AlertDialogTitle>Eliminar servicio</AlertDialogTitle>
          <AlertDialogDescription>
            Esta acción no se puede deshacer. Se eliminará permanentemente el
            servicio{" "}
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
            disabled={isPending || !service}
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
