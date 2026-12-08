"use client";

import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

export function EmailDeliveriesBreadcrumbOverride() {
  useBreadcrumbOverride({
    pattern: "/email-deliveries",
    label: "Entregas de correo",
    type: "replace-all",
  });

  return null;
}
