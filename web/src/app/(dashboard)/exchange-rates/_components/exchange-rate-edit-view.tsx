"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { exchangeRatePermissions } from "../_constants/exchange-rate-permissions";
import { useExchangeRate } from "../_hooks/use-exchange-rate";
import { ActivateExchangeRateDialog } from "./activate-exchange-rate-dialog";
import { DeactivateExchangeRateDialog } from "./deactivate-exchange-rate-dialog";
import { DeleteExchangeRateDialog } from "./delete-exchange-rate-dialog";
import { ExchangeRateForm } from "./exchange-rate-form";
import { ExchangeRateStatusBadge } from "./exchange-rate-status-badge";
import { ExchangeRatesUnauthorized } from "./exchange-rates-unauthorized";

type ExchangeRateEditViewProps = {
  exchangeRateId: string;
};

export function ExchangeRateEditView({
  exchangeRateId,
}: ExchangeRateEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el tipo de cambio">
      <ExchangeRateEditViewBody exchangeRateId={exchangeRateId} />
    </QueryPageErrorBoundary>
  );
}

function ExchangeRateEditViewBody({
  exchangeRateId,
}: ExchangeRateEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    exchangeRatePermissions.update.resource,
    exchangeRatePermissions.update.action,
  );
  const canView = canAccessPermission(
    exchangeRatePermissions.view.resource,
    exchangeRatePermissions.view.action,
  );
  const canArchive = canAccessPermission(
    exchangeRatePermissions.archive.resource,
    exchangeRatePermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    exchangeRatePermissions.delete.resource,
    exchangeRatePermissions.delete.action,
  );

  const {
    data: exchangeRate,
    isLoading,
    isError,
    refetch,
  } = useExchangeRate(exchangeRateId, canView);

  useBreadcrumbOverride({
    pattern: "/exchange-rates/[exchangeRateId]",
    label: exchangeRate
      ? `${exchangeRate.baseCurrency}/${exchangeRate.targetCurrency} (${exchangeRate.rateDate})`
      : "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [deactivateOpen, setDeactivateOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar tipo de cambio" : "Tipo de cambio";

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
        <ExchangeRatesUnauthorized description="Necesitas el permiso ExchangeRate:ViewResource para ver este tipo de cambio." />
      </PageContainer>
    );
  }

  if (isError || !exchangeRate) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el tipo de cambio.
          </p>
          <Button
            type="button"
            variant="outline"
            className="mt-3"
            onClick={() => {
              void refetch();
            }}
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
          <ExchangeRateStatusBadge isActive={exchangeRate.isActive} />
        </span>
      }
      pageDescription={`${exchangeRate.baseCurrency} (${exchangeRate.baseCurrencySymbol || ""}) a ${exchangeRate.targetCurrency} (${exchangeRate.targetCurrencySymbol || ""}) — Vigencia: ${exchangeRate.rateDate}`}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && exchangeRate.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setDeactivateOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Desactivar
            </Button>
          ) : null}
          {canArchive && !exchangeRate.isActive ? (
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
      {!exchangeRate.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este tipo de cambio está inactivo. Puedes editar sus tasas,
          reactivarlo o eliminarlo definitivamente.
        </div>
      ) : null}

      <ExchangeRateForm
        mode={canUpdate ? "edit" : "view"}
        exchangeRate={exchangeRate}
      />

      <DeactivateExchangeRateDialog
        item={exchangeRate}
        open={deactivateOpen}
        onOpenChange={setDeactivateOpen}
      />
      <ActivateExchangeRateDialog
        item={exchangeRate}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteExchangeRateDialog
        item={exchangeRate}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
