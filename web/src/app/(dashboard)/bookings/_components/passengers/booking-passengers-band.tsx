"use client";

import { CopyIcon, PlusIcon, RotateCcwIcon, UsersIcon } from "lucide-react";
import { useState } from "react";

import { FormBand, FormLayout } from "@/components/layout/form-layout";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { useAuthorization } from "@/hooks/use-authorization";
import { cn } from "@/lib/utils";

import { QueryError } from "../../../billing/_components/query-error";
import { passengerPermissions } from "../../_constants/passenger-permissions";
import {
  useBookingRoster,
  useCreatePassenger,
  useTogglePassenger,
  useUpdatePassenger,
} from "../../_hooks/use-passengers";
import { PassengerRow } from "./passenger-row";

type Props = {
  bookingId: string;
  /** Nombre del cliente: el pasajero líder suele ser quien compró. */
  customerName?: string | null;
  /** Fecha de viaje de la reserva, para la alerta de vencimiento de documentos. */
  travelDate?: string | null;
  /** Dentro de una pestaña el título ya lo pone la pestaña. */
  showHeading?: boolean;
};

/**
 * Quiénes viajan en la reserva (cupo total = `PaxCount`).
 *
 * <p>No bloquea nada: la reserva se cotiza, se confirma y se cobra con cero
 * pasajeros cargados. El titular reserva para cinco y manda las fotos de los
 * pasaportes días después, así que la banda muestra lo que falta pero no lo
 * exige.</p>
 */
export function BookingPassengersBand({
  bookingId,
  customerName,
  travelDate,
  showHeading = true,
}: Props) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    passengerPermissions.view.resource,
    passengerPermissions.view.action,
  );
  const canCreate = canAccessPermission(
    passengerPermissions.create.resource,
    passengerPermissions.create.action,
  );
  const canUpdate = canAccessPermission(
    passengerPermissions.update.resource,
    passengerPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    passengerPermissions.archive.resource,
    passengerPermissions.archive.action,
  );

  const roster = useBookingRoster(bookingId, canView);
  const { createAsync, isPending: isCreating } = useCreatePassenger();
  const { updateAsync } = useUpdatePassenger();
  const { deactivateAsync, activateAsync } = useTogglePassenger();
  const [draft, setDraft] = useState("");

  if (!canView) return null;

  const data = roster.data;
  const editable = Boolean(data?.canEdit);
  const totalSeats = Number(data?.totalSeats ?? 0);
  const loadedCount = Number(data?.loadedCount ?? 0);
  const completeCount = Number(data?.completeCount ?? 0);
  const missingCount = Number(
    data?.missingCount ?? Math.max(totalSeats - loadedCount, 0),
  );
  const passengers = data?.passengers ?? [];
  const archivedPassengers = data?.archivedPassengers ?? [];
  const full = missingCount === 0 && totalSeats > 0;
  const allLoaded = loadedCount >= totalSeats;
  const allComplete = completeCount >= totalSeats;

  const add = (name: string) => {
    const clean = name.trim();
    if (!clean) return;
    void createAsync(bookingId, { fullName: clean });
    setDraft("");
  };

  return (
    <FormLayout>
      <FormBand
        title={showHeading ? "Pasajeros" : undefined}
        description="Quiénes viajan en esta reserva. No hace falta completarlos para cotizar ni cobrar: los datos del manifiesto pueden llegar después."
      >
        {roster.isLoading ? (
          <Skeleton className="h-32 rounded-xl" />
        ) : roster.isError ? (
          <QueryError
            error={roster.error}
            onRetry={() => void roster.refetch()}
          />
        ) : !data ? null : (
          <div className="@container space-y-5">
            <div className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-xl bg-muted/50 px-4 py-3">
              <span className="flex items-center gap-2 text-sm font-medium">
                <UsersIcon className="size-4 text-muted-foreground" />
                <span
                  className={cn(
                    allLoaded
                      ? "text-foreground"
                      : "text-amber-700 dark:text-amber-300",
                  )}
                >
                  {loadedCount} de {totalSeats} pasajeros
                </span>
              </span>

              {/* Cargado no es lo mismo que listo: un nombre suelto no sirve para un tren. */}
              <span className="text-xs text-muted-foreground">
                {allComplete
                  ? "Todos con datos completos"
                  : `${completeCount} con datos completos para el manifiesto`}
              </span>

              {missingCount > 0 ? (
                <span className="ml-auto text-xs text-muted-foreground">
                  Faltan {missingCount}
                </span>
              ) : null}
            </div>

            {passengers.length > 0 ? (
              <ul className="space-y-2">
                {passengers.map((passenger, position) => (
                  <PassengerRow
                    key={passenger.id}
                    passenger={passenger}
                    index={position}
                    travelDate={travelDate}
                    canUpdate={canUpdate && editable}
                    canArchive={canArchive && editable}
                    onSave={(body) => updateAsync(passenger.id, body)}
                    onArchive={() => void deactivateAsync(passenger.id)}
                  />
                ))}
              </ul>
            ) : null}

            {canCreate && editable && !full ? (
              <form
                className="flex flex-wrap items-center gap-2"
                onSubmit={(e) => {
                  e.preventDefault();
                  add(draft);
                }}
              >
                <Input
                  className="w-64"
                  placeholder="Nombre del pasajero"
                  value={draft}
                  disabled={isCreating}
                  onChange={(e) => setDraft(e.target.value)}
                />
                <Button
                  type="submit"
                  size="sm"
                  disabled={isCreating || !draft.trim()}
                >
                  <PlusIcon className="size-4" />
                  Agregar
                </Button>

                {/* En el 90% de los casos quien compra es el pasajero líder. */}
                {customerName && passengers.length === 0 ? (
                  <Button
                    type="button"
                    variant="ghost"
                    size="sm"
                    disabled={isCreating}
                    onClick={() => add(customerName)}
                  >
                    <CopyIcon className="size-3.5" />
                    Copiar del titular
                  </Button>
                ) : null}
              </form>
            ) : null}

            {/* Los archivados no ocupan cupo, pero tienen que verse para poder reactivarlos. */}
            {archivedPassengers.length > 0 ? (
              <div className="space-y-1 pt-1">
                <p className="text-xs text-muted-foreground">
                  Archivados ({archivedPassengers.length}) — no ocupan cupo
                </p>
                <ul className="space-y-1">
                  {archivedPassengers.map((passenger) => (
                    <li
                      key={passenger.id}
                      className="flex flex-wrap items-center gap-2 rounded-lg border border-dashed border-border/60 px-3 py-1.5 text-sm text-muted-foreground"
                    >
                      <span className="line-through">{passenger.fullName}</span>
                      {passenger.documentNumber ? (
                        <span className="text-xs">
                          {passenger.documentType} {passenger.documentNumber}
                        </span>
                      ) : null}
                      {canArchive && editable ? (
                        <Button
                          type="button"
                          variant="ghost"
                          size="xs"
                          className="ml-auto"
                          disabled={full}
                          title={
                            full
                              ? "La reserva ya tiene todos sus pasajeros cargados"
                              : "Vuelve a ocupar un cupo en esta reserva"
                          }
                          onClick={() => void activateAsync(passenger.id)}
                        >
                          <RotateCcwIcon className="size-3.5" />
                          Reactivar
                        </Button>
                      ) : null}
                    </li>
                  ))}
                </ul>
              </div>
            ) : null}
          </div>
        )}
      </FormBand>
    </FormLayout>
  );
}
