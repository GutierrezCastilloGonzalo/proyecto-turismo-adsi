"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { supplierPermissions } from "../_constants/supplier-permissions";
import { SuppliersAppTabs } from "./suppliers-app-tabs";
import { SuppliersPageContent } from "./suppliers-page-content";
import { SuppliersUnauthorized } from "./suppliers-unauthorized";

export function SuppliersListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Proveedores">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Proveedores">
        <SuppliersUnauthorized description="Necesitas el permiso Supplier:ViewResource para ver los proveedores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Proveedores"
      pageDescription="Directorio de proveedores del sistema"
    >
      <div className="space-y-6">
        <SuppliersAppTabs />
        <SuppliersPageContent />
      </div>
    </PageContainer>
  );
}
