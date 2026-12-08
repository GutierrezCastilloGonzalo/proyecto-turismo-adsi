"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { Controller, useForm } from "react-hook-form";

import { FormSection } from "@/components/layout/form-layout";
import { FormPageActions } from "@/components/layout/form-page-actions";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { PasswordInput } from "@/components/ui/password-input";

import { useMailServer } from "../_hooks/use-mail-server";
import {
  type MailServerFormValues,
  mailServerSchema,
} from "../_schemas/mail-server-schema";

const STATUS_LABEL: Record<string, string> = {
  Active: "Conectado",
  Invalid: "Credenciales inválidas",
  Disabled: "Desconectado",
  NotConfigured: "No configurado",
};

export function MailServerForm() {
  const {
    mailbox,
    isLoading,
    configure,
    isConfiguring,
    disconnect,
    isDisconnecting,
  } = useMailServer();

  const form = useForm<MailServerFormValues>({
    resolver: zodResolver(mailServerSchema),
    values: {
      emailAddress: mailbox?.emailAddress ?? "",
      appPassword: "",
    },
  });

  const status = mailbox?.status ?? "NotConfigured";
  const needsReconnect = status === "Invalid";
  const isActive = status === "Active";

  return (
    <FormSection
      title="Servidor de correos"
      description="Conecta tu Gmail para chatear con tus clientes por correo real, sin salir de la app."
    >
      <div className="space-y-6">
        {!isLoading ? (
          <div className="flex items-center justify-between rounded-xl border border-brand-border bg-card px-3 py-2 text-sm">
            <span>
              Estado:{" "}
              <span className="font-medium">
                {STATUS_LABEL[status] ?? status}
              </span>
              {mailbox?.emailAddress ? ` — ${mailbox.emailAddress}` : null}
            </span>
            {isActive || needsReconnect ? (
              <Button
                type="button"
                variant="outline"
                size="sm"
                disabled={isDisconnecting}
                onClick={() => disconnect({})}
              >
                Desconectar
              </Button>
            ) : null}
          </div>
        ) : null}

        {needsReconnect ? (
          <p className="rounded-xl border border-amber-500/40 bg-amber-500/10 px-3 py-2 text-sm text-amber-900 dark:text-amber-200">
            Tu contraseña de aplicación ya no es válida (puede haber sido
            revocada desde tu cuenta de Google). Genera una nueva y reconéctala
            abajo.
          </p>
        ) : null}

        {!isActive ? (
          <>
            <MailServerTutorial />

            <form
              className="space-y-6"
              noValidate
              onSubmit={form.handleSubmit((values) => {
                configure(
                  { body: values },
                  { onSuccess: () => form.resetField("appPassword") },
                );
              })}
            >
              <FieldGroup>
                <Controller
                  name="emailAddress"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="mail-server-email">
                        Correo de Gmail
                      </FieldLabel>
                      <Input
                        {...field}
                        id="mail-server-email"
                        type="email"
                        autoComplete="email"
                        placeholder="tu-correo@gmail.com"
                        disabled={isConfiguring}
                        aria-invalid={fieldState.invalid}
                      />
                      {fieldState.invalid ? (
                        <FieldError errors={[fieldState.error]} />
                      ) : null}
                    </Field>
                  )}
                />
                <Controller
                  name="appPassword"
                  control={form.control}
                  render={({ field, fieldState }) => (
                    <Field data-invalid={fieldState.invalid}>
                      <FieldLabel htmlFor="mail-server-app-password">
                        Contraseña de aplicación
                      </FieldLabel>
                      <PasswordInput
                        {...field}
                        id="mail-server-app-password"
                        autoComplete="off"
                        placeholder="xxxx xxxx xxxx xxxx"
                        disabled={isConfiguring}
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
                submitLabel={
                  needsReconnect ? "Reconectar buzón" : "Conectar buzón"
                }
                isPending={isConfiguring}
                isDirty={form.formState.isDirty}
              />
            </form>
          </>
        ) : null}
      </div>
    </FormSection>
  );
}

function MailServerTutorial() {
  return (
    <div className="space-y-2 rounded-xl border border-brand-border bg-muted/40 px-4 py-3 text-sm">
      <p className="font-medium">¿Cómo obtengo una contraseña de aplicación?</p>
      <ol className="list-decimal space-y-1 pl-4 text-muted-foreground">
        <li>
          Activa la verificación en 2 pasos en tu cuenta de Google (requisito de
          Google para poder generar la contraseña).
        </li>
        <li>
          Entra a{" "}
          <a
            href="https://myaccount.google.com/apppasswords"
            target="_blank"
            rel="noreferrer"
            className="underline underline-offset-2"
          >
            myaccount.google.com/apppasswords
          </a>
          .
        </li>
        <li>Crea una contraseña de aplicación para &quot;Correo&quot;.</li>
        <li>
          Copia el código de 16 caracteres que te muestra Google y pégalo abajo
          — no es la contraseña normal de tu cuenta.
        </li>
      </ol>
    </div>
  );
}
