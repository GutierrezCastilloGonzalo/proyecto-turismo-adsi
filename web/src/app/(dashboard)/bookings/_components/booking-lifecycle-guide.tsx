"use client";

import {
  AlertCircleIcon,
  CheckIcon,
  ChevronDownIcon,
  CompassIcon,
  LockIcon,
} from "lucide-react";
import { useEffect, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { cn } from "@/lib/utils";

import { useBookingAccount } from "../_hooks/use-booking-account";
import { useBookingItineraries } from "../_hooks/use-booking-itineraries";
import { useBookingRecommendations } from "../_hooks/use-booking-recommendations";
import { useBookingServices } from "../_hooks/use-booking-services";
import { useBookingPurchaseOrders } from "../_hooks/use-itinerary-purchases";
import { useBookingRoster } from "../_hooks/use-passengers";
import type { BookingResponse } from "../_types/booking";

type Props = {
  booking: BookingResponse;
  activeTab: string;
  onTabChange: (tab: string) => void;
};

const STORAGE_KEY = "tourism-hub-booking-lifecycle-guide-collapsed";

export function BookingLifecycleGuide({
  booking,
  activeTab,
  onTabChange,
}: Props) {
  const [collapsed, setCollapsed] = useState(false);

  useEffect(() => {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved !== null) {
        setCollapsed(saved === "true");
      }
    } catch {
      // Ignorar fallo de storage
    }
  }, []);

  const toggleCollapsed = () => {
    setCollapsed((prev) => {
      const next = !prev;
      try {
        localStorage.setItem(STORAGE_KEY, String(next));
      } catch {
        // Ignorar
      }
      return next;
    });
  };

  const isQuote = booking.status === "QUOTE";
  const isConfirmed = booking.status === "CONFIRMED";
  const isCancelled = booking.status === "CANCELLED";

  // Requisitos de Venta
  const tourLines = booking.items.filter((i) => Boolean(i.tourVariantId));
  const distinctToursCount = new Set(tourLines.map((i) => i.tourId)).size;
  const hasTourLine = tourLines.length > 0;
  const hasTravelDate = Boolean(booking.travelDate);
  const isReadyToConfirm = isQuote && hasTourLine && hasTravelDate;

  // Itinerario, Servicios y Recomendaciones
  const itinerary = useBookingItineraries(booking.id, !isCancelled);
  const itineraryCount = itinerary.data?.length ?? 0;
  const missingRatesCount = new Set(
    (itinerary.data ?? [])
      .flatMap((d) => d.costs ?? [])
      .filter(
        (c) =>
          c.unitPrice != null &&
          c.convertedAmount == null &&
          c.currencyCode &&
          c.currencyCode.toUpperCase() !== booking.mainCurrency.toUpperCase(),
      )
      .map((c) => c.currencyCode!.toUpperCase()),
  ).size;
  const services = useBookingServices(booking.id, !isCancelled);
  const servicesCount = services.data?.length ?? 0;
  const recommendations = useBookingRecommendations(booking.id, !isCancelled);
  const recommendationsCount = recommendations.data?.length ?? 0;

  // Pasajeros
  const roster = useBookingRoster(booking.id, isConfirmed);
  const totalSeats = Number(roster.data?.totalSeats ?? booking.paxCount ?? 1);
  const loadedSeats = Number(roster.data?.loadedCount ?? 0);
  const completeSeats = Number(roster.data?.completeCount ?? 0);
  const passengersComplete = loadedSeats >= totalSeats && totalSeats > 0;

  // Cobranzas
  const account = useBookingAccount(booking.id, isConfirmed);
  const balance = Number(account.data?.balance ?? 0);
  const isFullyPaid = account.isSuccess && balance <= 0;

  // Por pagar a proveedores (Órdenes de compra)
  const purchaseOrders = useBookingPurchaseOrders(booking.id, isConfirmed);
  const activeOrders = (purchaseOrders.data ?? []).filter(
    (o) => o.status !== "CANCELLED",
  );
  const confirmedOrdersCount = activeOrders.filter(
    (o) => o.status === "CONFIRMED",
  ).length;
  const allOrdersConfirmed =
    activeOrders.length > 0 && confirmedOrdersCount === activeOrders.length;

  if (isCancelled) {
    return (
      <div className="rounded-xl border border-destructive/30 bg-destructive/5 p-4 text-xs text-foreground">
        <div className="flex items-center gap-1.5 font-medium text-destructive">
          <AlertCircleIcon className="size-4 shrink-0" />
          Reserva Cancelada
        </div>
        <p className="mt-1 text-muted-foreground">
          Venta dada de baja. Puedes revivirla a cotización en la cabecera
          derecha de la página.
        </p>
      </div>
    );
  }

  return (
    <section className="overflow-hidden rounded-xl border border-brand-border bg-card shadow-xs">
      {/* Encabezado */}
      <button
        type="button"
        onClick={toggleCollapsed}
        className="flex w-full items-center justify-between gap-3 p-4 text-left transition-colors hover:bg-muted/40"
      >
        <div className="min-w-0">
          <span className="flex items-center gap-1.5 font-mono text-[10px] tracking-wider text-muted-foreground uppercase">
            <CompassIcon className="size-3 text-primary" />
            Guía de reserva
          </span>
          <p className="mt-0.5 truncate text-sm font-semibold text-foreground">
            {isConfirmed
              ? "Venta confirmada"
              : isReadyToConfirm
                ? "Lista para confirmar"
                : "Cotización en curso"}
          </p>
        </div>
        <ChevronDownIcon
          className={cn(
            "size-4 shrink-0 text-muted-foreground transition-transform duration-200",
            collapsed ? "-rotate-90" : "",
          )}
        />
      </button>

      {collapsed ? null : (
        <ol className="border-t border-brand-border px-4 pt-4 pb-2 text-xs">
          {/* PASO 1: COTIZAR */}
          <li className="relative flex gap-3 pb-5">
            <span
              aria-hidden
              className={cn(
                "absolute top-6 bottom-0 left-[11px] w-px",
                isConfirmed
                  ? "bg-primary"
                  : "border-l border-dashed border-muted-foreground/40",
              )}
            />
            <span
              className={cn(
                "relative z-10 flex size-6 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold tabular-nums",
                isConfirmed
                  ? "bg-primary text-primary-foreground"
                  : "border-2 border-primary bg-card text-primary",
              )}
            >
              {isConfirmed ? (
                <CheckIcon className="size-3.5" strokeWidth={3} />
              ) : (
                "1"
              )}
            </span>

            <div className="min-w-0 flex-1 pt-0.5">
              <div className="flex items-center justify-between gap-1">
                <span className="font-medium text-foreground">1. Cotizar</span>
                <span className="text-[10px] text-muted-foreground">
                  {isConfirmed ? "Congelado" : "Editable"}
                </span>
              </div>

              <p className="mt-1 text-[11px] leading-relaxed text-muted-foreground">
                {isConfirmed
                  ? "Tours, fechas y tarifas acordadas ya no admiten cambios."
                  : "Configura cliente, fecha y paquete de tours con su recorrido."}
              </p>

              <ul className="mt-1.5 space-y-1 text-[11px]">
                <li
                  className={cn(
                    "flex items-center gap-1.5",
                    hasTourLine
                      ? "text-foreground"
                      : "text-amber-600 dark:text-amber-400",
                  )}
                >
                  <span className="text-xs">{hasTourLine ? "✓" : "•"}</span>
                  <span>
                    {hasTourLine
                      ? `${distinctToursCount} ${distinctToursCount === 1 ? "tour" : "tours"} (${tourLines.length} ${tourLines.length === 1 ? "línea" : "líneas"})`
                      : "Falta agregar tour al paquete"}
                  </span>
                </li>
                <li
                  className={cn(
                    "flex items-center gap-1.5",
                    hasTravelDate
                      ? "text-foreground"
                      : "text-amber-600 dark:text-amber-400",
                  )}
                >
                  <span className="text-xs">{hasTravelDate ? "✓" : "•"}</span>
                  <span>
                    {hasTravelDate
                      ? `Viaje: ${booking.travelDate}`
                      : "Falta fecha tentativa de viaje"}
                  </span>
                </li>
                <li className="flex items-center gap-1.5 text-muted-foreground">
                  <span className="text-xs">
                    {itineraryCount > 0 ? "✓" : "•"}
                  </span>
                  <span>
                    {itineraryCount > 0
                      ? `${itineraryCount} día${itineraryCount === 1 ? "" : "s"} de itinerario`
                      : "Sin días en el itinerario"}
                  </span>
                </li>
                {missingRatesCount > 0 ? (
                  <li className="flex items-center gap-1.5 text-amber-600 dark:text-amber-400">
                    <span className="text-xs">!</span>
                    <span>
                      Faltan {missingRatesCount} tipo
                      {missingRatesCount === 1 ? "" : "s"} de cambio en costos
                    </span>
                  </li>
                ) : null}
                <li className="flex items-center gap-1.5 text-muted-foreground">
                  <span className="text-xs">
                    {servicesCount > 0 ? "✓" : "•"}
                  </span>
                  <span>
                    {servicesCount > 0
                      ? `${servicesCount} servicio${servicesCount === 1 ? "" : "s"} en el paquete`
                      : "Sin servicios registrados"}
                  </span>
                </li>
                <li className="flex items-center gap-1.5 text-muted-foreground">
                  <span className="text-xs">
                    {recommendationsCount > 0 ? "✓" : "•"}
                  </span>
                  <span>
                    {recommendationsCount > 0
                      ? `${recommendationsCount} recomendaci${recommendationsCount === 1 ? "ón" : "ones"}`
                      : "Sin recomendaciones"}
                  </span>
                </li>
              </ul>

              <div className="mt-2.5 flex flex-wrap gap-1.5">
                <button
                  type="button"
                  onClick={() => onTabChange("sale")}
                  className={cn(
                    "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                    activeTab === "sale"
                      ? "bg-primary text-primary-foreground"
                      : "bg-muted text-muted-foreground hover:bg-muted/80",
                  )}
                >
                  Venta
                </button>
                <button
                  type="button"
                  onClick={() => onTabChange("itinerary")}
                  className={cn(
                    "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                    activeTab === "itinerary"
                      ? "bg-primary text-primary-foreground"
                      : "bg-muted text-muted-foreground hover:bg-muted/80",
                  )}
                >
                  Itinerario
                </button>
                <button
                  type="button"
                  onClick={() => onTabChange("services")}
                  className={cn(
                    "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                    activeTab === "services"
                      ? "bg-primary text-primary-foreground"
                      : "bg-muted text-muted-foreground hover:bg-muted/80",
                  )}
                >
                  Servicios
                </button>
                <button
                  type="button"
                  onClick={() => onTabChange("recommendations")}
                  className={cn(
                    "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                    activeTab === "recommendations"
                      ? "bg-primary text-primary-foreground"
                      : "bg-muted text-muted-foreground hover:bg-muted/80",
                  )}
                >
                  Recomendaciones
                </button>
              </div>
            </div>
          </li>

          {/* PASO 2: CONFIRMAR */}
          <li className="relative flex gap-3 pb-5">
            <span
              aria-hidden
              className={cn(
                "absolute top-6 bottom-0 left-[11px] w-px",
                isConfirmed
                  ? "bg-primary"
                  : "border-l border-dashed border-muted-foreground/40",
              )}
            />
            <span
              className={cn(
                "relative z-10 flex size-6 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold tabular-nums",
                isConfirmed
                  ? "bg-primary text-primary-foreground"
                  : isReadyToConfirm
                    ? "border-2 border-emerald-600 bg-card text-emerald-600 dark:border-emerald-400 dark:text-emerald-400"
                    : "border border-dashed border-muted-foreground/60 bg-card text-muted-foreground",
              )}
            >
              {isConfirmed ? (
                <CheckIcon className="size-3.5" strokeWidth={3} />
              ) : (
                "2"
              )}
            </span>

            <div className="min-w-0 flex-1 pt-0.5">
              <div className="flex items-center justify-between gap-1">
                <span className="font-medium text-foreground">
                  2. Confirmar
                </span>
                {isConfirmed ? (
                  <Badge
                    variant="outline"
                    className="h-4 border-emerald-500/40 bg-emerald-500/10 px-1 text-[9px] text-emerald-700 dark:text-emerald-300"
                  >
                    Confirmada
                  </Badge>
                ) : isReadyToConfirm ? (
                  <Badge
                    variant="outline"
                    className="h-4 border-emerald-500/40 bg-emerald-500/10 px-1 text-[9px] text-emerald-700 dark:text-emerald-300"
                  >
                    Lista
                  </Badge>
                ) : (
                  <span className="text-[10px] text-muted-foreground">
                    Requisitos pendientes
                  </span>
                )}
              </div>

              <p className="mt-1 text-[11px] leading-relaxed text-muted-foreground">
                {isConfirmed
                  ? "Venta cerrada y asegurada. Los cupos y la cuenta corriente están activos."
                  : isReadyToConfirm
                    ? "Cotización completa. Presiona 'Confirmar cotización' en la cabecera para congelar precios y habilitar operación."
                    : "Requiere al menos un tour y la fecha tentativa antes de confirmar con el cliente."}
              </p>
            </div>
          </li>

          {/* PASO 3: OPERACIÓN & COBROS */}
          <li className="relative flex gap-3 pb-3">
            <span
              className={cn(
                "relative z-10 flex size-6 shrink-0 items-center justify-center rounded-full font-mono text-[11px] font-semibold tabular-nums",
                isConfirmed && passengersComplete && isFullyPaid
                  ? "bg-primary text-primary-foreground"
                  : isConfirmed
                    ? "border-2 border-primary bg-card text-primary"
                    : "border border-dashed border-muted-foreground/40 bg-card text-muted-foreground/60",
              )}
            >
              {isConfirmed && passengersComplete && isFullyPaid ? (
                <CheckIcon className="size-3.5" strokeWidth={3} />
              ) : isQuote ? (
                <LockIcon className="size-3" />
              ) : (
                "3"
              )}
            </span>

            <div className="min-w-0 flex-1 pt-0.5">
              <div className="flex items-center justify-between gap-1">
                <span className="font-medium text-foreground">
                  3. Operación y Cobros
                </span>
                <span className="text-[10px] text-muted-foreground">
                  {isConfirmed ? "En curso" : "Bloqueado"}
                </span>
              </div>

              {isQuote ? (
                <p className="mt-1 text-[11px] leading-relaxed text-muted-foreground">
                  Las pestañas de{" "}
                  <strong className="font-medium text-foreground">
                    Pasajeros
                  </strong>
                  ,{" "}
                  <strong className="font-medium text-foreground">
                    Cobranzas
                  </strong>{" "}
                  y{" "}
                  <strong className="font-medium text-foreground">
                    Por pagar
                  </strong>{" "}
                  se desbloquearán automáticamente al confirmar la cotización.
                </p>
              ) : (
                <>
                  <p className="mt-1 text-[11px] leading-relaxed text-muted-foreground">
                    Gestiona los datos de los pasajeros, supervisa los cobros
                    del cliente y controla las órdenes por pagar a proveedores.
                  </p>

                  <ul className="mt-1.5 space-y-1 text-[11px] text-muted-foreground">
                    <li className="flex items-center justify-between gap-2">
                      <span>Pasajeros:</span>
                      <span
                        className={cn(
                          "font-medium",
                          passengersComplete
                            ? "text-emerald-600 dark:text-emerald-400"
                            : "text-amber-600 dark:text-amber-400",
                        )}
                      >
                        {loadedSeats} de {totalSeats} cargados
                        {completeSeats > 0 && completeSeats < totalSeats
                          ? ` (${completeSeats} listos)`
                          : completeSeats >= totalSeats && totalSeats > 0
                            ? " (completos)"
                            : ""}
                      </span>
                    </li>
                    <li className="flex items-center justify-between gap-2">
                      <span>Cobranzas:</span>
                      <span
                        className={cn(
                          "font-medium",
                          isFullyPaid
                            ? "text-emerald-600 dark:text-emerald-400"
                            : "text-amber-600 dark:text-amber-400",
                        )}
                      >
                        {isFullyPaid
                          ? "Saldada (100%)"
                          : `Resta ${balance.toFixed(2)} ${booking.mainCurrency}`}
                      </span>
                    </li>
                    <li className="flex items-center justify-between gap-2">
                      <span>Por pagar:</span>
                      <span
                        className={cn(
                          "font-medium",
                          allOrdersConfirmed
                            ? "text-emerald-600 dark:text-emerald-400"
                            : "text-amber-600 dark:text-amber-400",
                        )}
                      >
                        {activeOrders.length === 0
                          ? "Sin órdenes generadas"
                          : allOrdersConfirmed
                            ? `${activeOrders.length} confirmada${activeOrders.length === 1 ? "" : "s"}`
                            : `${confirmedOrdersCount} de ${activeOrders.length} confirmadas`}
                      </span>
                    </li>
                  </ul>

                  <div className="mt-2.5 flex flex-wrap gap-1.5">
                    <button
                      type="button"
                      onClick={() => onTabChange("passengers")}
                      className={cn(
                        "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                        activeTab === "passengers"
                          ? "bg-primary text-primary-foreground"
                          : "bg-muted text-muted-foreground hover:bg-muted/80",
                      )}
                    >
                      Pasajeros
                    </button>
                    <button
                      type="button"
                      onClick={() => onTabChange("billing")}
                      className={cn(
                        "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                        activeTab === "billing"
                          ? "bg-primary text-primary-foreground"
                          : "bg-muted text-muted-foreground hover:bg-muted/80",
                      )}
                    >
                      Cobranzas
                    </button>
                    <button
                      type="button"
                      onClick={() => onTabChange("purchases")}
                      className={cn(
                        "rounded px-2 py-0.5 text-[10px] font-medium transition-colors",
                        activeTab === "purchases"
                          ? "bg-primary text-primary-foreground"
                          : "bg-muted text-muted-foreground hover:bg-muted/80",
                      )}
                    >
                      Por pagar
                    </button>
                  </div>
                </>
              )}
            </div>
          </li>
        </ol>
      )}
    </section>
  );
}
