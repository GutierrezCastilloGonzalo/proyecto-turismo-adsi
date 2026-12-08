"use client";

import { RefreshCwIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { exchangeRatePermissions } from "../_constants/exchange-rate-permissions";
import { ExchangeRateLatestBanner } from "./exchange-rate-latest-banner";
import { ExchangeRateSyncDialog } from "./sync/exchange-rate-sync-dialog";
import { ExchangeRateSyncHistory } from "./sync/exchange-rate-sync-history";
import { ExchangeRatesDataTable } from "./table/exchange-rates-data-table";

export function ExchangeRatesPageContent() {
  const { canAccessPermission } = useAuthorization();
  const canSync = canAccessPermission(
    exchangeRatePermissions.sync.resource,
    exchangeRatePermissions.sync.action,
  );
  const [syncOpen, setSyncOpen] = useState(false);

  return (
    <div className="space-y-6">
      <ExchangeRateLatestBanner />
      <ExchangeRatesDataTable
        extraToolbarAction={
          canSync ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setSyncOpen(true)}
            >
              <RefreshCwIcon data-icon="inline-start" />
              Sincronizar BCRP
            </Button>
          ) : null
        }
      />

      {canSync ? <ExchangeRateSyncHistory /> : null}
      <ExchangeRateSyncDialog open={syncOpen} onOpenChange={setSyncOpen} />
    </div>
  );
}
