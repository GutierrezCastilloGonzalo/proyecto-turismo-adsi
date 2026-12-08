"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { AccessAppTabs } from "../../_components/access-app-tabs";
import { rolePermissions } from "../_constants/role-permissions";
import { RolesPageContent } from "./roles-page-content";
import { RolesUnauthorized } from "./roles-unauthorized";

export function RolesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    rolePermissions.view.resource,
    rolePermissions.view.action,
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
        <RolesUnauthorized description="Necesitas el permiso Role:ViewResource para ver los roles." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Accesos"
      pageDescription="Define roles y asigna permisos del panel"
    >
      <div className="space-y-6">
        <AccessAppTabs />
        <RolesPageContent />
      </div>
    </PageContainer>
  );
}
