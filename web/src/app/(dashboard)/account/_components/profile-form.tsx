"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import Link from "next/link";
import { Controller, useForm } from "react-hook-form";

import {
  FormBand,
  FormLayout,
  FormRow,
  FormSection,
} from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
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
import { Skeleton } from "@/components/ui/skeleton";
import { useSession } from "@/hooks/use-auth";

import { useCompleteProfile } from "../_hooks/use-complete-profile";
import {
  type CompleteProfileFormValues,
  completeProfileSchema,
  toCompleteProfileBody,
} from "../_schemas/complete-profile.schema";

function emailInitial(email: string) {
  const local = email.trim().split("@")[0] ?? "";
  return (local.charAt(0) || "?").toUpperCase();
}

export function ProfileForm() {
  const { data: session, isLoading } = useSession();
  const { completeProfile, isPending } = useCompleteProfile();

  if (isLoading) {
    return (
      <FormLayout>
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-40 w-full" />
      </FormLayout>
    );
  }

  const email = session?.email ?? "";
  const roles = session?.roles ?? [];
  const person = session?.person;
  const isSystemSeed = session?.isSystemSeed === true;

  return (
    <FormLayout>
      <FormRow>
        <FormSection
          title="Identidad de la cuenta"
          description="El correo no se edita desde aquí. El nombre vive en tu ficha de persona."
        >
          <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
            <div className="flex size-14 shrink-0 items-center justify-center rounded-2xl bg-primary/10 font-heading text-xl font-semibold text-primary">
              {person?.displayName
                ? person.displayName.charAt(0).toUpperCase()
                : email
                  ? emailInitial(email)
                  : "?"}
            </div>
            <div className="min-w-0 space-y-1.5">
              <p className="truncate text-base font-medium text-foreground">
                {person?.displayName || email || "Sin correo"}
              </p>
              {person?.displayName ? (
                <p className="truncate text-sm text-muted-foreground">
                  {email}
                </p>
              ) : null}
              {session?.mustChangePassword ? (
                <Badge
                  variant="outline"
                  className="border-amber-500/40 text-amber-700 dark:text-amber-400"
                >
                  Debe cambiar contraseña
                </Badge>
              ) : null}
            </div>
            {session?.mustChangePassword ? (
              <Button
                size="sm"
                className="sm:ml-auto"
                nativeButton={false}
                render={<Link href="/account/security" />}
              >
                Cambiar contraseña
              </Button>
            ) : null}
          </div>
        </FormSection>

        {isSystemSeed && !person ? (
          <FormSection
            title="Ficha personal"
            description="La cuenta de sistema no crea una ficha civil. Los usuarios del panel se dan de alta con DNI o pasaporte."
          >
            {null}
          </FormSection>
        ) : (
          <ProfilePersonFields
            key={person?.id ?? "new"}
            defaultValues={{
              firstName: person?.firstName ?? "",
              firstLastName: person?.firstLastName ?? "",
              secondLastName: person?.secondLastName ?? "",
              documentType:
                person?.documentType === "PASSPORT" ? "PASSPORT" : "DNI",
              documentNumber: person?.documentNumber ?? "",
            }}
            isPending={isPending}
            onSubmit={(values) => {
              completeProfile({ body: toCompleteProfileBody(values) });
            }}
          />
        )}
      </FormRow>

      <FormBand title="Roles">
        {roles.length === 0 ? (
          <p className="text-sm text-muted-foreground">Sin roles asignados.</p>
        ) : (
          <div className="flex flex-wrap gap-2">
            {roles.map((role) => (
              <Badge key={role} variant="secondary">
                {role}
              </Badge>
            ))}
          </div>
        )}
      </FormBand>
    </FormLayout>
  );
}

function ProfilePersonFields({
  defaultValues,
  isPending,
  onSubmit,
}: {
  defaultValues: CompleteProfileFormValues;
  isPending: boolean;
  onSubmit: (values: CompleteProfileFormValues) => void;
}) {
  const form = useForm<CompleteProfileFormValues>({
    resolver: zodResolver(completeProfileSchema),
    defaultValues,
  });

  return (
    <FormSection
      title="Ficha personal"
      description="Nombre y documento. Si el DNI ya existe (por ejemplo como proveedor), se liga esa misma persona."
    >
      <form
        className="space-y-4"
        noValidate
        onSubmit={form.handleSubmit(onSubmit)}
      >
        <FieldGroup>
          <div className="grid gap-4 sm:grid-cols-2">
            <Controller
              name="documentType"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor="profile-doc-type">Tipo</FieldLabel>
                  <Select
                    items={[
                      { value: "DNI", label: "DNI" },
                      { value: "PASSPORT", label: "Pasaporte" },
                    ]}
                    value={field.value}
                    onValueChange={(value) => {
                      if (value != null) field.onChange(value);
                    }}
                    disabled={isPending}
                  >
                    <SelectTrigger
                      id="profile-doc-type"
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
                  <FieldLabel htmlFor="profile-doc-number">Número</FieldLabel>
                  <Input
                    {...field}
                    id="profile-doc-number"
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
          </div>
          <Controller
            name="firstName"
            control={form.control}
            render={({ field, fieldState }) => (
              <Field data-invalid={fieldState.invalid}>
                <FieldLabel htmlFor="profile-first-name">Nombre</FieldLabel>
                <Input
                  {...field}
                  id="profile-first-name"
                  disabled={isPending}
                  autoComplete="given-name"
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
                  <FieldLabel htmlFor="profile-first-last">
                    Apellido paterno
                  </FieldLabel>
                  <Input
                    {...field}
                    id="profile-first-last"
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
              name="secondLastName"
              control={form.control}
              render={({ field, fieldState }) => (
                <Field data-invalid={fieldState.invalid}>
                  <FieldLabel htmlFor="profile-second-last">
                    Apellido materno
                  </FieldLabel>
                  <Input
                    {...field}
                    id="profile-second-last"
                    disabled={isPending}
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
        <FormPageActions
          submitLabel="Guardar ficha"
          isPending={isPending}
          isDirty={form.formState.isDirty}
        />
      </form>
    </FormSection>
  );
}
