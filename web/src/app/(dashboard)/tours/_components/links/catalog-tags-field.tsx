"use client";

import { Loader2Icon, SparklesIcon } from "lucide-react";
import { useMemo } from "react";

import {
  EntitySearchField,
  type EntitySearchItem,
} from "@/components/common/entity-search-field";

import { useCatalogCreate } from "../../_hooks/use-catalog-search";
import {
  type ClassificationCatalogKind,
  useClassificationSearch,
} from "../../_hooks/use-classification-search";
import type { PickerItem } from "../../_types/tour-link";

type CatalogTagsFieldProps = {
  /** Contra qué catálogo maestro busca este campo. */
  catalog: ClassificationCatalogKind;
  /** Nombre accesible del campo (ej. "Categorías"): pasa a la label del picker. */
  fieldLabel: string;
  items: PickerItem[];
  disabled?: boolean;
  /** Sin el permiso {Catalog}:Create no se ofrece "Crear …", aunque haya cero resultados. */
  canCreate?: boolean;
  placeholder?: string;
  onAdd: (item: PickerItem) => void;
  onRemove: (id: string) => void;
};

/**
 * Selector múltiple estilo tags sobre `EntitySearchField` (new-async-picker,
 * opción B: combobox/tags con `useInfiniteQuery`) — mismo catálogo/búsqueda
 * que `CatalogPickerColumn`, pero compacto e inline, y con scroll infinito en
 * vez del tope de 20 resultados de la primera implementación.
 */
export function CatalogTagsField({
  catalog,
  fieldLabel,
  items,
  disabled = false,
  canCreate = false,
  placeholder = "Buscar o crear…",
  onAdd,
  onRemove,
}: CatalogTagsFieldProps) {
  const search = useClassificationSearch(catalog, { enabled: !disabled });
  const { createAsync, isPending: isCreating } = useCatalogCreate(catalog);

  const selectedIds = useMemo(() => new Set(items.map((i) => i.id)), [items]);
  const selectedAsItems = useMemo<EntitySearchItem[]>(
    () =>
      items.map((item) => ({ id: item.id, label: item.name ?? "Sin nombre" })),
    [items],
  );
  const newSearchResults = useMemo<EntitySearchItem[]>(
    () =>
      search.allItems
        .filter((item) => !selectedIds.has(item.id))
        .map((item) => ({ id: item.id, label: item.name ?? "Sin nombre" })),
    [search.allItems, selectedIds],
  );
  /**
   * `EntitySearchField` resuelve la etiqueta de cada pill buscándola dentro de
   * `allItems`: si sólo mandara los resultados de la búsqueda activa, un tag ya
   * elegido perdería su nombre en cuanto el usuario busque otra cosa. Por eso
   * los ya seleccionados van siempre incluidos, además de los resultados nuevos.
   */
  const allItems = useMemo<EntitySearchItem[]>(
    () => [...selectedAsItems, ...newSearchResults],
    [selectedAsItems, newSearchResults],
  );

  const trimmed = search.search.trim();
  const normalized = trimmed.toLocaleLowerCase("es");
  /**
   * Ya elegido en este mismo campo: si no se chequea contra `items` (no sólo
   * contra los resultados ya filtrados), escribir el mismo nombre dos veces
   * ofrece "Crear" de nuevo y crea un duplicado real en el catálogo.
   */
  const matchesSelected = items.some(
    (item) => (item.name ?? "").trim().toLocaleLowerCase("es") === normalized,
  );
  const canOfferCreate =
    canCreate &&
    !disabled &&
    trimmed.length > 0 &&
    !matchesSelected &&
    !search.isLoading &&
    !search.isError &&
    newSearchResults.length === 0;

  async function handleCreate() {
    if (!trimmed || matchesSelected) return;
    const created = await createAsync(trimmed);
    onAdd(created);
    search.handleSearchChange("");
  }

  return (
    <EntitySearchField<EntitySearchItem>
      multiple
      values={items.map((item) => item.id)}
      onValuesChange={(nextItems) => {
        const nextIds = new Set(nextItems.map((item) => item.id));
        const prevIds = selectedIds;

        for (const item of nextItems) {
          if (!prevIds.has(item.id)) onAdd({ id: item.id, name: item.label });
        }
        for (const id of prevIds) {
          if (!nextIds.has(id)) onRemove(id);
        }
      }}
      allItems={allItems}
      handleSearchChange={search.handleSearchChange}
      handleLoadMore={search.handleLoadMore}
      isLoading={search.isLoading}
      isError={search.isError}
      refetch={search.refetch}
      label={fieldLabel}
      placeholder={items.length === 0 ? placeholder : "Agregar más…"}
      searchPlaceholder={placeholder}
      emptyMessage={
        matchesSelected
          ? "Ya lo agregaste."
          : trimmed
            ? "Sin resultados."
            : "Escribe para buscar…"
      }
      disabled={disabled}
      notFoundAction={
        canOfferCreate ? (
          <button
            type="button"
            disabled={isCreating}
            onClick={() => void handleCreate()}
            className="flex w-full items-center gap-2 rounded-lg px-2 py-1.5 text-left text-sm text-primary hover:bg-primary/5 disabled:pointer-events-none disabled:opacity-50"
          >
            {isCreating ? (
              <Loader2Icon className="size-4 shrink-0 animate-spin" />
            ) : (
              <SparklesIcon className="size-4 shrink-0" />
            )}
            <span className="min-w-0 flex-1 truncate">Crear «{trimmed}»</span>
          </button>
        ) : undefined
      }
    />
  );
}
