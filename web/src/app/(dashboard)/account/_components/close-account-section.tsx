"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import { useState } from "react";
import { Controller, useForm } from "react-hook-form";
import { FormSection } from "@/components/layout/form-layout";
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@/components/ui/alert-dialog";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { PasswordInput } from "@/components/ui/password-input";

import { useCloseAccount } from "../_hooks/use-close-account";
import {
  type CloseAccountFormValues,
  closeAccountSchema,
} from "../_schemas/close-account-schema";

export function CloseAccountSection() {
  const [open, setOpen] = useState(false);
  const { closeAccount, isPending } = useCloseAccount();

  const form = useForm<CloseAccountFormValues>({
    resolver: zodResolver(closeAccountSchema),
    defaultValues: { password: "" },
  });

  const handleOpenChange = (next: boolean) => {
    if (!next && isPending) return;
    setOpen(next);
    if (!next) form.reset();
  };

  return (
    <>
      <FormSection
        title="Cerrar cuenta"
        description="Desactiva tu acceso y cierra todas las sesiones. Reservas e historial del negocio se conservan; solo pierdes el login."
      >
        <Button
          type="button"
          variant="destructive"
          size="sm"
          className="w-fit"
          disabled={isPending}
          onClick={() => setOpen(true)}
        >
          Cerrar mi cuenta
        </Button>
      </FormSection>

      <AlertDialog open={open} onOpenChange={handleOpenChange}>
        <AlertDialogContent className="sm:max-w-md">
          <form
            className="contents"
            noValidate
            onSubmit={form.handleSubmit((values) => {
              closeAccount(
                { body: { password: values.password } },
                { onSuccess: () => handleOpenChange(false) },
              );
            })}
          >
            <AlertDialogHeader>
              <AlertDialogTitle>¿Cerrar tu cuenta?</AlertDialogTitle>
              <AlertDialogDescription>
                Esta acción desactiva tu login de inmediato. No elimina reservas
                ni historial del negocio. Para confirmar, escribe tu contraseña.
              </AlertDialogDescription>
            </AlertDialogHeader>

            <FieldGroup>
              <Controller
                name="password"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="close-account-password">
                      Contraseña
                    </FieldLabel>
                    <PasswordInput
                      {...field}
                      id="close-account-password"
                      autoComplete="current-password"
                      disabled={isPending}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>

            <AlertDialogFooter>
              <AlertDialogCancel disabled={isPending}>
                Cancelar
              </AlertDialogCancel>
              <Button type="submit" variant="destructive" disabled={isPending}>
                {isPending ? <Loader2Icon className="animate-spin" /> : null}
                Cerrar cuenta
              </Button>
            </AlertDialogFooter>
          </form>
        </AlertDialogContent>
      </AlertDialog>
    </>
  );
}
