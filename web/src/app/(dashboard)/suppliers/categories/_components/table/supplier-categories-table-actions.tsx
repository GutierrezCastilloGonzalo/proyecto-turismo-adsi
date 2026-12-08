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

import { supplierCategoryPermissions } from "../../_constants/supplier-category-permissions";
import type { SupplierCategoryResponse } from "../../_types/supplier-category";
import { ActivateSupplierCategoryDialog } from "../activate-supplier-category-dialog";
import { ArchiveSupplierCategoryDialog } from "../archive-supplier-category-dialog";
import { DeleteSupplierCategoryDialog } from "../delete-supplier-category-dialog";

type SupplierCategoriesTableActionsProps = {
  supplierCategory: SupplierCategoryResponse;
};

export function SupplierCategoriesTableActions({
  supplierCategory,
}: SupplierCategoriesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();
  const canUpdate = canAccessPermission(
    supplierCategoryPermissions.update.resource,
    supplierCategoryPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    supplierCategoryPermissions.archive.resource,
    supplierCategoryPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    supplierCategoryPermissions.delete.resource,
    supplierCategoryPermissions.delete.action,
  );
  const canView = canAccessPermission(
    supplierCategoryPermissions.view.resource,
    supplierCategoryPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/suppliers/categories/${supplierCategory.id}`;
  const handlePrefetch = () => prefetch.supplierCategory(supplierCategory.id);

  if (!hasMutations && !canView) return null;

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver ${supplierCategory.name}`}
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
              aria-label={`Acciones de ${supplierCategory.name}`}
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
            {canArchive && supplierCategory.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !supplierCategory.isActive ? (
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

      <ArchiveSupplierCategoryDialog
        supplierCategory={supplierCategory}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateSupplierCategoryDialog
        supplierCategory={supplierCategory}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteSupplierCategoryDialog
        supplierCategory={supplierCategory}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
