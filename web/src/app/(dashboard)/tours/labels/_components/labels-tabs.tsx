"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { TOUR_LABELS_TABS_HELP } from "@/lib/help/content/tours";
import { useHelpTabs } from "@/lib/help/help-tabs-context";

import { tourCategoryPermissions } from "../categories/_constants/tour-category-permissions";
import { destinationPermissions } from "../destinations/_constants/destination-permissions";
import { tagPermissions } from "../tags/_constants/tag-permissions";

/** Sub-pestañas de Etiquetas, como Costos · Tarifario dentro de Precios. */
export function LabelsTabs() {
  const pathname = usePathname();
  const { canAccessPermission } = useAuthorization();

  const tabs = [
    canAccessPermission(
      tourCategoryPermissions.view.resource,
      tourCategoryPermissions.view.action,
    )
      ? {
          value: "categories",
          label: "Categorías",
          href: "/tours/labels/categories",
        }
      : null,
    canAccessPermission(
      destinationPermissions.view.resource,
      destinationPermissions.view.action,
    )
      ? {
          value: "destinations",
          label: "Destinos",
          href: "/tours/labels/destinations",
        }
      : null,
    canAccessPermission(
      tagPermissions.view.resource,
      tagPermissions.view.action,
    )
      ? { value: "tags", label: "Palabras clave", href: "/tours/labels/tags" }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null);

  const active = pathname.startsWith("/tours/labels/destinations")
    ? "destinations"
    : pathname.startsWith("/tours/labels/tags")
      ? "tags"
      : "categories";

  useHelpTabs({
    id: "tours.labels",
    title: "Tipos de etiqueta",
    level: 1,
    // Si la barra no se dibuja, la guía tampoco la muestra.
    tabs: tabs.length < 2 ? [] : tabs,
    active,
    help: TOUR_LABELS_TABS_HELP,
  });

  if (tabs.length < 2) return null;

  return (
    <Tabs value={active} className="w-full gap-0">
      <TabsList className="h-auto w-full justify-start gap-0 overflow-x-auto">
        {tabs.map((tab) => (
          <TabsTrigger
            key={tab.value}
            value={tab.value}
            nativeButton={false}
            render={<Link href={tab.href} prefetch={false} />}
            className="shrink-0 px-3"
          >
            {tab.label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
