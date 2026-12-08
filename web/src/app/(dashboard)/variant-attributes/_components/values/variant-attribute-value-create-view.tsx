"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { variantAttributePermissions } from "../../_constants/variant-attribute-permissions";
import { useVariantAttributes } from "../../_hooks/use-variant-attributes";
import { variantAttributeDisplayName } from "../../_types/variant-attribute";
import { VariantAttributesUnauthorized } from "../variant-attributes-unauthorized";
import { VariantAttributeValueForm } from "./variant-attribute-value-form";

type Props = { attributeId: string };

export function VariantAttributeValueCreateView({ attributeId }: Props) {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    variantAttributePermissions.create.resource,
    variantAttributePermissions.create.action,
  );
  const { data } = useVariantAttributes();
  const attribute = data?.find((a) => a.id === attributeId) ?? null;

  useBreadcrumbOverride({
    pattern: "/variant-attributes/[attributeId]/values/new",
    label: attribute ? variantAttributeDisplayName(attribute) : "…",
    type: "replace-segment",
    segmentIndex: 1,
  });
  useBreadcrumbOverride({
    pattern: "/variant-attributes/[attributeId]/values/new",
    label: "Nuevo valor",
    type: "replace-from-segment",
    fromSegmentIndex: 2,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo valor">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo valor">
        <VariantAttributesUnauthorized description="Necesitas el permiso VariantAttribute:Create para crear valores." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo valor"
      pageDescription={
        attribute
          ? `Una opción más del eje ${variantAttributeDisplayName(attribute)}`
          : "Una opción más del eje"
      }
    >
      <VariantAttributeValueForm attributeId={attributeId} mode="create" />
    </PageContainer>
  );
}
