"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useId, useMemo } from "react";
import { Controller, useForm } from "react-hook-form";

import { EntityI18nProvider } from "@/components/entity-i18n/entity-i18n-context";
import { EntityTranslationsTrigger } from "@/components/entity-i18n/entity-translations-trigger";
import { TranslatableFieldLabel } from "@/components/entity-i18n/translatable-field-label";
import { FormLayout, FormSection } from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";

import { useCreateService } from "../_hooks/use-create-service";
import { useUpdateService } from "../_hooks/use-update-service";
import {
  NAME_MAX_LENGTH,
  SERVICE_TYPE_OPTIONS,
  type ServiceFormValues,
  serviceSchema,
  serviceTypeHelp,
  toCreateServiceBody,
  toUpdateServiceBody,
} from "../_schemas/service-schema";
import type { ServiceResponse } from "../_types/service";

type ServiceFormProps =
  | { mode: "create"; service?: undefined }
  | { mode: "edit" | "view"; service: ServiceResponse };

export function ServiceForm({ mode, service }: ServiceFormProps) {
  const nameId = useId();
  const { createService, isPending: isCreating } = useCreateService();
  const { updateService, isPending: isUpdating } = useUpdateService();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<ServiceFormValues>({
    resolver: zodResolver(serviceSchema),
    defaultValues:
      mode !== "create" && service
        ? {
            name: service.name ?? "",
            serviceType: (service.serviceType ??
              "OTHER") as ServiceFormValues["serviceType"],
          }
        : { name: "", serviceType: "OTHER" as const },
  });

  const name = form.watch("name");
  const serviceType = form.watch("serviceType");
  const sourceValues = useMemo(() => ({ name }), [name]);

  return (
    <EntityI18nProvider
      entityType="Service"
      entityId={service?.id ?? null}
      sourceValues={sourceValues}
      readOnly={isView}
    >
      <form
        onSubmit={form.handleSubmit((values) => {
          if (mode === "create") {
            createService({ body: toCreateServiceBody(values) });
            return;
          }
          if (mode === "view") return;
          updateService(
            {
              params: { path: { serviceId: service.id } },
              body: toUpdateServiceBody(values),
            },
            { onSuccess: () => form.reset(values) },
          );
        })}
        noValidate
      >
        <FormLayout>
          <FormSection description="El nombre se carga acá en español. Las traducciones a otros idiomas se cargan con el botón «Traducir para la web».">
            <FieldGroup>
              <Controller
                name="name"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <TranslatableFieldLabel htmlFor={nameId}>
                      Nombre
                    </TranslatableFieldLabel>
                    <Input
                      {...field}
                      id={nameId}
                      placeholder="Ej. Entrada a Machu Picchu"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="off"
                      maxLength={NAME_MAX_LENGTH}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
              <Controller
                name="serviceType"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel>Tipo</FieldLabel>
                    <Select
                      items={SERVICE_TYPE_OPTIONS}
                      value={field.value}
                      onValueChange={(val) => {
                        if (val) field.onChange(val);
                      }}
                      disabled={fieldsDisabled}
                    >
                      <SelectTrigger className="w-full">
                        <SelectValue placeholder="Tipo de servicio" />
                      </SelectTrigger>
                      <SelectContent>
                        {SERVICE_TYPE_OPTIONS.map((opt) => (
                          <SelectItem key={opt.value} value={opt.value}>
                            {opt.label}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                    <p className="text-xs text-muted-foreground">
                      {serviceTypeHelp(serviceType)}
                    </p>
                  </Field>
                )}
              />
            </FieldGroup>

            <EntityTranslationsTrigger />
          </FormSection>

          <FormPageActions
            listHref="/services"
            isView={isView}
            isPending={isPending}
            isDirty={form.formState.isDirty}
            submitLabel={
              mode === "create" ? "Crear servicio" : "Guardar cambios"
            }
          />
        </FormLayout>
      </form>
    </EntityI18nProvider>
  );
}
