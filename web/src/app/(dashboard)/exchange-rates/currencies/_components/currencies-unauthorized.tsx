"use client";

import { CoinsIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";

type CurrenciesUnauthorizedProps = {
  title?: string;
  description?: string;
};

export function CurrenciesUnauthorized({
  title = "Sin acceso",
  description = "No tienes permiso para ver esta sección.",
}: CurrenciesUnauthorizedProps) {
  return (
    <div className="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed px-6 py-16 text-center">
      <div className="flex size-12 items-center justify-center rounded-full bg-muted">
        <CoinsIcon className="size-6 text-muted-foreground" />
      </div>
      <div className="space-y-1">
        <h2 className="text-lg font-medium">{title}</h2>
        <p className="max-w-sm text-sm text-muted-foreground">{description}</p>
      </div>
      <Button variant="outline" nativeButton={false} render={<Link href="/" />}>
        Volver al inicio
      </Button>
    </div>
  );
}
