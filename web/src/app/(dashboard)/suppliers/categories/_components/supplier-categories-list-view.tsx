"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { SuppliersAppTabs } from "../../_components/suppliers-app-tabs";
import { supplierCategoryPermissions } from "../_constants/supplier-category-permissions";
import { SupplierCategoriesPageContent } from "./supplier-categories-page-content";
import { SupplierCategoriesUnauthorized } from "./supplier-categories-unauthorized";

export function SupplierCategoriesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    supplierCategoryPermissions.view.resource,
    supplierCategoryPermissions.view.action,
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
        <SupplierCategoriesUnauthorized description="Necesitas el permiso SupplierCategory:ViewResource para ver las categorías de proveedores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Proveedores"
      pageDescription="Catálogo de categorías de proveedores"
    >
      <div className="space-y-6">
        <SuppliersAppTabs />
        <SupplierCategoriesPageContent />
      </div>
    </PageContainer>
  );
}
