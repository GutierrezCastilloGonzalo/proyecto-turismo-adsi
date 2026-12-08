"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { rolePermissions } from "../_constants/role-permissions";
import { useRole } from "../_hooks/use-role";
import { isSuperAdminRole } from "../_lib/superadmin-role";
import { ActivateRoleDialog } from "./activate-role-dialog";
import { ArchiveRoleDialog } from "./archive-role-dialog";
import { DeleteRoleDialog } from "./delete-role-dialog";
import { RoleForm } from "./role-form";
import { RoleStatusBadge } from "./role-status-badge";
import { RolesUnauthorized } from "./roles-unauthorized";

type RoleEditViewProps = {
  roleId: string;
};

export function RoleEditView({ roleId }: RoleEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el rol">
      <RoleEditViewBody roleId={roleId} />
    </QueryPageErrorBoundary>
  );
}

function RoleEditViewBody({ roleId }: RoleEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    rolePermissions.update.resource,
    rolePermissions.update.action,
  );
  const canView = canAccessPermission(
    rolePermissions.view.resource,
    rolePermissions.view.action,
  );
  const canArchive = canAccessPermission(
    rolePermissions.archive.resource,
    rolePermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    rolePermissions.delete.resource,
    rolePermissions.delete.action,
  );

  const { data: role, isLoading, isError, refetch } = useRole(roleId, canView);

  useBreadcrumbOverride({
    pattern: "/users/roles/[roleId]",
    label: role?.name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar rol" : "Rol";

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
        <RolesUnauthorized description="Necesitas el permiso Role:ViewResource para ver este rol." />
      </PageContainer>
    );
  }

  if (isError || !role) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el rol.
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

  const isProtected = isSuperAdminRole(role.name);
  const canMutate = !isProtected;

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {isProtected ? "Rol de sistema" : heading}
          <RoleStatusBadge isActive={role.isActive} />
        </span>
      }
      pageDescription={role.name}
      pageHeaderAction={
        canMutate ? (
          <div className="flex flex-wrap gap-2">
            {canArchive && role.isActive ? (
              <Button
                type="button"
                variant="outline"
                onClick={() => setArchiveOpen(true)}
              >
                <ArchiveIcon data-icon="inline-start" />
                Archivar
              </Button>
            ) : null}
            {canArchive && !role.isActive ? (
              <Button
                type="button"
                variant="outline"
                onClick={() => setActivateOpen(true)}
              >
                <RotateCcwIcon data-icon="inline-start" />
                Reactivar
              </Button>
            ) : null}
            {canDelete ? (
              <Button
                type="button"
                variant="destructive"
                onClick={() => setDeleteOpen(true)}
              >
                <Trash2Icon data-icon="inline-start" />
                Eliminar
              </Button>
            ) : null}
          </div>
        ) : (
          <Button
            variant="outline"
            nativeButton={false}
            render={<Link href="/users/roles" />}
          >
            Volver al listado
          </Button>
        )
      }
    >
      {isProtected ? (
        <div className="mb-4 space-y-4">
          <div className="rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
            El rol <span className="font-medium">Superadmin</span> es de
            sistema: concede acceso total (<code>*:*</code>) y no se puede
            editar, archivar ni eliminar.
          </div>
          <dl className="grid max-w-xl gap-3 text-sm">
            <div>
              <dt className="text-muted-foreground">Nombre</dt>
              <dd className="font-medium">{role.name}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground">Descripción</dt>
              <dd>{role.description || "—"}</dd>
            </div>
            <div>
              <dt className="text-muted-foreground">Permisos</dt>
              <dd>Todos los del sistema (wildcard *:*)</dd>
            </div>
          </dl>
        </div>
      ) : (
        <>
          {!role.isActive ? (
            <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
              Este rol está archivado. Puedes editarlo, reactivarlo o
              eliminarlo.
            </div>
          ) : null}

          <RoleForm mode={canUpdate ? "edit" : "view"} role={role} />
        </>
      )}

      {canMutate ? (
        <>
          <ArchiveRoleDialog
            role={role}
            open={archiveOpen}
            onOpenChange={setArchiveOpen}
          />
          <ActivateRoleDialog
            role={role}
            open={activateOpen}
            onOpenChange={setActivateOpen}
          />
          <DeleteRoleDialog
            role={role}
            open={deleteOpen}
            onOpenChange={setDeleteOpen}
            redirectToList
          />
        </>
      ) : null}
    </PageContainer>
  );
}
