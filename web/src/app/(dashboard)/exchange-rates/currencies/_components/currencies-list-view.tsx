"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { ExchangeRatesAppTabs } from "../../_components/exchange-rates-app-tabs";
import { currencyPermissions } from "../_constants/currency-permissions";
import { CurrenciesPageContent } from "./currencies-page-content";
import { CurrenciesUnauthorized } from "./currencies-unauthorized";

export function CurrenciesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    currencyPermissions.view.resource,
    currencyPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Monedas">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Monedas">
        <CurrenciesUnauthorized description="Necesitas el permiso Currency:ViewResource para ver las monedas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Monedas"
      pageDescription="Catálogo de monedas del sistema"
    >
      <div className="space-y-6">
        <ExchangeRatesAppTabs />
        <CurrenciesPageContent />
      </div>
    </PageContainer>
  );
}
