"use client";

import { ArchiveIcon, RotateCcwIcon } from "lucide-react";
import { useState } from "react";

import { SectionHelpPopover } from "@/components/common/help-popover";
import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { variantAttributePermissions } from "../_constants/variant-attribute-permissions";
import { useVariantAttributes } from "../_hooks/use-variant-attributes";
import { variantAttributeDisplayName } from "../_types/variant-attribute";
import { ActivateVariantAttributeDialog } from "./activate-variant-attribute-dialog";
import { ArchiveVariantAttributeDialog } from "./archive-variant-attribute-dialog";
import { VariantAttributeValuesDataTable } from "./values/table/variant-attribute-values-data-table";
import { VariantAttributeForm } from "./variant-attribute-form";
import { VariantAttributeStatusBadge } from "./variant-attribute-status-badge";
import { VariantAttributesUnauthorized } from "./variant-attributes-unauthorized";

type VariantAttributeEditViewProps = {
  attributeId: string;
};

export function VariantAttributeEditView({
  attributeId,
}: VariantAttributeEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el eje de variación">
      <VariantAttributeEditViewBody attributeId={attributeId} />
    </QueryPageErrorBoundary>
  );
}

function VariantAttributeEditViewBody({
  attributeId,
}: VariantAttributeEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    variantAttributePermissions.update.resource,
    variantAttributePermissions.update.action,
  );
  const canView = canAccessPermission(
    variantAttributePermissions.view.resource,
    variantAttributePermissions.view.action,
  );
  const canArchive = canAccessPermission(
    variantAttributePermissions.archive.resource,
    variantAttributePermissions.archive.action,
  );

  // No hay GET por id: la ficha sale del mismo listado, que ya está cacheado.
  const { data, isLoading, isError, refetch } = useVariantAttributes(canView);
  const attribute = data?.find((a) => a.id === attributeId) ?? null;

  useBreadcrumbOverride({
    pattern: "/variant-attributes/[attributeId]",
    label: attribute ? variantAttributeDisplayName(attribute) : "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const heading = canUpdate ? "Editar eje" : "Eje de variación";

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
        <VariantAttributesUnauthorized description="Necesitas el permiso VariantAttribute:ViewResource para ver este eje." />
      </PageContainer>
    );
  }

  if (isError || !attribute) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el eje.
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
          <VariantAttributeStatusBadge isActive={attribute.isActive} />
        </span>
      }
      pageDescription={variantAttributeDisplayName(attribute)}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && attribute.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !attribute.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setActivateOpen(true)}
            >
              <RotateCcwIcon data-icon="inline-start" />
              Reactivar
            </Button>
          ) : null}
        </div>
      }
    >
      {!attribute.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este eje está archivado. Puedes editarlo o reactivarlo.
        </div>
      ) : null}

      <VariantAttributeForm
        mode={canUpdate ? "edit" : "view"}
        attribute={attribute}
      />
      <section className="mt-8 space-y-4">
        <div className="space-y-1">
          <div className="flex items-center gap-1.5">
            <h2 className="text-sm font-medium">Valores</h2>
            <SectionHelpPopover help="variant-attribute.values" />
          </div>
          <p className="text-sm text-muted-foreground">
            Las opciones que un tour puede habilitar en este eje.
          </p>
        </div>
        <VariantAttributeValuesDataTable attributeId={attribute.id} />
      </section>
      <ArchiveVariantAttributeDialog
        attribute={attribute}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateVariantAttributeDialog
        attribute={attribute}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
    </PageContainer>
  );
}
