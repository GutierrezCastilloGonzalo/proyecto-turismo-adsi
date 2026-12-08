"use client";

import {
  BanIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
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

import { accountPermissions } from "../../_constants/account-permissions";
import { isSystemSeedUser } from "../../_lib/system-seed";
import type { PanelUserListItemDto } from "../../_types/user";
import { ActivateUserDialog } from "../activate-user-dialog";
import { DeactivateUserDialog } from "../deactivate-user-dialog";

type UsersTableActionsProps = {
  user: PanelUserListItemDto;
};

export function UsersTableActions({ user }: UsersTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const isProtected = isSystemSeedUser(user);

  const canUpdate = canAccessPermission(
    accountPermissions.update.resource,
    accountPermissions.update.action,
  );
  const canArchive =
    canAccessPermission(
      accountPermissions.archive.resource,
      accountPermissions.archive.action,
    ) && !isProtected;
  const canView = canAccessPermission(
    accountPermissions.view.resource,
    accountPermissions.view.action,
  );

  const [deactivateOpen, setDeactivateOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);

  const hasMutations = canUpdate || canArchive;

  if (!hasMutations && !canView) {
    return null;
  }

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={`/users/${user.id}`} />}
        aria-label={`Ver ${user.displayName || user.email}`}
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
              aria-label={`Acciones de ${user.displayName || user.email}`}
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
              <DropdownMenuItem render={<Link href={`/users/${user.id}`} />}>
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && user.isActive ? (
              <DropdownMenuItem onClick={() => setDeactivateOpen(true)}>
                <BanIcon />
                Desactivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !user.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
          {isProtected ? (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuGroup>
                <DropdownMenuLabel className="font-normal text-muted-foreground">
                  Cuenta de sistema
                </DropdownMenuLabel>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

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
  );
}
