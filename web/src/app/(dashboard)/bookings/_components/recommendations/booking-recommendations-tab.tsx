"use client";

import {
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
  type BookingRecommendationResponse,
  useBookingRecommendations,
  useCreateBookingRecommendation,
  useDeleteBookingRecommendation,
  useReorderBookingRecommendations,
  useUpdateBookingRecommendation,
} from "../../_hooks/use-booking-recommendations";
import type { BookingItemResponse } from "../../_types/booking";

type Props = {
  bookingId: string;
  items: BookingItemResponse[];
  canEdit: boolean;
};

export function BookingRecommendationsTab({
  bookingId,
  items,
  canEdit,
}: Props) {
  const { data, isLoading, isError, refetch } =
    useBookingRecommendations(bookingId);
  const { createAsync, isPending: isCreating } =
    useCreateBookingRecommendation(bookingId);
  const { updateAsync, isPending: isUpdating } =
    useUpdateBookingRecommendation(bookingId);
  const { deleteAsync, isPending: isDeleting } =
    useDeleteBookingRecommendation(bookingId);
  const { reorderAsync, isPending: isReordering } =
    useReorderBookingRecommendations(bookingId);

  const [input, setInput] = useState("");
  const [search, setSearch] = useState("");
  const debouncedSetSearch = useDebouncedCallback(setSearch, 350);

  const [editingId, setEditingId] = useState<string | null>(null);
  const [editText, setEditText] = useState("");

  const recommendations = useMemo(() => data ?? [], [data]);
  const excludeIds = useMemo(
    () =>
      recommendations
        .map((item) => item.recommendationId)
        .filter((id): id is string => Boolean(id)),
    [recommendations],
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

  const isPending = isCreating || isUpdating || isDeleting || isReordering;
  const disabled = !canEdit || isPending;

  const results = useCatalogSearch(
    "recommendations",
    search,
    excludeIds,
    canEdit && !disabled,
  );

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
          No se pudieron cargar las recomendaciones.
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

  const trimmedInput = input.trim();

  async function handleSelectCatalog(item: PickerItem) {
    const name = pickerDisplayName(item);
    if (!name) return;
    await createAsync({
      recommendationId: item.id,
      recommendationText: name,
    });
    setInput("");
    setSearch("");
  }

  async function handleCreateCustom() {
    if (!trimmedInput) return;
    await createAsync({
      recommendationText: trimmedInput,
    });
    setInput("");
    setSearch("");
  }

  function startEdit(rec: BookingRecommendationResponse) {
    setEditingId(rec.id);
    setEditText(rec.recommendationText);
  }

  function cancelEdit() {
    setEditingId(null);
  }

  async function submitEdit(rec: BookingRecommendationResponse) {
    const text = editText.trim();
    if (!text) return;
    await updateAsync(rec.id, { recommendationText: text });
    setEditingId(null);
  }

  async function reorder(index: number, delta: -1 | 1) {
    const targetIndex = index + delta;
    if (targetIndex < 0 || targetIndex >= recommendations.length) return;

    const next = [...recommendations];
    const [moved] = next.splice(index, 1);
    next.splice(targetIndex, 0, moved);

    await reorderAsync(next.map((item) => item.id));
  }

  return (
    <div className="space-y-4">
      <div className="max-w-xl">
        <div className="flex flex-col gap-4 rounded-2xl border border-brand-border bg-card p-4">
          <div className="space-y-0.5">
            <h3 className="text-sm font-medium">
              Recomendaciones{" "}
              <span className="font-normal text-muted-foreground tabular-nums">
                ({recommendations.length})
              </span>
            </h3>
            <p className="text-xs text-muted-foreground">
              Qué llevar, qué tener en cuenta antes de salir. Copiado de los
              tours cotizados; edítalo a gusto sin tocar la plantilla.
            </p>
          </div>

          {recommendations.length === 0 ? (
            <p className="rounded-lg border border-dashed px-3 py-6 text-center text-xs text-muted-foreground">
              Todavía no hay recomendaciones en esta reserva.
            </p>
          ) : (
            <ul className="flex flex-col gap-1">
              {recommendations.map((rec, index) => {
                const tourName = rec.bookingItemId
                  ? tourNameByItemId.get(rec.bookingItemId)
                  : undefined;

                if (editingId === rec.id) {
                  return (
                    <li
                      key={rec.id}
                      className="space-y-2 rounded-lg border p-3"
                    >
                      <Input
                        value={editText}
                        onChange={(event) => setEditText(event.target.value)}
                        placeholder="Texto de la recomendación"
                        disabled={disabled}
                        maxLength={500}
                        autoFocus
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
                          disabled={disabled || !editText.trim()}
                          onClick={() => void submitEdit(rec)}
                        >
                          Guardar
                        </Button>
                      </div>
                    </li>
                  );
                }

                return (
                  <li
                    key={rec.id}
                    className="flex items-center gap-1 rounded-lg border px-3 py-2"
                  >
                    <div className="min-w-0 flex-1">
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="min-w-0 truncate text-sm">
                          {rec.recommendationText}
                        </span>
                        {tourName ? (
                          <Badge variant="outline" className="font-normal">
                            {tourName}
                          </Badge>
                        ) : null}
                        {rec.isEdited ? (
                          <Badge variant="warning" className="font-normal">
                            Editado
                          </Badge>
                        ) : null}
                      </div>
                    </div>

                    {canEdit ? (
                      <span className="flex shrink-0 items-center gap-0.5">
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          disabled={disabled || index === 0}
                          title="Subir"
                          aria-label={`Subir ${rec.recommendationText}`}
                          onClick={() => void reorder(index, -1)}
                        >
                          <ChevronUpIcon className="size-4" />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          disabled={
                            disabled || index === recommendations.length - 1
                          }
                          title="Bajar"
                          aria-label={`Bajar ${rec.recommendationText}`}
                          onClick={() => void reorder(index, 1)}
                        >
                          <ChevronDownIcon className="size-4" />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          disabled={disabled}
                          title="Editar"
                          aria-label={`Editar ${rec.recommendationText}`}
                          onClick={() => startEdit(rec)}
                        >
                          <PencilIcon className="size-4" />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          disabled={disabled}
                          title="Quitar"
                          aria-label={`Quitar ${rec.recommendationText}`}
                          onClick={() => void deleteAsync(rec.id)}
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
                  placeholder="Buscar una recomendación…"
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
                  Escribe para buscar o agregar una recomendación a esta
                  reserva.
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
      </div>
    </div>
  );
}
