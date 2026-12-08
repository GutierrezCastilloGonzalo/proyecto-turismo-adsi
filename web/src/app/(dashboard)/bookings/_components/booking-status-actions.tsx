"use client";

import { useState } from "react";

import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { useAuthorization } from "@/hooks/use-authorization";
import { bookingPermissions } from "../_constants/booking-permissions";
import { useBookingItineraries } from "../_hooks/use-booking-itineraries";
import { useCancelBooking, useConfirmBooking } from "../_hooks/use-bookings";
import type { BookingResponse } from "../_types/booking";
import { BookingReverseWizard } from "./booking-reverse-wizard";

export function BookingStatusActions({
  booking,
  size = "sm",
}: {
  booking: BookingResponse;
  size?: "default" | "sm";
}) {
  const { canAccessPermission } = useAuthorization();
  const canChangeStatus = canAccessPermission(
    bookingPermissions.changeStatus.resource,
    bookingPermissions.changeStatus.action,
  );
  const canReverseStatus = canAccessPermission(
    bookingPermissions.reverseStatus.resource,
    bookingPermissions.reverseStatus.action,
  );

  const { confirmBookingAsync, isPending: isConfirming } = useConfirmBooking(
    booking.id,
  );
  const { cancelBookingAsync, isPending: isCancelling } = useCancelBooking(
    booking.id,
  );
  const itinerary = useBookingItineraries(
    booking.id,
    booking.status === "QUOTE",
  );
  const hasItineraryDays = (itinerary.data?.length ?? 0) > 0;

  const [confirmOpen, setConfirmOpen] = useState(false);
  const [cancelOpen, setCancelOpen] = useState(false);
  const [wizardMode, setWizardMode] = useState<"reverse" | "revive" | null>(
    null,
  );

  if (!canChangeStatus && !canReverseStatus) return null;

  // Lo mismo que exige el backend al confirmar: fecha y al menos un tour.
  const hasTourLine = booking.items.some((item) => item.tourVariantId);
  const hasTravelDate = Boolean(booking.travelDate);
  const blockedReason = !hasTourLine
    ? "Agrega al menos un tour para confirmar"
    : !hasTravelDate
      ? "Define la fecha de viaje para confirmar"
      : undefined;

  if (booking.status === "CANCELLED") {
    return (
      <div className="flex flex-wrap items-center gap-2">
        <p className="text-sm italic text-muted-foreground">
          Reserva cancelada — sin más acciones disponibles.
        </p>
        {canReverseStatus ? (
          <Button
            type="button"
            variant="outline"
            size={size}
            onClick={() => setWizardMode("revive")}
          >
            Revivir a cotización
          </Button>
        ) : null}
        <BookingReverseWizard
          booking={booking}
          mode="revive"
          open={wizardMode === "revive"}
          onOpenChange={(open) => {
            if (!open) setWizardMode(null);
          }}
        />
      </div>
    );
  }

  return (
    <div className="flex flex-wrap items-center gap-2">
      {booking.status === "QUOTE" ? (
        <Button
          type="button"
          size={size}
          disabled={Boolean(blockedReason)}
          title={blockedReason}
          onClick={() => setConfirmOpen(true)}
        >
          Confirmar cotización
        </Button>
      ) : null}

      {booking.status === "CONFIRMED" && canReverseStatus ? (
        <Button
          type="button"
          variant="outline"
          size={size}
          onClick={() => setWizardMode("reverse")}
        >
          Revertir a cotización
        </Button>
      ) : null}

      <Button
        type="button"
        variant="outline"
        size={size}
        className="text-destructive hover:text-destructive"
        onClick={() => setCancelOpen(true)}
      >
        Cancelar reserva
      </Button>

      <BookingReverseWizard
        booking={booking}
        mode="reverse"
        open={wizardMode === "reverse"}
        onOpenChange={(open) => {
          if (!open) setWizardMode(null);
        }}
      />

      <ConfirmDialog
        open={confirmOpen}
        onOpenChange={setConfirmOpen}
        title="¿Confirmar esta cotización?"
        description="La fecha de viaje pasa a ser definitiva y ya no podrás editar cliente, vendedor ni los tours del paquete."
        confirmLabel="Confirmar"
        cancelLabel="Seguir editando"
        isPending={isConfirming}
        onConfirm={() =>
          void confirmBookingAsync().then(() => setConfirmOpen(false))
        }
      >
        {itinerary.isSuccess && !hasItineraryDays ? (
          <p className="-mt-1 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-sm text-amber-700 dark:text-amber-300">
            Este paquete no tiene itinerario: al confirmar no se generarán
            tareas de compra. Puedes confirmarlo igual y agregar los días en la
            pestaña Itinerario.
          </p>
        ) : null}
      </ConfirmDialog>

      <ConfirmDialog
        open={cancelOpen}
        onOpenChange={setCancelOpen}
        title="¿Cancelar esta reserva?"
        description="Esta acción no se puede deshacer."
        confirmLabel="Cancelar reserva"
        cancelLabel="Volver"
        destructive
        isPending={isCancelling}
        onConfirm={() =>
          void cancelBookingAsync().then(() => setCancelOpen(false))
        }
      />
    </div>
  );
}
