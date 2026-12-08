"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { accountPermissions } from "../_constants/account-permissions";
import { AccessAppTabs } from "./access-app-tabs";
import { UsersPageContent } from "./users-page-content";
import { UsersUnauthorized } from "./users-unauthorized";

export function UsersListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    accountPermissions.view.resource,
    accountPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Accesos">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Accesos">
        <UsersUnauthorized description="Necesitas el permiso Account:ViewResource para ver los usuarios." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Accesos"
      pageDescription="Cuentas del panel, roles y estado de acceso"
    >
      <div className="space-y-6">
        <AccessAppTabs />
        <UsersPageContent />
      </div>
    </PageContainer>
  );
}
