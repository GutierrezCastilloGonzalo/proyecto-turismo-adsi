"use client";

import { ChevronDownIcon, ChevronUpIcon } from "lucide-react";
import { useMemo, useState } from "react";

import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import { Switch } from "@/components/ui/switch";
import { useAuthorization } from "@/hooks/use-authorization";

import { servicePermissions } from "../../../services/_constants/service-permissions";
import { tourPermissions } from "../../_constants/tour-permissions";
import {
  useSetTourServices,
  useTourServices,
} from "../../_hooks/use-tour-services";
import type { PickerItem, TourServiceResponse } from "../../_types/tour-link";
import { useRegisterUnsavedChanges } from "../unsaved-changes-guard";
import { CatalogPickerColumn } from "./catalog-picker-column";

type TourServicesTabProps = {
  tourId: string;
};

/** Firma estable del conjunto, para comparar pantalla contra servidor. */
function servicesKey(items: TourServiceResponse[]): string {
  return items
    .map(
      (item) =>
        `${item.serviceId}:${item.isIncluded}:${item.sortOrder}:${item.isOptional}`,
    )
    .sort()
    .join("|");
}

export function TourServicesTab({ tourId }: TourServicesTabProps) {
  const { canAccessPermission } = useAuthorization();
  const canView = canAccessPermission(
    tourPermissions.view.resource,
    tourPermissions.view.action,
  );
  const canUpdate = canAccessPermission(
    tourPermissions.update.resource,
    tourPermissions.update.action,
  );
  const canCreateService = canAccessPermission(
    servicePermissions.create.resource,
    servicePermissions.create.action,
  );

  const { data, isLoading, isError, refetch } = useTourServices(
    tourId,
    canView,
  );
  const { setServices, isPending } = useSetTourServices(tourId);

  /** null = no se tocó nada todavía y se muestra tal cual vino del servidor. */
  const [draft, setDraft] = useState<TourServiceResponse[] | null>(null);

  const serverItems = useMemo(() => data ?? [], [data]);
  const items = draft ?? serverItems;

  const isDirty =
    draft !== null && servicesKey(draft) !== servicesKey(serverItems);

  const changeCount = useMemo(() => {
    const key = (i: TourServiceResponse) =>
      `${i.isIncluded}:${i.sortOrder}:${i.isOptional}`;
    const before = new Map(
      serverItems.map((item) => [item.serviceId, key(item)]),
    );
    const after = new Map(items.map((item) => [item.serviceId, key(item)]));
    let count = 0;
    for (const [id, k] of after) {
      if (!before.has(id) || before.get(id) !== k) count += 1;
    }
    for (const id of before.keys()) {
      if (!after.has(id)) count += 1;
    }
    return count;
  }, [serverItems, items]);

  useRegisterUnsavedChanges("servicios", isDirty);

  if (!canView) return null;

  if (isLoading) {
    return (
      <div className="flex items-center justify-center py-16">
        <Spinner className="size-6" />
      </div>
    );
  }

  if (isError) {
    return (
      <div className="rounded-xl border border-dashed p-8 text-center">
        <p className="text-sm text-muted-foreground">
          No se pudieron cargar los servicios.
        </p>
        <Button
          type="button"
          variant="outline"
          className="mt-3"
          onClick={() => {
            void refetch();
          }}
        >
          Reintentar
        </Button>
      </div>
    );
  }

  const included = items.filter((item) => item.isIncluded);
  const excluded = items.filter((item) => !item.isIncluded);
  const excludeIds = items.map((item) => item.serviceId);

  function add(item: PickerItem, isIncluded: boolean) {
    const maxOrder = items.reduce(
      (m, i) => Math.max(m, Number(i.sortOrder) || 0),
      -1,
    );
    setDraft([
      ...items,
      {
        serviceId: item.id,
        name: item.name,
        isIncluded,
        sortOrder: maxOrder + 1,
        isOptional: false,
      },
    ]);
  }

  function remove(serviceId: string) {
    setDraft(items.filter((item) => item.serviceId !== serviceId));
  }

  function move(serviceId: string) {
    setDraft(
      items.map((item) =>
        item.serviceId === serviceId
          ? { ...item, isIncluded: !item.isIncluded }
          : item,
      ),
    );
  }

  /** Sube/baja dentro de su columna (misma isIncluded), intercambiando el orden. */
  function reorder(serviceId: string, delta: -1 | 1) {
    const column = items.filter(
      (i) =>
        i.isIncluded ===
        items.find((x) => x.serviceId === serviceId)?.isIncluded,
    );
    const pos = column.findIndex((i) => i.serviceId === serviceId);
    const other = column[pos + delta];
    if (pos < 0 || !other) return;
    const orderById = new Map(items.map((i) => [i.serviceId, i.sortOrder]));
    orderById.set(serviceId, other.sortOrder);
    orderById.set(other.serviceId, column[pos].sortOrder);
    setDraft(
      [...items]
        .map((i) => ({ ...i, sortOrder: orderById.get(i.serviceId) ?? 0 }))
        .sort((a, b) => Number(a.sortOrder) - Number(b.sortOrder)),
    );
  }

  function toggleOptional(serviceId: string) {
    setDraft(
      items.map((item) =>
        item.serviceId === serviceId
          ? { ...item, isOptional: !item.isOptional }
          : item,
      ),
    );
  }

  function save() {
    setServices(
      {
        params: { path: { tourId } },
        body: {
          services: items.map((item, index) => ({
            serviceId: item.serviceId,
            isIncluded: item.isIncluded,
            sortOrder: item.sortOrder ?? index,
            isOptional: item.isOptional ?? false,
          })),
        },
      },
      {
        // Volver a null deja mandar la respuesta del GET, con los nombres resueltos.
        onSuccess: () => setDraft(null),
      },
    );
  }

  const disabled = !canUpdate || isPending;

  return (
    <div className="space-y-4">
      <div className="grid gap-4 lg:grid-cols-2">
        <CatalogPickerColumn
          title="Incluye"
          description="Lo que el precio del tour cubre. Orden y opcional se guardan con el conjunto."
          catalog="services"
          items={included.map((item) => ({
            id: item.serviceId,
            name: item.name,
          }))}
          excludeIds={excludeIds}
          emptyLabel="Todavía no hay servicios incluidos."
          searchPlaceholder="Buscar un servicio para incluir…"
          disabled={disabled}
          canCreate={canCreateService}
          moveLabel="Mover a No incluye"
          onMove={move}
          onAdd={(item) => add(item, true)}
          onRemove={remove}
          renderActions={(row) => {
            const full = included.find((i) => i.serviceId === row.id);
            if (!full) return null;
            return (
              <span className="flex items-center gap-0.5">
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  disabled={disabled}
                  title="Subir"
                  aria-label={`Subir ${full.name ?? "servicio"}`}
                  onClick={() => reorder(full.serviceId, -1)}
                >
                  <ChevronUpIcon className="size-4" />
                </Button>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  disabled={disabled}
                  title="Bajar"
                  aria-label={`Bajar ${full.name ?? "servicio"}`}
                  onClick={() => reorder(full.serviceId, 1)}
                >
                  <ChevronDownIcon className="size-4" />
                </Button>
                <span
                  className="flex items-center gap-1 pl-1"
                  title="El asesor puede retirarlo en venta (con recálculo)"
                >
                  <Switch
                    checked={full.isOptional}
                    disabled={disabled}
                    aria-label={`Opcional: ${full.name ?? "servicio"}`}
                    onCheckedChange={() => toggleOptional(full.serviceId)}
                  />
                  <span className="text-[11px] text-muted-foreground">
                    Opc.
                  </span>
                </span>
              </span>
            );
          }}
        />

        <CatalogPickerColumn
          title="No incluye"
          description="Lo que queda por fuera y conviene aclarar."
          catalog="services"
          items={excluded.map((item) => ({
            id: item.serviceId,
            name: item.name,
          }))}
          excludeIds={excludeIds}
          emptyLabel="Todavía no hay servicios excluidos."
          searchPlaceholder="Buscar un servicio para excluir…"
          disabled={disabled}
          canCreate={canCreateService}
          moveLabel="Mover a Incluye"
          onMove={move}
          onAdd={(item) => add(item, false)}
          onRemove={remove}
        />
      </div>

      {isDirty ? (
        <div className="flex flex-wrap items-center gap-2 rounded-2xl border border-brand-border bg-card px-5 py-4">
          <p className="text-sm text-muted-foreground">
            {changeCount === 1
              ? "1 cambio sin guardar"
              : `${changeCount} cambios sin guardar`}
          </p>
          <div className="flex flex-wrap gap-2 sm:ml-auto">
            <Button
              type="button"
              variant="outline"
              disabled={isPending}
              onClick={() => setDraft(null)}
            >
              Descartar
            </Button>
            <Button type="button" disabled={disabled} onClick={save}>
              Guardar
            </Button>
          </div>
        </div>
      ) : null}
    </div>
  );
}
