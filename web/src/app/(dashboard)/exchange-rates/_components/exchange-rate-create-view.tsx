"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { exchangeRatePermissions } from "../_constants/exchange-rate-permissions";
import { ExchangeRateForm } from "./exchange-rate-form";
import { ExchangeRatesUnauthorized } from "./exchange-rates-unauthorized";

export function ExchangeRateCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    exchangeRatePermissions.create.resource,
    exchangeRatePermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/exchange-rates/new",
    label: "Nuevo tipo de cambio",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nuevo tipo de cambio">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nuevo tipo de cambio">
        <ExchangeRatesUnauthorized description="Necesitas el permiso ExchangeRate:Create para registrar tipos de cambio." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nuevo tipo de cambio"
      pageDescription="Fecha de vigencia, par de divisas y precios de compra/venta"
    >
      <ExchangeRateForm mode="create" />
    </PageContainer>
  );
}
