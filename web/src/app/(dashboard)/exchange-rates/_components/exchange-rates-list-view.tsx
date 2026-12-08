"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";

import { exchangeRatePermissions } from "../_constants/exchange-rate-permissions";
import { ExchangeRatesAppTabs } from "./exchange-rates-app-tabs";
import { ExchangeRatesPageContent } from "./exchange-rates-page-content";
import { ExchangeRatesUnauthorized } from "./exchange-rates-unauthorized";

export function ExchangeRatesListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    exchangeRatePermissions.view.resource,
    exchangeRatePermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Tipos de Cambio">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Tipos de Cambio">
        <ExchangeRatesUnauthorized description="Necesitas el permiso ExchangeRate:ViewResource para ver los tipos de cambio." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Tipos de Cambio"
      pageDescription="Gestiona las cotizaciones y tipos de cambio diarios entre divisas"
    >
      <div className="space-y-6">
        <ExchangeRatesAppTabs />
        <ExchangeRatesPageContent />
      </div>
    </PageContainer>
  );
}
