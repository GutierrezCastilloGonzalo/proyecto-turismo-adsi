"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { ACCESS_TABS_HELP } from "@/lib/help/content/access";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";

import { accountPermissions } from "../_constants/account-permissions";
import { rolePermissions } from "../roles/_constants/role-permissions";

/** Pestañas de la app Accesos: usuarios y roles, como Proveedores con sus categorías. */
export function AccessAppTabs() {
  const pathname = usePathname();
  const { canAccessPermission } = useAuthorization();
  const canViewUsers = canAccessPermission(
    accountPermissions.view.resource,
    accountPermissions.view.action,
  );
  const canViewRoles = canAccessPermission(
    rolePermissions.view.resource,
    rolePermissions.view.action,
  );

  const tabs = [
    canViewUsers ? { value: "users", label: "Usuarios", href: "/users" } : null,
    canViewRoles
      ? { value: "roles", label: "Roles y permisos", href: "/users/roles" }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null);

  const active = pathname.startsWith("/users/roles") ? "roles" : "users";

  useHelpTabs({
    id: "access",
    title: "Secciones de Accesos",
    level: 0,
    // Si la barra no se dibuja, la guía tampoco la muestra.
    tabs: tabs.length < 2 ? [] : tabs,
    active,
    help: ACCESS_TABS_HELP,
  });

  if (tabs.length < 2) return null;

  return (
    <Tabs value={active} className="w-full gap-0">
      <TabsList variant="line" className="h-auto w-full justify-start gap-0">
        {tabs.map((tab) => (
          <TabsTrigger
            key={tab.value}
            value={tab.value}
            nativeButton={false}
            render={<Link href={tab.href} prefetch={false} />}
            className={cn("px-3")}
          >
            {tab.label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
