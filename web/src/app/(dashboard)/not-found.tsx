import { CompassIcon, HomeIcon } from "lucide-react";
import Link from "next/link";

import { Button } from "@/components/ui/button";

export default function DashboardNotFound() {
  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center px-4 text-center">
      <div className="flex size-16 items-center justify-center rounded-2xl bg-primary/10 text-primary shadow-inner">
        <CompassIcon className="size-8" />
      </div>

      <div className="mt-6 space-y-2">
        <span className="font-mono text-xs font-semibold tracking-widest text-primary uppercase">
          Error 404
        </span>
        <h1 className="font-heading text-3xl font-semibold tracking-tight text-foreground sm:text-4xl">
          Sección no encontrada
        </h1>
        <p className="mx-auto max-w-md text-sm text-muted-foreground">
          La página solicitada no existe dentro del panel de administración o
          fue reubicada.
        </p>
      </div>

      <div className="mt-8 flex items-center justify-center gap-3">
        <Button
          variant="outline"
          nativeButton={false}
          render={<Link href="/" />}
        >
          <HomeIcon className="size-4" />
          Ir al Panel de Inicio
        </Button>
      </div>
    </div>
  );
}
