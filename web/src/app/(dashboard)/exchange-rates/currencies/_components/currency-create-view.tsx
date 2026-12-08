"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { currencyPermissions } from "../_constants/currency-permissions";
import { CurrenciesUnauthorized } from "./currencies-unauthorized";
import { CurrencyForm } from "./currency-form";

export function CurrencyCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    currencyPermissions.create.resource,
    currencyPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/exchange-rates/currencies/new",
    label: "Nueva moneda",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva moneda">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva moneda">
        <CurrenciesUnauthorized description="Necesitas el permiso Currency:Create para crear monedas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva moneda"
      pageDescription="Código ISO, nombre y símbolo"
    >
      <CurrencyForm mode="create" />
    </PageContainer>
  );
}
