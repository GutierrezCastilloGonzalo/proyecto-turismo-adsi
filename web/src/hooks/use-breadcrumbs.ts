"use client";

import { usePathname } from "next/navigation";
import { useMemo } from "react";

import {
  type NavGroup,
  type NavMainItem,
  navigationRoutes,
} from "@/lib/navigation-routes";
import {
  type BreadcrumbOverride,
  useBreadcrumbStore,
} from "@/stores/breadcrumbs-store";

export type BreadcrumbItemType = {
  title: string;
  url?: string;
  isCurrent?: boolean;
};

/** Labels fijos para segmentos comunes */
const STATIC_SEGMENT_LABELS: Record<string, string> = {
  dashboard: "Dashboard",
  users: "Accesos",
  roles: "Roles y Permisos",
  new: "Crear",
  edit: "Editar",
  create: "Crear",
  account: "Mi cuenta",
  preferences: "Preferencias",
  profile: "Perfil",
  security: "Seguridad",
  sessions: "Sesiones",
  dictionaries: "Diccionarios",
  suppliers: "Proveedores",
  categories: "Categorías",
  sellers: "Asesores",
  labels: "Etiquetas",
  destinations: "Destinos",
  tags: "Palabras clave",
};

const UUID_RE =
  /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function isLikelyId(segment: string) {
  return UUID_RE.test(segment) || /^[0-9a-f]{16,}$/i.test(segment);
}

function buildIndexes(navGroups: NavGroup[]) {
  const exactPathToTitle = new Map<string, string>();

  const walk = (items: NavMainItem[]) => {
    for (const item of items) {
      if (item.url) exactPathToTitle.set(item.url, item.title);
      if (item.subItems) walk(item.subItems);
    }
  };

  for (const group of navGroups) walk(group.items);
  return { exactPathToTitle };
}

function formatSegment(segment: string) {
  if (STATIC_SEGMENT_LABELS[segment]) {
    return STATIC_SEGMENT_LABELS[segment];
  }
  if (isLikelyId(segment)) {
    return "…";
  }
  return segment
    .replace(/^\[|\]$/g, "")
    .replace(/[-_]/g, " ")
    .replace(/\b\w/g, (c) => c.toUpperCase());
}

function matchesPattern(path: string, pattern: string): boolean {
  const pathSegments = path.split("/").filter(Boolean);
  const patternSegments = pattern.split("/").filter(Boolean);
  if (pathSegments.length !== patternSegments.length) return false;
  return patternSegments.every((patternSegment, index) => {
    const pathSegment = pathSegments[index];
    if (patternSegment.startsWith("[") && patternSegment.endsWith("]")) {
      return true;
    }
    return pathSegment === patternSegment;
  });
}

function applyBreadcrumbOverride(
  items: BreadcrumbItemType[],
  override: BreadcrumbOverride,
): BreadcrumbItemType[] {
  switch (override.type) {
    case "replace-all":
      return [
        {
          title: override.label,
          url: override.url,
          isCurrent: !override.url,
        },
      ];
    case "replace-segment": {
      const index = override.segmentIndex;
      if (index === undefined || index >= items.length) return items;
      const next = [...items];
      next[index] = {
        ...next[index],
        title: override.label,
        ...(override.url !== undefined && { url: override.url }),
        ...(override.removeUrl && { url: undefined }),
      };
      return next;
    }
    case "replace-from-segment": {
      const from = override.fromSegmentIndex;
      if (from === undefined || from > items.length) return items;
      const extra = override.append ?? [];
      const tail = [{ title: override.label, url: override.url }, ...extra].map(
        (item, i, all) => ({
          ...item,
          url: i === all.length - 1 ? undefined : item.url,
          isCurrent: i === all.length - 1,
        }),
      );
      return [...items.slice(0, from), ...tail];
    }
    case "remove-segment": {
      const index = override.segmentIndex;
      if (index === undefined || index >= items.length) return items;
      const next = items.filter((_, i) => i !== index);
      return next.map((item, i) => {
        const isLast = i === next.length - 1;
        return {
          ...item,
          isCurrent: isLast,
          url: isLast ? undefined : item.url,
        };
      });
    }
    default:
      return items;
  }
}

/**
 * Construye el trail de breadcrumbs a partir del módulo actual (sin "Inicio").
 */
export function useBreadcrumbs(): BreadcrumbItemType[] {
  const pathname = usePathname();
  const breadcrumbOverrides = useBreadcrumbStore((state) => state.overrides);

  const { exactPathToTitle } = useMemo(
    () => buildIndexes(navigationRoutes as NavGroup[]),
    [],
  );

  const breadcrumbItems = useMemo(() => {
    // Si estamos en la raíz del lanzador, no hay breadcrumbs
    if (pathname === "/") {
      return [];
    }

    const pathSegments = pathname.split("/").filter(Boolean);
    const items: BreadcrumbItemType[] = [];

    pathSegments.forEach((segment, index) => {
      const currentPath = `/${pathSegments.slice(0, index + 1).join("/")}`;
      const isLast = index === pathSegments.length - 1;
      const title = exactPathToTitle.get(currentPath) ?? formatSegment(segment);

      items.push({
        title,
        url: isLast ? undefined : currentPath,
        isCurrent: isLast,
      });
    });

    return items;
  }, [pathname, exactPathToTitle]);

  return useMemo(() => {
    const matching = breadcrumbOverrides.filter((override) =>
      matchesPattern(pathname, override.pattern),
    );
    if (matching.length === 0) return breadcrumbItems;

    let result = breadcrumbItems;
    for (const override of matching) {
      result = applyBreadcrumbOverride(result, override);
    }
    return result;
  }, [breadcrumbItems, breadcrumbOverrides, pathname]);
}
