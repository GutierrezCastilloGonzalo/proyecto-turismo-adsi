import Image from "next/image";
import type { ReactNode } from "react";

import { BrandMark } from "@/components/brand/brand-mark";
import { APP_NAME } from "@/lib/constants";

const HERO_IMAGE_URL =
  "https://images.unsplash.com/photo-1526392060635-9d6019884377?auto=format&fit=crop&w=3840&q=80";

type AuthShellProps = {
  title: string;
  description: string;
  children: ReactNode;
};

/**
 * Cubierta de las páginas públicas de autenticación: foto editorial a
 * pantalla completa con velo de marca y tarjeta del formulario flotante.
 * El formulario siempre queda sobre superficie sólida; solo el encabezado
 * de marca flota sobre la foto con contraste controlado.
 */
export function AuthShell({ title, description, children }: AuthShellProps) {
  return (
    <main
      id="main-content"
      className="relative flex min-h-[100dvh] flex-col items-center justify-center overflow-hidden bg-background px-4 py-10"
    >
      <Image
        src={HERO_IMAGE_URL}
        alt=""
        fill
        priority
        sizes="100vw"
        className="object-cover"
      />
      <div aria-hidden="true" className="absolute inset-0 bg-brand-stone/30" />

      <div className="relative z-10 w-full max-w-md duration-[var(--duration-ui)] animate-in fade-in slide-in-from-bottom-2 ease-[var(--ease-out-ui)]">
        <div className="mb-8 text-center">
          <div className="mx-auto mb-5 flex size-14 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-md">
            <BrandMark className="size-9" title="Tourism Hub" />
          </div>
          <p className="font-heading text-4xl font-semibold tracking-tight text-brand-ink md:text-5xl">
            {APP_NAME}
          </p>
          <p className="mt-2 text-[10px] tracking-[0.22em] text-brand-muted uppercase">
            Operations &amp; Admin Platform
          </p>
        </div>

        <div className="rounded-2xl border border-brand-border bg-card p-6 md:p-8">
          <h1 className="font-heading text-xl font-medium tracking-tight text-foreground">
            {title}
          </h1>
          <p className="mt-1.5 text-sm text-muted-foreground">{description}</p>
          <div className="mt-6">{children}</div>
        </div>
      </div>
    </main>
  );
}
