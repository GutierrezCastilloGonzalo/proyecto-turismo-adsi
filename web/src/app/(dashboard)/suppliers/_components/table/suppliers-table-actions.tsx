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

import { supplierPermissions } from "../../_constants/supplier-permissions";
import type { SupplierResponse } from "../../_types/supplier";
import { ActivateSupplierDialog } from "../activate-supplier-dialog";
import { ArchiveSupplierDialog } from "../archive-supplier-dialog";
import { DeleteSupplierDialog } from "../delete-supplier-dialog";

type SuppliersTableActionsProps = {
  supplier: SupplierResponse;
};

export function SuppliersTableActions({
  supplier,
}: SuppliersTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();
  const canUpdate = canAccessPermission(
    supplierPermissions.update.resource,
    supplierPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    supplierPermissions.archive.resource,
    supplierPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    supplierPermissions.delete.resource,
    supplierPermissions.delete.action,
  );
  const canView = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/suppliers/${supplier.id}`;
  const handlePrefetch = () => prefetch.supplier(supplier.id);

  if (!hasMutations && !canView) return null;

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${supplier.businessName}`}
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
              aria-label={`Acciones de ${supplier.businessName}`}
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
            {canArchive && supplier.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !supplier.isActive ? (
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

      <ArchiveSupplierDialog
        supplier={supplier}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateSupplierDialog
        supplier={supplier}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteSupplierDialog
        supplier={supplier}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
