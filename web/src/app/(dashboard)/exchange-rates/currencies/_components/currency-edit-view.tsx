"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { currencyPermissions } from "../_constants/currency-permissions";
import { useCurrency } from "../_hooks/use-currency";
import { ActivateCurrencyDialog } from "./activate-currency-dialog";
import { ArchiveCurrencyDialog } from "./archive-currency-dialog";
import { CurrenciesUnauthorized } from "./currencies-unauthorized";
import { CurrencyForm } from "./currency-form";
import { CurrencyStatusBadge } from "./currency-status-badge";
import { DeleteCurrencyDialog } from "./delete-currency-dialog";

type CurrencyEditViewProps = {
  currencyId: string;
};

export function CurrencyEditView({ currencyId }: CurrencyEditViewProps) {
  return (
    <QueryPageErrorBoundary label="la moneda">
      <CurrencyEditViewBody currencyId={currencyId} />
    </QueryPageErrorBoundary>
  );
}

function CurrencyEditViewBody({ currencyId }: CurrencyEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    currencyPermissions.update.resource,
    currencyPermissions.update.action,
  );
  const canView = canAccessPermission(
    currencyPermissions.view.resource,
    currencyPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    currencyPermissions.archive.resource,
    currencyPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    currencyPermissions.delete.resource,
    currencyPermissions.delete.action,
  );

  const {
    data: currency,
    isLoading,
    isError,
    refetch,
  } = useCurrency(currencyId, canView);

  useBreadcrumbOverride({
    pattern: "/exchange-rates/currencies/[currencyId]",
    label: currency?.code ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const heading = canUpdate ? "Editar moneda" : "Moneda";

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
        <CurrenciesUnauthorized description="Necesitas el permiso Currency:ViewResource para ver esta moneda." />
      </PageContainer>
    );
  }

  if (isError || !currency) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la moneda.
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
          <CurrencyStatusBadge isActive={currency.isActive} />
        </span>
      }
      pageDescription={`${currency.code} — ${currency.name}`}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && currency.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !currency.isActive ? (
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
      {!currency.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Esta moneda está archivada. Puedes editarla, reactivarla o eliminarla.
        </div>
      ) : null}

      <CurrencyForm mode={canUpdate ? "edit" : "view"} currency={currency} />

      <ArchiveCurrencyDialog
        currency={currency}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateCurrencyDialog
        currency={currency}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteCurrencyDialog
        currency={currency}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
