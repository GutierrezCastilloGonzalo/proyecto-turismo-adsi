import type { Metadata } from "next";

import { AccountShell } from "../_components/account-shell";
import { ProfileForm } from "../_components/profile-form";

export const metadata: Metadata = {
  title: "Perfil",
  description: "Datos de tu cuenta",
};

export default function AccountProfilePage() {
  return (
    <AccountShell
      title="Perfil"
      description="Consulta la identidad de tu cuenta y los roles asignados."
    >
      <ProfileForm />
    </AccountShell>
  );
}
