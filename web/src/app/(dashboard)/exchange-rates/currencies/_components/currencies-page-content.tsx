"use client";

import { RefreshCwIcon } from "lucide-react";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { useAuthorization } from "@/hooks/use-authorization";

import { currencyPermissions } from "../_constants/currency-permissions";
import { CurrencySyncDialog } from "./sync/currency-sync-dialog";
import { CurrencySyncHistory } from "./sync/currency-sync-history";
import { CurrenciesDataTable } from "./table/currencies-data-table";

export function CurrenciesPageContent() {
  const { canAccessPermission } = useAuthorization();
  const canSync = canAccessPermission(
    currencyPermissions.sync.resource,
    currencyPermissions.sync.action,
  );
  const [syncOpen, setSyncOpen] = useState(false);

  return (
    <div className="space-y-6">
      <CurrenciesDataTable
        extraToolbarAction={
          canSync ? (
            <Button
              type="button"
              variant="outline"
              onClick={() => setSyncOpen(true)}
            >
              <RefreshCwIcon data-icon="inline-start" />
              Sincronizar ISO 4217
            </Button>
          ) : null
        }
      />

      {canSync ? <CurrencySyncHistory /> : null}
      <CurrencySyncDialog open={syncOpen} onOpenChange={setSyncOpen} />
    </div>
  );
}
