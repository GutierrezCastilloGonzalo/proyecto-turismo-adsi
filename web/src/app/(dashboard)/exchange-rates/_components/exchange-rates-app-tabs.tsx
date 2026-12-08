"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";

import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import { EXCHANGE_RATES_TABS_HELP } from "@/lib/help/content/exchange-rates";
import { useHelpTabs } from "@/lib/help/help-tabs-context";
import { cn } from "@/lib/utils";
import { exchangeRatePermissions } from "../_constants/exchange-rate-permissions";
import { currencyPermissions } from "../currencies/_constants/currency-permissions";

export function ExchangeRatesAppTabs() {
  const pathname = usePathname();
  const { canAccessPermission } = useAuthorization();
  const canViewExchangeRates = canAccessPermission(
    exchangeRatePermissions.view.resource,
    exchangeRatePermissions.view.action,
  );
  const canViewCurrencies = canAccessPermission(
    currencyPermissions.view.resource,
    currencyPermissions.view.action,
  );

  const tabs = [
    canViewExchangeRates
      ? { value: "rates", label: "Tipos de Cambio", href: "/exchange-rates" }
      : null,
    canViewCurrencies
      ? {
          value: "currencies",
          label: "Monedas",
          href: "/exchange-rates/currencies",
        }
      : null,
  ].filter((tab): tab is NonNullable<typeof tab> => tab !== null);

  const active = pathname.startsWith("/exchange-rates/currencies")
    ? "currencies"
    : "rates";

  useHelpTabs({
    id: "exchange-rates",
    title: "Secciones de Tipos de cambio",
    level: 0,
    // Si la barra no se dibuja, la guía tampoco la muestra.
    tabs: tabs.length < 2 ? [] : tabs,
    active,
    help: EXCHANGE_RATES_TABS_HELP,
  });

  if (tabs.length < 2) return null;

  return (
    <Tabs value={active} className="w-full gap-0">
      <TabsList variant="line" className="h-auto w-full justify-start gap-0">
        {tabs.map((tab) => (
          <TabsTrigger
            key={tab.value}
            value={tab.value}
            nativeButton={false}
            render={<Link href={tab.href} prefetch={false} />}
            className={cn("px-3")}
          >
            {tab.label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
