"use client";

import { AlertTriangleIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";

export function MustChangePasswordBanner() {
  return (
    <div className="flex flex-col gap-3 rounded-xl border border-amber-500/40 bg-amber-500/10 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
      <div className="flex gap-3">
        <AlertTriangleIcon className="mt-0.5 size-4 shrink-0 text-amber-700 dark:text-amber-400" />
        <div className="space-y-0.5 text-sm">
          <p className="font-medium text-foreground">
            Debes cambiar tu contraseña
          </p>
          <p className="text-muted-foreground">
            Por seguridad, actualiza tu contraseña antes de continuar usando el
            panel.
          </p>
        </div>
      </div>
      <Button
        size="sm"
        nativeButton={false}
        render={<Link href="/account/security" prefetch={false} />}
        className="shrink-0"
      >
        Ir a Seguridad
      </Button>
    </div>
  );
}
