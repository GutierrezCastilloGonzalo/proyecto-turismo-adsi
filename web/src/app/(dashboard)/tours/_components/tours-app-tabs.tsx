"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { TOURS_APP_TABS_HELP } from "@/lib/help/content/tours";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";

import { tourPermissions } from "../_constants/tour-permissions";
import { tourCategoryPermissions } from "../labels/categories/_constants/tour-category-permissions";
import { destinationPermissions } from "../labels/destinations/_constants/destination-permissions";
import { tagPermissions } from "../labels/tags/_constants/tag-permissions";

/**
 * Pestañas de la app Tours: el catálogo y sus etiquetas, como Proveedores con
 * sus categorías. Etiquetas lleva a la primera sub-pestaña que se pueda ver.
 */
export function ToursAppTabs() {
  const pathname = usePathname();
  const { canAccessPermission } = useAuthorization();
  const canViewTours = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );
  const labelsHref = [
    canAccessPermission(
      tourCategoryPermissions.view.resource,
      tourCategoryPermissions.view.action,
    )
      ? "/tours/labels/categories"
      : null,
    canAccessPermission(
      destinationPermissions.view.resource,
      destinationPermissions.view.action,
    )
      ? "/tours/labels/destinations"
      : null,
    canAccessPermission(
      tagPermissions.view.resource,
      tagPermissions.view.action,
    )
      ? "/tours/labels/tags"
      : null,
  ].find((href) => href !== null);

  const tabs = [
    canViewTours ? { value: "tours", label: "Tours", href: "/tours" } : null,
    labelsHref
      ? { value: "labels", label: "Etiquetas", href: labelsHref }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null);

  const active = pathname.startsWith("/tours/labels") ? "labels" : "tours";

  useHelpTabs({
    id: "tours.app",
    title: "Secciones de Catálogo",
    level: 0,
    // Si la barra no se dibuja, la guía tampoco la muestra.
    tabs: tabs.length < 2 ? [] : tabs,
    active,
    help: TOURS_APP_TABS_HELP,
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
