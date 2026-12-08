"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { supplierPermissions } from "../_constants/supplier-permissions";
import { useSupplier } from "../_hooks/use-supplier";
import { ActivateSupplierDialog } from "./activate-supplier-dialog";
import { ArchiveSupplierDialog } from "./archive-supplier-dialog";
import { DeleteSupplierDialog } from "./delete-supplier-dialog";
import { SupplierForm } from "./supplier-form";
import { SupplierPurchaseRatesBand } from "./supplier-purchase-rates-band";
import { SupplierPurchasesBand } from "./supplier-purchases-band";
import { SupplierStatusBadge } from "./supplier-status-badge";
import { SuppliersUnauthorized } from "./suppliers-unauthorized";

type SupplierEditViewProps = {
  supplierId: string;
};

export function SupplierEditView({ supplierId }: SupplierEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el proveedor">
      <SupplierEditViewBody supplierId={supplierId} />
    </QueryPageErrorBoundary>
  );
}

function SupplierEditViewBody({ supplierId }: SupplierEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    supplierPermissions.update.resource,
    supplierPermissions.update.action,
  );
  const canView = canAccessPermission(
    supplierPermissions.view.resource,
    supplierPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    supplierPermissions.archive.resource,
    supplierPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    supplierPermissions.delete.resource,
    supplierPermissions.delete.action,
  );

  const {
    data: supplier,
    isLoading,
    isError,
    refetch,
  } = useSupplier(supplierId, canView);

  useBreadcrumbOverride({
    pattern: "/suppliers/[supplierId]",
    label: supplier?.businessName ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const heading = canUpdate ? "Editar proveedor" : "Proveedor";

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
        <SuppliersUnauthorized description="Necesitas el permiso Supplier:ViewResource para ver esta proveedor." />
      </PageContainer>
    );
  }

  if (isError || !supplier) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el proveedor.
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
          <SupplierStatusBadge isActive={supplier.isActive} />
        </span>
      }
      pageDescription={supplier.businessName}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && supplier.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !supplier.isActive ? (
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
      {!supplier.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este proveedor está archivado. Puedes editarla, reactivarla o
          eliminarla.
        </div>
      ) : null}

      <SupplierForm mode={canUpdate ? "edit" : "view"} supplier={supplier} />
      <SupplierPurchaseRatesBand supplierId={supplier.id} isView={!canUpdate} />
      <SupplierPurchasesBand supplierId={supplier.id} />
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
        redirectToList
      />
    </PageContainer>
  );
}
