"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";

import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { TOUR_PRICING_TABS_HELP } from "@/lib/help/content/tours";
import { useHelpTabs } from "@/lib/help/help-tabs-context";

import { tariffPermissions } from "../../_constants/pricing-permissions";
import { TourItineraryCostsBand } from "../tour-itinerary-costs-band";
import { TariffWorkspace } from "./tariff-workspace";

export const SUB_TABS = [
  { value: "costs", label: "Costos" },
  { value: "tariff", label: "Tarifario" },
] as const;

type SubTab = (typeof SUB_TABS)[number]["value"];

type Props = {
  tourId: string;
  canEditTour: boolean;
};

/**
 * Tarifario (precio base + criterios + tabla de precios) y costos son dos cosas
 * distintas. Se separan acá dentro en vez de sumar pestañas de primer nivel a
 * la ficha del tour.
 */
export function TourPricingTabs({ tourId, canEditTour }: Props) {
  const { canAccessPermission } = useAuthorization();
  const canViewTariff = canAccessPermission(
    tariffPermissions.view.resource,
    tariffPermissions.view.action,
  );
  const canEditTariff =
    canEditTour &&
    canAccessPermission(
      tariffPermissions.update.resource,
      tariffPermissions.update.action,
    );

  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();

  const visible = SUB_TABS.filter((tab) =>
    tab.value === "tariff" ? canViewTariff : true,
  );

  // Costos es el default: se va sin ?subtab= para no ensuciar los enlaces que
  // ya existen. Un valor desconocido o no visible (ej. Tarifario sin permiso)
  // no rompe, cae a la primera pestaña visible.
  const requested = searchParams.get("subtab");
  const active =
    visible.find((tab) => tab.value === requested)?.value ?? visible[0].value;

  function goToSubTab(tab: SubTab) {
    const params = new URLSearchParams(searchParams.toString());
    if (tab === SUB_TABS[0].value) {
      params.delete("subtab");
    } else {
      params.set("subtab", tab);
    }
    const query = params.toString();
    router.replace(query ? `${pathname}?${query}` : pathname, {
      scroll: false,
    });
  }

  useHelpTabs({
    id: "tours.pricing",
    title: "Sub-pestañas de Precios",
    level: 1,
    tabs: visible,
    active,
    help: TOUR_PRICING_TABS_HELP,
  });

  return (
    <Tabs
      value={active}
      onValueChange={(value) => {
        if (typeof value !== "string") return;
        const next = visible.find((tab) => tab.value === value);
        if (next) goToSubTab(next.value);
      }}
      className="w-full gap-0"
    >
      <TabsList className="h-auto w-full justify-start gap-0 overflow-x-auto">
        {visible.map((tab) => (
          <TabsTrigger key={tab.value} value={tab.value} className="shrink-0">
            {tab.label}
          </TabsTrigger>
        ))}
      </TabsList>

      {canViewTariff ? (
        <TabsContent value="tariff" className="pt-4">
          <TariffWorkspace tourId={tourId} canEdit={canEditTariff} />
        </TabsContent>
      ) : null}

      <TabsContent value="costs" className="pt-4">
        <TourItineraryCostsBand tourId={tourId} canEditTour={canEditTour} />
      </TabsContent>
    </Tabs>
  );
}
