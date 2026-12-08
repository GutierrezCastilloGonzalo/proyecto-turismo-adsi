"use client";

import { LayoutGridIcon, PinIcon } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useMemo, useState } from "react";

import {
  Tooltip,
  TooltipContent,
  TooltipProvider,
  TooltipTrigger,
} from "@/components/ui/tooltip";
import { useAccountPreferences } from "@/hooks/use-account-preferences";
import { useAuthorization } from "@/hooks/use-authorization";
import {
  APPS_CATALOG,
  APPS_ORDER_STORAGE_KEY,
  type AppDefinition,
} from "@/lib/apps-config";
import { DEFAULT_DOCK_TRANSPARENCY, dockGlassStyle } from "@/lib/dock-glass";
import { cn } from "@/lib/utils";
import { useDockStore } from "@/stores/dock-store";

export function AppDock() {
  const pathname = usePathname();
  const { canAccessPermission, isSuperAdmin } = useAuthorization();
  const { preferences } = useAccountPreferences();
  const [orderedApps, setOrderedApps] = useState<AppDefinition[]>(APPS_CATALOG);
  const isVisible = useDockStore((state) => state.isVisible);
  const transparency = useDockStore((state) => state.transparency);
  const setDockVisibility = useDockStore((state) => state.setVisibility);
  const setTransparency = useDockStore((state) => state.setTransparency);

  useEffect(() => {
    if (typeof preferences?.isDockVisible === "boolean") {
      setDockVisibility(preferences.isDockVisible);
    }
    if (
      typeof preferences?.dockTransparency === "number" ||
      typeof preferences?.dockTransparency === "string"
    ) {
      setTransparency(Number(preferences.dockTransparency));
    }
  }, [
    preferences?.isDockVisible,
    preferences?.dockTransparency,
    setDockVisibility,
    setTransparency,
  ]);

  // Sincronizar el orden del Dock con las preferencias del backend o local
  useEffect(() => {
    const savedOrder = preferences?.launcherAppOrder?.length
      ? preferences.launcherAppOrder
      : (() => {
          try {
            const raw = localStorage.getItem(APPS_ORDER_STORAGE_KEY);
            return raw ? JSON.parse(raw) : null;
          } catch {
            return null;
          }
        })();

    if (savedOrder && Array.isArray(savedOrder)) {
      const ordered = [...APPS_CATALOG].sort((a, b) => {
        const idxA = savedOrder.indexOf(a.id);
        const idxB = savedOrder.indexOf(b.id);
        if (idxA === -1 && idxB === -1) return 0;
        if (idxA === -1) return 1;
        if (idxB === -1) return -1;
        return idxA - idxB;
      });
      setOrderedApps(ordered);
    }
  }, [preferences?.launcherAppOrder]);

  const visibleApps = useMemo(() => {
    const pinned = preferences?.pinnedDockAppIds;
    if (!pinned?.length) return [];

    const byId = new Map(orderedApps.map((app) => [app.id, app]));
    return pinned
      .map((id) => byId.get(id))
      .filter((app): app is AppDefinition => Boolean(app))
      .filter((app) => {
        if (!app.permission || isSuperAdmin) return true;
        const [res, act] = app.permission.split(":");
        return canAccessPermission(res, act || "ViewResource");
      });
  }, [
    orderedApps,
    preferences?.pinnedDockAppIds,
    canAccessPermission,
    isSuperAdmin,
  ]);

  if (pathname === "/") {
    return null;
  }

  return (
    <TooltipProvider delay={100} closeDelay={50}>
      <nav
        aria-label="Barra de aplicaciones"
        className={cn(
          "fixed bottom-[max(0.75rem,env(safe-area-inset-bottom,0px))] left-1/2 z-40 w-max max-w-[calc(100vw-1.5rem)] -translate-x-1/2 transition-all duration-300 ease-out sm:bottom-[max(1rem,env(safe-area-inset-bottom,0px))]",
          isVisible
            ? "translate-y-0 opacity-100 scale-100 pointer-events-auto"
            : "translate-y-8 opacity-0 scale-95 pointer-events-none",
        )}
      >
        <div className="relative">
          <div
            aria-hidden
            className="pointer-events-none absolute inset-0 rounded-[24px] border border-border/80 shadow-[0_12px_40px_rgba(0,0,0,0.16)] ring-1 ring-black/5 transition-[background-color,backdrop-filter] duration-150 dark:border-white/15 dark:shadow-[0_16px_50px_rgba(0,0,0,0.65)] dark:ring-white/10"
            style={dockGlassStyle(transparency ?? DEFAULT_DOCK_TRANSPARENCY)}
          />
          <div className="relative flex w-max max-w-full items-center gap-1.5 overflow-x-auto overflow-y-hidden bg-transparent p-1.5 sm:gap-2 sm:p-2.5 touch-pan-x">
            {/* Botón de acceso al Lanzador general de Apps */}
            <Tooltip>
              <TooltipTrigger
                render={
                  <Link
                    href="/"
                    className="group relative flex size-11 shrink-0 items-center justify-center rounded-2xl transition-all duration-100 ease-out hover:-translate-y-1 hover:bg-muted/80 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary sm:size-14"
                    aria-label="Centro de Aplicaciones"
                  >
                    <div className="flex size-9 items-center justify-center rounded-xl border border-black/10 bg-muted text-muted-foreground shadow-sm ring-1 ring-black/5 transition-colors duration-100 group-hover:border-primary/30 group-hover:bg-primary group-hover:text-primary-foreground sm:size-12 dark:border-white/12 dark:ring-white/10">
                      <LayoutGridIcon className="size-5" />
                    </div>
                  </Link>
                }
              />
              <TooltipContent side="top" className="font-medium text-xs">
                Lanzador de Apps
              </TooltipContent>
            </Tooltip>

            <div className="mx-1 h-7 w-px bg-border/60" />

            {visibleApps.length === 0 ? (
              <Tooltip>
                <TooltipTrigger
                  render={
                    <Link
                      href="/account/preferences"
                      className="group relative flex size-11 shrink-0 items-center justify-center rounded-2xl transition-all duration-100 ease-out hover:-translate-y-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary sm:size-14"
                      aria-label="Fijar aplicaciones en Preferencias"
                    >
                      <div className="flex size-9 items-center justify-center rounded-xl border border-dashed border-black/20 bg-transparent text-muted-foreground/80 shadow-none transition-all duration-100 group-hover:border-primary/50 group-hover:text-primary sm:size-12 dark:border-white/25">
                        <PinIcon
                          className="size-4 sm:size-5"
                          strokeWidth={1.6}
                        />
                      </div>
                    </Link>
                  }
                />
                <TooltipContent side="top" className="font-medium text-xs">
                  Fija apps en Preferencias
                </TooltipContent>
              </Tooltip>
            ) : (
              visibleApps.map((app) => {
                const Icon = app.icon;
                const isActive =
                  app.href === "/"
                    ? pathname === "/"
                    : pathname.startsWith(app.href);

                return (
                  <Tooltip key={app.id}>
                    <TooltipTrigger
                      render={
                        <Link
                          href={app.href}
                          className={cn(
                            "group relative flex size-11 shrink-0 flex-col items-center justify-center rounded-2xl transition-all duration-100 ease-out hover:-translate-y-1 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary sm:size-14",
                            isActive ? "bg-muted/60" : "hover:bg-muted/40",
                          )}
                          aria-label={app.title}
                        >
                          {/* Caja de icono ampliada para el Dock */}
                          <div
                            className={cn(
                              "flex size-9 items-center justify-center rounded-xl border border-black/12 shadow-sm ring-1 ring-black/5 transition-all duration-100 ease-out group-hover:scale-105 sm:size-12 dark:border-white/12 dark:ring-white/10",
                              app.bgClass,
                            )}
                          >
                            <Icon
                              size={24}
                              strokeWidth={1.6}
                              className={app.iconColorClass}
                            />
                          </div>

                          {/* Indicador de aplicación activa */}
                          {isActive && (
                            <span className="absolute -bottom-1 size-1.5 rounded-full bg-primary shadow-xs" />
                          )}
                        </Link>
                      }
                    />
                    <TooltipContent side="top" className="font-medium text-xs">
                      {app.title}
                    </TooltipContent>
                  </Tooltip>
                );
              })
            )}
          </div>
        </div>
      </nav>
    </TooltipProvider>
  );
}
