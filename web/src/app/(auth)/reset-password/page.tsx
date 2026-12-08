import type { Metadata } from "next";

import { AuthShell } from "@/components/auth-shell";
import { ResetPasswordForm } from "./_components/reset-password-form";

export const metadata: Metadata = {
  title: "Restablecer contraseña",
  description: "Define una nueva contraseña para tu cuenta",
};

type ResetPasswordPageProps = {
  searchParams: Promise<{
    email?: string;
    token?: string;
  }>;
};

export default async function ResetPasswordPage({
  searchParams,
}: ResetPasswordPageProps) {
  const params = await searchParams;

  return (
    <AuthShell
      title="Nueva contraseña"
      description="Elige una contraseña segura para tu cuenta"
    >
      <ResetPasswordForm
        email={params.email ?? ""}
        token={params.token ?? ""}
      />
    </AuthShell>
  );
}
