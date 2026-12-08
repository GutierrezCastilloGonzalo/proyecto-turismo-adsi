"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { supplierCategoryPermissions } from "../_constants/supplier-category-permissions";
import { useSupplierCategory } from "../_hooks/use-supplier-category";
import { ActivateSupplierCategoryDialog } from "./activate-supplier-category-dialog";
import { ArchiveSupplierCategoryDialog } from "./archive-supplier-category-dialog";
import { DeleteSupplierCategoryDialog } from "./delete-supplier-category-dialog";
import { SupplierCategoriesUnauthorized } from "./supplier-categories-unauthorized";
import { SupplierCategoryForm } from "./supplier-category-form";
import { SupplierCategoryStatusBadge } from "./supplier-category-status-badge";

type SupplierCategoryEditViewProps = {
  supplierCategoryId: string;
};

export function SupplierCategoryEditView({
  supplierCategoryId,
}: SupplierCategoryEditViewProps) {
  return (
    <QueryPageErrorBoundary label="la categoría de proveedor">
      <SupplierCategoryEditViewBody supplierCategoryId={supplierCategoryId} />
    </QueryPageErrorBoundary>
  );
}

function SupplierCategoryEditViewBody({
  supplierCategoryId,
}: SupplierCategoryEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    supplierCategoryPermissions.update.resource,
    supplierCategoryPermissions.update.action,
  );
  const canView = canAccessPermission(
    supplierCategoryPermissions.view.resource,
    supplierCategoryPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    supplierCategoryPermissions.archive.resource,
    supplierCategoryPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    supplierCategoryPermissions.delete.resource,
    supplierCategoryPermissions.delete.action,
  );

  const {
    data: supplierCategory,
    isLoading,
    isError,
    refetch,
  } = useSupplierCategory(supplierCategoryId, canView);

  useBreadcrumbOverride({
    pattern: "/suppliers/categories/[supplierCategoryId]",
    label: supplierCategory?.name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const heading = canUpdate ? "Editar categoría" : "Categoría de proveedor";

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
        <SupplierCategoriesUnauthorized description="Necesitas el permiso SupplierCategory:ViewResource para ver esta categoría de proveedor." />
      </PageContainer>
    );
  }

  if (isError || !supplierCategory) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la categoría de proveedor.
          </p>
          <Button
            type="button"
            variant="outline"
            className="mt-3"
            onClick={() => void refetch()}
          >
            Reintentar
          </Button>
        </div>
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {heading}
          <SupplierCategoryStatusBadge isActive={supplierCategory.isActive} />
        </span>
      }
      pageDescription={supplierCategory.name}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && supplierCategory.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !supplierCategory.isActive ? (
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
      }
    >
      {!supplierCategory.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta categoría está archivada. Puedes editarla, reactivarla o
          eliminarla.
        </div>
      ) : null}

      <SupplierCategoryForm
        mode={canUpdate ? "edit" : "view"}
        supplierCategory={supplierCategory}
      />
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
        redirectToList
      />
    </PageContainer>
  );
}
