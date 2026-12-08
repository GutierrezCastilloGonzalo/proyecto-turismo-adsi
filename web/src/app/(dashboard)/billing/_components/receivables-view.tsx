"use client";

import { SearchIcon } from "lucide-react";
import Link from "next/link";
import { useState } from "react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Skeleton } from "@/components/ui/skeleton";
import { Switch } from "@/components/ui/switch";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import type { components } from "@/lib/api-types";

import { useReceivables } from "../_hooks/use-billing-views";
import { QueryError } from "./query-error";

type Receivable = components["schemas"]["ReceivableResponse"];

const PAGE_SIZE = 20;

export function ReceivablesView() {
  const [searchDraft, setSearchDraft] = useState("");
  const [search, setSearch] = useState("");
  const [onlyWithBalance, setOnlyWithBalance] = useState(true);
  const [page, setPage] = useState(1);

  const receivables = useReceivables({
    search,
    onlyWithBalance,
    page,
    pageSize: PAGE_SIZE,
  });

  const items = (receivables.data?.items ?? []) as Receivable[];
  const total = Number(receivables.data?.total ?? 0);
  const lastPage = Math.max(1, Math.ceil(total / PAGE_SIZE));

  // Suma de la página, no del total: el backend pagina y sumar todo exigiría otra consulta.
  const pageBalance = items.reduce((acc, x) => acc + Number(x.balance), 0);

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <form
          className="flex items-end gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            setSearch(searchDraft.trim());
            setPage(1);
          }}
        >
          <Input
            placeholder="Código de reserva o titular"
            className="w-72"
            value={searchDraft}
            onChange={(e) => setSearchDraft(e.target.value)}
          />
          <Button type="submit" variant="outline" size="sm">
            <SearchIcon className="size-4" />
            Buscar
          </Button>
        </form>

        <label className="flex items-center gap-2 text-sm">
          <Switch
            checked={onlyWithBalance}
            onCheckedChange={(checked) => {
              setOnlyWithBalance(Boolean(checked));
              setPage(1);
            }}
          />
          Sólo con saldo pendiente
        </label>

        <span className="ml-auto text-sm text-muted-foreground">
          {total} reserva{total === 1 ? "" : "s"}
        </span>
      </div>

      {receivables.isLoading ? (
        <Skeleton className="h-64 rounded-xl" />
      ) : receivables.isError ? (
        <QueryError
          error={receivables.error}
          onRetry={() => void receivables.refetch()}
        />
      ) : items.length === 0 ? (
        <p className="rounded-xl border border-dashed border-border/70 px-4 py-10 text-center text-sm text-muted-foreground">
          {onlyWithBalance
            ? "No hay reservas con saldo pendiente."
            : "Sin reservas para este filtro."}
        </p>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-border/60">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Reserva</TableHead>
                <TableHead>Cliente</TableHead>
                <TableHead>Viaje</TableHead>
                <TableHead className="text-right">Total</TableHead>
                <TableHead className="text-right">Cobrado</TableHead>
                <TableHead className="text-right">Saldo</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {items.map((item) => (
                <TableRow key={item.bookingId}>
                  <TableCell>
                    <Link
                      href={`/bookings/${item.bookingId}`}
                      className="text-sm underline underline-offset-2"
                    >
                      {item.bookingCode}
                    </Link>
                  </TableCell>
                  <TableCell className="text-sm">
                    <span className="block">{item.customerName}</span>
                    <span className="block text-xs text-muted-foreground">
                      {item.bookingName}
                    </span>
                  </TableCell>
                  <TableCell className="text-sm text-muted-foreground">
                    {item.travelDate
                      ? new Date(item.travelDate).toLocaleDateString()
                      : "Por definir"}
                  </TableCell>
                  <TableCell className="text-right text-sm">
                    {Number(item.totalAmount).toFixed(2)} {item.currency}
                  </TableCell>
                  <TableCell className="text-right text-sm text-muted-foreground">
                    {Number(item.paidAmount).toFixed(2)}
                  </TableCell>
                  <TableCell className="text-right text-sm font-semibold">
                    {Number(item.balance).toFixed(2)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </div>
      )}

      {items.length > 0 ? (
        <p className="text-right text-xs text-muted-foreground">
          Saldo de esta página: <strong>{pageBalance.toFixed(2)}</strong>{" "}
          {items[0].currency}
        </p>
      ) : null}

      {lastPage > 1 ? (
        <div className="flex items-center justify-end gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => p - 1)}
          >
            Anterior
          </Button>
          <span className="text-sm text-muted-foreground">
            {page} de {lastPage}
          </span>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={page >= lastPage}
            onClick={() => setPage((p) => p + 1)}
          >
            Siguiente
          </Button>
        </div>
      ) : null}
    </div>
  );
}
