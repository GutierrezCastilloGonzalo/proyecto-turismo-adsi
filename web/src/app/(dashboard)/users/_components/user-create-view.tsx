"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { accountPermissions } from "../_constants/account-permissions";
import { UserCreateForm } from "./user-create-form";
import { UsersUnauthorized } from "./users-unauthorized";

export function UserCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    accountPermissions.create.resource,
    accountPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/users/new",
    label: "Nuevo usuario",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo usuario">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo usuario">
        <UsersUnauthorized description="Necesitas el permiso Account:Create para crear usuarios." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo usuario"
      pageDescription="Cuenta, roles y datos de persona en un solo paso"
    >
      <UserCreateForm />
    </PageContainer>
  );
}
