"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useEffect, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";

import {
  FormBand,
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { PasswordInput } from "@/components/ui/password-input";
import { Skeleton } from "@/components/ui/skeleton";

import { useSaveUser } from "../_hooks/use-save-user";
import { useUserRoles } from "../_hooks/use-user-roles";
import {
  createEditUserSchema,
  type EditUserFormValues,
} from "../_schemas/edit-user.schema";
import type { PanelUserListItemDto } from "../_types/user";
import { UserRolesPicker } from "./user-roles-picker";
import { UserSummarySection } from "./user-summary-section";

type UserEditFormProps = {
  user: PanelUserListItemDto;
  canEdit: boolean;
  canViewRoles: boolean;
};

export function UserEditForm({
  user,
  canEdit,
  canViewRoles,
}: UserEditFormProps) {
  const rolesQuery = useUserRoles(user.id, canViewRoles);
  const { saveUser, isPending } = useSaveUser(user.id);
  const previousRoleIds = rolesQuery.data?.roles.map((role) => role.id) ?? [];
  const isView = !canEdit;

  const schema = useMemo(
    () => createEditUserSchema(canViewRoles && canEdit),
    [canViewRoles, canEdit],
  );

  const form = useForm<EditUserFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: user.email,
      roleIds: [],
      password: "",
      confirmPassword: "",
    },
  });

  useEffect(() => {
    form.reset({
      email: user.email,
      roleIds: previousRoleIds,
      password: "",
      confirmPassword: "",
    });
  }, [form, user.email, rolesQuery.data]);

  const disabled = isView || isPending;

  if (canViewRoles && rolesQuery.isLoading) {
    return (
      <FormLayout>
        <FormRow>
          <FormSection>
            <UserSummarySection user={user} />
          </FormSection>
          <FormSection>
            <Skeleton className="h-24 w-full" />
          </FormSection>
        </FormRow>
        <FormBand>
          <Skeleton className="h-32 w-full" />
        </FormBand>
      </FormLayout>
    );
  }

  return (
    <form
      noValidate
      onSubmit={form.handleSubmit(async (values) => {
        if (isView) return;
        await saveUser({
          email: values.email,
          previousEmail: user.email,
          roleIds: values.roleIds,
          previousRoleIds,
          password: values.password,
          includeRoles: canViewRoles && canEdit,
        });
        form.reset({
          email: values.email.trim(),
          roleIds: values.roleIds,
          password: "",
          confirmPassword: "",
        });
      })}
    >
      <FormLayout>
        <FormRow>
          <FormSection>
            <UserSummarySection user={user} />
          </FormSection>

          <FormSection
            title="Correo de acceso"
            description="Correo con el que inicia sesión este usuario."
          >
            <FieldGroup>
              <Controller
                name="email"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="edit-user-email">
                      Correo electrónico
                    </FieldLabel>
                    <Input
                      {...field}
                      id="edit-user-email"
                      type="email"
                      autoComplete="off"
                      disabled={disabled}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>
          </FormSection>
        </FormRow>

        {canViewRoles ? (
          <FormBand
            title="Roles"
            description={
              canEdit ? "Asigna al menos un rol activo." : "Solo lectura."
            }
          >
            <Controller
              name="roleIds"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <UserRolesPicker
                    value={field.value}
                    onChange={field.onChange}
                    pinnedRoles={rolesQuery.data?.roles ?? []}
                    disabled={disabled}
                    aria-invalid={fieldState.invalid}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FormBand>
        ) : null}

        {canEdit ? (
          <FormBand
            title="Contraseña"
            description="Déjala en blanco si no quieres cambiarla."
          >
            <FieldGroup>
              <Controller
                name="password"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="edit-user-password">
                      Nueva contraseña
                    </FieldLabel>
                    <PasswordInput
                      {...field}
                      id="edit-user-password"
                      autoComplete="new-password"
                      placeholder="Opcional"
                      disabled={disabled}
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
                    <FieldLabel htmlFor="edit-user-confirm-password">
                      Confirmar contraseña
                    </FieldLabel>
                    <PasswordInput
                      {...field}
                      id="edit-user-confirm-password"
                      autoComplete="new-password"
                      placeholder="Opcional"
                      disabled={disabled}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>
          </FormBand>
        ) : null}

        <FormPageActions
          listHref="/users"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel="Guardar cambios"
          variant="flush"
        />
      </FormLayout>
    </form>
  );
}
