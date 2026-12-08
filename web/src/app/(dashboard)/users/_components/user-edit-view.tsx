"use client";

import { BanIcon, RotateCcwIcon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import {
  accountPermissions,
  accountRolePermissions,
} from "../_constants/account-permissions";
import { useUser } from "../_hooks/use-user";
import { isSystemSeedUser } from "../_lib/system-seed";
import { ActivateUserDialog } from "./activate-user-dialog";
import { DeactivateUserDialog } from "./deactivate-user-dialog";
import { UserEditForm } from "./user-edit-form";
import { UserStatusBadge } from "./user-status-badge";
import { UsersUnauthorized } from "./users-unauthorized";

type UserEditViewProps = {
  userId: string;
};

export function UserEditView({ userId }: UserEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el usuario">
      <UserEditViewBody userId={userId} />
    </QueryPageErrorBoundary>
  );
}

function UserEditViewBody({ userId }: UserEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    accountPermissions.update.resource,
    accountPermissions.update.action,
  );
  const canView = canAccessPermission(
    accountPermissions.view.resource,
    accountPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    accountPermissions.archive.resource,
    accountPermissions.archive.action,
  );
  const canSetRoles = canUpdate;
  const canViewRoles = canAccessPermission(
    accountRolePermissions.view.resource,
    accountRolePermissions.view.action,
  );

  const { data: user, isLoading, isError, refetch } = useUser(userId, canView);

  useBreadcrumbOverride({
    pattern: "/users/[userId]",
    label: user?.displayName || user?.email || "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [deactivateOpen, setDeactivateOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);

  const heading = canUpdate ? "Editar usuario" : "Usuario";

  if (authLoading || isLoading) {
    return (
      <PageContainer isLoading pageTitle={heading}>
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle={heading}>
        <UsersUnauthorized description="Necesitas el permiso Account:ViewResource para ver este usuario." />
      </PageContainer>
    );
  }

  if (isError || !user) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el usuario.
          </p>
          <Button
            type="button"
            variant="outline"
            className="mt-3"
            onClick={() => {
              void refetch();
            }}
          >
            Reintentar
          </Button>
        </div>
      </PageContainer>
    );
  }

  const isProtected = isSystemSeedUser(user);
  const titleLabel = user.displayName || user.email;

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {isProtected ? "Usuario de sistema" : heading}
          <UserStatusBadge isActive={user.isActive} />
        </span>
      }
      pageDescription={titleLabel}
      pageHeaderAction={
        canArchive && !isProtected ? (
          <div className="flex flex-wrap gap-2">
            {user.isActive ? (
              <Button
                type="button"
                variant="outline"
                onClick={() => setDeactivateOpen(true)}
              >
                <BanIcon data-icon="inline-start" />
                Desactivar
              </Button>
            ) : (
              <Button
                type="button"
                variant="outline"
                onClick={() => setActivateOpen(true)}
              >
                <RotateCcwIcon data-icon="inline-start" />
                Reactivar
              </Button>
            )}
          </div>
        ) : undefined
      }
    >
      <div className="space-y-6">
        {!user.isActive && !isProtected ? (
          <div className="rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
            Este usuario está desactivado. Puede reactivarse; sus datos
            operativos se conservan.
          </div>
        ) : null}

        <UserEditForm
          user={user}
          canEdit={canUpdate && !isProtected}
          canViewRoles={canViewRoles || canSetRoles}
        />
      </div>

      {!isProtected ? (
        <>
          <DeactivateUserDialog
            user={user}
            open={deactivateOpen}
            onOpenChange={setDeactivateOpen}
          />
          <ActivateUserDialog
            user={user}
            open={activateOpen}
            onOpenChange={setActivateOpen}
          />
        </>
      ) : null}
    </PageContainer>
  );
}
