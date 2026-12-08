"use client";

import { useCallback, useMemo } from "react";

import {
  AutoComplete,
  type AutocompleteQueryState,
  type Option,
} from "@/components/ui/autocomplete";
import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";

export type ComboBoxItemType<V> = {
  value: string;
  label: string;
  entity?: V;
  component?: React.ReactNode;
  disabled?: boolean;
};

interface GenericSearchProps<T> {
  queryState?: AutocompleteQueryState;
  allItems: T[];
  fetchNextPage?: () => void;
  onSearchChange?: (value: string) => void;
  onItemSelect: (value: Option<T> | Option<T>[] | undefined) => void;
  itemToOption: (item: T) => ComboBoxItemType<T>;
  label?: string;
  placeholder?: string;
  searchPlaceholder?: string;
  emptyMessage?: string;
  notFoundAction?: React.ReactNode;
  selectedAction?: React.ReactNode;
  debounceMs?: number;
  className?: string;
  value?: Option<T>;
  values?: Option<T>[];
  disabled?: boolean;
  onClear?: () => void;
  noLabel?: boolean;
  multiple?: boolean;
  maxSelected?: number;
  tagClassName?: string;
  multiplePlaceholder?: string;
  hideTags?: boolean;
}

export default function GenericSearch<T>({
  queryState,
  allItems,
  fetchNextPage,
  onSearchChange,
  onItemSelect,
  itemToOption,
  label = "Buscar",
  placeholder = "Seleccionar...",
  searchPlaceholder = "Buscar...",
  emptyMessage = "No se encontraron resultados",
  notFoundAction,
  selectedAction,
  debounceMs = 400,
  className,
  value,
  values,
  disabled,
  onClear,
  noLabel,
  multiple = false,
  maxSelected,
  tagClassName,
  multiplePlaceholder = "Agregar más...",
  hideTags = false,
}: GenericSearchProps<T>) {
  const options: ComboBoxItemType<T>[] = useMemo(
    () => allItems.map((item) => itemToOption(item)),
    [allItems, itemToOption],
  );

  const handleItemSelect = useCallback(
    (selectedValue: Option<T> | Option<T>[] | undefined) => {
      if (multiple) {
        const newValues = Array.isArray(selectedValue) ? selectedValue : [];
        if (newValues.length === 0) {
          onClear?.();
        }
        onItemSelect(newValues);
        return;
      }

      const singleValue = Array.isArray(selectedValue)
        ? selectedValue[0]
        : selectedValue;

      if (!singleValue?.value) {
        onClear?.();
        onItemSelect(undefined);
        return;
      }
      onItemSelect(singleValue);
    },
    [onItemSelect, onClear, multiple],
  );

  const handleSearchChange = useCallback(
    (searchValue: string) => {
      if (onSearchChange && searchValue !== "None") {
        onSearchChange(searchValue.trim());
      }
    },
    [onSearchChange],
  );

  const _valuesKey = useMemo(() => {
    if (!multiple || !values || values.length === 0) return "";
    return values
      .map((item) => item.value)
      .sort()
      .join(",");
  }, [multiple, values]);

  const autoCompleteValue = useMemo(() => {
    if (multiple) {
      if (!values || values.length === 0) return undefined;
      return [...values];
    }
    return value || undefined;
  }, [multiple, value, values]);

  return (
    <div className="w-full space-y-2">
      {!noLabel ? (
        <Label htmlFor="generic-search" className="text-sm font-medium">
          {label}
        </Label>
      ) : null}

      <AutoComplete<T>
        disabled={disabled}
        {...(queryState ? { queryState } : {})}
        options={options}
        value={autoCompleteValue}
        onValueChange={handleItemSelect}
        {...(onSearchChange ? { onSearchChange: handleSearchChange } : {})}
        {...(fetchNextPage ? { onScrollEnd: fetchNextPage } : {})}
        placeholder={placeholder}
        searchPlaceholder={searchPlaceholder}
        emptyMessage={emptyMessage}
        {...(notFoundAction ? { notFoundAction } : {})}
        {...(selectedAction ? { selectedAction } : {})}
        {...(debounceMs ? { debounceMs } : {})}
        className={cn("w-full min-w-0", className)}
        clearable={Boolean(onClear)}
        multiple={multiple}
        maxSelected={maxSelected}
        tagClassName={tagClassName}
        multiplePlaceholder={multiplePlaceholder}
        hideTags={hideTags}
      />
    </div>
  );
}
