"use client";

import { InboxIcon, SearchIcon } from "lucide-react";
import type { RefObject } from "react";

import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";

import type {
  EmailDeliveryListItem,
  EmailDeliveryQueryState,
} from "../../_types/email-deliveries.types";
import {
  EMAIL_DELIVERY_BUCKETS,
  getBucketLabel,
  groupEmailDeliveriesByTime,
} from "../../_utils/email-deliveries";
import { EmailDeliveryListItem as DeliveryRow } from "./email-delivery-list-item";

type Props = {
  state: EmailDeliveryQueryState;
  items: EmailDeliveryListItem[];
  isLoading: boolean;
  isError: boolean;
  isFetchingNextPage: boolean;
  totalCount: number;
  canRetry: boolean;
  sentinelRef: RefObject<HTMLDivElement | null>;
  onSearchChange: (value: string) => void;
  onOpen: (id: string) => void;
  onRetry: (id: string) => void;
};

export function EmailDeliveriesList({
  state,
  items,
  isLoading,
  isError,
  isFetchingNextPage,
  totalCount,
  canRetry,
  sentinelRef,
  onSearchChange,
  onOpen,
  onRetry,
}: Props) {
  const groups = groupEmailDeliveriesByTime(items, (item) => item.createdAt);

  return (
    <section className="min-w-0 overflow-hidden rounded-xl border bg-card">
      <div className="flex flex-col gap-3 border-b px-4 py-3 sm:flex-row sm:items-center">
        <div className="relative min-w-0 flex-1 sm:max-w-md">
          <SearchIcon
            className="absolute left-2.5 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
            aria-hidden="true"
          />
          <Input
            value={state.search ?? ""}
            placeholder="Buscar por ID de entrega o reserva"
            aria-label="Buscar por ID de entrega o reserva"
            className="h-9 pl-9"
            onChange={(event) => onSearchChange(event.target.value)}
          />
        </div>
        <p className="text-xs text-muted-foreground sm:ml-auto">
          {items.length}
          {totalCount > items.length ? ` de ${totalCount}` : ""} entrega
          {items.length === 1 ? "" : "s"}
        </p>
      </div>

      {isLoading ? <LoadingState /> : null}
      {!isLoading && isError ? <ErrorState /> : null}
      {!isLoading && !isError && items.length === 0 ? (
        <EmptyState state={state} />
      ) : null}

      {!isLoading && !isError && items.length > 0 ? (
        <div>
          {EMAIL_DELIVERY_BUCKETS.map((bucket) => {
            const group = groups.get(bucket);
            if (!group?.length) return null;

            return (
              <div key={bucket}>
                <div className="flex items-center gap-2 bg-muted/30 px-4 pb-1.5 pt-2.5 text-[10.5px] font-semibold uppercase tracking-wider text-muted-foreground">
                  {getBucketLabel(bucket)}
                  <span className="font-mono font-normal">{group.length}</span>
                  <div className="h-px flex-1 bg-border" />
                </div>
                {group.map((delivery) => (
                  <DeliveryRow
                    key={delivery.id}
                    delivery={delivery}
                    canRetry={canRetry}
                    selected={state.delivery === delivery.id}
                    onOpen={onOpen}
                    onRetry={onRetry}
                  />
                ))}
              </div>
            );
          })}
          <div ref={sentinelRef} className="h-1" aria-hidden="true" />
          {isFetchingNextPage ? (
            <div className="flex justify-center py-4">
              <Spinner className="size-5" />
            </div>
          ) : null}
        </div>
      ) : null}
    </section>
  );
}

function LoadingState() {
  return (
    <div
      className="space-y-px"
      role="status"
      aria-label="Cargando entregas"
      aria-busy="true"
    >
      {["one", "two", "three"].map((key) => (
        <div key={key} className="flex gap-3 border-b px-4 py-5 last:border-0">
          <div className="size-9 animate-pulse rounded-lg bg-muted" />
          <div className="flex-1 space-y-2">
            <div className="h-4 w-2/5 animate-pulse rounded bg-muted" />
            <div className="h-3 w-4/5 animate-pulse rounded bg-muted" />
            <div className="h-3 w-1/2 animate-pulse rounded bg-muted" />
          </div>
        </div>
      ))}
    </div>
  );
}

function EmptyState({ state }: { state: EmailDeliveryQueryState }) {
  const hasFilter = Boolean(state.search || state.type || state.view !== "all");
  return (
    <div className="px-6 py-20 text-center">
      <div className="mx-auto mb-3 flex size-11 items-center justify-center rounded-xl border bg-muted">
        <InboxIcon
          className="size-5 text-muted-foreground"
          aria-hidden="true"
        />
      </div>
      <p className="text-sm font-semibold">
        {hasFilter
          ? "No hay entregas con estos filtros"
          : "No hay entregas todavía"}
      </p>
      <p className="mx-auto mt-1 max-w-sm text-xs text-muted-foreground">
        {hasFilter
          ? "Prueba con otra vista, tipo de correo o término de búsqueda."
          : "Las entregas transaccionales aparecerán aquí cuando se procesen."}
      </p>
    </div>
  );
}

function ErrorState() {
  return (
    <div className="px-6 py-16 text-center">
      <p className="text-sm font-semibold">No se pudo cargar la bandeja</p>
      <p className="mt-1 text-xs text-muted-foreground">
        Actualiza la página o vuelve a intentarlo en unos segundos.
      </p>
    </div>
  );
}
