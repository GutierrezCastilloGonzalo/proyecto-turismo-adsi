"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Controller, useForm } from "react-hook-form";
import { toast } from "sonner";
import { z } from "zod";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import type { FetchErrorResponse } from "@/lib/api";

import { useStartThread } from "../../_hooks/correspondence-hooks";

const newThreadSchema = z.object({
  toAddress: z
    .string()
    .min(1, "El destinatario es obligatorio")
    .email("Correo inválido"),
  subject: z.string().min(1, "El asunto es obligatorio").max(300),
  bodyText: z.string().min(1, "El mensaje es obligatorio"),
});

type NewThreadFormValues = z.infer<typeof newThreadSchema>;

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onCreated: (threadId: string) => void;
};

export function NewThreadDialog({ open, onOpenChange, onCreated }: Props) {
  const startThread = useStartThread();

  const form = useForm<NewThreadFormValues>({
    resolver: zodResolver(newThreadSchema),
    defaultValues: { toAddress: "", subject: "", bodyText: "" },
  });

  function handleOpenChange(next: boolean) {
    if (!next) form.reset();
    onOpenChange(next);
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="sm:max-w-md">
        <form
          onSubmit={form.handleSubmit((values) => {
            startThread.mutate(
              { body: values },
              {
                onSuccess: (data) => {
                  form.reset();
                  onOpenChange(false);
                  onCreated(data.threadId);
                },
                onError: (error) => {
                  const err = error as unknown as FetchErrorResponse;
                  toast.error(
                    err?.message || "No se pudo iniciar la conversación",
                  );
                },
              },
            );
          })}
        >
          <DialogHeader>
            <DialogTitle>Nueva conversación</DialogTitle>
            <DialogDescription>
              Se enviará un correo real desde tu buzón conectado.
            </DialogDescription>
          </DialogHeader>

          <FieldGroup className="py-4">
            <Controller
              name="toAddress"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor="new-thread-to">Destinatario</FieldLabel>
                  <Input
                    {...field}
                    id="new-thread-to"
                    type="email"
                    placeholder="cliente@correo.com"
                    disabled={startThread.isPending}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="subject"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor="new-thread-subject">Asunto</FieldLabel>
                  <Input
                    {...field}
                    id="new-thread-subject"
                    disabled={startThread.isPending}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <Controller
              name="bodyText"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor="new-thread-body">Mensaje</FieldLabel>
                  <Textarea
                    {...field}
                    id="new-thread-body"
                    className="min-h-28"
                    disabled={startThread.isPending}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FieldGroup>

          <DialogFooter>
            <Button type="submit" disabled={startThread.isPending}>
              Enviar
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
