"use client";

import { CompassIcon } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";

import { Breadcrumbs } from "@/components/layout/breadcrumbs";
import { DockVisibilityToggle } from "@/components/layout/header/dock-visibility-toggle";
import { NotificationBell } from "@/components/layout/header/notification-bell";
import { SearchDialog } from "@/components/layout/header/search-dialog";
import { ThemeModeToggle } from "@/components/layout/header/theme-mode-toggle";
import { UserNav } from "@/components/layout/header/user-nav";
import { InstallAppButton } from "@/components/pwa/install-app-button";
import { Separator } from "@/components/ui/separator";
import { APP_NAME } from "@/lib/constants";
import { cn } from "@/lib/utils";

export function Header() {
  const pathname = usePathname();
  const isLauncher = pathname === "/";

  return (
    <header
      className={cn(
        "sticky top-0 z-40 flex h-14 shrink-0 items-center bg-background/85 py-2 backdrop-blur-md transition-[width,height,border-color] duration-[var(--duration-ui)] ease-[var(--ease-out-ui)]",
        isLauncher ? "border-b-0" : "border-b border-brand-border",
      )}
    >
      <div className="flex w-full min-w-0 items-center justify-between gap-3 px-4 sm:px-6 lg:px-8">
        {/* Izquierda: Logo & Marca + Breadcrumbs */}
        <div className="flex min-w-0 items-center gap-3 overflow-hidden">
          <Link
            href="/"
            className="flex items-center gap-2.5 rounded-lg py-1 transition-opacity hover:opacity-85 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
            title="Ir al Centro de Aplicaciones"
          >
            <div className="flex size-7 items-center justify-center rounded-lg bg-primary text-primary-foreground shadow-xs">
              <CompassIcon className="size-4" />
            </div>
            <span className="hidden font-heading text-base font-bold tracking-tight text-foreground sm:inline-block">
              {APP_NAME}
            </span>
          </Link>

          {!isLauncher && (
            <div className="hidden min-w-0 items-center gap-3 sm:flex">
              <Separator orientation="vertical" className="h-5" />
              <Breadcrumbs />
            </div>
          )}
        </div>

        {/* Derecha: Buscador + Acciones */}
        <div className="flex shrink-0 items-center gap-2 sm:gap-2.5">
          {/* Modal Command Palette idéntico y consistente en toda la app */}
          <SearchDialog />

          {/* Instalación PWA (visible solo si el navegador ofrece instalar y no está en standalone) */}
          <InstallAppButton />

          {/* Toggle visibilidad Dock (solo en submódulos, no en el lanzador principal) */}
          {!isLauncher && <DockVisibilityToggle />}

          {/* Popover interactivo de Notificaciones */}
          <NotificationBell />

          {/* Botón Tema */}
          <ThemeModeToggle />

          {/* Avatar Usuario */}
          <UserNav />
        </div>
      </div>
    </header>
  );
}
