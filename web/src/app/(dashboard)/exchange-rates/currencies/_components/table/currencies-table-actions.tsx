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

import { currencyPermissions } from "../../_constants/currency-permissions";
import type { CurrencyResponse } from "../../_types/currency";
import { ActivateCurrencyDialog } from "../activate-currency-dialog";
import { ArchiveCurrencyDialog } from "../archive-currency-dialog";
import { DeleteCurrencyDialog } from "../delete-currency-dialog";

type CurrenciesTableActionsProps = {
  currency: CurrencyResponse;
};

export function CurrenciesTableActions({
  currency,
}: CurrenciesTableActionsProps) {
  const { canAccessPermission } = useAuthorization();
  const prefetch = useIntentPrefetch();

  const canUpdate = canAccessPermission(
    currencyPermissions.update.resource,
    currencyPermissions.update.action,
  );
  const canArchive = canAccessPermission(
    currencyPermissions.archive.resource,
    currencyPermissions.archive.action,
  );
  const canDelete = canAccessPermission(
    currencyPermissions.delete.resource,
    currencyPermissions.delete.action,
  );
  const canView = canAccessPermission(
    currencyPermissions.view.resource,
    currencyPermissions.view.action,
  );

  const [archiveOpen, setArchiveOpen] = useState(false);
  const [activateOpen, setActivateOpen] = useState(false);
  const [deleteOpen, setDeleteOpen] = useState(false);

  const hasMutations = canUpdate || canArchive || canDelete;
  const detailHref = `/exchange-rates/currencies/${currency.id}`;

  function handlePrefetch() {
    prefetch.currency(currency.id);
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
        aria-label={`Ver ${currency.code}`}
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
              aria-label={`Acciones de ${currency.code}`}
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
            {canArchive && currency.isActive ? (
              <DropdownMenuItem onClick={() => setArchiveOpen(true)}>
                <ArchiveIcon />
                Archivar
              </DropdownMenuItem>
            ) : null}
            {canArchive && !currency.isActive ? (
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

      <ArchiveCurrencyDialog
        currency={currency}
        open={archiveOpen}
        onOpenChange={setArchiveOpen}
      />
      <ActivateCurrencyDialog
        currency={currency}
        open={activateOpen}
        onOpenChange={setActivateOpen}
      />
      <DeleteCurrencyDialog
        currency={currency}
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
      />
    </>
  );
}
