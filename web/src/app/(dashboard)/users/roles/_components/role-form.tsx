"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useId } from "react";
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
import { Textarea } from "@/components/ui/textarea";

import { useCreateRole } from "../_hooks/use-create-role";
import { usePermissionModulesCatalog } from "../_hooks/use-permission-modules-catalog";
import { usePermissionsCatalog } from "../_hooks/use-permissions-catalog";
import { useUpdateRole } from "../_hooks/use-update-role";
import {
  type RoleFormValues,
  roleSchema,
  toRoleRequestBody,
} from "../_schemas/role-schema";
import type { RoleDto } from "../_types/role";
import { RolePermissionsPicker } from "./role-permissions-picker";

type RoleFormProps =
  | {
      mode: "create";
      role?: undefined;
    }
  | {
      mode: "edit" | "view";
      role: RoleDto;
    };

export function RoleForm({ mode, role }: RoleFormProps) {
  const nameId = useId();
  const descriptionId = useId();
  const catalogQuery = usePermissionsCatalog();
  const modulesQuery = usePermissionModulesCatalog();
  const { createRole, isPending: isCreating } = useCreateRole();
  const { updateRole, isPending: isUpdating } = useUpdateRole();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<RoleFormValues>({
    resolver: zodResolver(roleSchema),
    defaultValues:
      mode !== "create" && role
        ? {
            name: role.name,
            description: role.description ?? "",
            permissions: (role.permissions ?? []).map((permission) => ({
              resource: permission.resource,
              action: permission.action,
            })),
          }
        : {
            name: "",
            description: "",
            permissions: [],
          },
  });

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        const body = toRoleRequestBody(values);
        if (mode === "create") {
          createRole({ body });
          return;
        }
        if (mode === "view") return;
        updateRole(
          {
            params: { path: { roleId: role.id } },
            body,
          },
          {
            onSuccess: () => {
              form.reset(values);
            },
          },
        );
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection
            title="Identificación"
            description="Nombre único del rol de seguridad."
          >
            <FieldGroup>
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={nameId}>Nombre</FieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder="Ej. Recepcionista"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="off"
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </FieldGroup>
          </FormSection>
          <FormSection
            title="Detalles y Alcance"
            description="Descripción sobre las funciones y alcance del rol (opcional)."
          >
            <Controller
              name="description"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={descriptionId}>Descripción</FieldLabel>
                  <Textarea
                    {...field}
                    id={descriptionId}
                    placeholder="Qué puede hacer quien tenga este rol"
                    aria-invalid={fieldState.invalid}
                    disabled={fieldsDisabled}
                    rows={3}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FormSection>
        </FormRow>

        <FormBand title="Permisos">
          <Controller
            name="permissions"
            control={form.control}
            render={({ field }) => (
              <RolePermissionsPicker
                catalog={catalogQuery.data}
                modulesCatalog={modulesQuery.data?.modules}
                value={field.value}
                onChange={field.onChange}
                isLoading={catalogQuery.isLoading}
                disabled={fieldsDisabled}
              />
            )}
          />
        </FormBand>

        <FormPageActions
          listHref="/users/roles"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={mode === "create" ? "Crear rol" : "Guardar cambios"}
        />
      </FormLayout>
    </form>
  );
}
