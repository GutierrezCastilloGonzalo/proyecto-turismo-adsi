"use client";

import {
  ArchiveIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
  Trash2Icon,
} from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useAuthorization } from "@/hooks/use-authorization";

import { rolePermissions } from "../../_constants/role-permissions";
import { isSuperAdminRole } from "../../_lib/superadmin-role";
import type { RoleDto } from "../../_types/role";
import { ActivateRoleDialog } from "../activate-role-dialog";
import { ArchiveRoleDialog } from "../archive-role-dialog";
import { DeleteRoleDialog } from "../delete-role-dialog";

type RolesTableActionsProps = {
  role: RoleDto;
};

export function RolesTableActions({ role }: RolesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const isProtected = isSuperAdminRole(role.name);

  const canUpdate =
    canAccessPermission(
      rolePermissions.update.resource,
      rolePermissions.update.action,
    ) && !isProtected;
  const canArchive =
    canAccessPermission(
      rolePermissions.archive.resource,
      rolePermissions.archive.action,
    ) && !isProtected;
  const canDelete =
    canAccessPermission(
      rolePermissions.delete.resource,
      rolePermissions.delete.action,
    ) && !isProtected;
  const canView = canAccessPermission(
    rolePermissions.view.resource,
    rolePermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;

  if (!hasMutations && !canView) {
    return null;
  }

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={`/users/roles/${role.id}`} />}
        aria-label={`Ver ${role.name}`}
        onClick={(event) => event.stopPropagation()}
      >
        <EyeIcon />
      </Button>
    );
  }

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          onClick={(event) => event.stopPropagation()}
          render={
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={`Acciones de ${role.name}`}
            />
          }
        >
          <MoreHorizontalIcon />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          align="end"
          className="w-44"
          onClick={(event) => event.stopPropagation()}
        >
          <DropdownMenuGroup>
            <DropdownMenuLabel>Acciones</DropdownMenuLabel>
            {canView || canUpdate ? (
              <DropdownMenuItem
                render={<Link href={`/users/roles/${role.id}`} />}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && role.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !role.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
          {canDelete ? (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuGroup>
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => setDeleteOpen(true)}
                >
                  <Trash2Icon />
                  Eliminar
                </DropdownMenuItem>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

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
      />
    </>
  );
}
