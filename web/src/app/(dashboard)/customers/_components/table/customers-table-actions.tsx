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

import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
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

import { customerPermissions } from "../../_constants/customer-permissions";
import type { CustomerResponse } from "../../_types/customer";
import { ActivateCustomerDialog } from "../activate-customer-dialog";
import { ArchiveCustomerDialog } from "../archive-customer-dialog";
import { DeleteCustomerDialog } from "../delete-customer-dialog";

type CustomersTableActionsProps = {
  customer: CustomerResponse;
};

export function CustomersTableActions({
  customer,
}: CustomersTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();
  const canUpdate = canAccessPermission(
    customerPermissions.update.resource,
    customerPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    customerPermissions.archive.resource,
    customerPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    customerPermissions.delete.resource,
    customerPermissions.delete.action,
  );
  const canView = canAccessPermission(
    customerPermissions.view.resource,
    customerPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/customers/${customer.id}`;
  const handlePrefetch = () => prefetch.customer(customer.id);

  if (!hasMutations && !canView) return null;

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${customer.displayName}`}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={handlePrefetch}
        onFocus={handlePrefetch}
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
              aria-label={`Acciones de ${customer.displayName}`}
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
                render={<Link href={detailHref} />}
                onMouseEnter={handlePrefetch}
                onFocus={handlePrefetch}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && customer.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !customer.isActive ? (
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

      <ArchiveCustomerDialog
        customer={customer}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateCustomerDialog
        customer={customer}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteCustomerDialog
        customer={customer}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
