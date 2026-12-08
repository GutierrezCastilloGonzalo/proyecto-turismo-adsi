"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { SUPPLIERS_TABS_HELP } from "@/lib/help/content/suppliers";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";

import { supplierPermissions } from "../_constants/supplier-permissions";
import { supplierCategoryPermissions } from "../categories/_constants/supplier-category-permissions";

export function SuppliersAppTabs() {
  const pathname = usePathname();
  const { canAccessPermission } = useAuthorization();
  const canViewSuppliers = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );
  const canViewCategories = canAccessPermission(
    supplierCategoryPermissions.view.resource,
    supplierCategoryPermissions.view.action,
  );

  const tabs = [
    canViewSuppliers
      ? { value: "directory", label: "Directorio", href: "/suppliers" }
      : null,
    canViewCategories
      ? {
          value: "categories",
          label: "Categorías",
          href: "/suppliers/categories",
        }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null);

  const active = pathname.startsWith("/suppliers/categories")
    ? "categories"
    : "directory";

  useHelpTabs({
    id: "suppliers",
    title: "Secciones de Proveedores",
    level: 0,
    // Si la barra no se dibuja, la guía tampoco la muestra.
    tabs: tabs.length < 2 ? [] : tabs,
    active,
    help: SUPPLIERS_TABS_HELP,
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
