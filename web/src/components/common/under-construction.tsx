"use client";

import {
  ArrowLeftIcon,
  HardHatIcon,
  ShieldCheckIcon,
  SparklesIcon,
  UsersIcon,
} from "lucide-react";
import Link from "next/link";
import { PageContainer } from "@/components/layout/page-container";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from "@/components/ui/card";
import { cn } from "@/lib/utils";

export interface UnderConstructionProps {
  /** Título principal de la página */
  title?: string;
  /** Descripción explicativa del estado (por defecto genérica) */
  description?: string;
  /** Nombre del módulo o sección en construcción */
  moduleName?: string;
  /** Mostrar u ocultar la tarjeta de accesos rápidos a módulos disponibles */
  showAvailableModules?: boolean;
  /** Mostrar u ocultar el botón de volver */
  showBackButton?: boolean;
  /** Ruta destino para el botón de volver (por defecto "/") */
  backHref?: string;
  /** Clases CSS adicionales para el contenedor */
  className?: string;
  /** Si es true, renderiza el contenido sin el PageContainer exterior (ideal para pestañas o incrustaciones) */
  embedded?: boolean;
}

export function UnderConstruction({
  title = "Módulo en Construcción",
  description = "Estamos preparando esta sección para ofrecerte una experiencia completa en la administración de la plataforma. Mientras tanto, puedes acceder a los módulos disponibles.",
  moduleName,
  showAvailableModules = true,
  showBackButton = false,
  backHref = "/",
  className,
  embedded = false,
}: UnderConstructionProps) {
  const content = (
    <div
      className={cn(
        "mx-auto flex w-full max-w-2xl flex-col items-center space-y-6 text-center sm:space-y-8 py-6 sm:py-10",
        className,
      )}
    >
      {/* Icono con animación pulse y badge */}
      <div className="relative flex size-16 sm:size-20 items-center justify-center rounded-2xl bg-primary/10 text-primary shadow-inner">
        <HardHatIcon className="size-8 sm:size-10 animate-pulse" />
        <div className="absolute -bottom-1 -right-1 flex size-5 sm:size-6 items-center justify-center rounded-full bg-background ring-2 ring-border">
          <SparklesIcon className="size-3 sm:size-3.5 text-primary" />
        </div>
      </div>

      {/* Título y descripción */}
      <div className="w-full space-y-2.5 sm:space-y-3">
        <div className="flex flex-wrap items-center justify-center gap-2">
          <Badge
            variant="outline"
            className="border-primary/20 bg-primary/5 text-primary text-xs"
          >
            {moduleName ? `Módulo: ${moduleName}` : "En Construcción"}
          </Badge>
          <Badge variant="secondary" className="text-xs">
            Próximamente
          </Badge>
        </div>
        <h1 className="font-heading text-2xl font-semibold tracking-tight text-foreground sm:text-3xl md:text-4xl">
          {title}
        </h1>
        <p className="mx-auto max-w-lg text-xs leading-relaxed text-muted-foreground sm:text-sm md:text-base">
          {description}
        </p>
      </div>

      {/* Tarjeta con módulos habilitados en la plataforma */}
      {showAvailableModules && (
        <Card className="w-full text-left overflow-hidden border-border/80">
          <CardHeader className="p-4 pb-2 sm:p-6 sm:pb-3">
            <CardTitle className="font-heading text-sm sm:text-base">
              Módulos disponibles
            </CardTitle>
            <CardDescription className="text-xs sm:text-sm">
              Funcionalidades operativas habilitadas en la plataforma:
            </CardDescription>
          </CardHeader>
          <CardContent className="grid gap-2.5 p-4 pt-2 sm:grid-cols-2 sm:gap-3 sm:p-6 sm:pt-0">
            <Link
              href="/users"
              className="group flex items-center gap-3 rounded-lg border border-border/70 p-2.5 sm:p-3 transition-colors hover:bg-muted/70 hover:border-primary/30"
            >
              <div className="flex size-8 sm:size-9 shrink-0 items-center justify-center rounded-md bg-primary/10 text-primary">
                <UsersIcon className="size-4" />
              </div>
              <div className="min-w-0 flex-1">
                <div className="truncate text-xs sm:text-sm font-medium text-foreground group-hover:text-primary">
                  Cuentas de Usuario
                </div>
                <div className="truncate text-[11px] sm:text-xs text-muted-foreground">
                  Listado, alta y edición
                </div>
              </div>
            </Link>

            <Link
              href="/users/roles"
              className="group flex items-center gap-3 rounded-lg border border-border/70 p-2.5 sm:p-3 transition-colors hover:bg-muted/70 hover:border-primary/30"
            >
              <div className="flex size-8 sm:size-9 shrink-0 items-center justify-center rounded-md bg-primary/10 text-primary">
                <ShieldCheckIcon className="size-4" />
              </div>
              <div className="min-w-0 flex-1">
                <div className="truncate text-xs sm:text-sm font-medium text-foreground group-hover:text-primary">
                  Roles y Permisos
                </div>
                <div className="truncate text-[11px] sm:text-xs text-muted-foreground">
                  Matriz de privilegios
                </div>
              </div>
            </Link>
          </CardContent>
        </Card>
      )}

      {/* Botón de volver opcional */}
      {showBackButton && (
        <div className="flex items-center justify-center pt-2">
          <Button
            variant="outline"
            nativeButton={false}
            render={<Link href={backHref} />}
            className="h-9 px-4 text-xs sm:text-sm"
          >
            <ArrowLeftIcon className="mr-1.5 size-3.5 sm:size-4" />
            Volver
          </Button>
        </div>
      )}
    </div>
  );

  if (embedded) {
    return content;
  }

  return (
    <PageContainer className="flex-1 justify-start">{content}</PageContainer>
  );
}
