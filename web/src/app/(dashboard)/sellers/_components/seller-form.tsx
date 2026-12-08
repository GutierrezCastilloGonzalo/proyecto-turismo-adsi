"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import {
  CheckCircle2Icon,
  Loader2Icon,
  SearchIcon,
  XCircleIcon,
} from "lucide-react";
import { useEffect, useId, useState } from "react";
import { Controller, useForm, useWatch } from "react-hook-form";

import { AccountPicker } from "@/components/accounts/account-picker";
import {
  FormBand,
  FormLayout,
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
import { isLookupUnavailableError } from "@/lib/identity-lookup";

import { useCreateSeller } from "../_hooks/use-create-seller";
import { useIdentityLookupByDni } from "../_hooks/use-identity-lookup-by-dni";
import { useUpdateSeller } from "../_hooks/use-update-seller";
import {
  type SellerFormValues,
  sellerSchema,
  toCreateSellerBody,
  toUpdateSellerBody,
} from "../_schemas/seller-schema";
import type { SellerResponse } from "../_types/seller";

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
    // mismo DNI, pulsar la lupa no cambia el estado y no re-dispara la query.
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

type SellerFormProps =
  | { mode: "create"; seller?: undefined }
  | { mode: "edit" | "view"; seller: SellerResponse };

export function SellerForm({ mode, seller }: SellerFormProps) {
  const businessNameId = useId();
  const documentTypeId = useId();
  const documentNumberId = useId();
  const phoneId = useId();
  const emailId = useId();
  const addressLineId = useId();
  const { createSeller, isPending: isCreating } = useCreateSeller();
  const { updateSeller, isPending: isUpdating } = useUpdateSeller();

  const isView = mode === "view";
  const isPending = isCreating || isUpdating;
  const fieldsDisabled = isPending || isView;

  const form = useForm<SellerFormValues>({
    resolver: zodResolver(sellerSchema),
    defaultValues:
      mode !== "create" && seller
        ? {
            businessName: seller.displayName,
            accountId: seller.accountId ?? "",
            documentType:
              (seller.documentType as SellerFormValues["documentType"]) ??
              "DNI",
            documentNumber: seller.documentNumber ?? "",
            phone: seller.phone ?? "",
            email: seller.email ?? "",
            addressLine: seller.addresses?.[0]?.line ?? "",
          }
        : {
            businessName: "",
            accountId: "",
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

  const isDni = documentType === "DNI";
  const documentNumberValue = documentNumber ?? "";
  const digits = documentNumberValue.replace(/\D/g, "");
  const canSearchDni = isDni && digits.length === 8;
  const dniLookup = useIdentityLookupByDni(
    documentNumberValue,
    dniSearchRequested && canSearchDni && !isView,
  );

  useEffect(() => {
    setDniSearchRequested(false);
  }, [documentType, digits]);

  useEffect(() => {
    if (!dniLookup.data?.name) return;
    form.setValue("businessName", dniLookup.data.name, { shouldDirty: true });
  }, [dniLookup.data, form]);

  return (
    <form
      onSubmit={form.handleSubmit((values) => {
        if (mode === "create") {
          createSeller({ body: toCreateSellerBody(values) });
          return;
        }
        if (mode === "view") return;
        updateSeller(
          {
            params: { path: { sellerId: seller.id } },
            body: toUpdateSellerBody(values),
          },
          { onSuccess: () => form.reset(values) },
        );
      })}
      noValidate
    >
      <FormLayout>
        <FormSection
          title="Documento"
          description="El asesor es persona natural. Con DNI de 8 dígitos, pulsa la lupa para consultar RENIEC."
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
                    <FieldLabel htmlFor={documentNumberId}>Número</FieldLabel>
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
                              event.target.value.replace(/\D/g, "").slice(0, 8),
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
                              fieldsDisabled ||
                              !canSearchDni ||
                              dniLookup.isFetching
                            }
                            title="Buscar en RENIEC"
                            aria-label="Buscar en RENIEC"
                            onClick={() => {
                              setDniSearchRequested(true);
                              if (dniSearchRequested) void dniLookup.refetch();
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

        <FormBand title="Persona" description="Nombre visible del asesor.">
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
            <Controller
              name="accountId"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel>Cuenta del panel (opcional)</FieldLabel>
                  <AccountPicker
                    value={field.value || null}
                    onValueChange={(id) => field.onChange(id ?? "")}
                    disabled={fieldsDisabled}
                    placeholder="Vincular usuario…"
                  />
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
                      placeholder="asesor@agencia.com"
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
          listHref="/sellers"
          isView={isView}
          isPending={isPending}
          isDirty={form.formState.isDirty}
          submitLabel={
            mode === "create" ? "Registrar asesor" : "Guardar cambios"
          }
        />
      </FormLayout>
    </form>
  );
}
