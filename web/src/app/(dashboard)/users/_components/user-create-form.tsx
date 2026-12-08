"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import {
  CheckCircle2Icon,
  Loader2Icon,
  SearchIcon,
  XCircleIcon,
} from "lucide-react";
import { useEffect, useState } from "react";
import { Controller, useForm, useWatch } from "react-hook-form";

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
import {
  InputGroup,
  InputGroupAddon,
  InputGroupButton,
  InputGroupInput,
} from "@/components/ui/input-group";
import { PasswordInput } from "@/components/ui/password-input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { isLookupUnavailableError } from "@/lib/identity-lookup";
import { useCreateUser } from "../_hooks/use-create-user";
import { useIdentityLookupByDni } from "../_hooks/use-identity-lookup-by-dni";
import {
  type CreateUserFormValues,
  createUserSchema,
  toCreatePanelUserBody,
} from "../_schemas/create-user-schema";
import { UserRolesPicker } from "./user-roles-picker";

export function UserCreateForm() {
  const { createUser, isPending } = useCreateUser();
  const [dniSearchRequested, setDniSearchRequested] = useState(false);

  const form = useForm<CreateUserFormValues>({
    resolver: zodResolver(createUserSchema),
    defaultValues: {
      email: "",
      password: "",
      roleIds: [],
      firstName: "",
      firstLastName: "",
      secondLastName: "",
      documentType: "DNI",
      documentNumber: "",
    },
  });

  const documentType = useWatch({
    control: form.control,
    name: "documentType",
  });
  const documentNumber = useWatch({
    control: form.control,
    name: "documentNumber",
  });
  const isDni = documentType === "DNI";
  const digits = (documentNumber ?? "").replace(/\D/g, "");
  const canSearchDni = isDni && digits.length === 8;
  const dniLookup = useIdentityLookupByDni(
    documentNumber ?? "",
    dniSearchRequested && canSearchDni,
  );

  useEffect(() => {
    setDniSearchRequested(false);
  }, [documentType, digits]);

  useEffect(() => {
    if (!dniLookup.data) return;
    if (dniLookup.data.names)
      form.setValue("firstName", dniLookup.data.names, { shouldDirty: true });
    if (dniLookup.data.paternalSurname)
      form.setValue("firstLastName", dniLookup.data.paternalSurname, {
        shouldDirty: true,
      });
    if (dniLookup.data.maternalSurname)
      form.setValue("secondLastName", dniLookup.data.maternalSurname, {
        shouldDirty: true,
      });
  }, [dniLookup.data, form]);

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        createUser({ body: toCreatePanelUserBody(values) });
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection
            title="Credenciales de acceso"
            description="Correo y contraseña inicial para entrar al panel."
          >
            <FieldGroup>
              <Controller
                name="email"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="create-user-email">
                      Correo electrónico
                    </FieldLabel>
                    <Input
                      {...field}
                      id="create-user-email"
                      type="email"
                      placeholder="usuario@tourism-hub.dev"
                      disabled={isPending}
                      autoComplete="off"
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
              <Controller
                name="password"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="create-user-password">
                      Contraseña inicial
                    </FieldLabel>
                    <PasswordInput
                      {...field}
                      id="create-user-password"
                      placeholder="Mínimo 8 caracteres"
                      disabled={isPending}
                      autoComplete="new-password"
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

          <FormSection
            title="Persona"
            description="Ficha civil. Con DNI de 8 dígitos puedes consultar RENIEC."
          >
            <FieldGroup>
              <div className="grid gap-4 sm:grid-cols-2">
                <Controller
                  name="documentType"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="create-user-doc-type">
                        Tipo
                      </FieldLabel>
                      <Select
                        items={[
                          { value: "DNI", label: "DNI" },
                          { value: "PASSPORT", label: "Pasaporte" },
                        ]}
                        value={field.value}
                        onValueChange={(value) => {
                          if (value == null) return;
                          field.onChange(value);
                          form.setValue("documentNumber", "");
                        }}
                        disabled={isPending}
                      >
                        <SelectTrigger
                          id="create-user-doc-type"
                          className="w-full"
                          aria-invalid={fieldState.invalid}
                        >
                          <SelectValue />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="DNI">DNI</SelectItem>
                          <SelectItem value="PASSPORT">Pasaporte</SelectItem>
                        </SelectContent>
                      </Select>
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
                <Controller
                  name="documentNumber"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="create-user-doc-number">
                        Número
                      </FieldLabel>
                      {isDni ? (
                        <InputGroup>
                          <InputGroupInput
                            {...field}
                            id="create-user-doc-number"
                            disabled={isPending}
                            placeholder="Ej. 12345678"
                            inputMode="numeric"
                            maxLength={8}
                            autoComplete="off"
                            aria-invalid={fieldState.invalid}
                            onChange={(event) => {
                              field.onChange(
                                event.target.value
                                  .replace(/\D/g, "")
                                  .slice(0, 8),
                              );
                            }}
                          />
                          <InputGroupAddon align="inline-end">
                            {dniSearchRequested && dniLookup.isFetching ? (
                              <Loader2Icon className="size-4 animate-spin text-muted-foreground" />
                            ) : null}
                            {dniSearchRequested &&
                            !dniLookup.isFetching &&
                            dniLookup.isSuccess ? (
                              <CheckCircle2Icon className="size-4 text-emerald-600" />
                            ) : null}
                            {dniSearchRequested &&
                            !dniLookup.isFetching &&
                            dniLookup.isError ? (
                              <XCircleIcon className="size-4 text-destructive" />
                            ) : null}
                            <InputGroupButton
                              type="button"
                              size="icon-xs"
                              variant="ghost"
                              disabled={
                                isPending ||
                                !canSearchDni ||
                                dniLookup.isFetching
                              }
                              title="Buscar en RENIEC"
                              aria-label="Buscar en RENIEC"
                              onClick={() => {
                                setDniSearchRequested(true);
                                if (dniSearchRequested)
                                  void dniLookup.refetch();
                              }}
                            >
                              <SearchIcon />
                            </InputGroupButton>
                          </InputGroupAddon>
                        </InputGroup>
                      ) : (
                        <Input
                          {...field}
                          id="create-user-doc-number"
                          placeholder="Número de pasaporte"
                          disabled={isPending}
                          autoComplete="off"
                          maxLength={50}
                          aria-invalid={fieldState.invalid}
                        />
                      )}
                      {isDni &&
                      dniSearchRequested &&
                      !dniLookup.isFetching &&
                      dniLookup.isError ? (
                        <p className="text-xs text-muted-foreground">
                          {isLookupUnavailableError(dniLookup.error) ? (
                            <>
                              El servicio demoró o no está disponible; completa
                              el nombre manualmente o{" "}
                              <button
                                type="button"
                                className="font-medium text-foreground underline underline-offset-2"
                                onClick={() => void dniLookup.refetch()}
                              >
                                reintenta
                              </button>
                              .
                            </>
                          ) : (
                            "No se encontró en RENIEC; completa el nombre manualmente."
                          )}
                        </p>
                      ) : null}
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
              <Controller
                name="firstName"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor="create-user-first-name">
                      Nombre
                    </FieldLabel>
                    <Input
                      {...field}
                      id="create-user-first-name"
                      placeholder="Nombres"
                      disabled={isPending}
                      autoComplete="given-name"
                      maxLength={255}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
              <div className="grid gap-4 sm:grid-cols-2">
                <Controller
                  name="firstLastName"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="create-user-first-last">
                        Apellido paterno
                      </FieldLabel>
                      <Input
                        {...field}
                        id="create-user-first-last"
                        disabled={isPending}
                        autoComplete="family-name"
                        maxLength={100}
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
                <Controller
                  name="secondLastName"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="create-user-second-last">
                        Apellido materno
                      </FieldLabel>
                      <Input
                        {...field}
                        id="create-user-second-last"
                        disabled={isPending}
                        maxLength={100}
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </div>
            </FieldGroup>
          </FormSection>
        </FormRow>

        <FormBand
          title="Roles y privilegios"
          description="Selecciona al menos un rol para autorizar las acciones del usuario."
        >
          <Controller
            name="roleIds"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <UserRolesPicker
                  value={field.value}
                  onChange={field.onChange}
                  disabled={isPending}
                />
                {fieldState.invalid ? (
                  <FieldError errors={[fieldState.error]} />
                ) : null}
              </Field>
            )}
          />
        </FormBand>

        <FormPageActions
          listHref="/users"
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel="Crear usuario"
          variant="flush"
        />
      </FormLayout>
    </form>
  );
}
