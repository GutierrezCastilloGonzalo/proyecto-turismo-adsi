"use client";

import { useEffect, useState } from "react";

import { Badge } from "@/components/ui/badge";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { paymentHolderPermissions } from "@/lib/billing-permissions";
import { BOOKING_DETAIL_TABS_HELP } from "@/lib/help/content/bookings";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { purchaseOrderPermissions } from "@/lib/purchase-permissions";
import { cn } from "@/lib/utils";

import { passengerPermissions } from "../_constants/passenger-permissions";
import { useBookingAccount } from "../_hooks/use-booking-account";
import { useBookingPurchaseOrders } from "../_hooks/use-itinerary-purchases";
import { useBookingRoster } from "../_hooks/use-passengers";
import type { BookingResponse } from "../_types/booking";
import { BookingPaymentsBand } from "./billing/booking-payments-band";
import { BookingForm } from "./booking-form";
import { BookingItemsBand } from "./booking-items-band";
import { BookingItineraryTab } from "./itinerary/booking-itinerary-tab";
import { BookingPassengersBand } from "./passengers/booking-passengers-band";
import { BookingPurchasesTab } from "./purchases/booking-purchases-tab";
import { BookingRecommendationsTab } from "./recommendations/booking-recommendations-tab";
import { BookingServicesTab } from "./services/booking-services-tab";

type Props = {
  booking: BookingResponse;
  canEdit: boolean;
  activeTab?: string;
  onTabChange?: (tab: string) => void;
};

/**
 * El detalle de la reserva separado por **módulo**, no por pantalla: lo que se
 * vendió es de Ventas, quiénes viajan es de Pasajeros y lo que se cobró es de
 * Cobranzas. Cada pestaña es un contexto distinto con su propio permiso.
 *
 * <p>Los contadores van en la etiqueta de la pestaña a propósito: si hay que
 * abrir una pestaña para enterarse de que faltan dos pasaportes, las pestañas
 * esconden trabajo en vez de organizarlo. Las consultas son las mismas que usa
 * cada banda —React Query las comparte por clave— así que el badge no cuesta
 * una llamada extra.</p>
 */
export function BookingTabs({
  booking,
  canEdit,
  activeTab,
  onTabChange,
}: Props) {
  const { canAccessPermission } = useAuthorization();
  const isConfirmed = booking.status !== "QUOTE";
  const canViewPassengers =
    isConfirmed &&
    canAccessPermission(
      passengerPermissions.view.resource,
      passengerPermissions.view.action,
    );
  const canViewBilling =
    isConfirmed &&
    canAccessPermission(
      paymentHolderPermissions.view.resource,
      paymentHolderPermissions.view.action,
    );
  // Sin depender del estado: una reserva revertida a cotización o cancelada
  // puede tener órdenes vivas que hay que ver (y anular).
  const canViewPurchases = canAccessPermission(
    purchaseOrderPermissions.view.resource,
    purchaseOrderPermissions.view.action,
  );

  // El estado inicial no puede depender de los permisos: en el primer render
  // todavía no cargaron. La primera pestaña siempre está disponible, así que
  // acá alcanza con un valor fijo.
  const [internalTab, setInternalTab] = useState("sale");
  const tab = activeTab ?? internalTab;
  const setTab = onTabChange ?? setInternalTab;

  // Una pestaña que no existe para esta reserva o este usuario (`?tab=` a mano,
  // o la reserva volvió a cotización) cae en Venta.
  const availableTabs = [
    "sale",
    "itinerary",
    "services",
    "recommendations",
    ...(canViewPassengers ? ["passengers"] : []),
    ...(canViewBilling ? ["billing"] : []),
    ...(canViewPurchases ? ["purchases"] : []),
  ];
  const isAvailable = availableTabs.includes(tab);
  useEffect(() => {
    if (!isAvailable) setTab("sale");
  }, [isAvailable, setTab]);

  useHelpTabs({
    id: "booking",
    title: "Pestañas de la reserva",
    tabs: [
      { value: "sale", label: "Venta" },
      { value: "itinerary", label: "Itinerario" },
      { value: "services", label: "Servicios" },
      { value: "recommendations", label: "Recomendaciones" },
      ...(canViewPassengers
        ? [{ value: "passengers" as const, label: "Pasajeros" }]
        : []),
      ...(canViewBilling
        ? [{ value: "billing" as const, label: "Cobranzas" }]
        : []),
      ...(canViewPurchases
        ? [{ value: "purchases" as const, label: "Por pagar" }]
        : []),
    ],
    active: tab,
    help: BOOKING_DETAIL_TABS_HELP,
  });

  return (
    <Tabs
      value={tab}
      onValueChange={(value) => {
        if (typeof value === "string") setTab(value);
      }}
      className="w-full gap-0"
    >
      <TabsList
        variant="line"
        className="h-auto w-full justify-start gap-0 overflow-x-auto"
      >
        <TabsTrigger value="sale" className="shrink-0 px-3">
          Venta
        </TabsTrigger>

        <TabsTrigger value="itinerary" className="shrink-0 px-3">
          Itinerario
        </TabsTrigger>

        <TabsTrigger value="services" className="shrink-0 px-3">
          Servicios
        </TabsTrigger>

        <TabsTrigger value="recommendations" className="shrink-0 px-3">
          Recomendaciones
        </TabsTrigger>

        {canViewPassengers ? (
          <TabsTrigger value="passengers" className="shrink-0 gap-2 px-3">
            Pasajeros
            <PassengersBadge bookingId={booking.id} />
          </TabsTrigger>
        ) : null}

        {canViewBilling ? (
          <TabsTrigger value="billing" className="shrink-0 gap-2 px-3">
            Cobranzas
            <BalanceBadge
              bookingId={booking.id}
              currency={booking.mainCurrency}
            />
          </TabsTrigger>
        ) : null}

        {canViewPurchases ? (
          <TabsTrigger value="purchases" className="shrink-0 gap-2 px-3">
            Por pagar
            <PurchasesBadge bookingId={booking.id} />
          </TabsTrigger>
        ) : null}
      </TabsList>

      <TabsContent value="sale" className="space-y-8 pt-6">
        <BookingForm mode={canEdit ? "edit" : "view"} booking={booking} />
        <BookingItemsBand
          bookingId={booking.id}
          mainCurrency={booking.mainCurrency}
          paxCount={Number(booking.paxCount ?? 1)}
          items={booking.items}
          totalAmount={booking.totalAmount}
          canEdit={booking.status === "QUOTE"}
        />
      </TabsContent>

      {/* El itinerario es parte de la venta (permiso Booking), pero merece su
          propia pestaña: es largo y se edita con otro ritmo que las líneas. */}
      <TabsContent value="itinerary" className="pt-6">
        <BookingItineraryTab
          bookingId={booking.id}
          bookingCode={booking.code}
          customerName={booking.customerName}
          items={booking.items}
          canEdit={canEdit}
          bookingStatus={booking.status}
        />
      </TabsContent>

      <TabsContent value="services" className="pt-6">
        <BookingServicesTab
          bookingId={booking.id}
          items={booking.items}
          canEdit={canEdit}
        />
      </TabsContent>

      <TabsContent value="recommendations" className="pt-6">
        <BookingRecommendationsTab
          bookingId={booking.id}
          items={booking.items}
          canEdit={canEdit}
        />
      </TabsContent>

      {canViewPassengers ? (
        <TabsContent value="passengers" className="pt-6">
          <BookingPassengersBand
            bookingId={booking.id}
            customerName={booking.customerName}
            travelDate={booking.travelDate}
            showHeading={false}
          />
        </TabsContent>
      ) : null}

      {canViewBilling ? (
        <TabsContent value="billing" className="pt-6">
          <BookingPaymentsBand bookingId={booking.id} showHeading={false} />
        </TabsContent>
      ) : null}

      {canViewPurchases ? (
        <TabsContent value="purchases" className="pt-6">
          <BookingPurchasesTab
            bookingId={booking.id}
            bookingStatus={booking.status}
          />
        </TabsContent>
      ) : null}
    </Tabs>
  );
}

/** "2/4" mientras falten pasajeros; nada cuando están todos. */
function PassengersBadge({ bookingId }: { bookingId: string }) {
  const roster = useBookingRoster(bookingId);
  const data = roster.data;
  if (!data) return null;

  const total = Number(data.totalSeats);
  const loaded = Number(data.loadedCount);
  if (total === 0) return null;

  const complete = Number(data.completeCount) >= total;

  return (
    <Badge
      variant={complete ? "secondary" : "outline"}
      className={cn(
        "px-1.5 font-normal tabular-nums",
        complete
          ? null
          : "border-amber-500/40 bg-amber-500/10 text-amber-700 dark:text-amber-300",
      )}
      title={
        complete
          ? "Todos los pasajeros con datos completos"
          : "Faltan pasajeros o datos del manifiesto"
      }
    >
      {loaded}/{total}
    </Badge>
  );
}

/** El saldo pendiente. Se oculta en cero: una reserva saldada no necesita aviso. */
function BalanceBadge({
  bookingId,
  currency,
}: {
  bookingId: string;
  currency?: string | null;
}) {
  const account = useBookingAccount(bookingId);
  const balance = Number(account.data?.balance ?? 0);

  if (!account.data || balance <= 0) return null;

  return (
    <Badge
      variant="outline"
      className="border-amber-500/40 bg-amber-500/10 px-1.5 font-normal tabular-nums text-amber-700 dark:text-amber-300"
      title="Saldo pendiente de cobro"
    >
      {balance.toFixed(2)} {currency ?? ""}
    </Badge>
  );
}

/**
 * Cuántas órdenes piden hablar con el proveedor (reserva cancelada con la
 * orden viva, o devolución pendiente). Nada si no hay avisos.
 */
function PurchasesBadge({ bookingId }: { bookingId: string }) {
  const orders = useBookingPurchaseOrders(bookingId, true);
  const warnings = (orders.data ?? []).filter(
    (order) => order.bookingCancelled || order.requiresSupplierRefund,
  ).length;

  if (warnings === 0) return null;

  return (
    <Badge
      variant="outline"
      className="border-amber-500/40 bg-amber-500/10 px-1.5 font-normal tabular-nums text-amber-700 dark:text-amber-300"
      title="Órdenes de compra que piden hablar con el proveedor"
    >
      {warnings}
    </Badge>
  );
}
