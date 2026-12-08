"use client";

import { PageContainer } from "@/components/layout/page-container";
import { useAuthorization } from "@/hooks/use-authorization";
import { useBreadcrumbOverride } from "@/hooks/use-breadcrumb-override";
import { bookingPermissions } from "../_constants/booking-permissions";
import { BookingCreateForm } from "./booking-create-form";
import { BookingsUnauthorized } from "./bookings-unauthorized";

export function BookingCreateView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canCreate = canAccessPermission(
    bookingPermissions.create.resource,
    bookingPermissions.create.action,
  );

  useBreadcrumbOverride({
    pattern: "/bookings/new",
    label: "Nueva cotización",
    type: "replace-segment",
    segmentIndex: 1,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle="Nueva cotización">
        {null}
      </PageContainer>
    );
  }

  if (!canCreate) {
    return (
      <PageContainer pageTitle="Nueva cotización">
        <BookingsUnauthorized description="Necesitas el permiso Booking:Create para crear reservas." />
      </PageContainer>
    );
  }

  return (
    <PageContainer
      pageTitle="Nueva cotización"
      pageDescription="Primero el cliente y los pasajeros; los tours se agregan después como líneas"
    >
      <BookingCreateForm />
    </PageContainer>
  );
}
