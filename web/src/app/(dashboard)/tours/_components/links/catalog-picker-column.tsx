"use client";

import {
  ArrowLeftRightIcon,
  PlusIcon,
  SearchIcon,
  SparklesIcon,
  XIcon,
} from "lucide-react";
import { type ReactNode, useState } from "react";
import { useDebouncedCallback } from "use-debounce";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";

import {
  type CatalogKind,
  useCatalogCreate,
  useCatalogSearch,
} from "../../_hooks/use-catalog-search";
import { type PickerItem, pickerDisplayName } from "../../_types/tour-link";

type CatalogPickerColumnProps = {
  title: string;
  description?: string;
  /** Contra qué catálogo maestro busca esta columna. */
  catalog: CatalogKind;
  items: PickerItem[];
  /**
   * Todo lo ya elegido en la pantalla, no sólo en esta columna: la API rechaza
   * con 400 el mismo servicio en las dos columnas.
   */
  excludeIds: string[];
  emptyLabel: string;
  searchPlaceholder: string;
  disabled?: boolean;
  /** Sin el permiso {Catalog}:Create no se ofrece "Crear …", aunque haya cero resultados. */
  canCreate?: boolean;
  /** Si falta, la columna no muestra la flecha (recomendaciones es una sola lista). */
  moveLabel?: string;
  onMove?: (id: string) => void;
  onAdd: (item: PickerItem) => void;
  onRemove: (id: string) => void;
  /** Controles extra por fila (reordenar, marcar opcional…). Opcional. */
  renderActions?: (item: PickerItem) => ReactNode;
};

export function CatalogPickerColumn({
  title,
  description,
  catalog,
  items,
  excludeIds,
  emptyLabel,
  searchPlaceholder,
  disabled = false,
  canCreate = false,
  moveLabel,
  onMove,
  onAdd,
  onRemove,
  renderActions,
}: CatalogPickerColumnProps) {
  const [input, setInput] = useState("");
  const [search, setSearch] = useState("");
  const debouncedSetSearch = useDebouncedCallback(setSearch, 350);

  const results = useCatalogSearch(catalog, search, excludeIds, !disabled);
  const { createAsync, isPending: isCreating } = useCatalogCreate(catalog);

  const trimmedInput = input.trim();
  const canOfferCreate =
    canCreate &&
    !disabled &&
    trimmedInput.length > 0 &&
    !results.isFetching &&
    !results.isError &&
    results.items.length === 0;

  /**
   * Limpia búsqueda tras agregar (creado o existente): si no, el término
   * escrito sigue ahí, el ítem recién agregado pasa a excludeIds, la
   * búsqueda da 0 resultados con ese texto y aparece "Crear «X»" para algo
   * que ya existe y ya está agregado — ofreciendo crear un duplicado real.
   */
  function handleAdd(item: PickerItem) {
    onAdd(item);
    setInput("");
    setSearch("");
  }

  async function handleCreate() {
    if (!trimmedInput) return;
    const created = await createAsync(trimmedInput);
    handleAdd(created);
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
          {items.map((item) => {
            const name = pickerDisplayName(item);
            return (
              <li
                key={item.id}
                className="flex items-center gap-1 rounded-lg border px-3 py-2"
              >
                <span
                  className={cn(
                    "min-w-0 flex-1 truncate text-sm",
                    name ? null : "text-muted-foreground italic",
                  )}
                >
                  {name ?? "Sin nombre"}
                </span>
                {renderActions ? renderActions(item) : null}
                {onMove && moveLabel ? (
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon-sm"
                    disabled={disabled}
                    title={moveLabel}
                    aria-label={`${moveLabel}: ${name ?? "sin nombre"}`}
                    onClick={() => onMove(item.id)}
                  >
                    <ArrowLeftRightIcon />
                  </Button>
                ) : null}
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-sm"
                  disabled={disabled}
                  title="Quitar"
                  aria-label={`Quitar ${name ?? "sin nombre"}`}
                  onClick={() => onRemove(item.id)}
                >
                  <XIcon />
                </Button>
              </li>
            );
          })}
        </ul>
      )}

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
              // Esta columna puede vivir dentro de un <form> más grande (p. ej.
              // el formulario del tour): Enter acá no dispara nada propio, así
              // que hay que frenarlo para que no envíe ese form por accidente.
              if (event.key === "Enter") event.preventDefault();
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
        !canOfferCreate ? (
          <p className="px-1 text-xs text-muted-foreground">
            {trimmedInput
              ? "No hay resultados para agregar."
              : "Escribe para buscar o agregar un ítem nuevo."}
          </p>
        ) : null}

        {canOfferCreate ? (
          <button
            type="button"
            disabled={isCreating}
            onClick={() => void handleCreate()}
            className="flex w-full items-center gap-2 rounded-lg border border-dashed border-primary/40 px-3 py-2 text-left text-sm text-primary hover:bg-primary/5 disabled:pointer-events-none disabled:opacity-50"
          >
            {isCreating ? (
              <Spinner className="size-4 shrink-0" />
            ) : (
              <SparklesIcon className="size-4 shrink-0" />
            )}
            <span className="min-w-0 flex-1 truncate">
              Crear «{trimmedInput}»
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
                    disabled={disabled}
                    onClick={() => handleAdd(item)}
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
    </div>
  );
}
