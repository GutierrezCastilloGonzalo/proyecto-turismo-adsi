"use client";

import { WalletIcon } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { PageContainer } from "@/components/layout/page-container";
import { Button } from "@/components/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useAuthorization } from "@/hooks/use-authorization";
import {
  paymentHolderPermissions,
  paymentPermissions,
} from "@/lib/billing-permissions";
import { BILLING_TABS_HELP } from "@/lib/help/content/billing";
import { useHelpTabs } from "@/lib/help/help-tabs-context";

import { PaymentsInbox } from "./payments-inbox";
import { ReceivablesView } from "./receivables-view";

const TITLE = "Cuentas por cobrar";
const DESCRIPTION =
  "Qué abonos esperan verificación y qué reservas deben plata, sin tener que abrirlas una por una.";

export function BillingView() {
  const { canAccessPermission, isLoading } = useAuthorization();
  const canViewPayments = canAccessPermission(
    paymentPermissions.view.resource,
    paymentPermissions.view.action,
  );
  const canViewReceivables = canAccessPermission(
    paymentHolderPermissions.view.resource,
    paymentHolderPermissions.view.action,
  );

  // El estado inicial no puede depender de los permisos: en el primer render todavía no cargaron,
  // así que `canViewPayments` es false y la pestaña quedaba clavada en la segunda.
  const [tab, setTab] = useState<string | null>(null);
  const activeTab = tab ?? (canViewPayments ? "inbox" : "receivables");

  useHelpTabs({
    id: "billing",
    title: "Bandejas de Cobranzas",
    tabs: [
      ...(canViewPayments
        ? [{ value: "inbox" as const, label: "Por verificar" }]
        : []),
      ...(canViewReceivables
        ? [{ value: "receivables" as const, label: "Cuentas por cobrar" }]
        : []),
    ],
    active: activeTab,
    help: BILLING_TABS_HELP,
  });

  if (isLoading) {
    return (
      <PageContainer isLoading pageTitle={TITLE}>
        {null}
      </PageContainer>
    );
  }

  if (!canViewPayments && !canViewReceivables) {
    return (
      <PageContainer pageTitle={TITLE}>
        <div className="flex flex-col items-center justify-center gap-4 rounded-xl border border-dashed px-6 py-16 text-center">
          <div className="flex size-12 items-center justify-center rounded-full bg-muted">
            <WalletIcon className="size-6 text-muted-foreground" />
          </div>
          <div className="space-y-1">
            <h2 className="text-lg font-medium">Sin acceso</h2>
            <p className="max-w-sm text-sm text-muted-foreground">
              Necesitas el permiso Payment:ViewResource o
              PaymentHolder:ViewResource para ver cobranzas.
            </p>
          </div>
          <Button
            variant="outline"
            nativeButton={false}
            render={<Link href="/" />}
          >
            Volver al inicio
          </Button>
        </div>
      </PageContainer>
    );
  }

  return (
    <PageContainer pageTitle={TITLE} pageDescription={DESCRIPTION}>
      <Tabs
        value={activeTab}
        onValueChange={(value) => {
          if (typeof value === "string") setTab(value);
        }}
        className="w-full gap-0"
      >
        <TabsList
          variant="line"
          className="h-auto w-full justify-start gap-0 overflow-x-auto"
        >
          {canViewPayments ? (
            <TabsTrigger value="inbox" className="shrink-0 px-3">
              Por verificar
            </TabsTrigger>
          ) : null}
          {canViewReceivables ? (
            <TabsTrigger value="receivables" className="shrink-0 px-3">
              Cuentas por cobrar
            </TabsTrigger>
          ) : null}
        </TabsList>

        {canViewPayments ? (
          <TabsContent value="inbox" className="pt-6">
            <PaymentsInbox />
          </TabsContent>
        ) : null}
        {canViewReceivables ? (
          <TabsContent value="receivables" className="pt-6">
            <ReceivablesView />
          </TabsContent>
        ) : null}
      </Tabs>
    </PageContainer>
  );
}
