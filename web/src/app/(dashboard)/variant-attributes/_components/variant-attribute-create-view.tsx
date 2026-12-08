"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { variantAttributePermissions } from "../_constants/variant-attribute-permissions";
import { VariantAttributeForm } from "./variant-attribute-form";
import { VariantAttributesUnauthorized } from "./variant-attributes-unauthorized";

export function VariantAttributeCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    variantAttributePermissions.create.resource,
    variantAttributePermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/variant-attributes/new",
    label: "Nuevo eje",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo eje">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo eje">
        <VariantAttributesUnauthorized description="Necesitas el permiso VariantAttribute:Create para crear ejes." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo eje"
      pageDescription="Nombre y código; los valores se cargan en la ficha"
    >
      <VariantAttributeForm mode="create" />
    </PageContainer>
  );
}
