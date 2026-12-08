"use client";

import { TriangleAlertIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";

export function IncidentsUnauthorized() {
  return (
    <div className="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed px-6 py-16 text-center">
      <div className="flex size-12 items-center justify-center rounded-full bg-muted">
        <TriangleAlertIcon className="size-6 text-muted-foreground" />
      </div>
      <div className="space-y-1">
        <h2 className="text-lg font-medium">Sin acceso</h2>
        <p className="max-w-sm text-sm text-muted-foreground">
          No tienes permiso para ver el Monitor de Incidencias.
        </p>
      </div>
      <Button variant="outline" nativeButton={false} render={<Link href="/" />}>
        Volver al inicio
      </Button>
    </div>
  );
}
