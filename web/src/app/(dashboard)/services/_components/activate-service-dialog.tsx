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

import { useActivateService } from "../_hooks/use-activate-service";
import { type ServiceResponse, serviceDisplayName } from "../_types/service";

type ActivateServiceDialogProps = {
  service: ServiceResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ActivateServiceDialog({
  service,
  open,
  onOpenChange,
}: ActivateServiceDialogProps) {
  const { activateService, isPending } = useActivateService();
  const label = service ? (serviceDisplayName(service) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!service) return;
    activateService(
      { params: { path: { serviceId: service.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Reactivar servicio</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Reactivar el servicio{" "}
            <span className="font-medium text-foreground">{label}</span>?
            Volverá a estar disponible.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            disabled={isPending || !service}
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
