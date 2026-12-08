"use client";

import {
  SearchIcon,
  SettingsIcon,
  ShieldCheckIcon,
  UserPlusIcon,
  UserRoundIcon,
} from "lucide-react";
import { useRouter } from "next/navigation";
import { useCallback, useEffect, useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import {
  Command,
  CommandDialog,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandSeparator,
} from "@/components/ui/command";
import { useAuthorization } from "@/hooks/use-authorization";
import { useHydrated } from "@/hooks/use-hydrated";
import { APPS_CATALOG } from "@/lib/apps-config";

const QUICK_ACTIONS = [
  {
    title: "Crear nuevo usuario",
    url: "/users/new",
    icon: UserPlusIcon,
    permission: "Account:Create",
  },
  {
    title: "Crear nuevo rol",
    url: "/users/roles/new",
    icon: ShieldCheckIcon,
    permission: "Role:Create",
  },
  {
    title: "Preferencias",
    url: "/account/preferences",
    icon: SettingsIcon,
  },
  {
    title: "Mi perfil y cuenta",
    url: "/account/profile",
    icon: UserRoundIcon,
  },
];

export function SearchDialog() {
  const router = useRouter();
  const [open, setOpen] = useState(false);
  const hydrated = useHydrated();
  const { canAccessPermission, isSuperAdmin } = useAuthorization();

  // Atajo global de teclado Cmd+J / Ctrl+J
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (typeof event.key !== "string") return;
      if (event.key.toLowerCase() === "j" && (event.metaKey || event.ctrlKey)) {
        event.preventDefault();
        setOpen((value) => !value);
      }
    };
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, []);

  const navigateTo = useCallback(
    (url: string) => {
      setOpen(false);
      router.push(url);
    },
    [router],
  );

  const visibleGroups = useMemo(() => {
    const apps = APPS_CATALOG.filter((app) => {
      if (!app.permission || isSuperAdmin) return true;
      const [res, act] = app.permission.split(":");
      return canAccessPermission(res, act || "ViewResource");
    }).map((app) => ({
      title: app.title,
      url: app.href,
      icon: app.icon,
    }));

    const actions = QUICK_ACTIONS.filter((action) => {
      if (!action.permission || isSuperAdmin) return true;
      const [res, act] = action.permission.split(":");
      return canAccessPermission(res, act || "ViewResource");
    });

    const groups = [];
    if (apps.length > 0) {
      groups.push({
        id: "apps",
        label: "Aplicaciones",
        items: apps,
      });
    }
    if (actions.length > 0) {
      groups.push({
        id: "quick-actions",
        label: "Acciones rápidas",
        items: actions,
      });
    }
    return groups;
  }, [canAccessPermission, isSuperAdmin]);

  return (
    <>
      {/* Botón activador que se ve idéntico al diseño */}
      <button
        type="button"
        onClick={() => setOpen(true)}
        className="relative hidden items-center rounded-2xl border border-border/80 bg-background/70 shadow-2xs transition-all hover:border-border hover:bg-muted/40 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/20 sm:flex w-48 md:w-56 lg:w-64 h-9 px-3 text-left"
        aria-label="Buscar en la plataforma"
      >
        <SearchIcon className="mr-2 size-4 text-muted-foreground shrink-0" />
        <span className="text-xs text-muted-foreground/80 font-normal flex-1">
          Buscar
        </span>
        <kbd className="pointer-events-none flex items-center justify-center rounded-md border border-border/70 bg-muted/60 px-1.5 py-0.5 text-[10px] font-medium text-muted-foreground shadow-2xs">
          ⌘J
        </kbd>
      </button>

      {/* Botón móvil */}
      <Button
        type="button"
        variant="outline"
        size="icon"
        className="size-9 rounded-full border-border/60 bg-background/60 hover:bg-muted/80 transition-colors shadow-2xs sm:hidden"
        onClick={() => setOpen(true)}
        aria-label="Buscar"
      >
        <SearchIcon className="size-4 text-foreground/80" />
      </Button>

      {hydrated ? (
        <CommandDialog
          open={open}
          onOpenChange={setOpen}
          title="Buscar en la plataforma"
          description="Navega rápidamente a aplicaciones, secciones y acciones"
          className="sm:max-w-lg"
        >
          <Command>
            <CommandInput placeholder="Buscar en la plataforma..." />
            <CommandList>
              <CommandEmpty>No se encontraron resultados.</CommandEmpty>
              {visibleGroups.map((group, index) => (
                <div key={group.id}>
                  {index > 0 && <CommandSeparator />}
                  <CommandGroup heading={group.label}>
                    {group.items.map((item) => {
                      const Icon = item.icon;
                      return (
                        <CommandItem
                          key={item.title}
                          value={item.title}
                          onSelect={() => navigateTo(item.url)}
                          className="cursor-pointer"
                        >
                          <Icon className="size-4 text-muted-foreground mr-2" />
                          <span>{item.title}</span>
                        </CommandItem>
                      );
                    })}
                  </CommandGroup>
                </div>
              ))}
            </CommandList>
          </Command>
        </CommandDialog>
      ) : null}
    </>
  );
}
