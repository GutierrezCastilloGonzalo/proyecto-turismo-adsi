"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { rolePermissions } from "../_constants/role-permissions";
import { RoleForm } from "./role-form";
import { RolesUnauthorized } from "./roles-unauthorized";

export function RoleCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    rolePermissions.create.resource,
    rolePermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/users/roles/new",
    label: "Nuevo rol",
    type: "replace-segment",
    segmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo rol">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo rol">
        <RolesUnauthorized description="Necesitas el permiso Role:Create para crear roles." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo rol"
      pageDescription="Nombre, descripción y permisos en un solo paso"
    >
      <RoleForm mode="create" />
    </PageContainer>
  );
}
