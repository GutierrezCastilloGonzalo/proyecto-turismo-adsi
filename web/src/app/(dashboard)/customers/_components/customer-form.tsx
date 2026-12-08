"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import {
  Building2Icon,
  CheckCircle2Icon,
  Loader2Icon,
  SearchIcon,
  UserRoundIcon,
  XCircleIcon,
} from "lucide-react";
import { useEffect, useId, useState } from "react";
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
import { PhoneInput } from "@/components/ui/phone-input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { backend } from "@/lib/api";
import { isLookupUnavailableError } from "@/lib/identity-lookup";

import { useCreateCustomer } from "../_hooks/use-create-customer";
import { useIdentityLookupByDni } from "../_hooks/use-identity-lookup-by-dni";
import { useIdentityLookupByRuc } from "../_hooks/use-identity-lookup-by-ruc";
import { useUpdateCustomer } from "../_hooks/use-update-customer";
import {
  type CustomerFormValues,
  customerSchema,
  toCreateCustomerBody,
  toUpdateCustomerBody,
} from "../_schemas/customer-schema";
import type { CustomerResponse } from "../_types/customer";

type CustomerKind = "Natural" | "Legal";

type LookupQuery = {
  isFetching: boolean;
  isSuccess: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => unknown;
};

function LookupHints({
  canSearch,
  requested,
  lookup,
  idleHint,
  readyHint,
  searchingLabel,
  successLabel,
  errorHint,
  onRetry,
}: {
  canSearch: boolean;
  requested: boolean;
  lookup: LookupQuery;
  idleHint: string;
  readyHint: string;
  searchingLabel: string;
  successLabel: string;
  errorHint: string;
  onRetry: () => void;
}) {
  if (!canSearch) {
    return <p className="text-xs text-muted-foreground">{idleHint}</p>;
  }
  if (!requested) {
    return <p className="text-xs text-muted-foreground">{readyHint}</p>;
  }
  if (lookup.isFetching) {
    return (
      <p className="text-xs font-medium text-foreground">{searchingLabel}</p>
    );
  }
  if (lookup.isSuccess) {
    return (
      <p className="text-xs font-medium text-emerald-700 dark:text-emerald-400">
        {successLabel}
      </p>
    );
  }
  if (lookup.isError) {
    // Timeout o 503 (RENIEC/SUNAT caídos) no es "no encontrado": se dice y se
    // deja reintentar. Además el reintento necesita `refetch` explícito: con el
    // mismo documento, pulsar la lupa no cambia el estado y no re-dispara la
    // query.
    if (isLookupUnavailableError(lookup.error)) {
      return (
        <p className="text-xs text-muted-foreground">
          El servicio demoró o no está disponible; completa el dato manualmente
          o{" "}
          <button
            type="button"
            className="font-medium text-foreground underline underline-offset-2"
            onClick={onRetry}
          >
            reintenta
          </button>
          .
        </p>
      );
    }
    return <p className="text-xs text-muted-foreground">{errorHint}</p>;
  }
  return null;
}

type CustomerFormProps =
  | { mode: "create"; customer?: undefined }
  | { mode: "edit" | "view"; customer: CustomerResponse };

export function CustomerForm({ mode, customer }: CustomerFormProps) {
  const businessNameId = useId();
  const languageFieldId = useId();
  const documentTypeId = useId();
  const documentNumberId = useId();
  const phoneId = useId();
  const emailId = useId();
  const addressLineId = useId();
  const { createCustomer, isPending: isCreating } = useCreateCustomer();
  const { updateCustomer, isPending: isUpdating } = useUpdateCustomer();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const languagesQuery = backend.useQuery("get", "/api/languages", {
    params: {
      query: {
        Page: 1,
        PageSize: 100,
        IsActive: true,
        IncludeInactive: false,
      },
    },
  });
  const languages = languagesQuery.data?.items ?? [];

  const form = useForm<CustomerFormValues>({
    resolver: zodResolver(customerSchema),
    defaultValues:
      mode !== "create" && customer
        ? {
            businessName: customer.displayName,
            languageId: customer.languageId,
            documentType:
              (customer.documentType as CustomerFormValues["documentType"]) ??
              "",
            documentNumber: customer.documentNumber ?? "",
            phone: customer.phone ?? "",
            email: customer.email ?? "",
            addressLine: customer.addresses?.[0]?.line ?? "",
          }
        : {
            businessName: "",
            languageId: "",
            documentType: "DNI",
            documentNumber: "",
            phone: "",
            email: "",
            addressLine: "",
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
  const [dniSearchRequested, setDniSearchRequested] = useState(false);
  const [rucSearchRequested, setRucSearchRequested] = useState(false);

  const kind: CustomerKind = documentType === "RUC" ? "Legal" : "Natural";
  const isDni = documentType === "DNI";
  const documentNumberValue = documentNumber ?? "";
  const digits = documentNumberValue.replace(/\D/g, "");
  const canSearchDni = isDni && digits.length === 8;
  const canSearchRuc = documentType === "RUC" && digits.length === 11;
  const dniLookup = useIdentityLookupByDni(
    documentNumberValue,
    dniSearchRequested && canSearchDni && !isView,
  );
  const rucLookup = useIdentityLookupByRuc(
    documentNumberValue,
    rucSearchRequested && canSearchRuc && !isView,
  );

  useEffect(() => {
    setDniSearchRequested(false);
  }, [documentType, digits]);

  useEffect(() => {
    setRucSearchRequested(false);
  }, [digits]);

  useEffect(() => {
    if (!dniLookup.data?.name) return;
    form.setValue("businessName", dniLookup.data.name, { shouldDirty: true });
  }, [dniLookup.data, form]);

  useEffect(() => {
    if (!rucLookup.data?.businessName) return;
    form.setValue("businessName", rucLookup.data.businessName, {
      shouldDirty: true,
    });
  }, [rucLookup.data, form]);

  function setKind(next: CustomerKind) {
    if (next === kind) return;
    setDniSearchRequested(false);
    setRucSearchRequested(false);
    form.setValue("documentNumber", "");
    form.setValue("documentType", next === "Legal" ? "RUC" : "DNI", {
      shouldValidate: true,
    });
  }

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createCustomer({ body: toCreateCustomerBody(values) });
          return;
        }
        if (mode === "view") return;
        updateCustomer(
          {
            params: { path: { customerId: customer.id } },
            body: toUpdateCustomerBody(values),
          },
          { onSuccess: () => form.reset(values) },
        );
      })}
      noValidate
    >
      <FormLayout>
        <FormRow>
          <FormSection
            title="Tipo de cliente"
            description="Persona natural o empresa (persona jurídica)."
          >
            <Tabs
              value={kind}
              onValueChange={(value) => {
                if (fieldsDisabled) return;
                if (value === "Natural" || value === "Legal") setKind(value);
              }}
            >
              <TabsList variant="line" className="h-auto justify-start gap-0">
                <TabsTrigger
                  value="Natural"
                  disabled={fieldsDisabled}
                  className="px-3"
                >
                  <UserRoundIcon data-icon="inline-start" />
                  Persona
                </TabsTrigger>
                <TabsTrigger
                  value="Legal"
                  disabled={fieldsDisabled}
                  className="px-3"
                >
                  <Building2Icon data-icon="inline-start" />
                  Empresa
                </TabsTrigger>
              </TabsList>
            </Tabs>
          </FormSection>

          {kind === "Natural" ? (
            <FormSection
              title="Documento"
              description="Con DNI de 8 dígitos, pulsa la lupa para consultar RENIEC."
            >
              <FieldGroup>
                <div className="grid gap-4 sm:grid-cols-2">
                  <Controller
                    name="documentType"
                    control={form.control}
                    render={({ field, fieldState }) => (
                      <Field data-invalid={fieldState.invalid}>
                        <FieldLabel htmlFor={documentTypeId}>Tipo</FieldLabel>
                        <Select
                          items={[
                            { value: "DNI", label: "DNI" },
                            { value: "PASSPORT", label: "Pasaporte" },
                          ]}
                          value={field.value || null}
                          onValueChange={(value) => {
                            if (value == null) return;
                            field.onChange(value);
                            form.setValue("documentNumber", "");
                          }}
                          disabled={fieldsDisabled}
                        >
                          <SelectTrigger
                            id={documentTypeId}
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
                        <FieldLabel htmlFor={documentNumberId}>
                          Número
                        </FieldLabel>
                        {isDni && !isView ? (
                          <InputGroup>
                            <InputGroupInput
                              {...field}
                              id={documentNumberId}
                              disabled={fieldsDisabled}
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
                              onKeyDown={(event) => {
                                if (event.key === "Enter") {
                                  event.preventDefault();
                                  if (canSearchDni && !dniLookup.isFetching) {
                                    setDniSearchRequested(true);
                                    if (dniSearchRequested)
                                      void dniLookup.refetch();
                                  }
                                }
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
                                  fieldsDisabled ||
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
                            id={documentNumberId}
                            placeholder="Número de documento"
                            aria-invalid={fieldState.invalid}
                            disabled={fieldsDisabled}
                            autoComplete="off"
                            maxLength={50}
                          />
                        )}
                        {!isView && isDni ? (
                          <LookupHints
                            canSearch={canSearchDni}
                            requested={dniSearchRequested}
                            lookup={dniLookup}
                            idleHint="8 dígitos para consultar RENIEC."
                            readyHint="Listo. Pulsa la lupa para consultar RENIEC."
                            searchingLabel="Buscando en RENIEC…"
                            successLabel="Persona encontrada."
                            errorHint="No se encontró en RENIEC; completa el nombre manualmente."
                            onRetry={() => void dniLookup.refetch()}
                          />
                        ) : null}
                        {fieldState.invalid ? (
                          <FieldError errors={[fieldState.error]} />
                        ) : null}
                      </Field>
                    )}
                  />
                </div>
              </FieldGroup>
            </FormSection>
          ) : (
            <FormSection
              title="Empresa"
              description="Con RUC de 11 dígitos, pulsa la lupa para consultar SUNAT."
            >
              <FieldGroup>
                <Controller
                  name="documentNumber"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={documentNumberId}>RUC</FieldLabel>
                      {!isView ? (
                        <InputGroup>
                          <InputGroupInput
                            {...field}
                            id={documentNumberId}
                            disabled={fieldsDisabled}
                            placeholder="20123456789"
                            inputMode="numeric"
                            maxLength={11}
                            autoComplete="off"
                            aria-invalid={fieldState.invalid}
                            onChange={(event) => {
                              field.onChange(
                                event.target.value
                                  .replace(/\D/g, "")
                                  .slice(0, 11),
                              );
                            }}
                            onKeyDown={(event) => {
                              if (event.key === "Enter") {
                                event.preventDefault();
                                if (canSearchRuc && !rucLookup.isFetching) {
                                  setRucSearchRequested(true);
                                  if (rucSearchRequested)
                                    void rucLookup.refetch();
                                }
                              }
                            }}
                          />
                          <InputGroupAddon align="inline-end">
                            {rucSearchRequested && rucLookup.isFetching ? (
                              <Loader2Icon className="size-4 animate-spin text-muted-foreground" />
                            ) : null}
                            {rucSearchRequested &&
                            !rucLookup.isFetching &&
                            rucLookup.isSuccess ? (
                              <CheckCircle2Icon className="size-4 text-emerald-600" />
                            ) : null}
                            {rucSearchRequested &&
                            !rucLookup.isFetching &&
                            rucLookup.isError ? (
                              <XCircleIcon className="size-4 text-destructive" />
                            ) : null}
                            <InputGroupButton
                              type="button"
                              size="icon-xs"
                              variant="ghost"
                              disabled={
                                fieldsDisabled ||
                                !canSearchRuc ||
                                rucLookup.isFetching
                              }
                              title="Buscar en SUNAT"
                              aria-label="Buscar en SUNAT"
                              onClick={() => {
                                setRucSearchRequested(true);
                                if (rucSearchRequested)
                                  void rucLookup.refetch();
                              }}
                            >
                              <SearchIcon />
                            </InputGroupButton>
                          </InputGroupAddon>
                        </InputGroup>
                      ) : (
                        <Input
                          {...field}
                          id={documentNumberId}
                          disabled
                          aria-invalid={fieldState.invalid}
                        />
                      )}
                      {!isView ? (
                        <LookupHints
                          canSearch={canSearchRuc}
                          requested={rucSearchRequested}
                          lookup={rucLookup}
                          idleHint="11 dígitos para consultar SUNAT."
                          readyHint="Listo. Pulsa la lupa para consultar SUNAT."
                          searchingLabel="Buscando en SUNAT…"
                          successLabel="Empresa encontrada."
                          errorHint="No se encontró en SUNAT; completa la razón social manualmente."
                          onRetry={() => void rucLookup.refetch()}
                        />
                      ) : null}
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
                <Controller
                  name="businessName"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor={businessNameId}>
                        Razón social
                      </FieldLabel>
                      <Input
                        {...field}
                        id={businessNameId}
                        placeholder="Ej. Transportes Andinos S.A.C."
                        aria-invalid={fieldState.invalid}
                        disabled={fieldsDisabled}
                        autoComplete="organization"
                        maxLength={255}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
              </FieldGroup>
            </FormSection>
          )}
        </FormRow>

        {kind === "Natural" ? (
          <FormBand
            title="Persona"
            description="Un solo nombre visible (nombres y apellidos juntos)."
          >
            <FieldGroup>
              <Controller
                name="businessName"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={businessNameId}>Nombre</FieldLabel>
                    <Input
                      {...field}
                      id={businessNameId}
                      placeholder="Ej. Ana Pérez García"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="name"
                      maxLength={255}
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

        <FormBand
          title="Datos comerciales"
          description="Idioma de cotización, contacto y dirección."
        >
          <FieldGroup>
            <Controller
              name="languageId"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={languageFieldId}>Idioma</FieldLabel>
                  <Select
                    items={[
                      ...languages.map((language) => ({
                        value: language.id,
                        label: `${language.name} (${language.code})`,
                      })),
                      ...(mode !== "create" &&
                      customer &&
                      !languages.some((c) => c.id === customer.languageId)
                        ? [
                            {
                              value: customer.languageId,
                              label: customer.languageName,
                            },
                          ]
                        : []),
                    ]}
                    value={field.value || null}
                    onValueChange={(value) => {
                      if (value != null) field.onChange(value);
                    }}
                    disabled={fieldsDisabled || languagesQuery.isLoading}
                  >
                    <SelectTrigger
                      id={languageFieldId}
                      className="w-full"
                      aria-invalid={fieldState.invalid}
                    >
                      <SelectValue placeholder="Selecciona idioma" />
                    </SelectTrigger>
                    <SelectContent>
                      {languages.map((language) => (
                        <SelectItem key={language.id} value={language.id}>
                          {language.name} ({language.code})
                        </SelectItem>
                      ))}
                      {mode !== "create" &&
                      customer &&
                      !languages.some((c) => c.id === customer.languageId) ? (
                        <SelectItem value={customer.languageId}>
                          {customer.languageName}
                        </SelectItem>
                      ) : null}
                    </SelectContent>
                  </Select>
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
            <div className="grid gap-4 sm:grid-cols-2">
              <Controller
                name="phone"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={phoneId}>Teléfono</FieldLabel>
                    <PhoneInput
                      id={phoneId}
                      disabled={fieldsDisabled}
                      placeholder="999 888 777"
                      defaultCountry="PE"
                      countryCallingCodeEditable={false}
                      value={field.value || undefined}
                      onChange={field.onChange}
                      onBlur={field.onBlur}
                      name={field.name}
                      aria-invalid={fieldState.invalid}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
              <Controller
                name="email"
                control={form.control}
                render={({ field, fieldState }) => (
                  <Field data-invalid={fieldState.invalid}>
                    <FieldLabel htmlFor={emailId}>Email</FieldLabel>
                    <Input
                      {...field}
                      id={emailId}
                      type="email"
                      placeholder="contacto@cliente.com"
                      aria-invalid={fieldState.invalid}
                      disabled={fieldsDisabled}
                      autoComplete="email"
                      maxLength={255}
                    />
                    {fieldState.invalid ? (
                      <FieldError errors={[fieldState.error]} />
                    ) : null}
                  </Field>
                )}
              />
            </div>
            <Controller
              name="addressLine"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor={addressLineId}>Dirección</FieldLabel>
                  <Input
                    {...field}
                    id={addressLineId}
                    placeholder="Calle, número, distrito"
                    aria-invalid={fieldState.invalid}
                    disabled={fieldsDisabled}
                    autoComplete="street-address"
                    maxLength={500}
                  />
                  {fieldState.invalid ? (
                    <FieldError errors={[fieldState.error]} />
                  ) : null}
                </Field>
              )}
            />
          </FieldGroup>
        </FormBand>

        <FormPageActions
          listHref="/customers"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={
            mode === "create" ? "Registrar cliente" : "Guardar cambios"
          }
        />
      </FormLayout>
    </form>
  );
}
