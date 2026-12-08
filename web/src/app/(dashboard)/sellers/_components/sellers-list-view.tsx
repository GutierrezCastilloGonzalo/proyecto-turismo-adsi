"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { sellerPermissions } from "../_constants/seller-permissions";
import { SellersPageContent } from "./sellers-page-content";
import { SellersUnauthorized } from "./sellers-unauthorized";

export function SellersListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    sellerPermissions.view.resource,
    sellerPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Asesores">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Asesores">
        <SellersUnauthorized description="Necesitas el permiso Seller:ViewResource para ver los asesores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Asesores"
      pageDescription="Asesores comerciales (persona natural, cuenta opcional)"
    >
      <SellersPageContent />
    </PageContainer>
  );
}
