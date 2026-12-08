"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { customerPermissions } from "../_constants/customer-permissions";
import { CustomerForm } from "./customer-form";
import { CustomersUnauthorized } from "./customers-unauthorized";

export function CustomerCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    customerPermissions.create.resource,
    customerPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/customers/new",
    label: "Nuevo cliente",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo cliente">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo cliente">
        <CustomersUnauthorized description="Necesitas el permiso Customer:Create para crear clientes." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo cliente"
      pageDescription="Persona o empresa, documento, idioma de cotización y contacto"
    >
      <CustomerForm mode="create" />
    </PageContainer>
  );
}
