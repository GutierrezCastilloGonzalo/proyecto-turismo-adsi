"use client";

import {
  ArchiveIcon,
  EyeIcon,
  MoreHorizontalIcon,
  PencilIcon,
  RotateCcwIcon,
  Trash2Icon,
} from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { useIntentPrefetch } from "@/components/query/use-intent-prefetch";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { useAuthorization } from "@/hooks/use-authorization";
import type { components } from "@/lib/api-types";

import { exchangeRatePermissions } from "../../_constants/exchange-rate-permissions";
import { ActivateExchangeRateDialog } from "../activate-exchange-rate-dialog";
import { DeactivateExchangeRateDialog } from "../deactivate-exchange-rate-dialog";
import { DeleteExchangeRateDialog } from "../delete-exchange-rate-dialog";

type ExchangeRateItem = components["schemas"]["ExchangeRateResponse"];

type ExchangeRatesTableActionsProps = {
  item: ExchangeRateItem;
};

export function ExchangeRatesTableActions({
  item,
}: ExchangeRatesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    exchangeRatePermissions.update.resource,
    exchangeRatePermissions.update.action,
  );
  const canArchive = canAccessPermission(
    exchangeRatePermissions.archive.resource,
    exchangeRatePermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    exchangeRatePermissions.delete.resource,
    exchangeRatePermissions.delete.action,
  );
  const canView = canAccessPermission(
    exchangeRatePermissions.view.resource,
    exchangeRatePermissions.view.action,
  );

  const [deactivateOpen, setDeactivateOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/exchange-rates/${item.id}`;

  function handlePrefetch() {
    prefetch.exchangeRate(item.id);
  }

  if (!hasMutations && !canView) {
    return null;
  }

  if (!hasMutations) {
    return (
      <Button
        variant="ghost"
        size="icon-sm"
        nativeButton={false}
        render={<Link href={detailHref} />}
        aria-label={`Ver cotización ${item.baseCurrency}/${item.targetCurrency}`}
        onClick={(event) => event.stopPropagation()}
        onMouseEnter={handlePrefetch}
        onFocus={handlePrefetch}
      >
        <EyeIcon />
      </Button>
    );
  }

  return (
    <>
      <DropdownMenu>
        <DropdownMenuTrigger
          onClick={(event) => event.stopPropagation()}
          render={
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={`Acciones para cotización ${item.baseCurrency}/${item.targetCurrency}`}
            />
          }
        >
          <MoreHorizontalIcon />
        </DropdownMenuTrigger>
        <DropdownMenuContent
          align="end"
          className="w-44"
          onClick={(event) => event.stopPropagation()}
        >
          <DropdownMenuGroup>
            <DropdownMenuLabel>Acciones</DropdownMenuLabel>
            {canView || canUpdate ? (
              <DropdownMenuItem
                render={<Link href={detailHref} />}
                onMouseEnter={handlePrefetch}
                onFocus={handlePrefetch}
              >
                {canUpdate ? <PencilIcon /> : <EyeIcon />}
                {canUpdate ? "Editar" : "Ver"}
              </DropdownMenuItem>
            ) : null}
            {canArchive && item.isActive ? (
              <DropdownMenuItem onClick={() => setDeactivateOpen(true)}>
                <ArchiveIcon />
                Desactivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !item.isActive ? (
              <DropdownMenuItem onClick={() => setActivateOpen(true)}>
                <RotateCcwIcon />
                Reactivar
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuGroup>
          {canDelete ? (
            <>
              <DropdownMenuSeparator />
              <DropdownMenuGroup>
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => setDeleteOpen(true)}
                >
                  <Trash2Icon />
                  Eliminar
                </DropdownMenuItem>
              </DropdownMenuGroup>
            </>
          ) : null}
        </DropdownMenuContent>
      </DropdownMenu>

      <DeactivateExchangeRateDialog
        item={item}
        open={deactivateOpen}
        onOpenChange={setDeactivateOpen}
      />
      <ActivateExchangeRateDialog
        item={item}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteExchangeRateDialog
        item={item}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
