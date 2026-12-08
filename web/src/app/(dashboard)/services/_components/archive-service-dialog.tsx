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

import { useDeactivateService } from "../_hooks/use-deactivate-service";
import { type ServiceResponse, serviceDisplayName } from "../_types/service";

type ArchiveServiceDialogProps = {
  service: ServiceResponse | null;
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

export function ArchiveServiceDialog({
  service,
  open,
  onOpenChange,
}: ArchiveServiceDialogProps) {
  const { deactivateService, isPending } = useDeactivateService();
  const label = service ? (serviceDisplayName(service) ?? "sin nombre") : "";

  function handleConfirm() {
    if (!service) return;
    deactivateService(
      { params: { path: { serviceId: service.id } } },
      { onSuccess: () => onOpenChange(false) },
    );
  }

  return (
    <AlertDialog open={open} onOpenChange={onOpenChange}>
      <AlertDialogContent>
        <AlertDialogHeader>
          <AlertDialogTitle>Archivar servicio</AlertDialogTitle>
          <AlertDialogDescription>
            ¿Archivar el servicio{" "}
            <span className="font-medium text-foreground">{label}</span>? Dejará
            de estar disponible, pero no se eliminará y conserva sus
            traducciones.
          </AlertDialogDescription>
        </AlertDialogHeader>
        <AlertDialogFooter>
          <AlertDialogCancel disabled={isPending}>Cancelar</AlertDialogCancel>
          <AlertDialogAction
            variant="destructive"
            disabled={isPending || !service}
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
