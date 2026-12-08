"use client";

import { useEffect, useState } from "react";

import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import {
  useRemoveBookingItemCosts,
  useUpdateBookingItemCustomization,
  useUpdateBookingItemTexts,
} from "../_hooks/use-booking-items";
import type { BookingItineraryResponse } from "../_hooks/use-booking-itineraries";
import type { BookingItemResponse } from "../_types/booking";

type Props = {
  bookingId: string;
  item: BookingItemResponse | null;
  days: BookingItineraryResponse[];
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

/**
 * Edita el snapshot congelado de la línea sin tocar el tour base: textos,
 * notas de personalización y retiro de incluidos (cascada local). Todo marca
 * la línea como modificada para los reportes.
 */
export function BookingItemSnapshotDialog({
  bookingId,
  item,
  days,
  open,
  onOpenChange,
}: Props) {
  const [tourName, setTourName] = useState("");
  const [variantLabel, setVariantLabel] = useState("");
  const [note, setNote] = useState("");
  const [toRemoveCost, setToRemoveCost] = useState<{
    id: string;
    name: string;
  } | null>(null);

  const { updateTextsAsync, isPending: isSavingTexts } =
    useUpdateBookingItemTexts(bookingId);
  const { updateCustomizationAsync, isPending: isSavingNote } =
    useUpdateBookingItemCustomization(bookingId);
  const { removeCostsAsync } = useRemoveBookingItemCosts(bookingId);

  useEffect(() => {
    if (open && item) {
      setTourName(item.tourName);
      setVariantLabel(item.variantLabel ?? "");
      setNote("");
    }
  }, [open, item]);

  if (!item) return null;

  const itemDays = days.filter((d) => d.bookingItemId === item.id);
  const costs = itemDays.flatMap((d) =>
    (d.costs ?? []).map((c) => ({ ...c, dayNumber: d.dayNumber })),
  );

  const saveTexts = () =>
    updateTextsAsync(item.id, {
      tourName: tourName.trim() || null,
      variantLabel: variantLabel.trim() || null,
      optionalLabels: null,
    });

  const saveNote = () =>
    updateCustomizationAsync(item.id, { note: note.trim(), clear: false });

  const unmark = () =>
    updateCustomizationAsync(item.id, { note: null, clear: true });

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>Editar snapshot — {item.tourName}</DialogTitle>
        </DialogHeader>

        <div className="space-y-4">
          <Field>
            <FieldLabel>
              {item.tourVariantId
                ? "Nombre del tour (congelado)"
                : "Tour asociado (congelado)"}
            </FieldLabel>
            <Input
              value={tourName}
              onChange={(e) => setTourName(e.target.value)}
              maxLength={200}
            />
          </Field>

          <Field>
            <FieldLabel>
              {item.tourVariantId
                ? "Etiqueta de variante (congelada)"
                : "Nombre del adicional / extra (congelado)"}
            </FieldLabel>
            <Input
              value={variantLabel}
              onChange={(e) => setVariantLabel(e.target.value)}
              maxLength={300}
            />
          </Field>

          <div className="flex justify-end">
            <Button
              type="button"
              size="sm"
              disabled={isSavingTexts}
              onClick={() => void saveTexts().then(() => onOpenChange(false))}
            >
              Guardar textos
            </Button>
          </div>

          <Field>
            <FieldLabel>Nota de personalización</FieldLabel>
            <Textarea
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder="Sin tren a pedido del cliente…"
              rows={2}
            />
            <FieldDescription>
              {item.customizationNotes
                ? `Actuales: ${item.customizationNotes}`
                : "Se acumulan a las anteriores."}
            </FieldDescription>
          </Field>
          <div className="flex justify-end gap-2">
            {item.isCustomized ? (
              <Button
                type="button"
                size="sm"
                variant="outline"
                disabled={isSavingNote}
                onClick={() => void unmark().then(() => onOpenChange(false))}
              >
                Quitar marca
              </Button>
            ) : null}
            <Button
              type="button"
              size="sm"
              disabled={isSavingNote || !note.trim()}
              onClick={() => void saveNote().then(() => onOpenChange(false))}
            >
              Agregar nota
            </Button>
          </div>

          <div>
            <p className="text-sm font-medium">
              Costos del paquete ({costs.length})
            </p>
            <FieldDescription>
              Quitar uno saca ese costo de sus días y recalcula el precio. El
              tour base no se toca.
            </FieldDescription>
            <ul className="mt-2 space-y-1">
              {costs.map((c) => (
                <li
                  key={c.id}
                  className="flex items-center justify-between gap-2 rounded border border-border/60 px-2 py-1 text-xs"
                >
                  <span>
                    Día {c.dayNumber} · {c.serviceName ?? c.serviceId} ·{" "}
                    {c.billingUnit === "FREE"
                      ? "Gratis"
                      : `${Number(c.quantity ?? 1).toFixed(2)} × ${Number(c.unitPrice ?? 0).toFixed(2)} = ${Number(c.lineTotal ?? 0).toFixed(2)} ${c.currencyCode ?? ""}`}
                    {c.perPaxShare != null ? (
                      <span className="text-muted-foreground">
                        {" "}
                        ({Number(c.perPaxShare).toFixed(2)} x pax)
                      </span>
                    ) : null}
                  </span>
                  <Button
                    type="button"
                    size="sm"
                    variant="ghost"
                    onClick={() =>
                      setToRemoveCost({
                        id: c.id,
                        name: c.serviceName ?? c.serviceId,
                      })
                    }
                  >
                    Retirar
                  </Button>
                </li>
              ))}
              {costs.length === 0 ? (
                <li className="text-xs text-muted-foreground">
                  Sin costos en los días de esta línea.
                </li>
              ) : null}
            </ul>
          </div>
        </div>

        <DialogFooter />

        <ConfirmDialog
          open={toRemoveCost !== null}
          onOpenChange={(o) => {
            if (!o) setToRemoveCost(null);
          }}
          title="¿Retirar este costo del paquete?"
          description={
            toRemoveCost
              ? `«${toRemoveCost.name}» sale de los días de esta línea y se recalcula el precio. El tour base no cambia.`
              : ""
          }
          confirmLabel="Retirar"
          cancelLabel="Conservar"
          destructive
          onConfirm={() => {
            const target = toRemoveCost;
            setToRemoveCost(null);
            if (target) void removeCostsAsync(item.id, [target.id]);
          }}
        />
      </DialogContent>
    </Dialog>
  );
}
