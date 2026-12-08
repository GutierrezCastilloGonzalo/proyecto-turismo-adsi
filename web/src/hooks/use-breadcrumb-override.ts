"use client";

import { useLayoutEffect } from "react";

import {
  type BreadcrumbOverride,
  useBreadcrumbStore,
} from "@/stores/breadcrumbs-store";

/**
 * Registra un override del breadcrumb mientras el componente está montado
 * y lo limpia al desmontarse.
 *
 * @example
 * useBreadcrumbOverride({
 *   pattern: "/users/roles/[roleId]",
 *   label: role.name,
 *   type: "replace-segment",
 *   segmentIndex: 1,
 * });
 */
export function useBreadcrumbOverride(override: BreadcrumbOverride) {
  const setOverride = useBreadcrumbStore((state) => state.setOverride);
  const removeOverride = useBreadcrumbStore((state) => state.removeOverride);

  // Serializado: el array cambia de identidad en cada render.
  const appendKey = JSON.stringify(override.append ?? null);

  useLayoutEffect(() => {
    setOverride(override);
    return () => {
      removeOverride(override);
    };
  }, [
    removeOverride,
    override.label,
    override.pattern,
    override.removeUrl,
    override.segmentIndex,
    override.fromSegmentIndex,
    override.type,
    override.url,
    appendKey,
    setOverride,
    override,
  ]);
}
