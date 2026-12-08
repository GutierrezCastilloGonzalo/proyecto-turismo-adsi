"use client";

import {
  AlertTriangleIcon,
  ArchiveIcon,
  PencilIcon,
  PlusIcon,
  RotateCcwIcon,
} from "lucide-react";
import { useState } from "react";

import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import type { components } from "@/lib/api-types";
import {
  paymentHolderPermissions,
  paymentPermissions,
} from "@/lib/billing-permissions";
import { cn } from "@/lib/utils";
import { QueryError } from "../../../billing/_components/query-error";
import {
  useBookingAccount,
  useCreatePaymentHolder,
  useTogglePaymentHolder,
  useUpdatePaymentHolder,
} from "../../_hooks/use-booking-account";
import {
  useRefundPayment,
  useRegisterPayment,
  useReviewPayment,
  useTogglePayment,
  useUpdatePayment,
} from "../../_hooks/use-payments";
import { useUploadPaymentReceipt } from "../../_hooks/use-upload-payment-receipt";
import {
  type HolderFormValues,
  type PaymentFormValues,
  toPaymentForm,
} from "../../_schemas/payment-schema";
import { HolderDialog } from "./holder-dialog";
import { PaymentDialog } from "./payment-dialog";
import { PaymentRow } from "./payment-row";

type Account = components["schemas"]["BookingAccountResponse"];
type Holder = components["schemas"]["PaymentHolderResponse"];
type Payment = components["schemas"]["PaymentResponse"];

type Props = {
  bookingId: string;
  /** Dentro de una pestaña el título ya lo pone la pestaña. */
  showHeading?: boolean;
};

/** `datetime-local` no lleva zona; se manda como ISO para que el backend la interprete. */
function toIsoDate(value: string) {
  return new Date(value).toISOString();
}

export function BookingPaymentsBand({ bookingId, showHeading = true }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    paymentHolderPermissions.view.resource,
    paymentHolderPermissions.view.action,
  );
  const canCreatePayment = canAccessPermission(
    paymentPermissions.create.resource,
    paymentPermissions.create.action,
  );
  const canUpdatePayment = canAccessPermission(
    paymentPermissions.update.resource,
    paymentPermissions.update.action,
  );
  const canReview = canAccessPermission(
    paymentPermissions.changeStatus.resource,
    paymentPermissions.changeStatus.action,
  );
  const canRefund = canAccessPermission(
    paymentPermissions.refund.resource,
    paymentPermissions.refund.action,
  );
  const canArchivePayment = canAccessPermission(
    paymentPermissions.archive.resource,
    paymentPermissions.archive.action,
  );
  const canCreateHolder = canAccessPermission(
    paymentHolderPermissions.create.resource,
    paymentHolderPermissions.create.action,
  );
  const canUpdateHolder = canAccessPermission(
    paymentHolderPermissions.update.resource,
    paymentHolderPermissions.update.action,
  );
  const canArchiveHolder = canAccessPermission(
    paymentHolderPermissions.archive.resource,
    paymentHolderPermissions.archive.action,
  );

  const account = useBookingAccount(bookingId, canView);
  const {
    approveAsync,
    rejectAsync,
    isPending: isReviewing,
  } = useReviewPayment();
  const { refundAsync, isPending: isRefunding } = useRefundPayment();
  const {
    deactivateAsync,
    activateAsync,
    isPending: isToggling,
  } = useTogglePayment();
  const { uploadReceiptAsync, isPending: isUploading } =
    useUploadPaymentReceipt();
  const { createAsync: createHolderAsync, isPending: isCreatingHolder } =
    useCreatePaymentHolder(bookingId);
  const { updateAsync: updateHolderAsync, isPending: isUpdatingHolder } =
    useUpdatePaymentHolder();
  const {
    deactivateAsync: archiveHolderAsync,
    activateAsync: restoreHolderAsync,
    isPending: isTogglingHolder,
  } = useTogglePaymentHolder();

  const { updateAsync: updatePaymentAsync, isPending: isUpdatingPayment } =
    useUpdatePayment();

  const [payingHolder, setPayingHolder] = useState<Holder | null>(null);
  const [refunding, setRefunding] = useState<Payment | null>(null);
  const [editingPayment, setEditingPayment] = useState<Payment | null>(null);
  const [isAddingHolder, setIsAddingHolder] = useState(false);
  const [editingHolder, setEditingHolder] = useState<Holder | null>(null);

  if (!canView) return null;

  const data = account.data as Account | undefined;
  const isBusy =
    isReviewing || isRefunding || isToggling || isUploading || isTogglingHolder;
  const unassigned = data
    ? Number(data.totalAmount) - Number(data.assignedAmount)
    : 0;

  return (
    <FormLayout>
      <FormBand
        title={showHeading ? "Pagos" : undefined}
        description="Quién responde por esta reserva y qué se ha cobrado. Sólo los abonos aprobados mueven el saldo."
      >
        {account.isLoading ? (
          <Skeleton className="h-32 rounded-xl" />
        ) : account.isError ? (
          // Una reserva sin líneas todavía responde 404 y eso sí es "no hay nada que cobrar";
          // cualquier otro error hay que mostrarlo en vez de disfrazarlo de vacío.
          (account.error as { status?: number } | undefined)?.status === 404 ? (
            <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
              Todavía no hay nada que cobrar. La cuenta se abre sola al agregar
              la primera línea a la reserva.
            </p>
          ) : (
            <QueryError
              error={account.error}
              onRetry={() => void account.refetch()}
            />
          )
        ) : !data ? (
          <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
            Todavía no hay nada que cobrar. La cuenta se abre sola al agregar la
            primera línea a la reserva.
          </p>
        ) : (
          <>
            <AccountSummary account={data} />

            {data.holders.length === 0 ? (
              <p className="rounded-xl border border-dashed border-border/70 px-4 py-6 text-center text-sm text-muted-foreground">
                Sin titulares todavía.
              </p>
            ) : (
              <div className="space-y-3">
                {data.holders.map((holder) => (
                  <HolderCard
                    key={holder.id}
                    holder={holder}
                    currency={data.currency}
                    payments={data.payments.filter(
                      (x) => x.paymentHolderId === holder.id,
                    )}
                    canRegister={canCreatePayment}
                    canUpdatePayment={canUpdatePayment}
                    canReview={canReview}
                    canRefund={canRefund}
                    canArchivePayment={canArchivePayment}
                    canEditHolder={canUpdateHolder}
                    canArchiveHolder={canArchiveHolder}
                    isBusy={isBusy}
                    onEditHolder={() => setEditingHolder(holder)}
                    onArchiveHolder={() => void archiveHolderAsync(holder.id)}
                    onRestoreHolder={() => void restoreHolderAsync(holder.id)}
                    onRegister={() => setPayingHolder(holder)}
                    onEditPayment={(payment) => setEditingPayment(payment)}
                    onApprove={(id) => void approveAsync(id)}
                    onReject={(id) => void rejectAsync(id)}
                    onRefund={(payment) => setRefunding(payment)}
                    onArchive={(id) => void deactivateAsync(id)}
                    onRestore={(id) => void activateAsync(id)}
                    onUploadReceipt={(paymentId, file) =>
                      void uploadReceiptAsync({ paymentId, file })
                    }
                  />
                ))}
              </div>
            )}

            {canCreateHolder ? (
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setIsAddingHolder(true)}
              >
                <PlusIcon className="size-4" />
                Agregar titular
              </Button>
            ) : null}

            {isAddingHolder ? (
              <HolderDialog
                open
                onOpenChange={(open) => {
                  if (!open) setIsAddingHolder(false);
                }}
                currency={data.currency}
                unassigned={unassigned}
                title="Agregar titular de pago"
                submitLabel="Agregar"
                isPending={isCreatingHolder}
                onSubmit={async (values: HolderFormValues) => {
                  await createHolderAsync(values);
                  setIsAddingHolder(false);
                }}
              />
            ) : null}

            {editingHolder ? (
              <HolderDialog
                open
                onOpenChange={(open) => {
                  if (!open) setEditingHolder(null);
                }}
                currency={data.currency}
                // Al editar, lo disponible excluye lo que este titular ya tiene asignado.
                unassigned={unassigned + Number(editingHolder.assignedAmount)}
                title={`Editar ${editingHolder.fullName}`}
                submitLabel="Guardar"
                isPending={isUpdatingHolder}
                defaultValues={{
                  fullName: editingHolder.fullName,
                  assignedAmount: Number(editingHolder.assignedAmount),
                }}
                onSubmit={async (values: HolderFormValues) => {
                  await updateHolderAsync(editingHolder.id, values);
                  setEditingHolder(null);
                }}
              />
            ) : null}

            {editingPayment ? (
              <PaymentDialog
                open
                onOpenChange={(open) => {
                  if (!open) setEditingPayment(null);
                }}
                bookingCurrency={data.currency}
                lockedCurrency={
                  // Una devolución hereda la moneda del abono original y no puede cambiarla.
                  editingPayment.reversesPaymentId
                    ? editingPayment.currency
                    : undefined
                }
                title="Corregir movimiento"
                description="Sólo se puede corregir mientras está en verificación. Un movimiento aprobado se ajusta con una devolución."
                submitLabel="Guardar"
                isPending={isUpdatingPayment}
                defaultValues={toPaymentForm(editingPayment)}
                onSubmit={async (values) => {
                  await updatePaymentAsync(editingPayment.id, {
                    amount: values.amount,
                    currency: values.currency,
                    exchangeRate: values.exchangeRate,
                    paymentDate: toIsoDate(values.paymentDate),
                    method: values.method,
                    reference: values.reference || null,
                  });
                  setEditingPayment(null);
                }}
              />
            ) : null}

            {payingHolder ? (
              <RegisterPaymentDialog
                holder={payingHolder}
                bookingCurrency={data.currency}
                onClose={() => setPayingHolder(null)}
              />
            ) : null}

            {refunding ? (
              <PaymentDialog
                open
                onOpenChange={(open) => {
                  if (!open) setRefunding(null);
                }}
                bookingCurrency={data.currency}
                lockedCurrency={refunding.currency}
                title="Registrar devolución"
                description="Crea un movimiento en contra. El abono original no se toca, así queda el rastro de lo que entró y lo que salió."
                submitLabel="Registrar devolución"
                isPending={isRefunding}
                onSubmit={async (values) => {
                  await refundAsync(refunding.id, {
                    amount: values.amount,
                    exchangeRate: values.exchangeRate,
                    paymentDate: toIsoDate(values.paymentDate),
                    method: values.method,
                    reference: values.reference || null,
                  });
                  setRefunding(null);
                }}
              />
            ) : null}
          </>
        )}
      </FormBand>
    </FormLayout>
  );
}

function AccountSummary({ account }: { account: Account }) {
  const cells = [
    { label: "Total de la reserva", value: account.totalAmount },
    { label: "Asignado", value: account.assignedAmount },
    { label: "Cobrado", value: account.paidAmount },
    { label: "Saldo", value: account.balance, strong: true },
  ];

  return (
    <div className="space-y-2">
      <dl className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {cells.map((cell) => (
          <div
            key={cell.label}
            className="rounded-xl border border-border/60 px-3 py-2"
          >
            <dt className="text-xs text-muted-foreground">{cell.label}</dt>
            <dd
              className={cn(
                "text-sm",
                cell.strong ? "font-semibold" : "font-medium",
                cell.strong && Number(cell.value) < 0
                  ? "text-amber-600 dark:text-amber-400"
                  : "",
              )}
            >
              {Number(cell.value).toFixed(2)} {account.currency}
            </dd>
          </div>
        ))}
      </dl>

      {/* Se avisa, no se corrige solo: si el total cambió después de repartir, a quién le toca la
          diferencia lo decide una persona. */}
      {!account.isFullyAssigned ? (
        <p className="flex items-start gap-2 rounded-lg border border-amber-500/40 bg-amber-500/5 px-3 py-2 text-xs">
          <AlertTriangleIcon className="mt-0.5 size-3.5 shrink-0 text-amber-600 dark:text-amber-400" />
          <span>
            Lo asignado a los titulares (
            {Number(account.assignedAmount).toFixed(2)} {account.currency}) no
            coincide con el total de la reserva (
            {Number(account.totalAmount).toFixed(2)} {account.currency}). Ajusta
            el monto de algún titular o agrega otro.
          </span>
        </p>
      ) : null}
    </div>
  );
}

type HolderCardProps = {
  holder: Holder;
  currency: string;
  payments: Payment[];
  canRegister: boolean;
  canUpdatePayment: boolean;
  canReview: boolean;
  canRefund: boolean;
  canArchivePayment: boolean;
  canEditHolder: boolean;
  canArchiveHolder: boolean;
  isBusy: boolean;
  onEditHolder: () => void;
  onArchiveHolder: () => void;
  onRestoreHolder: () => void;
  onRegister: () => void;
  onEditPayment: (payment: Payment) => void;
  onApprove: (paymentId: string) => void;
  onReject: (paymentId: string) => void;
  onRefund: (payment: Payment) => void;
  onArchive: (paymentId: string) => void;
  onRestore: (paymentId: string) => void;
  onUploadReceipt: (paymentId: string, file: File) => void;
};

function HolderCard({
  holder,
  currency,
  payments,
  canRegister,
  canUpdatePayment,
  canReview,
  canRefund,
  canArchivePayment,
  canEditHolder,
  canArchiveHolder,
  isBusy,
  onEditHolder,
  onArchiveHolder,
  onRestoreHolder,
  onRegister,
  onEditPayment,
  onApprove,
  onReject,
  onRefund,
  onArchive,
  onRestore,
  onUploadReceipt,
}: HolderCardProps) {
  return (
    <div
      className={cn(
        "space-y-3 rounded-xl border border-border/60 px-3 py-3",
        !holder.isActive && "opacity-60",
      )}
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="min-w-0">
          <p className="truncate text-sm font-medium">{holder.fullName}</p>
          <p className="text-xs text-muted-foreground">
            Asignado {Number(holder.assignedAmount).toFixed(2)} {currency} ·
            Cobrado {Number(holder.paidAmount).toFixed(2)} ·{" "}
            <strong>Saldo {Number(holder.balance).toFixed(2)}</strong>
            {holder.isActive ? "" : " · archivado"}
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-1">
          {canEditHolder && holder.isActive ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              disabled={isBusy}
              onClick={onEditHolder}
            >
              <PencilIcon className="size-3.5" />
              Editar
            </Button>
          ) : null}
          {/* Archivar se ofrece sólo sin plata cobrada: el backend lo rechaza igual, pero
              esconder el botón evita el error innecesario. */}
          {canArchiveHolder &&
          holder.isActive &&
          Number(holder.paidAmount) === 0 ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              disabled={isBusy}
              onClick={onArchiveHolder}
            >
              <ArchiveIcon className="size-3.5" />
              Archivar
            </Button>
          ) : null}
          {canArchiveHolder && !holder.isActive ? (
            <Button
              type="button"
              variant="ghost"
              size="xs"
              disabled={isBusy}
              onClick={onRestoreHolder}
            >
              <RotateCcwIcon className="size-3.5" />
              Reactivar
            </Button>
          ) : null}
          {canRegister && holder.isActive ? (
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={onRegister}
            >
              <PlusIcon className="size-4" />
              Registrar abono
            </Button>
          ) : null}
        </div>
      </div>

      {payments.length === 0 ? (
        <p className="text-xs text-muted-foreground">Sin movimientos.</p>
      ) : (
        <ul className="space-y-2">
          {payments.map((payment) => (
            <PaymentRow
              key={payment.id}
              payment={payment}
              bookingCurrency={currency}
              canUpdate={canUpdatePayment}
              canReview={canReview}
              canRefund={canRefund}
              canArchive={canArchivePayment}
              isBusy={isBusy}
              onEdit={() => onEditPayment(payment)}
              onApprove={() => onApprove(payment.id)}
              onReject={() => onReject(payment.id)}
              onRefund={() => onRefund(payment)}
              onArchive={() => onArchive(payment.id)}
              onRestore={() => onRestore(payment.id)}
              onUploadReceipt={(file) => onUploadReceipt(payment.id, file)}
            />
          ))}
        </ul>
      )}
    </div>
  );
}

/** El hook de registro se liga a un titular, así que vive en su propio componente. */
function RegisterPaymentDialog({
  holder,
  bookingCurrency,
  onClose,
}: {
  holder: Holder;
  bookingCurrency: string;
  onClose: () => void;
}) {
  const { registerAsync, isPending } = useRegisterPayment(holder.id);

  const submit = async (values: PaymentFormValues) => {
    await registerAsync({
      amount: values.amount,
      currency: values.currency,
      exchangeRate: values.exchangeRate,
      paymentDate: toIsoDate(values.paymentDate),
      method: values.method,
      reference: values.reference || null,
    });
    onClose();
  };

  return (
    <PaymentDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      bookingCurrency={bookingCurrency}
      title={`Registrar abono de ${holder.fullName}`}
      description="Queda en verificación hasta que alguien lo confirme contra el banco."
      submitLabel="Registrar abono"
      isPending={isPending}
      onSubmit={submit}
    />
  );
}
