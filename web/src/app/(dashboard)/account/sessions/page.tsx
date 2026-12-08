import type { Metadata } from "next";

import { AccountShell } from "../_components/account-shell";
import { SessionsList } from "../_components/sessions-list";

export const metadata: Metadata = {
  title: "Sesiones",
  description: "Dispositivos con sesión activa",
};

export default function AccountSessionsPage() {
  return (
    <AccountShell
      title="Sesiones"
      description="Revisa dispositivos conectados y cierra sesiones que no uses."
    >
      <SessionsList />
    </AccountShell>
  );
}
