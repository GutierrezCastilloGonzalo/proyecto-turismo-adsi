"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import { useState } from "react";

import { ConfirmDialog } from "@/components/ui/confirm-dialog";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { TOUR_DETAIL_TABS_HELP } from "@/lib/help/content/tours";
import { useHelpTabs } from "@/lib/help/help-tabs-context";

import type { TourResponse } from "../_types/tour";
import { ImagesTab } from "./images/images-tab";
import { ItinerariesTab } from "./itineraries/itineraries-tab";
import { TourRecommendationsTab } from "./links/tour-recommendations-tab";
import { TourServicesTab } from "./links/tour-services-tab";
import { TourPricingTabs } from "./pricing/tour-pricing-tabs";
import { TourBookingReadiness } from "./tour-booking-readiness";
import { TourForm } from "./tour-form";
import {
  UnsavedChangesProvider,
  useUnsavedChanges,
} from "./unsaved-changes-guard";

export const TABS = [
  { value: "details", label: "Datos" },
  { value: "itinerary", label: "Itinerario" },
  { value: "gallery", label: "Galería" },
  { value: "services", label: "Servicios" },
  { value: "recommendations", label: "Recomendaciones" },
  { value: "rates", label: "Precios" },
] as const;

export type TabValue = (typeof TABS)[number]["value"];

/** Sin ?tab= o con un valor desconocido se muestra Datos, no se rompe. */
function parseTab(raw: string | null): TabValue {
  return TABS.find((tab) => tab.value === raw)?.value ?? "details";
}

type TourDetailTabsProps = {
  tour: TourResponse;
  canUpdate: boolean;
};

export function TourDetailTabs(props: TourDetailTabsProps) {
  return (
    <UnsavedChangesProvider>
      <TourDetailTabsBody {...props} />
    </UnsavedChangesProvider>
  );
}

function TourDetailTabsBody({ tour, canUpdate }: TourDetailTabsProps) {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();
  const { hasUnsavedChanges, clearAll } = useUnsavedChanges();

  const active = parseTab(searchParams.get("tab"));
  useHelpTabs({
    id: "tours.detail",
    title: "Pestañas del tour",
    level: 0,
    tabs: TABS,
    active,
    help: TOUR_DETAIL_TABS_HELP,
  });

  const [pendingTab, setPendingTab] = useState<{
    tab: TabValue;
    subtab?: "costs" | "tariff";
  } | null>(null);

  function goToTab(tab: TabValue, subtab?: "costs" | "tariff") {
    const params = new URLSearchParams(searchParams.toString());
    // Datos es el default: se va sin ?tab= para no ensuciar los enlaces que ya existen.
    if (tab === "details") {
      params.delete("tab");
    } else {
      params.set("tab", tab);
    }
    if (tab === "rates" && subtab && subtab !== "costs") {
      params.set("subtab", subtab);
    } else if (tab !== "rates" || subtab === "costs") {
      params.delete("subtab");
    }
    const query = params.toString();
    router.replace(query ? `${pathname}?${query}` : pathname, {
      scroll: false,
    });
  }

  function goToTabGuarded(tab: TabValue, subtab?: "costs" | "tariff") {
    const currentSubtab = searchParams.get("subtab") ?? "costs";
    if (
      active === tab &&
      (tab !== "rates" || (subtab ?? "costs") === currentSubtab)
    ) {
      return;
    }
    if (hasUnsavedChanges) {
      setPendingTab({ tab, subtab });
      return;
    }
    goToTab(tab, subtab);
  }

  return (
    <>
      <Tabs
        value={active}
        onValueChange={(value, eventDetails) => {
          const next = parseTab(typeof value === "string" ? value : null);
          if (next === active) return;
          if (hasUnsavedChanges) {
            // El panel se desmonta al cambiar, así que hay que frenarlo antes.
            eventDetails.cancel();
            setPendingTab({ tab: next });
            return;
          }
          goToTab(next);
        }}
        className="w-full gap-0"
      >
        {/* El checklist va a la izquierda del contenido de cada pestaña, como helper vertical,
            alineado con la fila de tabs igual que en la ficha de reserva. */}
        <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-[280px_1fr]">
          {/* top-20 = header sticky (h-14) + el mismo aire que el contenido. */}
          <aside className="lg:sticky lg:top-20">
            <TourBookingReadiness
              tour={tour}
              activeTab={active}
              activeSubtab={searchParams.get("subtab") ?? "costs"}
              onNavigateToTab={goToTabGuarded}
            />
          </aside>

          <div className="min-w-0">
            <TabsList
              variant="line"
              className="h-auto w-full justify-start gap-0 overflow-x-auto"
            >
              {TABS.map((tab) => (
                <TabsTrigger
                  key={tab.value}
                  value={tab.value}
                  className="shrink-0 px-3"
                >
                  {tab.label}
                </TabsTrigger>
              ))}
            </TabsList>

            <TabsContent value="details" className="pt-6">
              <TourForm mode={canUpdate ? "edit" : "view"} tour={tour} />
            </TabsContent>
            <TabsContent value="itinerary" className="pt-6">
              <ItinerariesTab tourId={tour.id} days={Number(tour.days)} />
            </TabsContent>
            <TabsContent value="gallery" className="pt-6">
              <ImagesTab tourId={tour.id} />
            </TabsContent>
            <TabsContent value="services" className="pt-6">
              <TourServicesTab tourId={tour.id} />
            </TabsContent>
            <TabsContent value="recommendations" className="pt-6">
              <TourRecommendationsTab tourId={tour.id} />
            </TabsContent>
            {/* Tarifario y costos son dos cosas distintas, así que se
                separan en sub-pestañas en vez de apilar bandas como hacía el
                tarifario plano anterior. */}
            <TabsContent value="rates" className="pt-6">
              <TourPricingTabs tourId={tour.id} canEditTour={canUpdate} />
            </TabsContent>
          </div>
        </div>
      </Tabs>

      <ConfirmDialog
        open={pendingTab !== null}
        onOpenChange={(open) => {
          if (!open) setPendingTab(null);
        }}
        title="¿Descartar cambios?"
        description="Tienes cambios sin guardar en esta pestaña. Si cambias de pestaña ahora, se pierden."
        confirmLabel="Descartar y cambiar"
        cancelLabel="Seguir editando"
        destructive
        onConfirm={() => {
          const target = pendingTab;
          setPendingTab(null);
          clearAll();
          if (target) goToTab(target.tab, target.subtab);
        }}
      />
    </>
  );
}
