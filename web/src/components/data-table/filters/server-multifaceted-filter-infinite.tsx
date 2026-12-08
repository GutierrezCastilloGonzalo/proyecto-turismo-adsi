"use client";

import {
  CheckSquare,
  ChevronDown,
  ChevronUp,
  PlusCircle,
  Search,
} from "lucide-react";
import * as React from "react";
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
  CommandSeparator,
} from "@/components/ui/command";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Separator } from "@/components/ui/separator";
import { Spinner } from "@/components/ui/spinner";
import { cn } from "@/lib/utils";
import { usePopoverCommandInfiniteLoad } from "./use-popover-command-infinite-load";

export type ServerMultiOptionInfinite = {
  label: string;
  value: string;
  icon?: React.ComponentType<{ className?: string }>;
  /** Si se omite y hay `icon`, se usa `text-muted-foreground`. */
  iconClassName?: string;
};

export type ServerMultiFacetedFilterVariant = "button" | "inline";

interface ServerMultiFacetedFilterInfiniteProps {
  icon?: React.ComponentType<{ className?: string }>;
  title: string;
  options: ServerMultiOptionInfinite[];
  values?: string[];
  onChange: (values: string[] | undefined) => void;
  onSearch?: (search: string) => void;
  onLoadMore?: () => void;
  hasNextPage?: boolean;
  isLoadingMore?: boolean;
  isSearching?: boolean;
  searchPlaceholder?: string;
  variant?: ServerMultiFacetedFilterVariant;
}

export function ServerMultiFacetedFilterInfinite({
  title,
  options,
  values,
  onChange,
  onSearch,
  onLoadMore,
  hasNextPage = false,
  isLoadingMore = false,
  isSearching = false,
  searchPlaceholder,
  icon: Icon,
  variant = "button",
}: ServerMultiFacetedFilterInfiniteProps) {
  const [searchTerm, setSearchTerm] = React.useState("");
  const [open, setOpen] = React.useState(false);
  const scrollRef = React.useRef<HTMLDivElement>(null);
  const loadSentinelRef = React.useRef<HTMLDivElement>(null);
  const selectedSet = React.useMemo(() => new Set(values ?? []), [values]);

  const inlineLabel = React.useMemo(() => {
    if (selectedSet.size === 0) return title;
    if (selectedSet.size > 2) return `${selectedSet.size} seleccionados`;
    return options
      .filter((o) => selectedSet.has(o.value))
      .map((o) => o.label)
      .join(", ");
  }, [selectedSet, options, title]);

  // Manejo de búsqueda con debounce
  const debouncedSearch = useDebouncedCallback((value: string) => {
    if (onSearch) {
      onSearch(value);
    }
  }, 300);

  const handleSearchChange = (value: string) => {
    setSearchTerm(value);
    debouncedSearch(value);
  };

  usePopoverCommandInfiniteLoad({
    open,
    hasNextPage,
    isLoadingMore,
    onLoadMore,
    scrollRootRef: scrollRef,
    sentinelRef: loadSentinelRef,
    contentVersion: options.length,
  });

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger
        render={
          variant === "inline" ? (
            <button
              type="button"
              className={cn(
                "flex h-full w-full items-center gap-1.5 px-3 text-sm whitespace-nowrap outline-none",
                "text-muted-foreground transition-colors hover:text-foreground",
                "data-[state=open]:text-foreground",
                selectedSet.size > 0 && "text-foreground",
              )}
            />
          ) : (
            <Button
              variant="outline"
              size="sm"
              className={cn(
                "h-8 border-dashed",
                values && "border-emerald-500",
              )}
            />
          )
        }
      >
        {variant === "inline" ? (
          <>
            {Icon && (
              <Icon className="h-4 w-4 shrink-0 text-muted-foreground" />
            )}
            {selectedSet.size > 0 &&
            selectedSet.size <= 2 &&
            options.some((o) => selectedSet.has(o.value) && o.icon) ? (
              <span className="flex shrink-0 items-center gap-0.5">
                {options
                  .filter((o) => selectedSet.has(o.value) && o.icon)
                  .map((o) => {
                    const OptIcon = o.icon;
                    if (!OptIcon) return null;
                    return (
                      <OptIcon
                        key={o.value}
                        className={cn(
                          "h-3.5 w-3.5 shrink-0",
                          o.iconClassName ?? "text-muted-foreground",
                        )}
                      />
                    );
                  })}
              </span>
            ) : null}
            <span className="truncate">{inlineLabel}</span>
            {open ? (
              <ChevronUp className="ml-auto h-4 w-4 shrink-0 opacity-50" />
            ) : (
              <ChevronDown className="ml-auto h-4 w-4 shrink-0 opacity-50" />
            )}
          </>
        ) : (
          <>
            {Icon ? (
              <Icon className="mr-2 h-4 w-4" />
            ) : (
              <PlusCircle className="mr-2 h-4 w-4" />
            )}
            {title}
            {selectedSet.size > 0 && (
              <>
                <Separator orientation="vertical" className="mx-2 h-4" />
                <Badge
                  variant="secondary"
                  className="rounded-sm px-1 font-normal lg:hidden"
                >
                  {selectedSet.size}
                </Badge>
                <div className="hidden space-x-1 lg:flex">
                  {selectedSet.size > 2 ? (
                    <Badge
                      variant="secondary"
                      className="rounded-sm px-1 font-normal"
                    >
                      {selectedSet.size} seleccionados
                    </Badge>
                  ) : (
                    options
                      .filter((o) => selectedSet.has(o.value))
                      .map((o) => (
                        <Badge
                          key={o.value}
                          variant="secondary"
                          className="rounded-sm px-1 font-normal"
                        >
                          {o.label}
                        </Badge>
                      ))
                  )}
                </div>
              </>
            )}
          </>
        )}
      </PopoverTrigger>
      <PopoverContent className="w-[240px] p-0" align="start">
        <Command shouldFilter={false}>
          {onSearch && (
            <CommandInput
              placeholder={searchPlaceholder ?? title}
              value={searchTerm}
              onValueChange={handleSearchChange}
            />
          )}
          <CommandList ref={scrollRef} className="max-h-[300px]">
            {isSearching ? (
              <div className="flex items-center justify-center py-6">
                <Spinner className="h-4 w-4" />
              </div>
            ) : (
              <>
                <CommandEmpty className="py-6">
                  <Empty className="min-h-0 flex-none gap-3 rounded-none border-0 p-4 shadow-none md:p-4">
                    <EmptyHeader className="max-w-none gap-1.5">
                      <EmptyMedia variant="icon">
                        {Icon ? (
                          <Icon className="size-5" />
                        ) : (
                          <Search className="size-5" />
                        )}
                      </EmptyMedia>
                      <EmptyTitle className="text-sm font-medium">
                        Sin resultados
                      </EmptyTitle>
                      <EmptyDescription className="text-xs">
                        {searchTerm.trim()
                          ? `No hay coincidencias con «${searchTerm.trim()}». Prueba con otro término.`
                          : "No hay opciones que mostrar. Prueba a buscar con otro criterio."}
                      </EmptyDescription>
                    </EmptyHeader>
                  </Empty>
                </CommandEmpty>
                <CommandGroup>
                  {options.map((option) => {
                    const isSelected = selectedSet.has(option.value);
                    return (
                      <CommandItem
                        key={option.value}
                        onSelect={() => {
                          const next = new Set(selectedSet);
                          if (isSelected) next.delete(option.value);
                          else next.add(option.value);
                          const arr = Array.from(next);
                          onChange(arr.length ? arr : undefined);
                        }}
                      >
                        <div
                          className={cn(
                            "mr-2 flex h-4 w-4 items-center justify-center rounded-sm border border-primary",
                            isSelected ? "" : "opacity-50 [&_svg]:invisible",
                          )}
                        >
                          <CheckSquare className={cn("text-primary h-4 w-4")} />
                        </div>
                        {option.icon ? (
                          <option.icon
                            className={cn(
                              "mr-2 h-4 w-4 shrink-0",
                              option.iconClassName ?? "text-muted-foreground",
                            )}
                          />
                        ) : null}
                        <span>{option.label}</span>
                      </CommandItem>
                    );
                  })}
                  {isLoadingMore && (
                    <div className="flex items-center justify-center py-2">
                      <Spinner className="h-4 w-4" />
                      <span className="ml-2 text-xs text-muted-foreground">
                        Cargando más...
                      </span>
                    </div>
                  )}
                  {onLoadMore && hasNextPage ? (
                    <div
                      ref={loadSentinelRef}
                      aria-hidden
                      className="h-1 w-full shrink-0"
                    />
                  ) : null}
                </CommandGroup>
              </>
            )}
            {selectedSet.size > 0 && !isSearching && (
              <>
                <CommandSeparator />
                <CommandGroup>
                  <CommandItem
                    onSelect={() => {
                      onChange(undefined);
                      setOpen(false);
                    }}
                    className="justify-center text-center"
                  >
                    Limpiar filtros
                  </CommandItem>
                </CommandGroup>
              </>
            )}
          </CommandList>
        </Command>
      </PopoverContent>
    </Popover>
  );
}

export default ServerMultiFacetedFilterInfinite;
