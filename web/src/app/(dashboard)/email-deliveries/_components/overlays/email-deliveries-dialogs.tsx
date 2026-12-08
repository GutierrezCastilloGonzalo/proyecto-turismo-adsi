"use client";

import { useEffect } from "react";
import { toast } from "sonner";

import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { getErrorMessage } from "@/lib/api";

import { useEmailDeliveryRetry } from "../../_hooks/email-deliveries-hooks";

type Props = {
  retryId: string | undefined;
  onRetryClose: () => void;
};

export function EmailDeliveriesDialogs({ retryId, onRetryClose }: Props) {
  const retry = useEmailDeliveryRetry();
  const { error, isError, isPending, isSuccess, mutate, reset } = retry;

  useEffect(() => {
    if (isSuccess) {
      toast.success("Reintento programado");
      onRetryClose();
      reset();
    }
  }, [isSuccess, onRetryClose, reset]);

  useEffect(() => {
    if (isError) {
      toast.error(getErrorMessage(error, "No se pudo programar el reintento."));
      reset();
    }
  }, [error, isError, reset]);

  return (
    <ConfirmDialog
      open={Boolean(retryId)}
      onOpenChange={(open) => {
        if (!open && !isPending) onRetryClose();
      }}
      title="Programar reintento"
      description="Se creará un nuevo intento manual respetando la idempotencia y los límites operativos de la entrega."
      confirmLabel={isPending ? "Programando…" : "Confirmar reintento"}
      isPending={isPending}
      disabled={!retryId}
      onConfirm={() => {
        if (retryId) {
          mutate({ params: { path: { id: retryId } } });
        }
      }}
    />
  );
}
