"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { bookingPermissions } from "../_constants/booking-permissions";
import { BookingsUnauthorized } from "./bookings-unauthorized";
import { BookingsDataTable } from "./table";

export function BookingsListView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canView = canAccessPermission(
    bookingPermissions.view.resource,
    bookingPermissions.view.action,
  );

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Reservas">
        {null}
      </PageContainer>
    );
  }

  if (!canView) {
    return (
      <PageContainer pageTitle="Reservas">
        <BookingsUnauthorized description="Necesitas el permiso Booking:ViewResource para ver las reservas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Reservas"
      pageDescription="Cotizaciones y reservas de tours"
    >
      <BookingsDataTable />
    </PageContainer>
  );
}
