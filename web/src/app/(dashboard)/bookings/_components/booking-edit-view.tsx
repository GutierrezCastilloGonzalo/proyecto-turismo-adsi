"use client";

import { TriangleAlertIcon } from "lucide-react";
import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useCallback, useState } from "react";

import { IncidentDialog } from "@/components/common/incident-dialog";
import { PageContainer } from "@/components/layout/page-container";
import { QueryPageErrorBoundary } from "@/components/query/query-page-error-boundary";
import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";
import { incidentPermissions } from "@/lib/incident-permissions";
import { bookingPermissions } from "../_constants/booking-permissions";
import { useBooking } from "../_hooks/use-booking";
import { BookingLifecycleGuide } from "./booking-lifecycle-guide";
import { BookingStatusActions } from "./booking-status-actions";
import { BookingStatusBadge } from "./booking-status-badge";
import { BookingTabs } from "./booking-tabs";
import { BookingsUnauthorized } from "./bookings-unauthorized";
import { DownloadBookingItineraryButton } from "./download-booking-itinerary-button";

type Props = {
  bookingId: string;
};

function formatTravelDate(value: string) {
  try {
    return new Intl.DateTimeFormat("es-PE", { dateStyle: "long" }).format(
      new Date(`${value}T00:00:00`),
    );
  } catch {
    return value;
  }
}

export function BookingEditView({ bookingId }: Props) {
  return (
    <QueryPageErrorBoundary label="la reserva">
      <BookingEditViewBody bookingId={bookingId} />
    </QueryPageErrorBoundary>
  );
}

function BookingEditViewBody({ bookingId }: Props) {
  const { canAccessPermission, isLoading: authLoading } = useAuthorization();
  const canView = canAccessPermission(
    bookingPermissions.view.resource,
    bookingPermissions.view.action,
  );
  const canUpdate = canAccessPermission(
    bookingPermissions.update.resource,
    bookingPermissions.update.action,
  );
  const canReportIncident = canAccessPermission(
    incidentPermissions.create.resource,
    incidentPermissions.create.action,
  );
  const [incidentOpen, setIncidentOpen] = useState(false);
  // La pestaña vive en la URL (`?tab=`, como la ficha del tour): así el
  // detalle de una orden de compra vuelve directo a Compras. Venta es el
  // default y va sin parámetro; una pestaña que no existe la corrige BookingTabs.
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();
  const activeTab = searchParams.get("tab") ?? "sale";
  const setActiveTab = useCallback(
    (tab: string) => {
      const params = new URLSearchParams(searchParams.toString());
      if (tab === "sale") params.delete("tab");
      else params.set("tab", tab);
      const query = params.toString();
      router.replace(query ? `${pathname}?${query}` : pathname, {
        scroll: false,
      });
    },
    [searchParams, pathname, router],
  );

  const {
    data: booking,
    isLoading,
    isError,
    refetch,
  } = useBooking(bookingId, canView);

  useBreadcrumbOverride({
    pattern: "/bookings/[bookingId]",
    label: booking?.name ?? "…",
    type: "replace-from-segment",
    fromSegmentIndex: 1,
  });

  const heading = "Reserva";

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
        <BookingsUnauthorized description="Necesitas el permiso Booking:ViewResource para ver esta reserva." />
      </PageContainer>
    );
  }

  if (isError || !booking) {
    return (
      <PageContainer pageTitle={heading}>
        <div className="rounded-xl border border-dashed p-8 text-center">
          <p className="text-sm text-muted-foreground">
            No se pudo cargar la reserva.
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

  const canEdit = canUpdate && booking.status === "QUOTE";
  const hasTourLine =
    booking.items?.some((i) => Boolean(i.tourVariantId)) ?? false;

  return (
    <PageContainer
      pageTitle={
        <span className="inline-flex flex-wrap items-center gap-2">
          {booking.name}
          <BookingStatusBadge status={booking.status} />
        </span>
      }
      pageDescription={
        <span className="flex flex-wrap items-center gap-x-2">
          <span className="font-mono">{booking.code}</span>
          {booking.customerName ? <span>· {booking.customerName}</span> : null}
          {booking.travelDate ? (
            <span>
              · {booking.status === "QUOTE" ? "Fecha tentativa" : "Viaja el"}{" "}
              {formatTravelDate(booking.travelDate)}
            </span>
          ) : booking.status === "QUOTE" ? (
            <span className="text-amber-700 dark:text-amber-300">
              · Sin fecha de viaje: defínela para poder confirmar
            </span>
          ) : null}
        </span>
      }
      pageHeaderAction={
        <div className="flex flex-wrap items-center gap-2">
          <DownloadBookingItineraryButton
            bookingId={booking.id}
            bookingCode={booking.code}
            customerName={booking.customerName ?? undefined}
            tourName={booking.items?.[0]?.tourName ?? booking.name}
            status={booking.status}
            disabled={!hasTourLine}
            disabledReason="Agrega al menos un tour al paquete para generar el PDF."
            size="sm"
          />
          {canReportIncident ? (
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => setIncidentOpen(true)}
            >
              <TriangleAlertIcon className="size-4 text-amber-600 dark:text-amber-400" />
              Reportar incidencia
            </Button>
          ) : null}

          <BookingStatusActions booking={booking} size="sm" />
        </div>
      }
    >
      <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-[280px_1fr]">
        {/* top-20 = header sticky (h-14) + el mismo aire que el contenido. */}
        <aside className="lg:sticky lg:top-20">
          <BookingLifecycleGuide
            booking={booking}
            activeTab={activeTab}
            onTabChange={setActiveTab}
          />
        </aside>

        <div className="min-w-0">
          <BookingTabs
            booking={booking}
            canEdit={canEdit}
            activeTab={activeTab}
            onTabChange={setActiveTab}
          />
        </div>
      </div>

      <IncidentDialog
        open={incidentOpen}
        onOpenChange={setIncidentOpen}
        bookingId={booking.id}
      />
    </PageContainer>
  );
}
