"use client";

import {
  ArrowLeftRightIcon,
  ChevronDownIcon,
  ChevronUpIcon,
  PencilIcon,
  PlusIcon,
  SearchIcon,
  SparklesIcon,
  XIcon,
} from "lucide-react";
import { useMemo, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";

import { useCatalogSearch } from "../../../tours/_hooks/use-catalog-search";
import {
  type PickerItem,
  pickerDisplayName,
} from "../../../tours/_types/tour-link";
import {
  type BookingServiceResponse,
  useBookingServices,
  useCreateBookingService,
  useDeleteBookingService,
  useReorderBookingServices,
  useUpdateBookingService,
} from "../../_hooks/use-booking-services";
import type { BookingItemResponse } from "../../_types/booking";

type Props = {
  bookingId: string;
  items: BookingItemResponse[];
  canEdit: boolean;
};

export function BookingServicesTab({ bookingId, items, canEdit }: Props) {
  const { data, isLoading, isError, refetch } = useBookingServices(bookingId);
  const { createAsync, isPending: isCreating } =
    useCreateBookingService(bookingId);
  const { updateAsync, isPending: isUpdating } =
    useUpdateBookingService(bookingId);
  const { deleteAsync, isPending: isDeleting } =
    useDeleteBookingService(bookingId);
  const { reorderAsync, isPending: isReordering } =
    useReorderBookingServices(bookingId);

  const services = useMemo(() => data ?? [], [data]);
  const included = useMemo(
    () => services.filter((item) => item.isIncluded),
    [services],
  );
  const excluded = useMemo(
    () => services.filter((item) => !item.isIncluded),
    [services],
  );
  const excludeIds = useMemo(
    () =>
      services
        .map((item) => item.serviceId)
        .filter((id): id is string => Boolean(id)),
    [services],
  );

  const tourNameByItemId = useMemo(() => {
    const map = new Map<string, string>();
    for (const item of items) {
      if (item.id && item.tourName) {
        map.set(item.id, item.tourName);
      }
    }
    return map;
  }, [items]);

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

  const isPending = isCreating || isUpdating || isDeleting || isReordering;
  const disabled = !canEdit || isPending;

  async function addFromCatalog(item: PickerItem, isIncluded: boolean) {
    const name = pickerDisplayName(item);
    if (!name) return;
    await createAsync({
      serviceId: item.id,
      serviceName: name,
      isIncluded,
    });
  }

  async function addCustom(name: string, isIncluded: boolean) {
    const trimmed = name.trim();
    if (!trimmed) return;
    await createAsync({
      serviceName: trimmed,
      isIncluded,
    });
  }

  async function move(service: BookingServiceResponse) {
    await updateAsync(service.id, {
      serviceName: service.serviceName,
      notes: service.notes,
      isIncluded: !service.isIncluded,
    });
  }

  async function reorder(
    column: BookingServiceResponse[],
    index: number,
    delta: -1 | 1,
  ) {
    const targetIndex = index + delta;
    if (targetIndex < 0 || targetIndex >= column.length) return;

    const nextColumn = [...column];
    const [moved] = nextColumn.splice(index, 1);
    nextColumn.splice(targetIndex, 0, moved);

    const otherColumn = services.filter(
      (s) => s.isIncluded !== column[0]?.isIncluded,
    );
    const orderedIds = [...nextColumn, ...otherColumn].map((s) => s.id);
    await reorderAsync(orderedIds);
  }

  return (
    <div className="space-y-4">
      <div className="grid gap-4 lg:grid-cols-2">
        <BookingServicesColumn
          title="Incluye"
          description="Lo que el precio del paquete cubre. Copiado de los tours cotizados; edítalo a gusto sin tocar la plantilla."
          items={included}
          excludeIds={excludeIds}
          tourNameByItemId={tourNameByItemId}
          emptyLabel="Todavía no hay servicios incluidos."
          searchPlaceholder="Buscar un servicio para incluir…"
          moveLabel="Mover a No incluye"
          canEdit={canEdit}
          disabled={disabled}
          onAddCatalog={(item) => addFromCatalog(item, true)}
          onAddCustom={(name) => addCustom(name, true)}
          onUpdate={(service, values) =>
            updateAsync(service.id, {
              serviceName: values.serviceName,
              notes: values.notes,
              isIncluded: service.isIncluded,
            })
          }
          onMove={move}
          onRemove={(id) => deleteAsync(id)}
          onReorder={(index, delta) => reorder(included, index, delta)}
        />

        <BookingServicesColumn
          title="No incluye"
          description="Lo que queda por fuera y conviene aclarar."
          items={excluded}
          excludeIds={excludeIds}
          tourNameByItemId={tourNameByItemId}
          emptyLabel="Todavía no hay servicios excluidos."
          searchPlaceholder="Buscar un servicio para excluir…"
          moveLabel="Mover a Incluye"
          canEdit={canEdit}
          disabled={disabled}
          onAddCatalog={(item) => addFromCatalog(item, false)}
          onAddCustom={(name) => addCustom(name, false)}
          onUpdate={(service, values) =>
            updateAsync(service.id, {
              serviceName: values.serviceName,
              notes: values.notes,
              isIncluded: service.isIncluded,
            })
          }
          onMove={move}
          onRemove={(id) => deleteAsync(id)}
          onReorder={(index, delta) => reorder(excluded, index, delta)}
        />
      </div>
    </div>
  );
}

type BookingServicesColumnProps = {
  title: string;
  description?: string;
  items: BookingServiceResponse[];
  excludeIds: string[];
  tourNameByItemId: Map<string, string>;
  emptyLabel: string;
  searchPlaceholder: string;
  moveLabel: string;
  canEdit: boolean;
  disabled: boolean;
  onAddCatalog: (item: PickerItem) => Promise<unknown>;
  onAddCustom: (name: string) => Promise<unknown>;
  onUpdate: (
    service: BookingServiceResponse,
    values: { serviceName: string; notes: string | null },
  ) => Promise<unknown>;
  onMove: (service: BookingServiceResponse) => Promise<unknown>;
  onRemove: (id: string) => Promise<unknown>;
  onReorder: (index: number, delta: -1 | 1) => Promise<unknown>;
};

function BookingServicesColumn({
  title,
  description,
  items,
  excludeIds,
  tourNameByItemId,
  emptyLabel,
  searchPlaceholder,
  moveLabel,
  canEdit,
  disabled,
  onAddCatalog,
  onAddCustom,
  onUpdate,
  onMove,
  onRemove,
  onReorder,
}: BookingServicesColumnProps) {
  const [input, setInput] = useState("");
  const [search, setSearch] = useState("");
  const debouncedSetSearch = useDebouncedCallback(setSearch, 350);

  const [editingId, setEditingId] = useState<string | null>(null);
  const [editName, setEditName] = useState("");
  const [editNotes, setEditNotes] = useState("");

  const results = useCatalogSearch(
    "services",
    search,
    excludeIds,
    canEdit && !disabled,
  );

  const trimmedInput = input.trim();

  async function handleSelectCatalog(item: PickerItem) {
    await onAddCatalog(item);
    setInput("");
    setSearch("");
  }

  async function handleCreateCustom() {
    if (!trimmedInput) return;
    await onAddCustom(trimmedInput);
    setInput("");
    setSearch("");
  }

  function startEdit(service: BookingServiceResponse) {
    setEditingId(service.id);
    setEditName(service.serviceName);
    setEditNotes(service.notes ?? "");
  }

  function cancelEdit() {
    setEditingId(null);
  }

  async function submitEdit(service: BookingServiceResponse) {
    const name = editName.trim();
    if (!name) return;
    await onUpdate(service, {
      serviceName: name,
      notes: editNotes.trim() || null,
    });
    setEditingId(null);
  }

  return (
    <div className="flex flex-col gap-4 rounded-2xl border border-brand-border bg-card p-4">
      <div className="space-y-0.5">
        <h3 className="text-sm font-medium">
          {title}{" "}
          <span className="font-normal text-muted-foreground tabular-nums">
            ({items.length})
          </span>
        </h3>
        {description ? (
          <p className="text-xs text-muted-foreground">{description}</p>
        ) : null}
      </div>

      {items.length === 0 ? (
        <p className="rounded-lg border border-dashed px-3 py-6 text-center text-xs text-muted-foreground">
          {emptyLabel}
        </p>
      ) : (
        <ul className="flex flex-col gap-1">
          {items.map((service, index) => {
            const tourName = service.bookingItemId
              ? tourNameByItemId.get(service.bookingItemId)
              : undefined;

            if (editingId === service.id) {
              return (
                <li
                  key={service.id}
                  className="space-y-2 rounded-lg border p-3"
                >
                  <Input
                    value={editName}
                    onChange={(event) => setEditName(event.target.value)}
                    placeholder="Nombre del servicio"
                    disabled={disabled}
                    maxLength={200}
                    autoFocus
                  />
                  <Input
                    value={editNotes}
                    onChange={(event) => setEditNotes(event.target.value)}
                    placeholder="Nota opcional…"
                    disabled={disabled}
                    maxLength={500}
                  />
                  <div className="flex justify-end gap-2">
                    <Button
                      type="button"
                      variant="outline"
                      size="sm"
                      disabled={disabled}
                      onClick={cancelEdit}
                    >
                      Cancelar
                    </Button>
                    <Button
                      type="button"
                      size="sm"
                      disabled={disabled || !editName.trim()}
                      onClick={() => void submitEdit(service)}
                    >
                      Guardar
                    </Button>
                  </div>
                </li>
              );
            }

            return (
              <li
                key={service.id}
                className="flex items-center gap-1 rounded-lg border px-3 py-2"
              >
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-1.5">
                    <span className="min-w-0 truncate text-sm">
                      {service.serviceName}
                    </span>
                    {tourName ? (
                      <Badge variant="outline" className="font-normal">
                        {tourName}
                      </Badge>
                    ) : null}
                    {service.isEdited ? (
                      <Badge variant="warning" className="font-normal">
                        Editado
                      </Badge>
                    ) : null}
                  </div>
                  {service.notes ? (
                    <p className="truncate text-xs text-muted-foreground">
                      {service.notes}
                    </p>
                  ) : null}
                </div>

                {canEdit ? (
                  <span className="flex shrink-0 items-center gap-0.5">
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      disabled={disabled || index === 0}
                      title="Subir"
                      aria-label={`Subir ${service.serviceName}`}
                      onClick={() => void onReorder(index, -1)}
                    >
                      <ChevronUpIcon className="size-4" />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      disabled={disabled || index === items.length - 1}
                      title="Bajar"
                      aria-label={`Bajar ${service.serviceName}`}
                      onClick={() => void onReorder(index, 1)}
                    >
                      <ChevronDownIcon className="size-4" />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      disabled={disabled}
                      title="Editar"
                      aria-label={`Editar ${service.serviceName}`}
                      onClick={() => startEdit(service)}
                    >
                      <PencilIcon className="size-4" />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      disabled={disabled}
                      title={moveLabel}
                      aria-label={`${moveLabel}: ${service.serviceName}`}
                      onClick={() => void onMove(service)}
                    >
                      <ArrowLeftRightIcon />
                    </Button>
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      disabled={disabled}
                      title="Quitar"
                      aria-label={`Quitar ${service.serviceName}`}
                      onClick={() => void onRemove(service.id)}
                    >
                      <XIcon />
                    </Button>
                  </span>
                ) : null}
              </li>
            );
          })}
        </ul>
      )}

      {canEdit ? (
        <div className="space-y-2 border-t border-brand-border pt-3">
          <div className="relative">
            <SearchIcon className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
            <Input
              value={input}
              onChange={(event) => {
                setInput(event.target.value);
                debouncedSetSearch(event.target.value);
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter") {
                  event.preventDefault();
                  if (trimmedInput) void handleCreateCustom();
                }
              }}
              placeholder={searchPlaceholder}
              disabled={disabled}
              autoComplete="off"
              className="pl-9"
            />
          </div>

          {results.isLoading || results.isFetching ? (
            <div className="flex justify-center py-3">
              <Spinner className="size-4" />
            </div>
          ) : null}

          {results.isError ? (
            <p className="px-1 text-xs text-destructive">
              No se pudo cargar el catálogo.
            </p>
          ) : null}

          {!results.isFetching &&
          !results.isError &&
          results.items.length === 0 &&
          !trimmedInput ? (
            <p className="px-1 text-xs text-muted-foreground">
              Escribe para buscar o agregar un servicio a esta reserva.
            </p>
          ) : null}

          {trimmedInput ? (
            <button
              type="button"
              disabled={disabled}
              onClick={() => void handleCreateCustom()}
              className="flex w-full items-center gap-2 rounded-lg border border-dashed border-primary/40 px-3 py-2 text-left text-sm text-primary hover:bg-primary/5 disabled:pointer-events-none disabled:opacity-50"
            >
              <SparklesIcon className="size-4 shrink-0" />
              <span className="min-w-0 flex-1 truncate">
                Agregar «{trimmedInput}»
              </span>
            </button>
          ) : null}

          {results.items.length > 0 ? (
            <ul className="max-h-56 overflow-y-auto">
              {results.items.map((item) => {
                const name = pickerDisplayName(item);
                return (
                  <li key={item.id}>
                    <button
                      type="button"
                      disabled={disabled || !name}
                      onClick={() => void handleSelectCatalog(item)}
                      className="flex w-full items-center gap-2 rounded-lg px-3 py-2 text-left text-sm hover:bg-muted disabled:pointer-events-none disabled:opacity-50"
                    >
                      <PlusIcon className="size-4 shrink-0 text-muted-foreground" />
                      <span
                        className={cn(
                          "min-w-0 flex-1 truncate",
                          name ? null : "text-muted-foreground italic",
                        )}
                      >
                        {name ?? "Sin nombre"}
                      </span>
                    </button>
                  </li>
                );
              })}
            </ul>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
