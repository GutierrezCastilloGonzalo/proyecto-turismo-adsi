import type { Metadata } from "next";

import { FormLayout, FormRow } from "@/components/layout/form-layout";

import { AccountShell } from "../_components/account-shell";
import { MailServerForm } from "../_components/mail-server-form";

export const metadata: Metadata = {
  title: "Servidor de correos",
  description: "Conecta tu Gmail para chatear con tus clientes por correo",
};

export default function AccountMailServerPage() {
  return (
    <AccountShell
      title="Servidor de correos"
      description="Conecta tu Gmail para chatear con tus clientes por correo real, sin salir de la app."
    >
      <FormLayout>
        <FormRow>
          <MailServerForm />
        </FormRow>
      </FormLayout>
    </AccountShell>
  );
}
