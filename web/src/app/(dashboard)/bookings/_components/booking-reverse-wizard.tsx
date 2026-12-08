"use client";

import { useState } from "react";

import { Button } from "@/components/ui/button";
import { Checkbox } from "@/components/ui/checkbox";
import {
  Dialog,
  DialogContent,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useBookingAccount } from "../_hooks/use-booking-account";
import { useReverseBooking, useReviveBooking } from "../_hooks/use-bookings";
import { useReversalReasons } from "../_hooks/use-reversal-reasons";
import type { BookingResponse } from "../_types/booking";

type Props = {
  booking: BookingResponse;
  mode: "reverse" | "revive";
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

/**
 * Proceso tedioso a propósito: 1) resumen de lo que se anula, 2) motivo de
 * catálogo + detalle + aceptación, 3) código tipeado. Desincentiva revertir o
 * revivir sin pensarlo, y deja rastro auditable.
 */
export function BookingReverseWizard({
  booking,
  mode,
  open,
  onOpenChange,
}: Props) {
  const [step, setStep] = useState(1);
  const [reasonId, setReasonId] = useState("");
  const [detail, setDetail] = useState("");
  const [accepted, setAccepted] = useState(false);
  const [typedCode, setTypedCode] = useState("");

  const reasons = useReversalReasons(open);
  const account = useBookingAccount(booking.id, open && mode === "reverse");

  const { reverseBookingAsync, isPending: isReversing } = useReverseBooking(
    booking.id,
  );
  const { reviveBookingAsync, isPending: isReviving } = useReviveBooking(
    booking.id,
  );
  const isPending = isReversing || isReviving;

  const close = () => {
    setStep(1);
    setReasonId("");
    setDetail("");
    setAccepted(false);
    setTypedCode("");
    onOpenChange(false);
  };

  const holders = account.data?.holders ?? [];
  const payments = account.data?.payments ?? [];
  const verifying = payments.filter((p) => p.status === "Verifying").length;
  const approved = payments.filter((p) => p.status === "Approved").length;

  const canGoStep3 = Boolean(reasonId) && detail.trim().length > 0 && accepted;
  const codesMatch =
    typedCode.trim().toUpperCase() === booking.code.trim().toUpperCase();

  const submit = () => {
    const body = {
      reasonId,
      detail: detail.trim(),
      expectedCode: typedCode.trim(),
    };
    const done = () => close();
    if (mode === "reverse") void reverseBookingAsync(body).then(done);
    else void reviveBookingAsync(body).then(done);
  };

  return (
    <Dialog open={open} onOpenChange={(next) => (next ? null : close())}>
      <DialogContent className="sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>
            {mode === "reverse"
              ? "Revertir confirmación (paso tedioso)"
              : "Revivir reserva cancelada (paso tedioso)"}{" "}
            — paso {step} de 3
          </DialogTitle>
        </DialogHeader>

        {step === 1 ? (
          <div className="space-y-3 text-sm">
            <p>
              {mode === "reverse" ? (
                <>
                  «{booking.code}» volverá a ser cotización editable. Esto se
                  anula:
                </>
              ) : (
                <>
                  «{booking.code}» volverá a ser cotización editable con todo
                  como quedó. Lo anulado no revive solo: tú decides.
                </>
              )}
            </p>
            {mode === "reverse" ? (
              <ul className="list-disc space-y-1 pl-5 text-muted-foreground">
                <li>
                  {holders.length} titular
                  {holders.length === 1 ? "" : "es"} de cobro (se desactivan)
                </li>
                <li>
                  {verifying} pago{verifying === 1 ? "" : "s"} en verificación
                  (se rechazan)
                </li>
                <li>
                  {approved} pago{approved === 1 ? "" : "s"} aprobado
                  {approved === 1 ? "" : "s"} (se conservan: requieren
                  devolución manual)
                </li>
                <li>
                  Tareas de compra generadas al confirmar (las anula
                  Operaciones)
                </li>
              </ul>
            ) : (
              <p className="text-muted-foreground">
                Titulares, pagos y líneas quedan como están. Todo queda
                registrado en el historial.
              </p>
            )}
            {approved > 0 && mode === "reverse" ? (
              <p className="rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-amber-700 dark:text-amber-300">
                Hay pagos aprobados: la plata ya entró y revertirla es una
                devolución manual. Quedará marcado para auditoría.
              </p>
            ) : null}
            <div className="flex justify-end">
              <Button type="button" onClick={() => setStep(2)}>
                Entendido, continuar
              </Button>
            </div>
          </div>
        ) : null}

        {step === 2 ? (
          <div className="space-y-4">
            <Field>
              <FieldLabel>Motivo</FieldLabel>
              <Select
                value={reasonId}
                onValueChange={(v) => setReasonId(v ?? "")}
              >
                <SelectTrigger>
                  <SelectValue placeholder="Selecciona el motivo…" />
                </SelectTrigger>
                <SelectContent>
                  {(reasons.data ?? []).map((r) => (
                    <SelectItem key={r.id} value={r.id}>
                      {r.name}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </Field>

            <Field>
              <FieldLabel>Detalle (obligatorio)</FieldLabel>
              <Textarea
                value={detail}
                onChange={(e) => setDetail(e.target.value)}
                placeholder="Qué pasó y por qué se revierte…"
                rows={3}
              />
              <FieldDescription>
                Queda en el historial de la reserva.
              </FieldDescription>
            </Field>

            <label className="flex items-start gap-2 text-sm">
              <Checkbox
                checked={accepted}
                onCheckedChange={(v) => setAccepted(v === true)}
              />
              <span>
                Entiendo las consecuencias
                {mode === "reverse" ? " y que lo anulado queda registrado" : ""}
                .
              </span>
            </label>

            <div className="flex justify-between">
              <Button
                type="button"
                variant="outline"
                onClick={() => setStep(1)}
              >
                Atrás
              </Button>
              <Button
                type="button"
                disabled={!canGoStep3}
                onClick={() => setStep(3)}
              >
                Continuar
              </Button>
            </div>
          </div>
        ) : null}

        {step === 3 ? (
          <div className="space-y-4">
            <Field>
              <FieldLabel>
                Escribe el código «{booking.code}» para confirmar
              </FieldLabel>
              <Input
                value={typedCode}
                onChange={(e) => setTypedCode(e.target.value)}
                placeholder={booking.code}
              />
              {!codesMatch && typedCode ? (
                <FieldError errors={[{ message: "No coincide" }]} />
              ) : null}
            </Field>

            <DialogFooter>
              <Button
                type="button"
                variant="outline"
                onClick={() => setStep(2)}
              >
                Atrás
              </Button>
              <Button
                type="button"
                variant="destructive"
                disabled={!codesMatch || isPending}
                onClick={submit}
              >
                {mode === "reverse" ? "Revertir" : "Revivir"}
              </Button>
            </DialogFooter>
          </div>
        ) : null}
      </DialogContent>
    </Dialog>
  );
}
