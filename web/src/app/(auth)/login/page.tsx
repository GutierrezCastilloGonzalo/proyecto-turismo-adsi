import type { Metadata } from "next";
import { Suspense } from "react";

import { AuthShell } from "@/components/auth-shell";
import { LoginForm } from "./_components/login-form";

export const metadata: Metadata = {
  title: "Iniciar sesión",
  description: "Accede al panel de administración de Tourism Hub",
};

export default function LoginPage() {
  return (
    <AuthShell
      title="Iniciar sesión"
      description="Ingresa tus credenciales correctas"
    >
      <Suspense fallback={null}>
        <LoginForm />
      </Suspense>
    </AuthShell>
  );
}
