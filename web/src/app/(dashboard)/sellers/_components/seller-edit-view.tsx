"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { sellerPermissions } from "../_constants/seller-permissions";
import { useSeller } from "../_hooks/use-seller";
import { ActivateSellerDialog } from "./activate-seller-dialog";
import { ArchiveSellerDialog } from "./archive-seller-dialog";
import { DeleteSellerDialog } from "./delete-seller-dialog";
import { SellerForm } from "./seller-form";
import { SellerStatusBadge } from "./seller-status-badge";
import { SellersUnauthorized } from "./sellers-unauthorized";

type SellerEditViewProps = {
  sellerId: string;
};

export function SellerEditView({ sellerId }: SellerEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el asesor">
      <SellerEditViewBody sellerId={sellerId} />
    </QueryPageErrorBoundary>
  );
}

function SellerEditViewBody({ sellerId }: SellerEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    sellerPermissions.update.resource,
    sellerPermissions.update.action,
  );
  const canView = canAccessPermission(
    sellerPermissions.view.resource,
    sellerPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    sellerPermissions.archive.resource,
    sellerPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    sellerPermissions.delete.resource,
    sellerPermissions.delete.action,
  );

  const {
    data: seller,
    isLoading,
    isError,
    refetch,
  } = useSeller(sellerId, canView);

  useBreadcrumbOverride({
    pattern: "/sellers/[sellerId]",
    label: seller?.displayName ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const heading = canUpdate ? "Editar asesor" : "Asesor";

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
        <SellersUnauthorized description="Necesitas el permiso Seller:ViewResource para ver este asesor." />
      </PageContainer>
    );
  }

  if (isError || !seller) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el asesor.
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
          <SellerStatusBadge isActive={seller.isActive} />
        </span>
      }
      pageDescription={seller.displayName}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && seller.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !seller.isActive ? (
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
      {!seller.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este asesor está archivado. Puedes editarlo, reactivarlo o eliminarla.
        </div>
      ) : null}

      <SellerForm mode={canUpdate ? "edit" : "view"} seller={seller} />
      <ArchiveSellerDialog
        seller={seller}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateSellerDialog
        seller={seller}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteSellerDialog
        seller={seller}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
