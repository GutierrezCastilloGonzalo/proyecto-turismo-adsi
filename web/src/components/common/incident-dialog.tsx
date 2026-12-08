"use client";

import { useState } from "react";

import { useBookingsSearch } from "@/app/(dashboard)/bookings/_hooks/use-bookings-search";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Spinner } from "@/components/ui/spinner";
import { Textarea } from "@/components/ui/textarea";
import { useCreateIncident } from "@/hooks/use-incident-actions";
import type { components } from "@/lib/api-types";

import { AsyncSearchPicker } from "./async-search-picker";

type IncidentType = components["schemas"]["IncidentType"];

const INCIDENT_TYPES: { value: IncidentType; label: string }[] = [
  { value: "TransportDelay", label: "Retraso de transporte" },
  { value: "NoShow", label: "No-show del pasajero" },
  { value: "HotelComplaint", label: "Queja de hotel" },
  { value: "Weather", label: "Clima" },
  { value: "Other", label: "Otro" },
];

type Props = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Fijo cuando se abre desde la ficha de una reserva; ausente desde una Salida. */
  bookingId?: string;
  departureId?: string;
  passengerId?: string;
};

/**
 * El botón de pánico: reutilizable desde el detalle de una reserva (bookingId ya
 * viene fijo) y desde el detalle de una salida (no hay una única reserva en
 * contexto, así que se pide elegirla — un imprevisto de toda la salida igual
 * necesita una reserva concreta contra la cual reportarse).
 */
export function IncidentDialog({
  open,
  onOpenChange,
  bookingId: fixedBookingId,
  departureId,
  passengerId,
}: Props) {
  const { createIncidentAsync, isPending } = useCreateIncident();
  const search = useBookingsSearch({ enabled: !fixedBookingId });

  const [bookingId, setBookingId] = useState<string | null>(null);
  const [incidentType, setIncidentType] =
    useState<IncidentType>("TransportDelay");
  const [description, setDescription] = useState("");
  const [incidentCost, setIncidentCost] = useState("");
  const [responsiblePerson, setResponsiblePerson] = useState("");

  const effectiveBookingId = fixedBookingId ?? bookingId;
  const canSubmit = effectiveBookingId !== null && description.trim() !== "";

  function reset() {
    setBookingId(null);
    setIncidentType("TransportDelay");
    setDescription("");
    setIncidentCost("");
    setResponsiblePerson("");
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(isOpen) => {
        if (!isOpen) reset();
        onOpenChange(isOpen);
      }}
    >
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Reportar incidencia</DialogTitle>
          <DialogDescription>
            Un imprevisto operativo: retraso, no-show, queja o clima, con el
            sobrecosto real si ya se gastó algo en resolverlo.
          </DialogDescription>
        </DialogHeader>

        <div className="space-y-3">
          {!fixedBookingId ? (
            <Field>
              <FieldLabel>Reserva afectada</FieldLabel>
              <AsyncSearchPicker
                value={bookingId}
                onValueChange={(id) => setBookingId(id)}
                items={search.items}
                onSearchChange={search.onSearchChange}
                onLoadMore={search.fetchNextPage}
                hasNextPage={search.hasNextPage}
                isLoading={search.isLoading}
                isFetchingNextPage={search.isFetchingNextPage}
                placeholder="Buscar reserva por código o cliente…"
                emptyTitle="Sin reservas que coincidan"
                className="w-full"
                triggerClassName="w-full"
              />
            </Field>
          ) : null}

          <Field>
            <FieldLabel>Tipo de incidente</FieldLabel>
            <Select
              items={INCIDENT_TYPES}
              value={incidentType}
              onValueChange={(value) => {
                if (typeof value === "string")
                  setIncidentType(value as IncidentType);
              }}
            >
              <SelectTrigger className="w-full">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {INCIDENT_TYPES.map((option) => (
                  <SelectItem key={option.value} value={option.value}>
                    {option.label}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </Field>

          <Field>
            <FieldLabel>Descripción</FieldLabel>
            <Textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              placeholder="Qué pasó, cuándo y a quién afectó"
              rows={3}
            />
          </Field>

          <Field>
            <FieldLabel>Costo del incidente (opcional)</FieldLabel>
            <Input
              type="number"
              min={0}
              step="0.01"
              inputMode="decimal"
              value={incidentCost}
              onChange={(e) => setIncidentCost(e.target.value)}
              placeholder="0.00"
            />
          </Field>

          <Field>
            <FieldLabel>Responsable (opcional)</FieldLabel>
            <Input
              value={responsiblePerson}
              onChange={(e) => setResponsiblePerson(e.target.value)}
              placeholder="Quién lo está atendiendo"
            />
          </Field>
        </div>

        <DialogFooter>
          <Button
            type="button"
            variant="outline"
            disabled={isPending}
            onClick={() => onOpenChange(false)}
          >
            Cancelar
          </Button>
          <Button
            type="button"
            variant="destructive"
            disabled={!canSubmit || isPending}
            onClick={async () => {
              if (!effectiveBookingId) return;
              try {
                await createIncidentAsync({
                  bookingId: effectiveBookingId,
                  departureId,
                  passengerId,
                  incidentType,
                  description: description.trim(),
                  incidentCost: incidentCost.trim()
                    ? Number(incidentCost)
                    : null,
                  responsiblePerson: responsiblePerson.trim() || null,
                });
                onOpenChange(false);
              } catch {
                // El toast de error lo emite el onError del hook.
              }
            }}
          >
            {isPending ? <Spinner className="size-4" /> : null}
            Reportar
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  );
}
