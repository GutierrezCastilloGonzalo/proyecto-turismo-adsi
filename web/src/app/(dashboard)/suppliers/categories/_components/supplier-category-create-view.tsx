"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { supplierCategoryPermissions } from "../_constants/supplier-category-permissions";
import { SupplierCategoriesUnauthorized } from "./supplier-categories-unauthorized";
import { SupplierCategoryForm } from "./supplier-category-form";

export function SupplierCategoryCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    supplierCategoryPermissions.create.resource,
    supplierCategoryPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/suppliers/categories/new",
    label: "Nueva categoría",
    type: "replace-segment",
    segmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva categoría de proveedor">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva categoría de proveedor">
        <SupplierCategoriesUnauthorized description="Necesitas el permiso SupplierCategory:Create para crear categorías de proveedores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva categoría de proveedor"
      pageDescription="Nombre y color de identificación"
    >
      <SupplierCategoryForm mode="create" />
    </PageContainer>
  );
}
