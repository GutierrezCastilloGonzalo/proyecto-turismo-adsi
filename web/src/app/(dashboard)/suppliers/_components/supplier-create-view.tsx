"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { supplierPermissions } from "../_constants/supplier-permissions";
import { SupplierForm } from "./supplier-form";
import { SuppliersUnauthorized } from "./suppliers-unauthorized";

export function SupplierCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    supplierPermissions.create.resource,
    supplierPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/suppliers/new",
    label: "Nuevo proveedor",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo proveedor">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo proveedor">
        <SuppliersUnauthorized description="Necesitas el permiso Supplier:Create para crear proveedores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo proveedor"
      pageDescription="Persona o empresa, documento, categoría y contacto"
    >
      <SupplierForm mode="create" />
    </PageContainer>
  );
}
