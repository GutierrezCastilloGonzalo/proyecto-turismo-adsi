"use client";

import { ArchiveIcon, RotateCcwIcon, Trash2Icon } from "lucide-react";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";

import { customerPermissions } from "../_constants/customer-permissions";
import { useCustomer } from "../_hooks/use-customer";
import { ActivateCustomerDialog } from "./activate-customer-dialog";
import { ArchiveCustomerDialog } from "./archive-customer-dialog";
import { CustomerForm } from "./customer-form";
import { CustomerStatusBadge } from "./customer-status-badge";
import { CustomersUnauthorized } from "./customers-unauthorized";
import { DeleteCustomerDialog } from "./delete-customer-dialog";

type CustomerEditViewProps = {
  customerId: string;
};

export function CustomerEditView({ customerId }: CustomerEditViewProps) {
  return (
    <QueryPageErrorBoundary label="el cliente">
      <CustomerEditViewBody customerId={customerId} />
    </QueryPageErrorBoundary>
  );
}

function CustomerEditViewBody({ customerId }: CustomerEditViewProps) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canUpdate = canAccessPermission(
    customerPermissions.update.resource,
    customerPermissions.update.action,
  );
  const canView = canAccessPermission(
    customerPermissions.view.resource,
    customerPermissions.view.action,
  );
  const canArchive = canAccessPermission(
    customerPermissions.archive.resource,
    customerPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    customerPermissions.delete.resource,
    customerPermissions.delete.action,
  );

  const {
    data: customer,
    isLoading,
    isError,
    refetch,
  } = useCustomer(customerId, canView);

  useBreadcrumbOverride({
    pattern: "/customers/[customerId]",
    label: customer?.displayName ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);
  const heading = canUpdate ? "Editar cliente" : "Cliente";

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
        <CustomersUnauthorized description="Necesitas el permiso Customer:ViewResource para ver este cliente." />
      </PageContainer>
    );
  }

  if (isError || !customer) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar el cliente.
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
          <CustomerStatusBadge isActive={customer.isActive} />
        </span>
      }
      pageDescription={customer.displayName}
      pageHeaderAction={
        <div className="flex flex-wrap gap-2">
          {canArchive && customer.isActive ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setArchiveOpen(true)}
            >
              <ArchiveIcon data-icon="inline-start" />
              Archivar
            </Button>
          ) : null}
          {canArchive && !customer.isActive ? (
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
      {!customer.isActive ? (
        <div className="mb-4 rounded-xl border border-dashed bg-muted/40 px-4 py-3 text-sm">
          Este cliente está archivado. Puedes editarlo, reactivarlo o
          eliminarla.
        </div>
      ) : null}

      <CustomerForm mode={canUpdate ? "edit" : "view"} customer={customer} />
      <ArchiveCustomerDialog
        customer={customer}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateCustomerDialog
        customer={customer}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteCustomerDialog
        customer={customer}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        redirectToList
      />
    </PageContainer>
  );
}
