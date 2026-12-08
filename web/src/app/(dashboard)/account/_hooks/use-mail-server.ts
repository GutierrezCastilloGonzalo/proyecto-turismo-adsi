"use client";

import { toast } from "sonner";

import { backend, type FetchErrorResponse } from "@/lib/api";

const MAILBOX_INVALIDATES = ["/api/correspondence/mailbox"] as const;

export function useMailServer() {
  const query = backend.useQuery("get", "/api/correspondence/mailbox", {});

  const configureMutation = backend.useMutation(
    "put",
    "/api/correspondence/mailbox",
    {
      meta: { invalidates: MAILBOX_INVALIDATES },
      onSuccess: () => {
        toast.success("Buzón de correo conectado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo conectar el buzón de correo");
      },
    },
  );

  const disconnectMutation = backend.useMutation(
    "delete",
    "/api/correspondence/mailbox",
    {
      meta: { invalidates: MAILBOX_INVALIDATES },
      onSuccess: () => {
        toast.success("Buzón de correo desconectado");
      },
      onError: (error) => {
        const err = error as unknown as FetchErrorResponse;
        toast.error(err?.message || "No se pudo desconectar el buzón");
      },
    },
  );

  return {
    mailbox: query.data,
    isLoading: query.isLoading,
    configure: configureMutation.mutate,
    isConfiguring: configureMutation.isPending,
    disconnect: disconnectMutation.mutate,
    isDisconnecting: disconnectMutation.isPending,
  };
}
