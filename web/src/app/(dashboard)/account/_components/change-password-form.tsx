"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Controller, useForm } from "react-hook-form";

import { FormSection } from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { PasswordInput } from "@/components/ui/password-input";
import { useSession } from "@/hooks/use-auth";

import { useChangePassword } from "../_hooks/use-change-password";
import {
  type ChangePasswordFormValues,
  changePasswordSchema,
} from "../_schemas/change-password-schema";

export function ChangePasswordForm() {
  const { data: session } = useSession();
  const { changePassword, isPending } = useChangePassword();

  const form = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: {
      currentPassword: "",
      newPassword: "",
      confirmPassword: "",
    },
  });

  return (
    <FormSection
      title="Contraseña"
      description="Mínimo 8 caracteres. Tras el cambio seguirás en esta sesión."
    >
      <form
        className="space-y-6"
        noValidate
        onSubmit={form.handleSubmit((values) => {
          changePassword(
            {
              body: {
                currentPassword: values.currentPassword,
                newPassword: values.newPassword,
              },
            },
            {
              onSuccess: () => {
                form.reset();
              },
            },
          );
        })}
      >
        {session?.mustChangePassword ? (
          <p className="rounded-xl border border-amber-500/40 bg-amber-500/10 px-3 py-2 text-sm text-amber-900 dark:text-amber-200">
            Tu cuenta requiere un cambio de contraseña obligatorio antes de
            continuar.
          </p>
        ) : null}

        <FieldGroup>
          <Controller
            name="currentPassword"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor="current-password">
                  Contraseña actual
                </FieldLabel>
                <PasswordInput
                  {...field}
                  id="current-password"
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
          <Controller
            name="newPassword"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor="new-password">Nueva contraseña</FieldLabel>
                <PasswordInput
                  {...field}
                  id="new-password"
                  autoComplete="new-password"
                  disabled={isPending}
                  aria-invalid={fieldState.invalid}
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />
          <Controller
            name="confirmPassword"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor="confirm-password">
                  Confirmar nueva contraseña
                </FieldLabel>
                <PasswordInput
                  {...field}
                  id="confirm-password"
                  autoComplete="new-password"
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

        <FormPageActions
          submitLabel="Actualizar contraseña"
          isPending={isPending}
          isDirty={form.formState.isDirty}
        />
      </form>
    </FormSection>
  );
}
