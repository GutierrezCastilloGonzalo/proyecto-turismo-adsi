import type { Metadata } from "next";

import { FormLayout, FormRow } from "@/components/layout/form-layout";

import { AccountShell } from "../_components/account-shell";
import { ChangePasswordForm } from "../_components/change-password-form";
import { CloseAccountSection } from "../_components/close-account-section";

export const metadata: Metadata = {
  title: "Seguridad",
  description: "Contraseña y cierre de cuenta",
};

export default function AccountSecurityPage() {
  return (
    <AccountShell
      title="Seguridad"
      description="Gestiona tu contraseña y el cierre de la cuenta."
    >
      <FormLayout>
        <FormRow>
          <ChangePasswordForm />
          <CloseAccountSection />
        </FormRow>
      </FormLayout>
    </AccountShell>
  );
}
