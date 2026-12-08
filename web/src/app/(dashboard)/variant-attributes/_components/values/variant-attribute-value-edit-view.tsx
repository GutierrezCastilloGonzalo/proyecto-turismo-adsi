"use client";

import { ArchiveIcon, RotateCcwIcon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { variantAttributePermissions } from "../../_constants/variant-attribute-permissions";
import { useVariantAttributeValues } from "../../_hooks/use-variant-attribute-values";
import { useVariantAttributes } from "../../_hooks/use-variant-attributes";
import { variantAttributeDisplayName } from "../../_types/variant-attribute";
import { VariantAttributeStatusBadge } from "../variant-attribute-status-badge";
import { VariantAttributesUnauthorized } from "../variant-attributes-unauthorized";
import { ActivateVariantAttributeValueDialog } from "./activate-variant-attribute-value-dialog";
import { ArchiveVariantAttributeValueDialog } from "./archive-variant-attribute-value-dialog";
import { VariantAttributeValueForm } from "./variant-attribute-value-form";

type Props = { attributeId: string; valueId: string };

export function VariantAttributeValueEditView(props: Props) {
  return (
    <QueryPageErrorBoundary label="el valor">
      <Body {...props} />
    </QueryPageErrorBoundary>
  );
}

function Body({ attributeId, valueId }: Props) {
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

  const attributes = useVariantAttributes(canView);
  const attribute = attributes.data?.find((a) => a.id === attributeId) ?? null;
  // No hay GET por id: el valor sale del listado del eje, que ya está cacheado.
  const { data, isLoading, isError, refetch } = useVariantAttributeValues(
    attributeId,
    canView,
  );
  const value = data?.find((v) => v.id === valueId) ?? null;

  useBreadcrumbOverride({
    pattern: "/variant-attributes/[attributeId]/values/[valueId]",
    label: attribute ? variantAttributeDisplayName(attribute) : "…",
    type: "replace-segment",
    segmentIndex: 1,
  });
  useBreadcrumbOverride({
    pattern: "/variant-attributes/[attributeId]/values/[valueId]",
    label: value ? (value.name ?? value.code) : "…",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const heading = canUpdate ? "Editar valor" : "Valor";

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
        <VariantAttributesUnauthorized description="Necesitas el permiso VariantAttribute:ViewResource para ver este valor." />
      </PageContainer>
    );
  }

  if (isError || !value) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el valor.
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
          <VariantAttributeStatusBadge isActive={value.isActive} />
        </span>
      }
      pageDescription={
        attribute
          ? `${value.name ?? value.code} · ${variantAttributeDisplayName(attribute)}`
          : (value.name ?? value.code)
      }
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && value.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !value.isActive ? (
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
      {!value.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este valor está archivado. Puedes editarlo o reactivarlo.
        </div>
      ) : null}

      <VariantAttributeValueForm
        attributeId={attributeId}
        mode={canUpdate ? "edit" : "view"}
        value={value}
      />
      <ArchiveVariantAttributeValueDialog
        value={value}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateVariantAttributeValueDialog
        value={value}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
    </PageContainer>
  );
}
