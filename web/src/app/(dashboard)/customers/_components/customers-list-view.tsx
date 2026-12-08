"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { customerPermissions } from "../_constants/customer-permissions";
import { CustomersPageContent } from "./customers-page-content";
import { CustomersUnauthorized } from "./customers-unauthorized";

export function CustomersListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    customerPermissions.view.resource,
    customerPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Clientes">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Clientes">
        <CustomersUnauthorized description="Necesitas el permiso Customer:ViewResource para ver los clientes." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Clientes"
      pageDescription="Directorio de clientes (quien paga el tour)"
    >
      <CustomersPageContent />
    </PageContainer>
  );
}
