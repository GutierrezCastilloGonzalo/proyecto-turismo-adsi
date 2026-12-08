"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { variantAttributePermissions } from "../_constants/variant-attribute-permissions";
import { VariantAttributesPageContent } from "./variant-attributes-page-content";
import { VariantAttributesUnauthorized } from "./variant-attributes-unauthorized";

const TITLE = "Ejes de variación";
const DESCRIPTION =
  "Vocabulario global de modalidad, tipo de pasajero y demás ejes por los que varía el precio de un tour.";

export function VariantAttributesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    variantAttributePermissions.view.resource,
    variantAttributePermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle={TITLE}>
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle={TITLE}>
        <VariantAttributesUnauthorized description="Necesitas el permiso VariantAttribute:ViewResource para ver los ejes de variación." />
      </PageContainer>
    );
  }

  return (
    <PageContainer pageTitle={TITLE} pageDescription={DESCRIPTION}>
      <VariantAttributesPageContent />
    </PageContainer>
  );
}
