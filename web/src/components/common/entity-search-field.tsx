"use client";

import { useCallback, useMemo } from "react";

import type { Option } from "@/components/ui/autocomplete";
import GenericSearch, {
  type ComboBoxItemType,
} from "@/components/ui/generic-search";

export type EntitySearchItem = {
  id: string;
  label: string;
};

type EntitySearchFieldSingleProps<T extends EntitySearchItem> = {
  multiple?: false;
  value?: string | null;
  onValueChange: (id: string | undefined, item?: T) => void;
  values?: undefined;
  onValuesChange?: undefined;
};

type EntitySearchFieldMultipleProps<T extends EntitySearchItem> = {
  multiple: true;
  /** Ids ya elegidos, en el orden que se muestran como tags. */
  values: string[];
  onValuesChange: (items: T[]) => void;
  value?: undefined;
  onValueChange?: undefined;
};

type EntitySearchFieldProps<T extends EntitySearchItem> = (
  | EntitySearchFieldSingleProps<T>
  | EntitySearchFieldMultipleProps<T>
) & {
  allItems: T[];
  handleSearchChange: (value: string) => void;
  handleLoadMore: () => void;
  isLoading: boolean;
  isError: boolean;
  refetch: () => unknown;
  label?: string;
  noLabel?: boolean;
  placeholder?: string;
  searchPlaceholder?: string;
  emptyMessage?: string;
  disabled?: boolean;
  className?: string;
  /** Modo `multiple`: alta al vuelo cuando no hay resultados para lo escrito. */
  notFoundAction?: React.ReactNode;
};

/**
 * Wrapper genérico sobre GenericSearch/AutoComplete para cualquier
 * `useXxxSearch` que siga el esqueleto de la skill new-async-picker
 * (useInfiniteQuery + allItems/handleSearchChange/handleLoadMore). Cada
 * entidad expone su propio `XxxSearchField` de unas pocas líneas que sólo
 * conecta su hook acá — igual al patrón `CurrencySearchField`.
 */
export function EntitySearchField<T extends EntitySearchItem>({
  multiple,
  value,
  onValueChange,
  values,
  onValuesChange,
  allItems,
  handleSearchChange,
  handleLoadMore,
  isLoading,
  isError,
  refetch,
  label = "Buscar",
  noLabel,
  placeholder = "Selecciona...",
  searchPlaceholder = "Buscar...",
  emptyMessage = "No se encontraron resultados",
  disabled,
  className,
  notFoundAction,
}: EntitySearchFieldProps<T>) {
  const itemToOption = useCallback(
    (item: T): ComboBoxItemType<T> => ({
      value: item.id,
      label: item.label,
      entity: item,
    }),
    [],
  );

  const selectedOption = useMemo(() => {
    if (multiple || !value) return undefined;
    const found = allItems.find((item) => item.id === value);
    return found ? itemToOption(found) : undefined;
  }, [multiple, value, allItems, itemToOption]);

  const selectedOptions = useMemo(() => {
    if (!multiple) return undefined;
    return values
      .map((id) => allItems.find((item) => item.id === id))
      .filter((item): item is T => item !== undefined)
      .map(itemToOption);
  }, [multiple, values, allItems, itemToOption]);

  const handleSelect = useCallback(
    (selected: Option<T> | Option<T>[] | undefined) => {
      if (multiple) {
        const list = Array.isArray(selected) ? selected : [];
        onValuesChange(list.map((option) => option.entity as T));
        return;
      }
      const single = Array.isArray(selected) ? selected[0] : selected;
      onValueChange(single?.value, single?.entity);
    },
    [multiple, onValueChange, onValuesChange],
  );

  return (
    <GenericSearch<T>
      queryState={{ isLoading, isError, refetch }}
      allItems={allItems}
      fetchNextPage={handleLoadMore}
      onSearchChange={handleSearchChange}
      onItemSelect={handleSelect}
      itemToOption={itemToOption}
      label={label}
      noLabel={noLabel}
      placeholder={placeholder}
      searchPlaceholder={searchPlaceholder}
      emptyMessage={emptyMessage}
      value={selectedOption}
      values={selectedOptions}
      multiple={multiple}
      notFoundAction={notFoundAction}
      disabled={disabled}
      onClear={multiple ? undefined : () => onValueChange(undefined, undefined)}
      className={className}
    />
  );
}
