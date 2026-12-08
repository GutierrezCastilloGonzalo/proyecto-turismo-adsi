"use client";

import {
  CheckIcon,
  ChevronsUpDownIcon,
  Loader2Icon,
  XIcon,
} from "lucide-react";
import type * as React from "react";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { FieldError } from "react-hook-form";
import { useDebouncedCallback } from "use-debounce";

import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
} from "@/components/ui/command";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { cn } from "@/lib/utils";

/** Forma mínima leída desde queryState (UseQueryResult de TanStack la cumple). */
export type AutocompleteQueryState = {
  isLoading?: boolean;
  isError?: boolean;
  error?: Error | null;
  refetch?: () => unknown;
};

export type Option<T> = {
  value: string;
  label: string;
  entity?: T;
  component?: React.ReactNode;
  disabled?: boolean;
};

type AutoCompleteProps<T> = {
  options?: Option<T>[];
  emptyMessage?: string;
  value?: Option<T> | Option<T>[];
  onValueChange?: (value: Option<T> | Option<T>[] | undefined) => void;
  isLoading?: boolean;
  disabled?: boolean;
  placeholder?: string;
  queryState?: AutocompleteQueryState;
  onSearchChange?: (searchTerm: string) => void;
  searchPlaceholder?: string;
  debounceMs?: number;
  notFoundAction?: React.ReactNode;
  onScrollEnd?: () => void;
  className?: string;
  clearable?: boolean;
  multiple?: boolean;
  maxSelected?: number;
  tagClassName?: string;
  multiplePlaceholder?: string;
  fieldError?: FieldError;
  hideTags?: boolean;
  selectedAction?: React.ReactNode;
};

export function AutoComplete<T = unknown>({
  options = [],
  placeholder = "Buscar...",
  emptyMessage = "No se encontraron resultados",
  value,
  onValueChange,
  disabled = false,
  isLoading: externalLoading = false,
  queryState,
  onSearchChange,
  searchPlaceholder,
  debounceMs = 300,
  notFoundAction,
  onScrollEnd,
  className,
  clearable = false,
  multiple = false,
  maxSelected,
  tagClassName,
  multiplePlaceholder = "Agregar más...",
  fieldError,
  hideTags = false,
  selectedAction,
}: AutoCompleteProps<T>) {
  const [open, setOpen] = useState(false);
  const [inputValue, setInputValue] = useState("");
  const listRef = useRef<HTMLDivElement>(null);
  const loadSentinelRef = useRef<HTMLDivElement>(null);

  const isRemoteSearch = Boolean(queryState && onSearchChange);
  const isLoading = isRemoteSearch
    ? Boolean(queryState?.isLoading)
    : externalLoading;
  const isError = Boolean(queryState?.isError);

  const selectedOptions = useMemo((): Option<T>[] => {
    if (!value) return [];
    return Array.isArray(value) ? value : [value];
  }, [value]);

  const selectedIds = useMemo(
    () => new Set(selectedOptions.map((option) => option.value)),
    [selectedOptions],
  );

  const debouncedSearch = useDebouncedCallback((term: string) => {
    if (!isRemoteSearch) return;
    onSearchChange?.(term);
  }, debounceMs);

  const handleSearchChange = useCallback(
    (term: string) => {
      setInputValue(term);
      debouncedSearch(term);
    },
    [debouncedSearch],
  );

  useEffect(() => {
    if (!open || !onScrollEnd) return;
    const root = listRef.current;
    const sentinel = loadSentinelRef.current;
    if (!root || !sentinel) return;

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          onScrollEnd();
        }
      },
      { root, rootMargin: "40px", threshold: 0 },
    );
    observer.observe(sentinel);
    return () => observer.disconnect();
  }, [open, onScrollEnd]);

  const triggerLabel = useMemo(() => {
    if (multiple) {
      if (selectedOptions.length === 0) return placeholder;
      if (hideTags) {
        return `${selectedOptions.length} seleccionado${selectedOptions.length === 1 ? "" : "s"}`;
      }
      return multiplePlaceholder;
    }
    return selectedOptions[0]?.label ?? placeholder;
  }, [multiple, selectedOptions, placeholder, hideTags, multiplePlaceholder]);

  function toggleOption(option: Option<T>) {
    if (option.disabled) return;

    if (multiple) {
      const exists = selectedIds.has(option.value);
      const next = exists
        ? selectedOptions.filter((item) => item.value !== option.value)
        : [...selectedOptions, option];

      if (
        !exists &&
        typeof maxSelected === "number" &&
        next.length > maxSelected
      ) {
        return;
      }

      onValueChange?.(next);
      return;
    }

    onValueChange?.(option);
    setOpen(false);
    setInputValue("");
  }

  function clearSelection(event: React.MouseEvent) {
    event.preventDefault();
    event.stopPropagation();
    onValueChange?.(multiple ? [] : undefined);
  }

  return (
    // `gap` en flex-col en vez de `space-y-*`: Base UI añade focus guards como
    // hijos del popover al abrirse y el margen automático movería el trigger.
    <div className={cn("flex w-full flex-col gap-2", className)}>
      {multiple && !hideTags && selectedOptions.length > 0 ? (
        <div className="flex flex-wrap gap-1.5">
          {selectedOptions.map((option) => (
            <Badge
              key={option.value}
              variant="secondary"
              className={cn("gap-1 pr-1", tagClassName)}
            >
              {option.label}
              {!disabled ? (
                <button
                  type="button"
                  className="rounded-sm p-0.5 hover:bg-muted"
                  aria-label={`Quitar ${option.label}`}
                  onClick={() =>
                    onValueChange?.(
                      selectedOptions.filter(
                        (item) => item.value !== option.value,
                      ),
                    )
                  }
                >
                  <XIcon className="size-3" />
                </button>
              ) : null}
            </Badge>
          ))}
        </div>
      ) : null}

      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger
          disabled={disabled}
          render={
            <Button
              type="button"
              variant="outline"
              role="combobox"
              aria-expanded={open}
              aria-invalid={Boolean(fieldError)}
              disabled={disabled}
              className="h-9 w-full justify-between font-normal"
            />
          }
        >
          <span
            className={cn(
              "truncate",
              selectedOptions.length === 0 && "text-muted-foreground",
            )}
          >
            {triggerLabel}
          </span>
          <span className="flex shrink-0 items-center gap-1">
            {clearable && selectedOptions.length > 0 && !disabled ? (
              <span
                role="button"
                tabIndex={-1}
                className="rounded-sm p-0.5 hover:bg-muted"
                onClick={clearSelection}
                onKeyDown={(event) => {
                  if (event.key === "Enter" || event.key === " ") {
                    clearSelection(event as unknown as React.MouseEvent);
                  }
                }}
              >
                <XIcon className="size-3.5 opacity-60" />
              </span>
            ) : null}
            <ChevronsUpDownIcon className="size-4 opacity-50" />
          </span>
        </PopoverTrigger>
        <PopoverContent
          align="start"
          className="w-(--anchor-width) min-w-72 p-0"
        >
          <Command shouldFilter={!isRemoteSearch}>
            <CommandInput
              value={inputValue}
              onValueChange={handleSearchChange}
              placeholder={searchPlaceholder ?? "Buscar..."}
              className="h-9"
            />
            <CommandList ref={listRef} className="max-h-64">
              {isLoading ? (
                <div className="flex items-center justify-center gap-2 py-6 text-sm text-muted-foreground">
                  <Loader2Icon className="size-4 animate-spin" />
                  Cargando...
                </div>
              ) : null}
              {isError ? (
                <div className="space-y-2 px-3 py-4 text-center text-sm">
                  <p className="text-destructive">Error al cargar los datos</p>
                  {queryState?.refetch ? (
                    <Button
                      type="button"
                      size="sm"
                      variant="outline"
                      onClick={() => queryState.refetch?.()}
                    >
                      Reintentar
                    </Button>
                  ) : null}
                </div>
              ) : null}
              {!isLoading && !isError ? (
                <>
                  <CommandEmpty>
                    <div className="space-y-2 py-2">
                      <p>{emptyMessage}</p>
                      {notFoundAction}
                    </div>
                  </CommandEmpty>
                  <CommandGroup>
                    {options.map((option) => {
                      const selected = selectedIds.has(option.value);
                      return (
                        <CommandItem
                          key={option.value}
                          value={`${option.label} ${option.value}`}
                          disabled={option.disabled}
                          onSelect={() => toggleOption(option)}
                        >
                          <CheckIcon
                            className={cn(
                              "size-4",
                              selected ? "opacity-100" : "opacity-0",
                            )}
                          />
                          {option.component ?? (
                            <span className="truncate">{option.label}</span>
                          )}
                        </CommandItem>
                      );
                    })}
                  </CommandGroup>
                  <div ref={loadSentinelRef} className="h-1 w-full" />
                </>
              ) : null}
            </CommandList>
          </Command>
          {selectedAction ? (
            <div className="border-t p-2">{selectedAction}</div>
          ) : null}
        </PopoverContent>
      </Popover>
    </div>
  );
}
