"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { sellerPermissions } from "../_constants/seller-permissions";
import { SellerForm } from "./seller-form";
import { SellersUnauthorized } from "./sellers-unauthorized";

export function SellerCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    sellerPermissions.create.resource,
    sellerPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/sellers/new",
    label: "Nuevo asesor",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo asesor">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo asesor">
        <SellersUnauthorized description="Necesitas el permiso Seller:Create para crear asesores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo asesor"
      pageDescription="Persona natural, documento y cuenta opcional del panel"
    >
      <SellerForm mode="create" />
    </PageContainer>
  );
}
