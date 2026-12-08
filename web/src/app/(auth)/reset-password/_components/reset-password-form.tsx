"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Loader2Icon } from "lucide-react";
import Link from "next/link";
import { Controller, useForm } from "react-hook-form";

import { Button, buttonVariants } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { PasswordInput } from "@/components/ui/password-input";
import { cn } from "@/lib/utils";
import {
  useResetPassword,
  useValidateResetToken,
} from "../_hooks/use-reset-password";
import {
  type ResetPasswordFormValues,
  resetPasswordSchema,
} from "../_schemas/reset-password-schema";

type ResetPasswordFormProps = {
  email: string;
  token: string;
};

export function ResetPasswordForm({ email, token }: ResetPasswordFormProps) {
  const { data, isLoading, isError, isFetched } = useValidateResetToken(
    email,
    token,
  );
  const { resetPassword, isPending } = useResetPassword();

  const form = useForm<ResetPasswordFormValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: {
      email,
      token,
      newPassword: "",
      confirmPassword: "",
    },
  });

  if (!email || !token) {
    return (
      <InvalidLink message="El enlace de restablecimiento está incompleto." />
    );
  }

  if (isLoading) {
    return (
      <div className="flex items-center justify-center gap-2 py-8 text-sm text-muted-foreground">
        <Loader2Icon className="size-4 animate-spin" />
        Validando enlace...
      </div>
    );
  }

  if (isError || (isFetched && !data?.valid)) {
    return (
      <InvalidLink message="El enlace no es válido o ya expiró. Solicita uno nuevo." />
    );
  }

  return (
    <form
      onSubmit={form.handleSubmit((values) =>
        resetPassword({
          body: {
            email: values.email.trim(),
            token: values.token,
            newPassword: values.newPassword,
          },
        }),
      )}
      className="space-y-6"
      noValidate
    >
      <FieldGroup>
        <Controller
          name="newPassword"
          control={form.control}
          render={({ field, fieldState }) => (
            <Field data-invalid={fieldState.invalid}>
              <FieldLabel htmlFor="reset-password">Nueva contraseña</FieldLabel>
              <PasswordInput
                {...field}
                id="reset-password"
                autoComplete="new-password"
                placeholder="Mínimo 8 caracteres"
                aria-invalid={fieldState.invalid}
                disabled={isPending}
              />
              <FieldDescription>
                Usa al menos 8 caracteres. Al cambiarla se cerrarán tus otras
                sesiones.
              </FieldDescription>
              {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
            </Field>
          )}
        />

        <Controller
          name="confirmPassword"
          control={form.control}
          render={({ field, fieldState }) => (
            <Field data-invalid={fieldState.invalid}>
              <FieldLabel htmlFor="reset-confirm">
                Confirmar contraseña
              </FieldLabel>
              <PasswordInput
                {...field}
                id="reset-confirm"
                autoComplete="new-password"
                placeholder="Repite la contraseña"
                aria-invalid={fieldState.invalid}
                disabled={isPending}
              />
              {fieldState.invalid && <FieldError errors={[fieldState.error]} />}
            </Field>
          )}
        />
      </FieldGroup>

      <Button type="submit" className="w-full" disabled={isPending}>
        {isPending ? (
          <>
            <Loader2Icon className="animate-spin" />
            Guardando...
          </>
        ) : (
          "Restablecer contraseña"
        )}
      </Button>
    </form>
  );
}

function InvalidLink({ message }: { message: string }) {
  return (
    <div className="space-y-4 text-center">
      <p className="text-sm text-muted-foreground">{message}</p>
      <div className="flex flex-col gap-2">
        <Link
          href="/forgot-password"
          className={cn(buttonVariants({ variant: "default" }), "w-full")}
        >
          Solicitar nuevo enlace
        </Link>
        <Link
          href="/login"
          className={cn(buttonVariants({ variant: "ghost" }), "w-full")}
        >
          Volver al inicio de sesión
        </Link>
      </div>
    </div>
  );
}
